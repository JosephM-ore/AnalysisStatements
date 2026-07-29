#!/usr/bin/env python3
import csv
import http.cookiejar
import io
import json
import re
import sys
import uuid
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

from pypdf import PdfReader

BASE_URL = "http://localhost:5299"
ROOT = Path("/workspaces/AnalysisStatements")
SOURCE = ROOT / "Analyisis Statements"
OUTPUT = ROOT / "Baseline" / "e2e_output"

CHILD_FILES = sorted(SOURCE.glob("Subsidiary Account Analysis Statement *.pdf"))
PARENT_FILES = sorted(SOURCE.glob("Family Parent Analysis Statement *.pdf"))
ALIAS_PATH = SOURCE / "config" / "default_aliases.json"

EXPECTED_ACCOUNTS = 6
EXPECTED_LINE_ITEMS = 14
EXPECTED_GRAND_TOTAL = "657.38"
EXPECTED_CSV_ROWS = 39


def fail(message: str) -> None:
    raise RuntimeError(message)


def build_client() -> urllib.request.OpenerDirector:
    cookie_jar = http.cookiejar.CookieJar()
    return urllib.request.build_opener(
        urllib.request.HTTPCookieProcessor(cookie_jar)
    )


def request_bytes(
    client: urllib.request.OpenerDirector,
    path: str,
    data: bytes | None = None,
    headers: dict[str, str] | None = None,
    method: str | None = None,
) -> tuple[int, dict[str, str], bytes]:
    request = urllib.request.Request(
        BASE_URL + path,
        data=data,
        headers=headers or {},
        method=method,
    )

    try:
        with client.open(request, timeout=120) as response:
            return (
                response.status,
                dict(response.headers.items()),
                response.read(),
            )
    except urllib.error.HTTPError as error:
        return (
            error.code,
            dict(error.headers.items()),
            error.read(),
        )


def get_token(client: urllib.request.OpenerDirector) -> tuple[str, str]:
    status, _, body = request_bytes(client, "/")
    if status != 200:
        fail(f"GET / returned HTTP {status}")

    html = body.decode("utf-8", errors="replace")
    match = re.search(
        r'name="__RequestVerificationToken"[^>]*value="([^"]+)"',
        html,
    )
    if not match:
        match = re.search(
            r'value="([^"]+)"[^>]*name="__RequestVerificationToken"',
            html,
        )
    if not match:
        fail("No antiforgery token was found on GET /")

    return match.group(1), html


def encode_form(values: dict[str, str]) -> bytes:
    return urllib.parse.urlencode(values).encode("utf-8")


def encode_multipart(
    fields: dict[str, str],
    files: list[tuple[str, Path]],
) -> tuple[bytes, str]:
    boundary = "----FamilyRollupBoundary" + uuid.uuid4().hex
    buffer = io.BytesIO()

    def write(value: str | bytes) -> None:
        buffer.write(value.encode("utf-8") if isinstance(value, str) else value)

    for name, value in fields.items():
        write(f"--{boundary}\r\n")
        write(
            f'Content-Disposition: form-data; name="{name}"\r\n\r\n'
        )
        write(value)
        write("\r\n")

    for field_name, path in files:
        write(f"--{boundary}\r\n")
        write(
            "Content-Disposition: form-data; "
            f'name="{field_name}"; filename="{path.name}"\r\n'
        )
        write("Content-Type: application/pdf\r\n\r\n")
        write(path.read_bytes())
        write("\r\n")

    write(f"--{boundary}--\r\n")
    return buffer.getvalue(), boundary


def assert_contains(text: str, values: list[str], label: str) -> None:
    missing = [value for value in values if value not in text]
    if missing:
        fail(f"{label} is missing: {', '.join(missing)}")


