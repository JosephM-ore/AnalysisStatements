# Service Inventory

## PdfTextExtractionService

Purpose:

Convert PDF bytes into text.

Source:

_extract_text()

---

## StatementParserService

Purpose:

Convert PDF text into Statement model.

Source:

parse_statement()

---

## ServiceChargeParserService

Purpose:

Parse Service Charge Detail section.

Source:

_parse_service_detail_rows()

Risk:
Very High

---

## RollupService

Purpose:

Combine subsidiary statements into relationship statement.

Source:

analyze_statements()

Risk:
Critical

---

## CsvExportService

Purpose:

Generate audit CSV output.

Source:

to_csv()

---

## RelationshipStatementPdfService

Purpose:

Generate Family Relationship Roll-Up PDF.

Source:

_build_statement_pdf()