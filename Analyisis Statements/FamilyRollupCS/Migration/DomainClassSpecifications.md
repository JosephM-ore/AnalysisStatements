# Domain Class Specifications

## AliasConfiguration

Purpose:

Controls alias mapping and ignored text.

Fields:

Aliases

IgnoreTerms

---

## ServiceRow

Purpose:

One parsed service charge.

Fields:

Category

LineItem

SourceLabel

Volume

UnitPrice

Charge

HasVolume

HasUnitPrice

---

## StatementMetrics

Purpose:

Financial values extracted from statement.

Fields:

CurrentPeriodCredit

CurrentPeriodAnalyzedCharges

AnalyzedChargesDueAfterCredit

FeesPassedToParent

TotalFeesNowDue

AverageDailyBookBalance

AverageDailyCollectedBalance

BalanceToSupportServices

ServiceBalanceRequired

ServiceFeeSavings

---

## Statement

Purpose:

One PDF statement.

Fields:

Filename

AccountId

BusinessName

ParentRelationshipAccountId

StatementType

PeriodStart

PeriodEnd

PeriodDays

ServiceRows

Items

Metrics

AnalyzedCharges

EarningsCredit

FeesPassedToParent

---

## RelationshipRow

Purpose:

Account summary row.

Fields:

AccountId

AverageLedgerBalance

AverageAvailableBalance

EarnedCredit

ActivityCharge

AnalysisPosition

Tooltips

---

## BalanceRequirements

Fields:

AverageDailyBookBalance

LessAverageDailyFloat

AverageDailyCollectedBalance

DdaBalanceReserve

BalanceToSupportServices

ServiceBalanceRequired

---

## NetEarnings

Fields:

CurrentPeriodCredit

CurrentPeriodAnalyzedCharges

AnalyzedChargesDueAfterCredit

TotalFeesNowDue

---

## AccountHistoryTotals

Fields:

AverageLedgerBalance

BalanceSupportingServices

ServiceBalanceRequired

ExcessDeficitBalance

---

## RelationshipStatement

Fields:

BusinessName

ParentAccountId

PeriodStart

PeriodEnd

PeriodDays

BalanceRequirements

NetEarnings

AccountHistoryTotals

AccountSummaryRows

ServiceDetailGroups

SummaryTooltips

LineItemBreakdowns

---

## AnalysisResult

Fields:

Accounts

Rollup

GrandTotal

AccountCount

RelationshipStatement