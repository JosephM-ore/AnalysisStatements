import json
import re
from difflib import unified_diff
from pathlib import Path
from typing import Any

from pypdf import PdfReader


BASELINE_DIRECTORY = Path(
    "/workspaces/AnalysisStatements/Baseline"
)

PYTHON_PATH = (
    BASELINE_DIRECTORY /
    "python_relationship_statement.pdf"
)

CSHARP_PATH = (
    BASELINE_DIRECTORY /
    "csharp_relationship_statement.pdf"
)

OUTPUT_DIRECTORY = (
    BASELINE_DIRECTORY /
    "pdf_text_comparison"
)

REQUIRED_SECTIONS = [
    "FAMILY RELATIONSHIP ROLL UP",
    "BALANCE REQUIREMENTS",
    "NET EARNINGS",
    "RELATIONSHIP ACCOUNT SUMMARY",
    "SERVICE CHARGE DETAIL",
    "SERVICE SUMMARY",
    "ACCOUNT HISTORY",
]

REQUIRED_VALUES = [
    "657.38",
    "303.10",
    "355.87",
    "3,965,376.59",
    "8,600,133",
]


def normalize_text(value: str) -> str:
    value = value.replace("\r\n", "\n")
    value = value.replace("\r", "\n")
    value = value.replace("\u00a0", " ")

    normalized_lines = []

    for line in value.splitlines():
        line = re.sub(r"\s+", " ", line).strip()

        if line:
            normalized_lines.append(line)

    return "\n".join(normalized_lines)


def inspect_pdf(path: Path) -> dict[str, Any]:
    if not path.exists():
        raise FileNotFoundError(
            f"PDF was not found: {path}"
        )

    reader = PdfReader(path)

    pages = []
    full_text_parts = []

    for page_number, page in enumerate(
        reader.pages,
        start=1,
    ):
        raw_text = page.extract_text() or ""
        normalized_text = normalize_text(raw_text)

        page_width = float(page.mediabox.width)
        page_height = float(page.mediabox.height)

        pages.append(
            {
                "page_number": page_number,
                "width": page_width,
                "height": page_height,
                "text": normalized_text,
            }
        )

        full_text_parts.append(normalized_text)

    return {
        "path": str(path),
        "bytes": path.stat().st_size,
        "page_count": len(reader.pages),
        "title": (
            reader.metadata.title
            if reader.metadata
            else None
        ),
        "pages": pages,
        "full_text": "\n".join(full_text_parts),
    }


def validate_structure(
    label: str,
    result: dict[str, Any],
) -> list[str]:
    problems: list[str] = []

    if result["page_count"] != 2:
        problems.append(
            f"{label}: expected 2 pages, "
            f"found {result['page_count']}."
        )

    for page in result["pages"]:
        width = page["width"]
        height = page["height"]

        if abs(width - 612.0) > 0.1:
            problems.append(
                f"{label} page "
                f"{page['page_number']}: "
                f"expected width 612, found {width:.2f}."
            )

        if abs(height - 792.0) > 0.1:
            problems.append(
                f"{label} page "
                f"{page['page_number']}: "
                f"expected height 792, found "
                f"{height:.2f}."
            )

    full_text = result["full_text"]

    for section in REQUIRED_SECTIONS:
        if section not in full_text:
            problems.append(
                f"{label}: missing required section "
                f"{section!r}."
            )

    for value in REQUIRED_VALUES:
        if value not in full_text:
            problems.append(
                f"{label}: required value "
                f"{value!r} was not found."
            )

    return problems


def write_text_outputs(
    python_result: dict[str, Any],
    csharp_result: dict[str, Any],
) -> None:
    OUTPUT_DIRECTORY.mkdir(
        parents=True,
        exist_ok=True,
    )

    for result_name, result in [
        ("python", python_result),
        ("csharp", csharp_result),
    ]:
        for page in result["pages"]:
            output_path = (
                OUTPUT_DIRECTORY /
                (
                    f"{result_name}_page_"
                    f"{page['page_number']}.txt"
                )
            )

            output_path.write_text(
                page["text"] + "\n",
                encoding="utf-8",
            )

    python_lines = python_result["full_text"].splitlines()
    csharp_lines = csharp_result["full_text"].splitlines()

    text_diff = "\n".join(
        unified_diff(
            python_lines,
            csharp_lines,
            fromfile="python_relationship_statement",
            tofile="csharp_relationship_statement",
            lineterm="",
        )
    )

    (
        OUTPUT_DIRECTORY /
        "normalized_text.diff"
    ).write_text(
        text_diff + ("\n" if text_diff else ""),
        encoding="utf-8",
    )


def main() -> None:
    python_result = inspect_pdf(PYTHON_PATH)
    csharp_result = inspect_pdf(CSHARP_PATH)

    problems: list[str] = []

    problems.extend(
        validate_structure(
            "Python",
            python_result,
        )
    )

    problems.extend(
        validate_structure(
            "C#",
            csharp_result,
        )
    )

    write_text_outputs(
        python_result,
        csharp_result,
    )

    summary = {
        "python": {
            "bytes": python_result["bytes"],
            "page_count": python_result["page_count"],
            "title": python_result["title"],
            "page_sizes": [
                {
                    "width": page["width"],
                    "height": page["height"],
                }
                for page in python_result["pages"]
            ],
        },
        "csharp": {
            "bytes": csharp_result["bytes"],
            "page_count": csharp_result["page_count"],
            "title": csharp_result["title"],
            "page_sizes": [
                {
                    "width": page["width"],
                    "height": page["height"],
                }
                for page in csharp_result["pages"]
            ],
        },
        "problems": problems,
    }

    summary_path = OUTPUT_DIRECTORY / "summary.json"

    summary_path.write_text(
        json.dumps(summary, indent=2) + "\n",
        encoding="utf-8",
    )

    print(
        "===== RELATIONSHIP PDF "
        "STRUCTURE/TEXT COMPARISON ====="
    )
    print(f"Python pages: {python_result['page_count']}")
    print(f"C# pages: {csharp_result['page_count']}")
    print(f"Python bytes: {python_result['bytes']}")
    print(f"C# bytes: {csharp_result['bytes']}")
    print(f"Structural/text problems: {len(problems)}")
    print(
        "Normalized text diff: "
        f"{OUTPUT_DIRECTORY / 'normalized_text.diff'}"
    )
    print(f"Summary: {summary_path}")

    if problems:
        print()

        for problem in problems:
            print(problem)

        raise SystemExit(1)

    print()
    print(
        "PASS: Both relationship PDFs have "
        "the required two-page structure."
    )
    print(
        "PASS: Required statement sections "
        "and financial values are present."
    )


if __name__ == "__main__":
    main()
