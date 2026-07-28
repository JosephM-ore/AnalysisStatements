# Implementation Backlog

Priority 1

Domain Models

---

Priority 2

ParserUtilities

---

Priority 3

PdfTextExtractionService

---

Priority 4

Metadata Parsing

Account Id

Business Name

Period

---

Priority 5

Section Detection

---

Priority 6

Metrics Extraction

---

Priority 7

Account History Parsing

---

Priority 8

Service Charge Parsing

Most difficult component.

---

Priority 9

StatementParser

---

Priority 10

RollupService

Highest business risk.

---

Priority 11

CsvExportService

---

Priority 12

RelationshipStatementPdfService

---

Priority 13

MVC Controllers

---

Priority 14

Views

---

Priority 15

End-to-End Validation

# Future Code Generation Order

Phase A

Domain Models

- AliasConfiguration
- ServiceRow
- StatementMetrics
- Statement

Phase B

Interfaces

- All service contracts

Phase C

Utilities

- ParserUtilities

Phase D

PDF Extraction

- PdfTextExtractionService

Phase E

Parser

- Metadata
- Metrics
- Account History
- Service Detail

Phase F

Rollup

- RollupService

Phase G

Exports

- CsvExportService
- PdfStatementService

Phase H

MVC

- Controllers
- ViewModels
- Razor Views