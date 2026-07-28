# Field Lineage Matrix

## AccountId

Source:
PDF

Extracted By:
_extract_account_id()

Stored In:
Statement.AccountId

Consumed By:
RelationshipRow

Displayed In:
UI
CSV
PDF

---

## BusinessName

Source:
PDF Header

Extracted By:
_extract_business_name()

Stored In:
Statement.BusinessName

Aggregated In:
RelationshipStatement.BusinessName

Displayed In:
UI
PDF

---

## CurrentPeriodCredit

Source:
NET EARNINGS

Extracted By:
_extract_statement_metrics()

Stored In:
StatementMetrics.CurrentPeriodCredit

Aggregated By:
analyze_statements()

Stored In:
RelationshipStatement.NetEarnings.CurrentPeriodCredit

Displayed In:
UI
CSV
PDF

---

## CurrentPeriodAnalyzedCharges

Source:
NET EARNINGS

Extracted By:
_extract_statement_metrics()

Aggregated By:
analyze_statements()

Displayed In:
UI
CSV
PDF

---

## DdaBalanceReserve

Source:
Calculated

Formula:

Collected Balance × Reserve %

Calculated By:
analyze_statements()

Displayed In:
UI
CSV
PDF

---

## BalanceToSupportServices

Source:
Calculated

Formula:

Collected Balance - DDA Reserve

Displayed In:
UI
CSV
PDF

---

## ServiceBalanceRequired

Source:
Parsed Statement Values

Aggregated By:
analyze_statements()

Displayed In:
UI
CSV
PDF

---

## FeesPassedToParent

Source:
Statement metrics

Fallback:

max(analyzed_charges - credit, 0)

Displayed In:
UI
CSV
PDF