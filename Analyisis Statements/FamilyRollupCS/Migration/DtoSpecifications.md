# DTO Specifications

## AnalyzeRequestDto

Purpose:

User upload request.

Properties:

- ChildPdfs
- ParentPdf
- AliasJson
- RelationshipCreditRate
- RelationshipReservePercent
- BusinessName
- BusinessAddress
- ContactName
- ContactPhone

---

## AnalyzeResponseDto

Purpose:

Analysis result returned to UI.

Contains:

- AnalysisResult
- ParentStatement
- ComparisonRows
- RelationshipComparisonRows
- CsvOutput

---

## HealthResponseDto

Properties:

- Status
- Version

Expected:

status = ok
version = current app version

---

## DownloadStatementPdfDto

Purpose:

Wrapper for generated PDF response.