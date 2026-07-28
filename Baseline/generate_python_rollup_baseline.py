import json
import sys
from pathlib import Path
from typing import Any


REPOSITORY_DIRECTORY = Path(
    "/workspaces/AnalysisStatements"
)

SOURCE_DIRECTORY = (
    REPOSITORY_DIRECTORY /
    "Analyisis Statements"
)

BASELINE_DIRECTORY = (
    REPOSITORY_DIRECTORY /
    "Baseline"
)

OUTPUT_PATH = (
    BASELINE_DIRECTORY /
    "python_rollup_baseline.json"
)

SUMMARY_PATH = (
    BASELINE_DIRECTORY /
    "python_rollup_summary.json"
)

sys.path.insert(
    0,
    str(SOURCE_DIRECTORY),
)

from parser import analyze_statements


def load_alias_configuration() -> dict[str, Any]:
    alias_path = (
        SOURCE_DIRECTORY /
        "config" /
        "default_aliases.json"
    )

    return json.loads(
        alias_path.read_text(
            encoding="utf-8"
        )
    )


def load_statement_payloads() -> list[tuple[str, bytes]]:
    pdf_paths = sorted(
        SOURCE_DIRECTORY.glob(
            "Subsidiary Account Analysis Statement *.pdf"
        )
    )

    return [
        (
            pdf_path.name,
            pdf_path.read_bytes(),
        )
        for pdf_path in pdf_paths
    ]


def build_summary(
    result: dict[str, Any],
) -> dict[str, Any]:
    relationship_statement = result.get(
        "relationship_statement",
        {},
    )

    balance_requirements = (
        relationship_statement.get(
            "balance_requirements",
            {},
        )
    )

    net_earnings = (
        relationship_statement.get(
            "net_earnings",
            {},
        )
    )

    account_history_totals = (
        relationship_statement.get(
            "account_history_totals",
            {},
        )
    )

    service_detail_groups = (
        relationship_statement.get(
            "service_detail_groups",
            [],
        )
    )

    relationship_totals = result.get(
        "relationship_totals",
        {},
    )

    return {
        "account_count": result.get(
            "account_count"
        ),
        "account_ids": [
            account.get("account_id")
            for account in result.get(
                "accounts",
                [],
            )
        ],
        "rollup_line_item_count": len(
            result.get(
                "rollup",
                {},
            )
        ),
        "rollup": result.get(
            "rollup",
            {},
        ),
        "grand_total": result.get(
            "grand_total"
        ),
        "relationship_totals":
            relationship_totals,
        "business_name":
            relationship_statement.get(
                "business_name"
            ),
        "parent_account_id":
            relationship_statement.get(
                "parent_account_id"
            ),
        "period_start":
            relationship_statement.get(
                "period_start"
            ),
        "period_end":
            relationship_statement.get(
                "period_end"
            ),
        "period_days":
            relationship_statement.get(
                "period_days"
            ),
        "statement_month":
            relationship_statement.get(
                "statement_month"
            ),
        "relationship_credit_rate_percent":
            relationship_statement.get(
                "relationship_credit_rate_percent"
            ),
        "relationship_reserve_percent":
            relationship_statement.get(
                "relationship_reserve_percent"
            ),
        "balance_requirements":
            balance_requirements,
        "net_earnings":
            net_earnings,
        "account_history_totals":
            account_history_totals,
        "relationship_row_count": len(
            relationship_statement.get(
                "account_summary_rows",
                [],
            )
        ),
        "service_detail_group_count": len(
            service_detail_groups
        ),
        "service_detail_groups":
            service_detail_groups,
        "service_detail_total_activity_charges":
            relationship_statement.get(
                "service_detail_total_activity_charges"
            ),
        "service_summary_total_service_fee_savings_due_to_special":
            relationship_statement.get(
                "service_summary_total_service_fee_savings_due_to_special"
            ),
        "total_fees_passed_to_parent":
            relationship_statement.get(
                "total_fees_passed_to_parent"
            ),
        "total_subsidiary_analyzed_charges":
            relationship_statement.get(
                "total_subsidiary_analyzed_charges"
            ),
        "total_subsidiary_earned_credit":
            relationship_statement.get(
                "total_subsidiary_earned_credit"
            ),
        "math_checks":
            relationship_statement.get(
                "math_checks",
                {},
            ),
    }


def main() -> None:
    BASELINE_DIRECTORY.mkdir(
        parents=True,
        exist_ok=True,
    )

    alias_configuration = (
        load_alias_configuration()
    )

    statement_payloads = (
        load_statement_payloads()
    )

    result = analyze_statements(
        statement_payloads,
        alias_configuration,
        relationship_credit_rate_percent=0.25,
        relationship_reserve_percent=10.0,
    )

    OUTPUT_PATH.write_text(
        json.dumps(
            result,
            indent=2,
            sort_keys=True,
        ),
        encoding="utf-8",
    )

    summary = build_summary(result)

    SUMMARY_PATH.write_text(
        json.dumps(
            summary,
            indent=2,
            sort_keys=True,
        ),
        encoding="utf-8",
    )

    print(
        "===== PYTHON ROLLUP BASELINE ====="
    )

    print(
        f"Statements processed: "
        f"{len(statement_payloads)}"
    )

    print(
        f"Account count: "
        f"{summary['account_count']}"
    )

    print(
        f"Rollup line items: "
        f"{summary['rollup_line_item_count']}"
    )

    print(
        f"Grand total: "
        f"{summary['grand_total']:.2f}"
    )

    print(
        f"Relationship rows: "
        f"{summary['relationship_row_count']}"
    )

    print(
        f"Service groups: "
        f"{summary['service_detail_group_count']}"
    )

    print(
        f"Service detail total: "
        f"{summary['service_detail_total_activity_charges']:.2f}"
    )

    print(
        f"Relationship credit: "
        f"{summary['net_earnings']['current_period_credit']:.2f}"
    )

    print(
        f"Relationship analyzed charges: "
        f"{summary['net_earnings']['current_period_analyzed_charges']:.2f}"
    )

    print(
        f"Relationship fees due: "
        f"{summary['net_earnings']['analyzed_charges_due_after_credit']:.2f}"
    )

    print(
        f"Book balance: "
        f"{summary['balance_requirements']['average_daily_book_balance']:.2f}"
    )

    print(
        f"Collected balance: "
        f"{summary['balance_requirements']['average_daily_collected_balance']:.2f}"
    )

    print(
        f"DDA reserve: "
        f"{summary['balance_requirements']['dda_balance_reserve']:.2f}"
    )

    print(
        f"Balance supporting services: "
        f"{summary['balance_requirements']['balance_to_support_services']:.2f}"
    )

    print(
        f"Service balance required: "
        f"{summary['balance_requirements']['service_balance_required']:.2f}"
    )

    print(
        f"Excess/deficit balance: "
        f"{summary['account_history_totals']['excess_deficit_balance']:.2f}"
    )

    print()
    print(
        f"Full baseline: {OUTPUT_PATH}"
    )

    print(
        f"Summary baseline: {SUMMARY_PATH}"
    )


if __name__ == "__main__":
    main()
