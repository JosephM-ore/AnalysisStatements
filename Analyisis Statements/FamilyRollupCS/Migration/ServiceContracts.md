# Service Contracts

## IPdfTextExtractionService

Purpose:

PDF -> Plain Text

Operations:

ExtractText(pdfBytes)

---

## IStatementParserService

Purpose:

PDF -> Statement

Operations:

ParseStatement()

---

## IServiceChargeParserService

Purpose:

Parse Service Charge Detail section.

Operations:

ParseServiceRows()

---

## IRollupService

Purpose:

Build Relationship Statement.

Operations:

AnalyzeStatements()

---

## ICsvExportService

Purpose:

Generate Audit CSV.

Operations:

GenerateCsv()

---

## IRelationshipStatementPdfService

Purpose:

Generate Relationship Statement PDF.

Operations:

GeneratePdf()

# Interface Inputs and Outputs

## IStatementParserService

Input:

filename
pdfBytes
aliasConfiguration

Output:

Statement

---

## IRollupService

Input:

List<Statement>

Output:

AnalysisResult

---

## ICsvExportService

Input:

AnalysisResult

Output:

String

---

## IRelationshipStatementPdfService

Input:

AnalysisResult

Output:

Byte Array (PDF)

---

## IServiceChargeParserService

Input:

Line Records

Output:

List<ServiceRow>