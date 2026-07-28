# Future Service Ownership

## PdfTextExtractionService

Owns:

_extract_text

---

## AliasNormalizationService

Owns:

_apply_alias
_looks_like_noise

---

## StatementParserService

Owns:

_extract_account_id

_extract_relationship_parent_id

_extract_business_name

_extract_period

_find_section

_find_account_history_section

_extract_amount_after_label

_extract_rate_from_label

_extract_reserve_rate

_extract_account_history_values

_extract_account_history_service_balance_required

_extract_labeled_service_balance_required

_extract_statement_metrics

parse_statement

---

## ServiceChargeParserService

Owns:

_parse_service_detail_rows

_service_rows_to_items

Risk:
VERY HIGH

---

## RollupService

Owns:

_aggregate_service_rows

analyze_statements

Risk:
CRITICAL

---

## CsvExportService

Owns:

to_csv

---

## RelationshipStatementPdfService

Owns:

_build_statement_pdf