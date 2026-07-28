# Integration Test Matrix

## Statement Parser

Input:

One subsidiary PDF

Validate:

- AccountId
- BusinessName
- Period
- Service Rows
- Metrics

---

## Rollup Service

Input:

All six sample PDFs

Validate:

- AccountCount

- Total Book Balance

- Total Collected Balance

- Relationship Credit

- Relationship Charges

- Fees Passed To Parent

---

## CSV Export

Validate:

Generated CSV matches Python baseline.

---

## PDF Export

Validate:

Generated PDF contains all expected sections.

- Balance Requirements
- Net Earnings
- Relationship Summary
- Service Detail
- Account History