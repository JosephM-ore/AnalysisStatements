# Domain Model Inventory

## AliasConfiguration

Purpose:

Provides service-charge alias mapping and ignore terms.

Properties:

- aliases
- ignore_terms

---

## ServiceRow

Purpose:

Represents one Service Charge Detail line item.

Properties:

- category
- line_item
- source_label
- volume
- unit_price
- charge
- has_volume
- has_unit_price

---

## StatementMetrics

Purpose:

Financial values extracted from a statement.

Examples:

- current_period_credit
- current_period_analyzed_charges
- fees_passed_to_parent
- total_fees_now_due
- average_daily_book_balance
- average_daily_collected_balance
- service_balance_required

---

## Statement

Purpose:

Represents one subsidiary or parent statement.

Properties:

- filename
- account_id
- business_name
- statement_type
- items
- metrics
- service_rows
- analyzed_charges
- earnings_credit
- fees_passed_to_parent

---

## RelationshipRow

Purpose:

Represents one account row in Relationship Account Summary.

Properties:

- account_id
- average_ledger_balance
- average_available_balance
- earned_credit
- activity_charge
- analysis_position

---

## RelationshipStatement

Purpose:

Represents generated Family Relationship Roll-Up statement.

Contains:

- Balance Requirements
- Net Earnings
- Account Summary
- Service Detail
- Account History

---

## AnalysisResult

Purpose:

Root output object from analysis.

Contains:

- Accounts
- Rollup
- Grand Total
- Relationship Statement