def validate_csv(data: bytes, output_path: Path) -> None:
    output_path.write_bytes(data)
    text = data.decode("utf-8-sig")
    rows = list(csv.reader(io.StringIO(text, newline="")))

    if len(rows) != EXPECTED_CSV_ROWS:
        fail(
            f"CSV expected {EXPECTED_CSV_ROWS} rows, found {len(rows)}"
        )

    flattened = "\n".join(" | ".join(row) for row in rows)
    assert_contains(
        flattened,
        [
            "Line Item Audit (Human Verification)",
            "Relationship Statement Math",
            "Subsidiary Account Inputs",
            EXPECTED_GRAND_TOTAL,
        ],
        "CSV",
    )


def validate_pdf(data: bytes, output_path: Path) -> None:
    output_path.write_bytes(data)
    reader = PdfReader(io.BytesIO(data))

    if len(reader.pages) != 2:
        fail(f"PDF expected 2 pages, found {len(reader.pages)}")

    for index, page in enumerate(reader.pages, start=1):
        width = float(page.mediabox.width)
        height = float(page.mediabox.height)
        if abs(width - 612.0) > 0.1 or abs(height - 792.0) > 0.1:
            fail(
                f"PDF page {index} expected 612x792, "
                f"found {width:.2f}x{height:.2f}"
            )

    text = "\n".join(page.extract_text() or "" for page in reader.pages)
    assert_contains(
        text,
        [
            "FAMILY RELATIONSHIP ROLL UP",
            "BALANCE REQUIREMENTS",
            "NET EARNINGS",
            "RELATIONSHIP ACCOUNT SUMMARY",
            "SERVICE CHARGE DETAIL",
            "SERVICE SUMMARY",
            "ACCOUNT HISTORY",
            EXPECTED_GRAND_TOTAL,
        ],
        "PDF",
    )


def check_health() -> None:
    client = build_client()
    status, headers, body = request_bytes(client, "/healthz")
    if status != 200:
        fail(f"GET /healthz returned HTTP {status}")

    payload = json.loads(body.decode("utf-8"))
    if payload.get("status") != "ok":
        fail(f"Unexpected health payload: {payload}")
    if not payload.get("version"):
        fail(f"Health payload has no version: {payload}")

    print(f"PASS health: {payload}")


def check_missing_upload_error() -> None:
    client = build_client()
    token, _ = get_token(client)
    data = encode_form(
        {
            "__RequestVerificationToken": token,
            "alias_json": ALIAS_PATH.read_text(encoding="utf-8"),
            "relationship_credit_rate": "0.25",
            "relationship_reserve_percent": "10.0",
            "relationship_business_name": "",
            "relationship_business_address": "",
            "relationship_contact_name": "",
            "relationship_contact_phone": "",
        }
    )
    status, _, body = request_bytes(
        client,
        "/analyze",
        data=data,
        headers={"Content-Type": "application/x-www-form-urlencoded"},
        method="POST",
    )
    html = body.decode("utf-8", errors="replace")
    if status != 200:
        fail(f"Missing-upload POST returned HTTP {status}")
    assert_contains(
        html,
        ["Upload at least one subsidiary statement PDF."],
        "Missing-upload response",
    )
    print("PASS missing-upload error handling")


def run_sample_workflow() -> None:
    client = build_client()
    token, _ = get_token(client)
    data = encode_form(
        {
            "__RequestVerificationToken": token,
            "relationship_business_name": "",
            "relationship_business_address": "",
            "relationship_contact_name": "",
            "relationship_contact_phone": "",
        }
    )
    status, _, body = request_bytes(
        client,
        "/analyze-sample",
        data=data,
        headers={"Content-Type": "application/x-www-form-urlencoded"},
        method="POST",
    )
    html = body.decode("utf-8", errors="replace")
    if status != 200:
        fail(f"POST /analyze-sample returned HTTP {status}")

    assert_contains(
        html,
        [
            "FAMILY RELATIONSHIP ROLL UP",
            "Roll-Up Summary",
            "Parent Comparison (Relationship)",
            "Parent Comparison (Service Line Items)",
            EXPECTED_GRAND_TOTAL,
        ],
        "Sample-analysis HTML",
    )

    csv_status, csv_headers, csv_data = request_bytes(
        client,
        "/download-rollup-csv",
    )
    if csv_status != 200:
        fail(f"Sample CSV download returned HTTP {csv_status}")
    if "text/csv" not in csv_headers.get("Content-Type", ""):
        fail(f"Unexpected sample CSV content type: {csv_headers}")
    validate_csv(csv_data, OUTPUT / "sample_rollup.csv")

    pdf_status, pdf_headers, pdf_data = request_bytes(
        client,
        "/download-statement-pdf",
    )
    if pdf_status != 200:
        fail(f"Sample PDF download returned HTTP {pdf_status}")
    if "application/pdf" not in pdf_headers.get("Content-Type", ""):
        fail(f"Unexpected sample PDF content type: {pdf_headers}")
    validate_pdf(pdf_data, OUTPUT / "sample_statement.pdf")

    print("PASS sample analysis, CSV download, and PDF download")


