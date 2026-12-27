// Recursos de F006 (research.md R2, R3 y R6), todos en niveles gratuitos permanentes:
// - Static Web App Free, que aloja la API como funciones gestionadas.
// - Cosmos DB for NoSQL con el nivel gratuito (1000 RU/s y 25 GB), sin superar 1000 RU/s.
// Todo lleva la etiqueta proyecto=hackmaster. La clave de Cosmos solo vive en Azure.
targetScope = 'resourceGroup'

@description('Región de la Static Web App y su API gestionada: solo centralus, eastus2, westus2, westeurope o eastasia. westeurope no acepta clientes nuevos (comprobado el 2026-12-14).')
param location string = 'eastus2'

@description('Región de Cosmos DB, donde se guardan los datos. Se queda en la UE, como dice la política de privacidad.')
param dataLocation string = 'swedencentral'

@description('Prefijo de los nombres; tiene que ser único en Azure para la cuenta de Cosmos.')
param namePrefix string = 'hackmaster'

@description('Autoridad de Entra External ID (https://<inquilino>.ciamlogin.com/<id-del-inquilino>/v2.0).')
param authAuthority string

@description('Audiencia de los tokens: el identificador de la aplicación «HackMaster API».')
param authAudience string

@description('Orígenes que pueden llamar a la API, separados por comas (la dirección de GitHub Pages).')
param allowedOrigins string

@description('Identificadores (oid) de las cuentas de administración, separados por comas. Se pasa al desplegar.')
@secure()
param adminAccountIds string

@description('Repositorio privado de GitHub al que llegan las sugerencias (dueño/nombre); vacío, sin buzón (F021).')
param suggestionsRepository string = ''

@description('Clave de GitHub limitada a ese repositorio. Se pasa al desplegar.')
@secure()
param suggestionsToken string = ''

@description('Contraseña del grupo para entrar sin invitación; vacía, solo se entra invitado (F031). Se pasa al desplegar.')
@secure()
param accessPassword string = ''

@description('Pista de esa contraseña, a la vista de quien inicia sesión sin invitación.')
@secure()
param accessHint string = ''

var tags = {
  proyecto: 'hackmaster'
}

resource cosmos 'Microsoft.DocumentDB/databaseAccounts@2024-11-15' = {
  name: '${namePrefix}-datos'
  location: dataLocation
  tags: tags
  kind: 'GlobalDocumentDB'
  properties: {
    databaseAccountOfferType: 'Standard'
    enableFreeTier: true
    consistencyPolicy: {
      defaultConsistencyLevel: 'Session'
    }
    locations: [
      {
        locationName: dataLocation
        failoverPriority: 0
        isZoneRedundant: false
      }
    ]
    backupPolicy: {
      type: 'Periodic'
      periodicModeProperties: {
        backupIntervalInMinutes: 1440
        backupRetentionIntervalInHours: 48
        backupStorageRedundancy: 'Local'
      }
    }
    minimalTlsVersion: 'Tls12'
  }
}

resource database 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases@2024-11-15' = {
  parent: cosmos
  name: 'hackmaster'
  tags: tags
  properties: {
    resource: {
      id: 'hackmaster'
    }
    options: {
      // Compartido por los dos contenedores. El nivel gratuito son 1000 RU/s para toda la cuenta:
      // 600 aquí y 400 en la base de pruebas (pruebas.bicep, F028).
      throughput: 600
    }
  }
}

resource userData 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases/containers@2024-11-15' = {
  parent: database
  name: 'userdata'
  tags: tags
  properties: {
    resource: {
      id: 'userdata'
      partitionKey: {
        paths: [
          '/userId'
        ]
        kind: 'Hash'
      }
    }
  }
}

resource invitations 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases/containers@2024-11-15' = {
  parent: database
  name: 'invitations'
  tags: tags
  properties: {
    resource: {
      id: 'invitations'
      partitionKey: {
        paths: [
          '/email'
        ]
        kind: 'Hash'
      }
    }
  }
}

resource site 'Microsoft.Web/staticSites@2024-04-01' = {
  name: '${namePrefix}-api'
  location: location
  tags: tags
  sku: {
    name: 'Free'
    tier: 'Free'
  }
  properties: {}
}

resource siteSettings 'Microsoft.Web/staticSites/config@2024-04-01' = {
  parent: site
  name: 'appsettings'
  // Con un ajuste vacío, Static Web Apps no despliega la API («Failed to deploy the Azure
  // Functions», comprobado el 2026-12-14). Mientras no haya administradores, no se envía.
  properties: union({
    AUTH_AUTHORITY: authAuthority
    AUTH_AUDIENCE: authAudience
    ALLOWED_ORIGINS: allowedOrigins
    COSMOS_ENDPOINT: cosmos.properties.documentEndpoint
    COSMOS_KEY: cosmos.listKeys().primaryMasterKey
    COSMOS_DATABASE: database.name
  }, empty(adminAccountIds) ? {} : { ADMIN_ACCOUNT_IDS: adminAccountIds }, empty(suggestionsRepository) || empty(suggestionsToken) ? {} : {
    SUGGESTIONS_REPOSITORY: suggestionsRepository
    SUGGESTIONS_TOKEN: suggestionsToken
    SUGGESTIONS_ORIGIN: 'usuarios'
  }, empty(accessPassword) ? {} : { ACCESS_PASSWORD: accessPassword }, empty(accessPassword) || empty(accessHint) ? {} : { ACCESS_HINT: accessHint })
}

output siteName string = site.name
output apiUrl string = 'https://${site.properties.defaultHostname}/'
