# Current Architecture

## Presentation Layer

Technology:
Flask

Files:

- app.py
- templates/index.html
- static/style.css

Responsibilities:

- File uploads
- Form handling
- Result rendering
- PDF download

---

## Business Logic Layer

Technology:
Python

File:

- parser.py

Responsibilities:

- PDF text extraction
- Statement parsing
- Service charge parsing
- Rollup calculations
- Reconciliation calculations
- CSV generation

---

## Output Layer

Outputs:

- HTML
- CSV
- PDF

---

## Future Architecture

ASP.NET Core MVC

Services:

- PdfTextExtractionService
- StatementParserService
- ServiceChargeParserService
- RollupService
- CsvExportService
- RelationshipStatementPdfService

Domain Models:

- Statement
- ServiceRow
- StatementMetrics
- RelationshipStatement
- AnalysisResult

# Architecture Decisions

Decision:

Separate parsing logic from rollup logic.

Reason:

Independent testing.

---

Decision:

Service Charge parser isolated.

Reason:

Highest complexity area.

---

Decision:

PDF generation isolated.

Reason:

Allow independent visual validation.

---

Decision:

Use strongly typed models.

Reason:

Avoid dictionary-heavy Python patterns.

---

Decision:

Preserve behavior before optimizing.

Reason:

Migration priority is correctness.