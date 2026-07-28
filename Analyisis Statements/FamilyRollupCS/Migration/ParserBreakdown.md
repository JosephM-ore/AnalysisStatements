# Statement Parser Breakdown

Phase 1

Text Extraction

Functions:

_extract_text

---

Phase 2

Normalization

Functions:

_normalize_whitespace

_line_records

---

Phase 3

Identity Extraction

Functions:

_extract_account_id

_extract_business_name

_extract_relationship_parent_id

_extract_period

---

Phase 4

Section Location

Functions:

_find_section

_find_account_history_section

---

Phase 5

Metric Extraction

Functions:

_extract_amount_after_label

_extract_rate_from_label

_extract_reserve_rate

_extract_statement_metrics

---

Phase 6

Account History Parsing

Functions:

_extract_account_history_values

_extract_account_history_service_balance_required

_extract_labeled_service_balance_required

---

Phase 7

Service Detail Parsing

Functions:

_parse_service_detail_rows

_service_rows_to_items

---

Phase 8

Statement Assembly

Functions:

parse_statement