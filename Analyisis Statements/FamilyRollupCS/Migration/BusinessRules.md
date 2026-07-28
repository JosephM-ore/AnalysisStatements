# Business Rules

## Rule 1

DDA Reserve

Formula:

Collected Balance × Reserve %

Source:

analyze_statements()

---

## Rule 2

Balance To Support Services

Formula:

Collected Balance - DDA Reserve

---

## Rule 3

Relationship Credit

Formula:

Sum of subsidiary credits

---

## Rule 4

Relationship Charges

Formula:

Sum of subsidiary analyzed charges

---

## Rule 5

Service Balance Required

Formula:

Sum of parsed subsidiary Service Balance Required values

Important:

No recalculation allowed.

---

## Rule 6

Fees Passed To Parent

Formula:

Parsed value

or

max(analyzed_charges - credit, 0)

if missing.

---

## Rule 7

Statement Reconciliation Adjustment

Condition:

Current Period Analyzed Charges
!=
Service Detail Total

Action:

Create line item:

Statement Reconciliation Adjustment

Purpose:

Maintain statement reconciliation.

# Critical Calculations

## DDA Balance Reserve

TotalCollectedBalance × ReservePercent

---

## Balance To Support Services

CollectedBalance - DDAReserve

---

## Relationship Credit

Sum(Account.Credit)

---

## Relationship Charges

Sum(Account.AnalyzedCharges)

---

## Fees Passed To Parent

Sum(Account.FeesPassedToParent)

---

## Service Detail Total

Sum(ServiceDetailGroups.Subtotals)

---

## Grand Rollup Total

Sum(Rollup Line Items)

---

## Account History Excess Deficit

Account Ledger Balance
-
Service Balance Required
