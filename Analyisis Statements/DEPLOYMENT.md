# Azure App Service (Linux) Handoff Spec

This document is the deployment handoff for the Family Analysis Roll-Up app.

## Scope

- Target platform: Azure App Service (Linux)
- Runtime: Python 3.12
- Web server: gunicorn
- Infra as Code: Bicep (`infra/main.bicep`)
- Deployment method: Zip deploy via Azure CLI

## Important Behavior Constraint

The app currently stores the latest analysis in process memory (`LAST_ANALYSIS_RESULT`).

- This is why the default startup command uses `--workers 1`.
- Keep `workerCount=1` and avoid horizontal scale-out until state is moved to durable storage (for example Redis or Blob Storage + tokenized lookup).

## Files Included In This Handoff

- `infra/main.bicep`: App Service, plan, Key Vault, Log Analytics, Application Insights, managed identity role assignment.
- `infra/main.parameters.json`: Example production-style parameters.
- `requirements.txt`: includes `gunicorn` for Linux App Service startup.
- `app.py`: adds `/healthz` endpoint for App Service health checks.

## Prerequisites

1. Azure CLI installed and logged in (`az login`).
2. Permissions to create resources in the target subscription/resource group.
3. A globally unique app name and Key Vault name.

## 1) Set Deployment Variables

```powershell
$subscriptionId = "<subscription-id>"
$resourceGroup = "rg-family-rollup-prod"
$location = "westus2"
$appName = "family-rollup-prod-001"
$keyVaultName = "family-rollup-prod-kv"
```

```powershell
az account set --subscription $subscriptionId
az group create --name $resourceGroup --location $location
```

## 2) Update Parameters

Edit `infra/main.parameters.json` values before deploy and keep them aligned with
`$appName` and `$keyVaultName` above:

- `appName` (must be globally unique)
- `keyVaultName` (must be globally unique)
- tags and SKU settings as needed

## 3) Deploy Infrastructure (Bicep)

```powershell
$deploymentName = "family-rollup-infra-$(Get-Date -Format 'yyyyMMddHHmmss')"

az deployment group create `
  --name $deploymentName `
  --resource-group $resourceGroup `
  --template-file infra/main.bicep `
  --parameters @infra/main.parameters.json `
  --parameters location=$location
```

## 4) Package App For Zip Deploy

Run from repo root:

```powershell
$packagePath = ".\release.zip"
if (Test-Path $packagePath) { Remove-Item -LiteralPath $packagePath -Force }

Compress-Archive `
  -Path .\app.py, .\parser.py, .\requirements.txt, .\templates, .\static, .\config `
  -DestinationPath $packagePath `
  -CompressionLevel Optimal
```

## 5) Deploy App Code

```powershell
az webapp deploy `
  --resource-group $resourceGroup `
  --name $appName `
  --src-path .\release.zip `
  --type zip `
  --restart true
```

## 6) Configure Secrets (Key Vault + Managed Identity)

The Bicep template creates:

- system-assigned identity on the web app
- Key Vault
- `Key Vault Secrets User` role assignment from app identity to vault

Set a secret and reference it from App Settings:

```powershell
az keyvault secret set --vault-name $keyVaultName --name "example-secret" --value "<secret-value>"

az webapp config appsettings set `
  --resource-group $resourceGroup `
  --name $appName `
  --settings "EXAMPLE_SECRET=@Microsoft.KeyVault(VaultName=$keyVaultName;SecretName=example-secret)"
```

## 7) Post-Deploy Validation

```powershell
$appUrl = "https://$appName.azurewebsites.net"
Invoke-RestMethod -Uri "$appUrl/healthz" -Method Get
```

Expected health response:

```json
{"status":"ok","version":"v2.5"}
```

Then manually verify:

1. Open site root (`$appUrl`).
2. Upload 1-2 child PDFs and run analysis.
3. Download generated statement PDF.
4. Confirm Application Insights telemetry appears.

## 8) Operational Settings

- Keep `workerCount=1` and gunicorn `--workers 1` until state is externalized.
- Use App Service scale-up (larger SKU) before scale-out.
- Enable alerts in Azure Monitor for:
  - HTTP 5xx count
  - Average response time
  - Availability test failures

## 9) Rollback

If a deployment fails functionally:

1. Re-deploy the last known good zip package.
2. Restart app:

```powershell
az webapp restart --resource-group $resourceGroup --name $appName
```

3. Confirm `/healthz` and upload/download flow.
