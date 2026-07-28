# Route Inventory

## GET /

Purpose:
Display Family Relationship Roll-Up UI.

Inputs:
None.

Outputs:
index.html view.

---

## GET /healthz

Purpose:
Application health endpoint.

Response:

{
  "status": "ok",
  "version": "v2.16"
}

---

## POST /analyze

Purpose:
Analyze user-uploaded PDF statements.

Inputs:

- Parent PDF (optional)
- Child PDFs (required)
- Alias JSON
- Relationship Credit Rate
- Relationship Reserve Percent
- Business Name
- Business Address
- Contact Name
- Contact Phone

Outputs:

- Relationship Statement
- CSV Output
- PDF Download Availability

---

## POST /analyze-sample

Purpose:
Run analysis using bundled sample PDFs.

Inputs:

Sample PDF files in application folder.

Outputs:

Same as /analyze.

---

## GET /download-statement-pdf

Purpose:
Generate Family Relationship Roll-Up PDF.

Output:

family_parent_analysis_statement.pdf