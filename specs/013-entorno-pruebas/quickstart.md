# Guía de comprobación: F028

## Puesta en marcha (una vez, en este orden)

1. Con la aprobación del usuario, fusionar en `main` el pull request de F028. `azure.yml` baja la base
   `hackmaster` a 600 RU/s. Comprobar en el portal: Cosmos DB → `hackmaster` → Scale.
2. Esperar a la hora de reloj siguiente: Cosmos cobra el máximo de RU/s de cada hora, y en la hora de la
   bajada todavía cuentan los 1000. Después, crear `develop` desde `main`. `pruebas.yml` comprueba los 600 RU/s, crea los recursos de pruebas y
   publica la web y la API.
3. El usuario añade en Entra, en «HackMaster Web», la dirección de vuelta de la web de pruebas.
4. Entrar en pruebas con la cuenta de administración e invitar a las cuentas de prueba.

## Comprobaciones automáticas

```
dotnet build -warnaserror
dotnet test --no-build
dotnet format --verify-no-changes
az bicep build --file infra/main.bicep --stdout
az bicep build --file infra/pruebas.bicep --stdout
```

## Comprobación a mano

1. Fusionar un cambio visible en `develop`: se ve en pruebas en menos de 45 minutos y la web de los
   usuarios no cambia (SC-001, SC-002).
2. Con la misma cuenta, crear y borrar fichas en pruebas: las de los usuarios siguen igual (SC-003).
3. Abrir una dirección interna, recargar, instalar y usar sin conexión la web de pruebas.
4. La marca se ve a 390 y 820 px, sin desbordamiento; en la de los usuarios no está (SC-005).
5. Al día siguiente, en Cost Management, el coste sigue como antes (SC-004).
