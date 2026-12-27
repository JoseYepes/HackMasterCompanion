// Entorno de pruebas (F028, specs/013-entorno-pruebas/research.md), todo en niveles gratuitos:
// - Static Web App Free con la web y la API de pruebas.
// - Base de datos propia dentro de la cuenta gratuita de Cosmos DB que crea main.bicep.
// La cuenta solo se referencia (existing): desplegar pruebas no puede cambiar nada de los usuarios.
// Antes hay que tener la base de los usuarios en 600 RU/s; lo comprueba pruebas.yml.
targetScope = 'resourceGroup'

@description('Región de la Static Web App y su API gestionada; la misma que la de los usuarios (main.bicep).')
param location string = 'eastus2'

@description('Autoridad de Entra External ID, la misma que la de los usuarios.')
param authAuthority string

@description('Audiencia de los tokens: el identificador de la aplicación «HackMaster API».')
param authAudience string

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

resource cosmos 'Microsoft.DocumentDB/databaseAccounts@2024-11-15' existing = {
  name: 'hackmaster-datos'
}

resource database 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases@2024-11-15' = {
  parent: cosmos
  name: 'hackmaster-pruebas'
  tags: tags
  properties: {
    resource: {
      id: 'hackmaster-pruebas'
    }
    options: {
      // El mínimo de una base compartida; con los 600 de los usuarios suma los 1000 gratuitos.
      throughput: 400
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
  name: 'hackmaster-pruebas'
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
  // Sin ajustes vacíos: ver main.bicep.
  properties: union({
    AUTH_AUTHORITY: authAuthority
    AUTH_AUDIENCE: authAudience
    ALLOWED_ORIGINS: 'https://${site.properties.defaultHostname}'
    COSMOS_ENDPOINT: cosmos.properties.documentEndpoint
    COSMOS_KEY: cosmos.listKeys().primaryMasterKey
    COSMOS_DATABASE: database.name
  }, empty(adminAccountIds) ? {} : { ADMIN_ACCOUNT_IDS: adminAccountIds }, empty(suggestionsRepository) || empty(suggestionsToken) ? {} : {
    SUGGESTIONS_REPOSITORY: suggestionsRepository
    SUGGESTIONS_TOKEN: suggestionsToken
    SUGGESTIONS_ORIGIN: 'pruebas'
  }, empty(accessPassword) ? {} : { ACCESS_PASSWORD: accessPassword }, empty(accessPassword) || empty(accessHint) ? {} : { ACCESS_HINT: accessHint })
}

output siteName string = site.name
output siteUrl string = 'https://${site.properties.defaultHostname}/'
