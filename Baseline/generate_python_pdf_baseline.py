import json
import sys
from pathlib import Path


REPOSITORY_ROOT = Path(
    "/workspaces/AnalysisStatements"
)

SOURCE_DIRECTORY = (
    REPOSITORY_ROOT /
    "Analyisis Statements"
)

OUTPUT_PATH = (
    REPOSITORY_ROOT /
    "Baseline" /
    "python_relationship_statement.pdf"
)

sys.path.insert(
    0,
    str(SOURCE_DIRECTORY),
)

from app import (  # noqa: E402
    _apply_relationship_display_fields,
    _build_statement_pdf,
)
from parser import analyze_statements  # noqa: E402


def main() -> None:
    alias_path = (
        SOURCE_DIRECTORY /
        "config" /
        "default_aliases.json"
    )

    alias_config = json.loads(
        alias_path.read_text(
            encoding="utf-8"
        )
    )

    child_paths = sorted(
        SOURCE_DIRECTORY.glob(
            "Subsidiary Account Analysis Statement *.pdf"
        ),
        key=lambda path: str(path).lower(),
    )

    if not child_paths:
        raise RuntimeError(
            "No subsidiary sample PDFs were found in "
            f"{SOURCE_DIRECTORY}"
        )

    child_payloads = [
        (
            path.name,
            path.read_bytes(),
        )
        for path in child_paths
    ]

    result = analyze_statements(
        child_payloads,
        alias_config,
        relationship_credit_rate_percent=0.25,
        relationship_reserve_percent=10.0,
    )

    _apply_relationship_display_fields(
        result,
        business_name="",
        business_address="",
        contact_name="",
        contact_phone="",
    )

    pdf_data = _build_statement_pdf(result)

    if not pdf_data.startswith(b"%PDF-"):
        raise RuntimeError(
            "Generated data does not have a valid PDF header."
        )

    OUTPUT_PATH.parent.mkdir(
        parents=True,
        exist_ok=True,
    )

    OUTPUT_PATH.write_bytes(pdf_data)

    print("===== PYTHON PDF BASELINE =====")
    print(f"Output: {OUTPUT_PATH}")
    print(f"Bytes: {len(pdf_data)}")
    print(
        "Accounts: "
        f"{len(result.get('accounts', []))}"
    )
    print(
        "Rollup items: "
        f"{len(result.get('rollup', {}))}"
    )
    print(
        "Grand total: "
        f"{float(result.get('grand_total', 0.0)):.2f}"
    )


if __name__ == "__main__":
    main()
