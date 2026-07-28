# Output Mapping

## UI

Template:

templates/index.html

Consumes:

AnalysisResult

RelationshipStatement

RelationshipRows

Comparisons

CSV Output

---

## CSV

Generator:

to_csv()

Consumes:

AnalysisResult

Outputs:

Audit Report

Math Validation

Account Validation

---

## PDF

Generator:

_build_statement_pdf()

Consumes:

RelationshipStatement

Outputs:

Family Relationship Roll-Up Statement