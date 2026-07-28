# Future File Inventory

## Domain

Models/

AliasConfiguration.cs

Statement.cs

StatementMetrics.cs

ServiceRow.cs

RelationshipRow.cs

BalanceRequirements.cs

NetEarnings.cs

AccountHistoryTotals.cs

RelationshipStatement.cs

AnalysisResult.cs

ServiceDetailGroup.cs

---

## Application

Interfaces/

IPdfTextExtractionService.cs

IStatementParserService.cs

IServiceChargeParserService.cs

IRollupService.cs

ICsvExportService.cs

IRelationshipStatementPdfService.cs

---

Services/

PdfTextExtractionService.cs

StatementParserService.cs

ServiceChargeParserService.cs

RollupService.cs

CsvExportService.cs

RelationshipStatementPdfService.cs

ParserUtilities.cs

---

## Web

Controllers/

HomeController.cs

AnalysisController.cs

HealthController.cs

---

ViewModels/

IndexViewModel.cs

AnalyzeRequestViewModel.cs

AnalyzeResultViewModel.cs

---

Views/

Home/

Index.cshtml

---

## Infrastructure

Pdf/

PdfExtractionProvider.cs

PdfStatementRenderer.cs

---

Csv/

CsvExporter.cs

---

Configuration/

AliasConfigurationProvider.cs
``