# Regression Dataset

Parent Statement

Family Parent Analysis Statement 103475.pdf

Subsidiary Statements

3678.pdf
3686.pdf
3694.pdf
4858.pdf
4866.pdf
9921.pdf

Purpose

Every migration stage must be validated against these documents.

Required Comparisons

- Account Id
- Business Name
- Period Dates
- Service Row Count
- Service Row Values
- Rollup Values
- CSV Output
- PDF Output

Acceptance

Numeric outputs must match Python results.

# Model Validation Checklist

For every sample PDF:

Verify:

- Account Id
- Parent Account Id
- Business Name
- Period Start
- Period End

Verify Metrics:

- Credit
- Charges
- Fees Due
- Service Balance Required

Verify Service Rows:

- Row Count
- Categories
- Charges
- Volumes
- Unit Prices

Verify Rollups:

- Relationship Credit
- Relationship Charges
- DDA Reserve
- Service Balance Required
- Fees Due

Verify Outputs:

- CSV
- Generated PDF

# Acceptance Tests

## Analyze Sample

Given:

Sample PDFs

Expect:

Successful analysis.

---

## Analyze Uploaded PDFs

Given:

User uploads PDFs.

Expect:

Successful analysis.

---

## CSV Export

Given:

Completed analysis.

Expect:

CSV downloads and values match baseline.

---

## PDF Export

Given:

Completed analysis.

Expect:

Relationship statement PDF downloads successfully.

---

## Health Endpoint

GET /healthz

Expect:

200 OK

Response:

status = ok