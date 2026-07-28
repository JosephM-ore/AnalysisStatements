# Domain Model Specifications

## Statement

Purpose:

Represents one parsed PDF statement.

Required Properties:

- Filename
- AccountId
- BusinessName
- RelationshipParentAccountId
- StatementType
- PeriodStart
- PeriodEnd
- PeriodDays

Financial Properties:

- AnalyzedCharges
- EarningsCredit
- FeesPassedToParent

Collections:

- ServiceRows
- Items
- Metrics

Validation Rules:

- AccountId required
- Period dates optional
- ServiceRows never null

---

## ServiceRow

Purpose:

Represents one SERVICE CHARGE DETAIL row.

Required:

- Category
- LineItem
- Charge

Optional:

- Volume
- UnitPrice

Validation:

Charge may be positive or negative.

---

## RelationshipStatement

Purpose:

Represents generated family roll-up statement.

Must contain:

- BalanceRequirements
- NetEarnings
- AccountSummaryRows
- ServiceDetailGroups
- AccountHistoryTotals

Validation:

Never null once generated.

---

## AnalysisResult

Purpose:

Root aggregate object.

Contains:

- Accounts
- Rollup
- GrandTotal
- RelationshipStatement

Validation:

Accounts required.