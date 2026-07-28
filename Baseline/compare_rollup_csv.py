import csv
from pathlib import Path
from typing import List


BASELINE_DIRECTORY = Path(
    "/workspaces/AnalysisStatements/Baseline"
)

PYTHON_PATH = (
    BASELINE_DIRECTORY /
    "python_rollup.csv"
)

CSHARP_PATH = (
    BASELINE_DIRECTORY /
    "csharp_rollup.csv"
)


def read_rows(path: Path) -> List[List[str]]:
    with path.open(
        "r",
        encoding="utf-8-sig",
        newline="",
    ) as csv_file:
        return list(csv.reader(csv_file))


def main() -> None:
    if not PYTHON_PATH.exists():
        raise FileNotFoundError(
            f"Python CSV baseline not found: {PYTHON_PATH}"
        )

    if not CSHARP_PATH.exists():
        raise FileNotFoundError(
            f"C# CSV baseline not found: {CSHARP_PATH}"
        )

    python_rows = read_rows(PYTHON_PATH)
    csharp_rows = read_rows(CSHARP_PATH)

    differences: List[str] = []

    maximum_rows = max(
        len(python_rows),
        len(csharp_rows),
    )

    for row_index in range(maximum_rows):
        row_number = row_index + 1

        if row_index >= len(python_rows):
            differences.append(
                f"Row {row_number}: "
                "unexpected C# row "
                f"{csharp_rows[row_index]!r}"
            )
            continue

        if row_index >= len(csharp_rows):
            differences.append(
                f"Row {row_number}: "
                "missing C# row; "
                f"Python={python_rows[row_index]!r}"
            )
            continue

        python_row = python_rows[row_index]
        csharp_row = csharp_rows[row_index]

        maximum_columns = max(
            len(python_row),
            len(csharp_row),
        )

        for column_index in range(maximum_columns):
            column_number = column_index + 1

            if column_index >= len(python_row):
                differences.append(
                    f"Row {row_number}, "
                    f"column {column_number}: "
                    "unexpected C# cell "
                    f"{csharp_row[column_index]!r}"
                )
                continue

            if column_index >= len(csharp_row):
                differences.append(
                    f"Row {row_number}, "
                    f"column {column_number}: "
                    "missing C# cell; "
                    f"Python={python_row[column_index]!r}"
                )
                continue

            python_cell = python_row[column_index]
            csharp_cell = csharp_row[column_index]

            if python_cell != csharp_cell:
                differences.append(
                    f"Row {row_number}, "
                    f"column {column_number}: "
                    f"Python={python_cell!r}, "
                    f"C#={csharp_cell!r}"
                )

    print("===== CSV COMPARISON =====")
    print(f"Python rows: {len(python_rows)}")
    print(f"C# rows: {len(csharp_rows)}")
    print(f"Differences: {len(differences)}")

    if not differences:
        print()
        print(
            "PASS: Python and C# normalized CSV content match."
        )
        return

    print()

    for difference in differences:
        print(difference)

    raise SystemExit(1)


if __name__ == "__main__":
    main()
