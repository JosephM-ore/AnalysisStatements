# Controller Responsibilities

## HomeController

Route:

GET /

Responsibility:

Display UI.

---

## HealthController

Route:

GET /healthz

Responsibility:

Return system health.

---

## AnalysisController

POST /analyze

POST /analyze-sample

GET /download-statement-pdf

Responsibilities:

Invoke services.

No calculations.