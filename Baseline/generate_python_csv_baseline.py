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
    "python_rollup.csv"
)

sys.path.insert(
    0,
    str(SOURCE_DIRECTORY),
)

from parser import analyze_statements, to_csv  # noqa: E402


def main() -> None:
    alias_path = (
        SOURCE_DIRECTORY /
        "config" /
        "default_aliases.json"
    )

    alias_config = json.loads(
        alias_path.read_text()
    )

    pdf_paths = sorted(
        SOURCE_DIRECTORY.glob(
            "Subsidiary Account Analysis Statement *.pdf"
        ),
        key=lambda path: str(path).lower(),
    )

    if not pdf_paths:
        raise RuntimeError(
            "No subsidiary sample PDFs were found in "
            f"{SOURCE_DIRECTORY}"
        )

    child_payloads = [
        (
            pdf_path.name,
            pdf_path.read_bytes(),
        )
        for pdf_path in pdf_paths
    ]

    result = analyze_statements(
        child_payloads,
        alias_config,
        relationship_credit_rate_percent=0.25,
        relationship_reserve_percent=10.0,
    )

    csv_text = to_csv(result)

    OUTPUT_PATH.parent.mkdir(
        parents=True,
        exist_ok=True,
    )

    OUTPUT_PATH.write_text(
        csv_text,
        newline="",
    )

    print("===== PYTHON CSV BASELINE =====")
    print(f"Output: {OUTPUT_PATH}")
    print(f"Accounts: {len(result.get('accounts', []))}")
    print(f"Rollup items: {len(result.get('rollup', {}))}")


if __name__ == "__main__":
    main()
