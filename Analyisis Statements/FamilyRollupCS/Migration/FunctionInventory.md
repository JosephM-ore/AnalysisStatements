# Function Inventory

## app.py

### UI Helpers

_money_filter
_amount_filter
_amount_paren_filter
_amount_whole_filter
_amount_whole_paren_filter

### Configuration

_load_default_alias_config
_safe_parse_alias_config

### Comparison Builders

_build_comparison_rows
_build_relationship_comparison_rows

### Address / Display Helpers

_parent_service_balance_required
_to_float
_clean_single_line
_clean_address
_standardize_address_lines
_apply_relationship_display_fields

### PDF Generation

_format_pdf_amount
_build_statement_pdf

### Routes

index
healthz
analyze_sample
analyze
download_statement_pdf

---

## parser.py

### Text Utilities

_normalize_whitespace
_line_records

### PDF Extraction

_extract_text

### Numeric Parsing

_to_amount
_try_to_amount
_to_number
_try_to_number
_try_to_history_amount
_history_amounts_from_line
_to_cents

### Token Detection

_is_numeric_token
_to_row_numeric

### Alias Processing

_looks_like_noise
_apply_alias

### Statement Metadata

_extract_account_id
_extract_relationship_parent_id
_extract_business_name
_calculate_period_days
_extract_period

### Section Detection

_find_section
_find_account_history_section

### Statement Metrics

_sanitize_label
_extract_amount_after_label
_extract_rate_from_label
_extract_reserve_rate

### Account History

_extract_account_history_values
_extract_account_history_service_balance_required
_extract_labeled_service_balance_required

### Service Detail Parsing

_parse_service_detail_rows
_service_rows_to_items

### Statement Metrics Extraction

_extract_statement_metrics

### Statement Parsing

_round_optional
parse_statement

### Formatting

_format_volume
_format_price
_format_money

### Rollup

_aggregate_service_rows
analyze_statements

### CSV

_csv_amount
to_csv