def run_upload_workflow() -> None:
    if len(CHILD_FILES) != EXPECTED_ACCOUNTS:
        fail(
            f"Expected {EXPECTED_ACCOUNTS} subsidiary PDFs, "
            f"found {len(CHILD_FILES)}"
        )
    if not PARENT_FILES:
        fail("No family parent PDF was found")

    client = build_client()
    token, _ = get_token(client)
    fields = {
        "__RequestVerificationToken": token,
        "alias_json": ALIAS_PATH.read_text(encoding="utf-8"),
        "relationship_credit_rate": "0.25",
        "relationship_reserve_percent": "10.0",
        "relationship_business_name": "E2E Family Relationship",
        "relationship_business_address": "123 Test Street\nCorona, CA 92882",
        "relationship_contact_name": "Regression Contact",
        "relationship_contact_phone": "555-0100",
    }
    files = [("child_pdfs", path) for path in CHILD_FILES]
    files.append(("parent_pdf", PARENT_FILES[0]))
    data, boundary = encode_multipart(fields, files)

    status, _, body = request_bytes(
        client,
        "/analyze",
        data=data,
        headers={"Content-Type": f"multipart/form-data; boundary={boundary}"},
        method="POST",
    )
    html = body.decode("utf-8", errors="replace")
    if status != 200:
        fail(f"POST /analyze returned HTTP {status}")

    assert_contains(
        html,
        [
            "E2E Family Relationship",
            "123 Test Street",
            "Regression Contact",
            "555-0100",
            "Parent Comparison (Relationship)",
            "Parent Comparison (Service Line Items)",
            EXPECTED_GRAND_TOTAL,
        ],
        "Upload-analysis HTML",
    )

    csv_status, _, csv_data = request_bytes(client, "/download-rollup-csv")
    if csv_status != 200:
        fail(f"Upload CSV download returned HTTP {csv_status}")
    validate_csv(csv_data, OUTPUT / "upload_rollup.csv")

    pdf_status, _, pdf_data = request_bytes(client, "/download-statement-pdf")
    if pdf_status != 200:
        fail(f"Upload PDF download returned HTTP {pdf_status}")
    validate_pdf(pdf_data, OUTPUT / "upload_statement.pdf")

    pdf_text = "\n".join(
        page.extract_text() or ""
        for page in PdfReader(io.BytesIO(pdf_data)).pages
    )
    assert_contains(
        pdf_text,
        [
            "E2E Family Relationship",
            "Regression Contact",
            "555-0100",
        ],
        "Upload PDF display fields",
    )

    print("PASS six-file upload, parent comparison, CSV, and PDF workflow")


def main() -> None:
    OUTPUT.mkdir(parents=True, exist_ok=True)
    check_health()
    check_missing_upload_error()
    run_sample_workflow()
    run_upload_workflow()
    print()
    print("PASS: Complete ASP.NET end-to-end regression suite.")
    print(f"Outputs: {OUTPUT}")


if __name__ == "__main__":
    try:
        main()
    except Exception as error:
        print(f"FAIL: {error}", file=sys.stderr)
        raise
