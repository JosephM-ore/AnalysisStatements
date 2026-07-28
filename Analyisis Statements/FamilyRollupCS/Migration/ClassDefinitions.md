# Future Domain Classes

## AliasConfiguration

Properties

- Dictionary<string, List<string>> Aliases
- List<string> IgnoreTerms

---

## ServiceRow

Properties

- string Category
- string LineItem
- string SourceLabel

- decimal Volume
- string VolumeRaw

- decimal UnitPrice
- string UnitPriceRaw

- bool HasVolume
- bool HasUnitPrice

- decimal Charge

---

## StatementMetrics

Properties

- decimal? CreditRatePercent

- decimal? CurrentPeriodCredit

- decimal? CurrentPeriodAnalyzedCharges

- decimal? AnalyzedChargesDueAfterCredit

- decimal? FeesPassedToParent

- decimal? TotalFeesNowDue

- decimal? AverageDailyBookBalance

- decimal? LessAverageDailyFloat

- decimal? AverageDailyCollectedBalance

- decimal? DdaBalanceReserve

- decimal? BalanceToSupportServices

- decimal? ServiceBalanceRequired

---

## Statement

Properties

Identity

- Filename
- AccountId
- BusinessName

Relationship

- RelationshipParentAccountId

Period

- PeriodStart
- PeriodEnd
- PeriodDays

Financial

- AnalyzedCharges
- EarningsCredit
- FeesPassedToParent

Collections

- ServiceRows
- Metrics
- Items

History

- AccountHistoryAverageLedgerBalance
- AccountHistoryBalanceSupportingServices
- AccountHistoryServiceBalanceRequired
- AccountHistoryExcessDeficitBalance