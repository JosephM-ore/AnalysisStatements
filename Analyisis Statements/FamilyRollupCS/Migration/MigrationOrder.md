# Migration Order

Phase 1

Domain models

---

Phase 2

Parser utilities

_normalize_whitespace

_to_amount

_try_to_amount

_to_number

_try_to_number

---

Phase 3

PDF extraction

_extract_text

---

Phase 4

Statement metadata

_extract_account_id

_extract_business_name

_extract_period

---

Phase 5

Section detection

_find_section

_find_account_history_section

---

Phase 6

Metrics extraction

_extract_amount_after_label

_extract_rate_from_label

_extract_reserve_rate

_extract_statement_metrics

---

Phase 7

Account history extraction

_extract_account_history_values

_extract_account_history_service_balance_required

_extract_labeled_service_balance_required

---

Phase 8

Service detail parser

_parse_service_detail_rows

_service_rows_to_items

---

Phase 9

Statement parser

parse_statement

---

Phase 10

Rollup engine

analyze_statements

---

Phase 11

CSV export

to_csv

---

Phase 12

PDF generation

_build_statement_pdf

---

Phase 13

MVC UI

Controllers

Views

File Uploads

Downloads