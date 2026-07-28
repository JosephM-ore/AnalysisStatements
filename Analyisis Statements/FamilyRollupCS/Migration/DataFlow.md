# System Data Flow

User Uploads PDFs
        │
        ▼
PdfTextExtractionService
        │
        ▼
StatementParserService
        │
        ▼
Statement Objects
        │
        ▼
RollupService
        │
        ▼
AnalysisResult
        │
        ├──── CSV Export
        │
        ├──── PDF Export
        │
        └──── MVC View Rendering