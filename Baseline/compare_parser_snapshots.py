import json
import math
from pathlib import Path
from typing import Any


BASELINE_DIRECTORY = Path(
    "/workspaces/AnalysisStatements/Baseline"
)

PYTHON_PATH = (
    BASELINE_DIRECTORY /
    "python_subsidiary_baseline.json"
)

CSHARP_PATH = (
    BASELINE_DIRECTORY /
    "csharp_subsidiary_baseline.json"
)

NUMERIC_TOLERANCE = 0.005

COMPARISON_FIELDS = [
    "filename",
    "account_id",
    "business_name",
    "relationship_parent_account_id",
    "statement_type",
    "period_start",
    "period_end",
    "period_days",
    "service_row_count",
    "service_rows",
    "items",
    "statement_total",
    "service_detail_total",
    "service_detail_reconciliation_delta",
    "analyzed_charges",
    "earnings_credit",
    "analyzed_charges_due_after_credit",
    "fees_passed_to_parent",
    "average_daily_book_balance",
    "average_daily_collected_balance",
    "less_average_daily_float",
    "service_balance_required",
    "service_balance_required_source",
    "account_history_average_ledger_balance",
    "account_history_balance_supporting_services",
    "account_history_excess_deficit_balance",
]


def load_json(path: Path) -> Any:
    if not path.exists():
        raise FileNotFoundError(
            f"Required snapshot does not exist: {path}"
        )

    return json.loads(
        path.read_text(encoding="utf-8")
    )


def is_number(value: Any) -> bool:
    return (
        isinstance(value, (int, float))
        and not isinstance(value, bool)
    )


def compare_values(
    python_value: Any,
    csharp_value: Any,
    path: str,
    differences: list[str],
) -> None:
    if python_value is None or csharp_value is None:
        if python_value != csharp_value:
            differences.append(
                f"{path}: "
                f"Python={python_value!r}, "
                f"C#={csharp_value!r}"
            )
        return

    if (
        is_number(python_value)
        and is_number(csharp_value)
    ):
        if not math.isclose(
            float(python_value),
            float(csharp_value),
            abs_tol=NUMERIC_TOLERANCE,
            rel_tol=0.0,
        ):
            differences.append(
                f"{path}: "
                f"Python={python_value}, "
                f"C#={csharp_value}"
            )
        return

    if isinstance(python_value, dict):
        if not isinstance(csharp_value, dict):
            differences.append(
                f"{path}: Python is object, "
                f"C# is {type(csharp_value).__name__}"
            )
            return

        python_keys = set(python_value)
        csharp_keys = set(csharp_value)

        for missing_key in sorted(
            python_keys - csharp_keys
        ):
            differences.append(
                f"{path}.{missing_key}: "
                "missing from C#"
            )

        for extra_key in sorted(
            csharp_keys - python_keys
        ):
            differences.append(
                f"{path}.{extra_key}: "
                "extra in C#"
            )

        for key in sorted(
            python_keys & csharp_keys
        ):
            compare_values(
                python_value[key],
                csharp_value[key],
                f"{path}.{key}",
                differences,
            )
        return

    if isinstance(python_value, list):
        if not isinstance(csharp_value, list):
            differences.append(
                f"{path}: Python is list, "
                f"C# is {type(csharp_value).__name__}"
            )
            return

        if len(python_value) != len(csharp_value):
            differences.append(
                f"{path}: "
                f"Python count={len(python_value)}, "
                f"C# count={len(csharp_value)}"
            )

        for index, (
            python_item,
            csharp_item,
        ) in enumerate(
            zip(python_value, csharp_value)
        ):
            compare_values(
                python_item,
                csharp_item,
                f"{path}[{index}]",
                differences,
            )
        return

    if python_value != csharp_value:
        differences.append(
            f"{path}: "
            f"Python={python_value!r}, "
            f"C#={csharp_value!r}"
        )


def select_comparison_fields(
    statement: dict[str, Any],
) -> dict[str, Any]:
    return {
        field: statement.get(field)
        for field in COMPARISON_FIELDS
    }


def index_statements(
    statements: list[dict[str, Any]],
) -> dict[str, dict[str, Any]]:
    return {
        str(statement["account_id"]): statement
        for statement in statements
    }


def main() -> int:
    python_data = load_json(PYTHON_PATH)
    csharp_data = load_json(CSHARP_PATH)

    python_by_account = index_statements(
        python_data
    )

    csharp_by_account = index_statements(
        csharp_data
    )

    python_accounts = set(python_by_account)
    csharp_accounts = set(csharp_by_account)

    differences: list[str] = []

    for missing_account in sorted(
        python_accounts - csharp_accounts
    ):
        differences.append(
            f"Account {missing_account}: "
            "missing from C# snapshot"
        )

    for extra_account in sorted(
        csharp_accounts - python_accounts
    ):
        differences.append(
            f"Account {extra_account}: "
            "extra in C# snapshot"
        )

    common_accounts = sorted(
        python_accounts & csharp_accounts
    )

    for account_id in common_accounts:
        python_statement = select_comparison_fields(
            python_by_account[account_id]
        )

        csharp_statement = select_comparison_fields(
            csharp_by_account[account_id]
        )

        compare_values(
            python_statement,
            csharp_statement,
            f"Account {account_id}",
            differences,
        )

    print("===== PARSER SNAPSHOT COMPARISON =====")
    print(
        f"Python statements: {len(python_data)}"
    )
    print(
        f"C# statements: {len(csharp_data)}"
    )
    print(
        f"Accounts compared: {len(common_accounts)}"
    )
    print(
        f"Differences: {len(differences)}"
    )

    if differences:
        print()
        print("===== DIFFERENCES =====")

        for difference in differences:
            print(difference)

        return 1

    print()
    print(
        "PASS: All selected parser fields match."
    )

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
