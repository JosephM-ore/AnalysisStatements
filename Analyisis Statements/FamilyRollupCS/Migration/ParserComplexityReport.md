# Parser Complexity Report

## Low Complexity

NormalizeWhitespace

TryParseNumber

TryParseAmount

Period Extraction

Business Name Extraction

Account Id Extraction

---

## Medium Complexity

Section Detection

Metric Extraction

Account History Parsing

CSV Generation

---

## High Complexity

Statement Parsing

PDF Statement Generation

---

## Critical Complexity

Service Charge Parsing

Reasons:

- Variable layout PDFs
- Multi-line labels
- Category recognition
- Inline numeric extraction
- Alias normalization

---

## Highest Business Risk

analyze_statements()

Reasons:

- Financial calculations
- Relationship balances
- Reserve calculations
- Credit calculations
- Final output generation