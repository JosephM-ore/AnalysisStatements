targetScope = 'resourceGroup'

@description('Azure region for all resources.')
param location string = resourceGroup().location

@description('Globally unique App Service site name (for example: family-rollup-prod-001).')
param appName string

@description('App Service plan name.')
param appServicePlanName string = '${appName}-plan'

@description('App Service plan SKU name (for example: B1, P1v3).')
param appServiceSkuName string = 'P1v3'

@description('App Service plan SKU tier (for example: Basic, PremiumV3).')
param appServiceSkuTier string = 'PremiumV3'

@minValue(1)
@description('Number of App Service workers in the plan.')
param workerCount int = 1

@description('Python runtime version for Linux App Service.')
param pythonVersion string = '3.12'

@description('Gunicorn startup command. Keep workers=1 until app state is externalized.')
param startupCommand string = 'gunicorn --bind=0.0.0.0 --workers 1 --timeout 600 app:app'

@description('Health check path configured in App Service.')
param healthCheckPath string = '/healthz'

@description('Azure Key Vault name (must be globally unique).')
param keyVaultName string = '${replace(appName, '_', '-')}-kv'

@description('Log Analytics workspace name.')
param logAnalyticsWorkspaceName string = '${appName}-law'

@description('Application Insights name.')
param applicationInsightsName string = '${appName}-appi'

@description('Enable Always On. Recommended for production.')
param alwaysOn bool = true

@description('Additional app settings merged into defaults.')
param additionalAppSettings object = {}

@description('Tags applied to all resources.')
param tags object = {}

var keyVaultSecretsUserRoleDefinitionId = '4633458b-17de-408a-b874-0445c86b69e6'

resource logAnalytics 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: logAnalyticsWorkspaceName
  location: location
  tags: tags
  properties: {
    retentionInDays: 30
  }
  sku: {
    name: 'PerGB2018'
  }
}

resource appInsights 'Microsoft.Insights/components@2020-02-02' = {
  name: applicationInsightsName
  location: location
  tags: tags
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logAnalytics.id
    IngestionMode: 'LogAnalytics'
  }
}

resource keyVault 'Microsoft.KeyVault/vaults@2023-02-01' = {
  name: keyVaultName
  location: location
  tags: tags
  properties: {
    tenantId: subscription().tenantId
    sku: {
      family: 'A'
      name: 'standard'
    }
    enableRbacAuthorization: true
    enabledForTemplateDeployment: true
    enablePurgeProtection: true
    softDeleteRetentionInDays: 90
    publicNetworkAccess: 'Enabled'
  }
}

resource appServicePlan 'Microsoft.Web/serverfarms@2022-09-01' = {
  name: appServicePlanName
  location: location
  tags: tags
  kind: 'linux'
  sku: {
    name: appServiceSkuName
    tier: appServiceSkuTier
    capacity: workerCount
  }
  properties: {
    reserved: true
  }
}

resource webApp 'Microsoft.Web/sites@2022-09-01' = {
  name: appName
  location: location
  tags: tags
  kind: 'app,linux'
  httpsOnly: true
  clientAffinityEnabled: true
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: appServicePlan.id
    siteConfig: {
      linuxFxVersion: 'PYTHON|${pythonVersion}'
      appCommandLine: startupCommand
      alwaysOn: alwaysOn
      healthCheckPath: healthCheckPath
      minTlsVersion: '1.2'
      ftpsState: 'Disabled'
      http20Enabled: true
    }
  }
}

var baseAppSettings = {
  SCM_DO_BUILD_DURING_DEPLOYMENT: 'true'
  ENABLE_ORYX_BUILD: 'true'
  PYTHONUNBUFFERED: '1'
  APPLICATIONINSIGHTS_CONNECTION_STRING: appInsights.properties.ConnectionString
  APPINSIGHTS_INSTRUMENTATIONKEY: appInsights.properties.InstrumentationKey
}

resource webAppAppSettings 'Microsoft.Web/sites/config@2022-09-01' = {
  name: '${webApp.name}/appsettings'
  properties: union(baseAppSettings, additionalAppSettings)
}

resource webAppLogs 'Microsoft.Web/sites/config@2022-09-01' = {
  name: '${webApp.name}/logs'
  properties: {
    applicationLogs: {
      fileSystem: {
        level: 'Information'
      }
    }
    detailedErrorMessages: {
      enabled: true
    }
    failedRequestsTracing: {
      enabled: true
    }
    httpLogs: {
      fileSystem: {
        enabled: true
        retentionInDays: 3
        retentionInMb: 100
      }
    }
  }
}

resource keyVaultSecretsRoleAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(keyVault.id, webApp.id, keyVaultSecretsUserRoleDefinitionId)
  scope: keyVault
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', keyVaultSecretsUserRoleDefinitionId)
    principalId: webApp.identity.principalId
    principalType: 'ServicePrincipal'
  }
}

output appName string = webApp.name
output appUrl string = 'https://${webApp.properties.defaultHostName}'
output appServicePlanId string = appServicePlan.id
output keyVaultName string = keyVault.name
output keyVaultUri string = keyVault.properties.vaultUri
output webAppManagedIdentityPrincipalId string = webApp.identity.principalId
output appInsightsConnectionString string = appInsights.properties.ConnectionString
output logAnalyticsWorkspaceId string = logAnalytics.properties.customerId
