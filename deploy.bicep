param location string = resourceGroup().location
param appName string
param planId string
@secure()
param sqlConnection string
@secure()
param workspaceKey string
resource site 'Microsoft.Web/sites@2023-12-01' = {
  name: appName
  location: location
  properties: {
    httpsOnly: true
    serverFarmId: planId
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      appSettings: [
        { name: 'CRM_SQLSERVER', value: sqlConnection }
        { name: 'Tenants__primary', value: workspaceKey }
      ]
    }
  }
}
