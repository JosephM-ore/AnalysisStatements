# Developer Handoff

Objective

Convert Python Family Relationship Roll-Up application into ASP.NET Core MVC.

Primary Business Rules

- Preserve calculations exactly.
- Preserve reconciliation logic.
- Preserve service detail parsing.
- Preserve rollup values.
- Preserve CSV outputs.
- Preserve statement PDF values.

Do Not Change

- Reserve calculations.
- Credit calculations.
- Service balance required calculations.
- Statement reconciliation adjustment logic.

Highest-Risk Areas

1. analyze_statements()

2. _parse_service_detail_rows()

3. parse_statement()

Validation Sources

- Sample PDFs
- Baseline CSV
- Baseline Generated PDF
- ExpectedResults.md

Migration Priority

1. Parser Utilities
2. Metadata Parsing
3. Service Detail Parser
4. Statement Parser
5. Rollup Engine
6. CSV Export
7. PDF Generation
8. MVC UI