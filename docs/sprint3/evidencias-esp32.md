# Sprint 3 — Evidencias de validación de la ESP32

**Proyecto:** AhorraTenergia
**Sprint:** 3 — Integración y validación del MVP
**Fecha de las pruebas:** 28/11/2026
**Fecha límite:** 01/12/2026
**Responsable:** Hebert Calderon
**Estado:** Pruebas funcionales superadas. Evidencias pendientes de integración y revisión.

**Issue relacionado:** [#47 — Validar ESP32 física y comunicación con Backend ASP.NET Core](https://github.com/rrrarrra9/AhorraTenergia/issues/47)

**Issue principal:** [#19 — Pruebas de integración](https://github.com/rrrarrra9/AhorraTenergia/issues/19)

## 1. Objetivo

Comprobar el funcionamiento del firmware de AhorraTenergia sobre una placa ESP32 física, verificando la generación de telemetría energética simulada y su comunicación con el Backend ASP.NET Core.

El objetivo es validar el siguiente flujo:

**ESP32 física → Wi-Fi → HTTP POST → ASP.NET Core → HTTP 201 Created**

No se utilizan sensores energéticos reales ni se realizan conexiones a instalaciones eléctricas domésticas.

## 2. Entorno de pruebas

| Componente | Configuración |
|---|---|
| Microcontrolador | ESP32-WROVER |
| Chip identificado | ESP32-D0WDQ6 |
| Framework | Arduino |
| Lenguaje | C++ |
| Herramienta | PlatformIO Core 6.2.0 |
| Entorno de compilación | esp-wrover-kit |
| Comunicación serie | USB, 115200 baudios |
| Backend | ASP.NET Core |
| Endpoint | POST /api/telemetry |
| Formato de datos | JSON |
| Sincronización horaria | NTP |

Las credenciales Wi-Fi y la URL del Backend se mantienen en el archivo local `include/secrets.h`, excluido del repositorio mediante `.gitignore`.

## 3. Pruebas realizadas

| ID | Prueba | Resultado |
|---|---|---|
| ESP-01 | Compilación del firmware | SUPERADA |
| ESP-02 | Carga del firmware en ESP32 física | SUPERADA |
| ESP-03 | Conexión Wi-Fi | SUPERADA |
| ESP-04 | Sincronización de hora NTP | SUPERADA |
| ESP-05 | Generación de telemetría | SUPERADA |
| ESP-06 | Envío POST /api/telemetry | SUPERADA |
| ESP-07 | Recepción HTTP 201 Created | SUPERADA |
| ESP-08 | Recepción de respuesta JSON | SUPERADA |
| ESP-09 | Persistencia de mediciones en Supabase | NO VERIFICADA |

### 3.1. Compilación del firmware

Se compiló el firmware existente con PlatformIO sin modificar su lógica principal.

**Resultado:** SUCCESS.

Utilización de recursos indicada por PlatformIO:

- RAM: 15,1 %.
- Espacio de programa: 85,8 %.

### 3.2. Carga en la ESP32 física

Se identificó correctamente la placa mediante la conexión USB serie y se cargó el firmware utilizando PlatformIO.

La herramienta confirmó la escritura y la verificación de los datos.

**Resultado:** SUCCESS.

### 3.3. Conexión Wi-Fi y NTP

Durante las primeras pruebas se detectó una configuración de red incorrecta.

Tras ajustar la conexión y la URL local del Backend, la ESP32 consiguió conectarse a Wi-Fi y sincronizar correctamente la fecha y hora mediante NTP.

**Resultado:** SUPERADA.

### 3.4. Generación de telemetría

La ESP32 generó mediciones energéticas simuladas aproximadamente cada cinco segundos.

Los mensajes incluyeron los campos definidos en el contrato del Sprint 2:

- `homeId`
- `deviceId`
- `timestamp`
- `consumptionPowerKw`
- `solarProductionPowerKw`
- `batteryLevelPercent`
- `batteryPowerKw`
- `gridPowerKw`

Los valores de potencia se expresan en kW, el nivel de batería en porcentaje y los timestamps en UTC.

### 3.5. Comunicación con el Backend

La ESP32 envió varias mediciones consecutivas al endpoint `POST /api/telemetry`.

El Backend ASP.NET Core recibió las solicitudes y respondió repetidamente con:

**HTTP 201 Created**

También devolvió objetos JSON que incluían los datos de telemetría y los campos gestionados por el Backend:

- `electricityPriceEurKwh`
- `systemMode`

Estas pruebas confirman la comunicación HTTP y el procesamiento de solicitudes por el Backend.

No permiten confirmar por sí solas el almacenamiento de las mediciones en Supabase PostgreSQL.

## 4. Incidencias detectadas

| Incidencia | Tratamiento | Estado |
|---|---|---|
| Configuración Wi-Fi incorrecta | Ajuste de la conexión utilizada | Resuelta |
| Dirección local del Backend desactualizada | Actualización de `BACKEND_URL` en `secrets.h` | Resuelta |
| Error HTTP -1 | Inicio del Backend y corrección de conectividad | Resuelta |
| Posible recuperación de credenciales Wi-Fi desde el firmware de la ESP32 | Cambio de contraseña del punto de acceso móvil, actualización de `secrets.h`, recarga del firmware y prueba de conectividad | Mitigación inmediata verificada; protección del firmware pendiente de mejora |

## 5. Seguridad

Durante una revisión física de la ESP32, el profesor advirtió sobre la posibilidad de recuperar la contraseña Wi-Fi almacenada en el dispositivo.

Se comprobó que `include/secrets.h` está excluido del seguimiento de Git mediante `.gitignore` y que no figura en el historial Git revisado. No se ha confirmado una exposición de la contraseña real en el repositorio.

Sin embargo, las credenciales definidas en `secrets.h` pueden incorporarse al firmware durante la compilación, por lo que excluir dicho archivo de Git no garantiza su protección frente a una inspección física del dispositivo.

### Medidas correctivas — 29/11/2026

- Se cambió la contraseña del punto de acceso móvil utilizado para las pruebas.
- Se actualizó el archivo local `include/secrets.h`.
- Se recompiló el firmware y se cargó nuevamente en la ESP32 física mediante PlatformIO.
- La compilación y la carga finalizaron con `SUCCESS`.
- Se verificó la conexión Wi-Fi con las nuevas credenciales.
- Se confirmó la sincronización NTP.
- Se comprobó el envío de telemetría al Backend local mediante HTTP 201.

### Resultado y limitaciones

La credencial anterior del punto de acceso móvil fue sustituida y el prototipo funciona correctamente con la nueva configuración.

Esta medida reduce el riesgo inmediato, pero no protege por sí sola las nuevas credenciales que puedan quedar incorporadas al firmware. El aprovisionamiento seguro y la protección frente a la extracción del firmware se consideran mejoras técnicas futuras.

No se publicarán contraseñas, tokens ni otros secretos en las evidencias del proyecto.

La verificación de conectividad se realizó con el Backend local y no demuestra persistencia en Supabase.

## 6. Evidencias y referencias

- [Issue #47 — Validación ESP32](https://github.com/rrrarrra9/AhorraTenergia/issues/47).
- [Issue #19 — Pruebas de integración](https://github.com/rrrarrra9/AhorraTenergia/issues/19).
- `src/esp32/platformio.ini` — Configuración del proyecto.
- `src/esp32/src/main.cpp` — Firmware utilizado.
- `docs/sprint2/contrato-datos.md` — Contrato de comunicación y unidades.

**Evidencias adicionales pendientes de incorporar:** registros o capturas depuradas de compilación, carga del firmware, conexión Wi-Fi/NTP y respuestas HTTP 201.

## 7. Conclusión

Las pruebas realizadas el 28 de noviembre de 2026 demuestran que la ESP32 física puede ejecutar el firmware de AhorraTenergia, generar telemetría energética simulada, sincronizar su reloj y comunicarse con el Backend ASP.NET Core.

Se ha validado la integración **ESP32 → Backend**, sin necesidad de modificar la lógica principal del firmware.

La validación completa del recorrido hasta Supabase PostgreSQL y el dashboard React queda fuera de lo demostrado en estas pruebas y deberá documentarse por separado.