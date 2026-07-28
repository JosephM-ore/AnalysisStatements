import json
import sys
from pathlib import Path

SOURCE_DIR = Path(
    "/workspaces/AnalysisStatements/Analyisis Statements"
)

sys.path.insert(0, str(SOURCE_DIR))

from parser import parse_statement


def load_alias_config():
    config_path = SOURCE_DIR / "config" / "default_aliases.json"

    with config_path.open("r", encoding="utf-8") as config_file:
        return json.load(config_file)


def build_statement_snapshot(statement):
    return {
        "filename": statement.get("filename"),
        "account_id": statement.get("account_id"),
        "business_name": statement.get("business_name"),
        "relationship_parent_account_id": statement.get(
            "relationship_parent_account_id"
        ),
        "statement_type": statement.get("statement_type"),
        "period_start": statement.get("period_start"),
        "period_end": statement.get("period_end"),
        "period_days": statement.get("period_days"),
        "service_row_count": len(
            statement.get("service_rows", [])
        ),
        "service_rows": statement.get("service_rows", []),
        "items": statement.get("items", {}),
        "statement_total": statement.get("statement_total"),
        "service_detail_total": statement.get(
            "service_detail_total"
        ),
        "service_detail_reconciliation_delta": statement.get(
            "service_detail_reconciliation_delta"
        ),
        "metrics": statement.get("metrics", {}),
        "analyzed_charges": statement.get("analyzed_charges"),
        "earnings_credit": statement.get("earnings_credit"),
        "analyzed_charges_due_after_credit": statement.get(
            "analyzed_charges_due_after_credit"
        ),
        "fees_passed_to_parent": statement.get(
            "fees_passed_to_parent"
        ),
        "average_daily_book_balance": statement.get(
            "average_daily_book_balance"
        ),
        "average_daily_collected_balance": statement.get(
            "average_daily_collected_balance"
        ),
        "less_average_daily_float": statement.get(
            "less_average_daily_float"
        ),
        "service_balance_required": statement.get(
            "service_balance_required"
        ),
        "service_balance_required_source": statement.get(
            "service_balance_required_source"
        ),
        "account_history_average_ledger_balance": statement.get(
            "account_history_average_ledger_balance"
        ),
        "account_history_balance_supporting_services": statement.get(
            "account_history_balance_supporting_services"
        ),
        "account_history_excess_deficit_balance": statement.get(
            "account_history_excess_deficit_balance"
        ),
    }


def main():
    alias_config = load_alias_config()

    pdf_paths = sorted(
        SOURCE_DIR.glob(
            "Subsidiary Account Analysis Statement *.pdf"
        )
    )

    snapshots = []

    for pdf_path in pdf_paths:
        statement = parse_statement(
            filename=pdf_path.name,
            pdf_bytes=pdf_path.read_bytes(),
            alias_config=alias_config,
        )

        snapshots.append(
            build_statement_snapshot(statement)
        )

    output_path = (
        Path(__file__).parent /
        "python_subsidiary_baseline.json"
    )

    output_path.write_text(
        json.dumps(
            snapshots,
            indent=2,
            sort_keys=True,
        ),
        encoding="utf-8",
    )

    print(f"Statements written: {len(snapshots)}")
    print(f"Output: {output_path}")

    for statement in snapshots:
        print(
            " | ".join(
                [
                    str(statement["account_id"]),
                    str(statement["service_row_count"]),
                    f'{statement["service_detail_total"]:.2f}',
                    f'{statement["analyzed_charges"]:.2f}',
                    f'{statement["earnings_credit"]:.2f}',
                    str(statement["service_balance_required"]),
                ]
            )
        )


if __name__ == "__main__":
    main()
