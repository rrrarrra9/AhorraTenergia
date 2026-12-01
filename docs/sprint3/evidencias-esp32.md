# Sprint 3 — Evidencias de validación de la ESP32

**Proyecto:** AhorraTenergia
**Sprint:** 3 — Integración y validación del MVP
**Fecha de las pruebas:** 28, 29 y 30/11/2026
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

### 3.6. Registros verificables de la prueba física

**Fechas de las pruebas documentadas:** 29 y 30/11/2026.

**Equipo:** ESP32-WROVER conectada mediante USB.

**Versiones de referencia:**
- Firmware ESP32: última modificación de `main.cpp` en `9032aad`.
- Backend ASP.NET Core: última modificación de `Program.cs` en `9ed9886`.
- Backend utilizado: versión local anterior a la integración de Supabase de la PR #48.
- Almacenamiento utilizado: temporal, en memoria.

Los hashes anteriores identifican las revisiones del código fuente. No constituyen una verificación independiente del binario ejecutado.

#### Compilación y carga del firmware — 30/11/2026

Se ejecutó PlatformIO sobre la ESP32-WROVER física utilizando el entorno `esp-wrover-kit`.

La ejecución comprobó el firmware previamente compilado y lo cargó en la placa mediante el puerto COM16.

**Extracto real depurado de PlatformIO:**

```text
Processing esp-wrover-kit (platform: espressif32; board: esp-wrover-kit; framework: arduino)

PLATFORM: Espressif 32 (8.0.0) > Espressif ESP-WROVER-KIT
HARDWARE: ESP32 240MHz, 320KB RAM, 4MB Flash

Building in release mode
Retrieving maximum program size .pio\build\esp-wrover-kit\firmware.elf
Checking size .pio\build\esp-wrover-kit\firmware.elf

RAM:   [==        ]  15.1% (used 49384 bytes from 327680 bytes)
Flash: [========= ]  85.8% (used 1124279 bytes from 1310720 bytes)

Configuring upload protocol...
CURRENT: upload_protocol = esptool
Looking for upload port...
Auto-detected: COM16
Uploading .pio\build\esp-wrover-kit\firmware.bin

esptool v5.4.0
Serial port COM16:
Connecting....
Connected to ESP32 on COM16:
Chip type: ESP32-D0WDQ6 (revision v1.0)

Uploading stub flasher...
Running stub flasher...
Stub flasher running.

Verifying written data...
Hash of data verified.

Writing at 0x001266d0 ============================== 100.0% 687.76kB/687.76kB [17s]
Wrote 1140432 bytes (704267 compressed) at 0x00010000 in 17.3 seconds (526.1 kbit/s).
Verifying written data...
Hash of data verified.

Hard resetting via RTS pin...
========================= [SUCCESS] Took 30.69 seconds =========================
```

**Código de salida del proceso:** `0`.

**Resultado:** firmware cargado y verificado correctamente en la ESP32 física.

El extracto procede del registro real del 30/11/2026. Se han omitido rutas personales, la dirección MAC del dispositivo y líneas repetitivas de progreso.

Esta ejecución reutilizó artefactos de compilación existentes, por lo que no demuestra una compilación completa desde cero.

#### Conexión y sincronización NTP — 30/11/2026

Durante una ejecución inicial se observó que la ESP32 enviaba mediciones con el timestamp de respaldo `1970-01-01T00:00:00Z`.

Aunque el Backend devolvía HTTP 201, estas respuestas no permitían considerar validada la sincronización NTP.

Se reinició físicamente la ESP32 mediante el botón de reinicio y se observó el siguiente registro real en el monitor serie:

```text
Conectando a Wi-Fi...
...
Wi-Fi conectado
[Dirección IP local omitida]
Sincronizando hora mediante NTP...
...........
Hora sincronizada correctamente.
AhorraTenergia - Simulador ESP32
Generando telemetria cada 5 segundos...
```

**Resultado:** sincronización NTP correcta después del reinicio.

#### Intercambio HTTP real — 30/11/2026

Se obtuvo el siguiente intercambio de telemetría desde la ESP32 física, utilizando el Backend local con almacenamiento temporal en memoria.

**Timestamp UTC:** `2026-11-30T13:54:01Z`.

**Solicitud POST /api/telemetry:**

```json
{"homeId":"home-01","deviceId":"esp32-01","timestamp":"2026-11-30T13:54:01Z","consumptionPowerKw":1.23,"solarProductionPowerKw":1.92,"batteryLevelPercent":68.03,"batteryPowerKw":-0.69,"gridPowerKw":0.00}
```

**Respuesta HTTP:**

```text
Codigo HTTP recibido: 201
Respuesta del Backend:
```

```json
{"homeId":"home-01","deviceId":"esp32-01","timestamp":"2026-11-30T13:54:01+00:00","consumptionPowerKw":1.23,"solarProductionPowerKw":1.92,"batteryLevelPercent":68.03,"batteryPowerKw":-0.69,"gridPowerKw":0,"electricityPriceEurKwh":0.18,"systemMode":"automatic"}
```

La solicitud contiene los ocho campos del contrato de telemetría.

La respuesta conserva los datos y añade los dos campos gestionados por el Backend:

- `electricityPriceEurKwh`: 0.18.
- `systemMode`: automatic.

Una segunda medición, con timestamp `2026-11-30T13:54:06Z`, también recibió HTTP 201.

Los intercambios anteriores son transcripciones reales del monitor serie del 30/11/2026. Se ha omitido la dirección IP privada.

**Alcance de la prueba:** ESP32 física → Backend ASP.NET Core local → almacenamiento en memoria.

**Pendiente:** repetir la prueba con el Backend autenticado y verificar la persistencia en Supabase PostgreSQL.

### 3.7. Pruebas complementarias de integración

El 29/11/2026 también se realizaron pruebas separadas para comprobar el contrato de datos, el dashboard React y las validaciones HTTP.

**INT-02 — Validación energética**

Se comprobaron 13 intercambios con respuestas HTTP 201, timestamps UTC, campos del contrato y balance energético con una desviación máxima de 0,01 kW por redondeo.

[Resultado INT-02](https://github.com/rrrarrra9/AhorraTenergia/issues/19#issuecomment-7255270801)

**INT-06 — Integración con React**

En una prueba local separada, React mostró las mediciones recibidas desde la ESP32 a través del Backend ASP.NET Core. Se comprobaron los valores del JSON y su correspondencia con el dashboard.

[Resultado INT-06](https://github.com/rrrarrra9/AhorraTenergia/issues/19#issuecomment-7255486474)

**INT-07 — Validaciones HTTP**

Se ejecutaron cuatro solicitudes incorrectas. Todas devolvieron HTTP 400, según lo esperado.

[Resultado INT-07](https://github.com/rrrarrra9/AhorraTenergia/issues/19#issuecomment-7255589882)

**Limitación de estas pruebas:** se utilizó el Backend local con almacenamiento temporal en memoria.

No se ha demostrado todavía, mediante estas pruebas, la persistencia en Supabase ni la compatibilidad con la autenticación del Backend actualizado.

La PR #48 contiene una nueva versión de integración, cuya revisión `9b4db84` incorpora autenticación Bearer para el envío desde ESP32. Su funcionamiento sobre la placa física deberá verificarse en una prueba posterior.

### 3.8. Verificación del Backend actualizado con React — 30/11/2026

Se probó localmente el Backend de la PR #48, revisión `9b4db84`, mediante una copia independiente del repositorio.

**Entorno utilizado:**

- Backend ASP.NET Core en `http://127.0.0.1:5053`.
- Dashboard React/Vite en `http://127.0.0.1:5174`.
- Proxy de Vite dirigido al Backend del puerto 5053.
- Almacenamiento temporal en memoria, sin conexión a Supabase.

**Resultados comprobados:**

- `GET /api/health`: servicio operativo.
- `POST /api/telemetry`: HTTP 201 con una medición simulada.
- `GET /api/energy/current`: recuperación correcta de la nueva medición.
- `GET /api/energy/history?limit=20`: cuatro mediciones.
- Dashboard React: representación correcta del consumo (2,50 kW), producción solar (1,50 kW), batería (65 %), potencia de batería (0,50 kW), red (0,50 kW) y precio (0,18 €/kWh).
- Gráfico histórico: cuatro puntos de medición.

**Evidencia visual:**

[Captura del dashboard conectado al Backend actualizado](capturas/react-backend-pr48-20261130.png).

**Alcance de esta prueba:** se verificó la comunicación entre React y el Backend actualizado. La medición de prueba se envió desde PowerShell, no desde la ESP32 física.

Esta comprobación no demuestra autenticación Bearer ni persistencia en Supabase PostgreSQL. La integración física completa permanece pendiente.

### 3.9. Verificación del dashboard actualizado — 01/12/2026

Se ha comprobado el funcionamiento conjunto de:

- Frontend React de `main`, commit `7dc4436`, que incorpora la PR #50 de Noa.
- Backend ASP.NET Core de la PR #48, ejecutado en modo memoria.
- Proxy de Vite para consultar la API.

**Prueba realizada:**

Se envió una nueva medición energética simulada desde PowerShell al endpoint `POST /api/telemetry`.

El Backend devolvió HTTP 201.

Posteriormente se consultaron los endpoints de lectura a través del proxy del frontend.

**Resultados:**

- Consumo: 3,20 kW.
- Producción solar: 1,40 kW.
- Nivel de batería: 64,80 %.
- Potencia de batería: 1,00 kW.
- Consumo de red: 0,80 kW.
- Precio eléctrico: 0,18 €/kWh.
- Modo del sistema: automatic.
- Histórico: 4 mediciones.
- Timestamp UTC: `2026-12-01T06:52:59+00:00`.
- Hora mostrada en React: `01/12/2026, 07:52:59`.

Se confirmó que las tarjetas del dashboard, el gráfico histórico y el campo «Última actualización» reflejaban correctamente los datos recibidos del Backend.

**Evidencia visual:**

[Captura React + Backend, 01/12/2026](capturas/react-backend-ultima-actualizacion-20261201.png).

**Limitaciones:**

Esta prueba utilizó telemetría simulada enviada desde PowerShell y almacenamiento temporal en memoria.

No demuestra persistencia en Supabase ni el envío desde la ESP32 física al Backend autenticado.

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
- [Resultado INT-02 — Validación energética](https://github.com/rrrarrra9/AhorraTenergia/issues/19#issuecomment-7255270801).
- [Resultado INT-06 — Integración Backend y React](https://github.com/rrrarrra9/AhorraTenergia/issues/19#issuecomment-7255486474).
- [Resultado INT-07 — Validaciones HTTP](https://github.com/rrrarrra9/AhorraTenergia/issues/19#issuecomment-7255589882).
- [Captura real de la prueba ESP32 y HTTP 201 — 30/11/2026](capturas/esp32-http-201.png).
- `src/esp32/platformio.ini` — Configuración de PlatformIO.
- `src/esp32/src/main.cpp` — Firmware utilizado.
- `docs/sprint2/contrato-datos.md` — Contrato de comunicación y unidades.

**Evidencias incorporadas:** extractos originales depurados de compilación, carga, conexión Wi-Fi, sincronización NTP, solicitud JSON y respuesta HTTP 201.

**Pendiente:** verificar la integración de la ESP32 física con el Backend autenticado y la persistencia en Supabase PostgreSQL. Las capturas de ESP32 y React ya están incorporadas.

## 7. Conclusión

Las pruebas realizadas los días 28, 29 y 30 de noviembre de 2026 demuestran que la ESP32-WROVER física puede ejecutar el firmware de AhorraTenergia, generar telemetría energética simulada, sincronizar su reloj y comunicarse con el Backend ASP.NET Core.

Se ha validado la comunicación **ESP32 física → Backend local**, utilizando almacenamiento temporal en memoria.

En una prueba local separada también se verificó que el dashboard React representaba correctamente las mediciones recibidas desde la ESP32 mediante el Backend.

Por tanto, el recorrido funcional ESP32 física → Backend local → React está comprobado.

La persistencia de las mediciones en Supabase PostgreSQL y la compatibilidad con el Backend autenticado de la PR #48 permanecen pendientes de validación conjunta sobre la placa física.

---

## 8. Actualizacion final - 01/12/2026

Esta seccion complementa las pruebas realizadas entre el
28 y el 30 de noviembre de 2026.

Las pruebas que figuraban como pendientes en las secciones
anteriores se completaron el 1 de diciembre.

### 8.1. Integracion completa

Se ha validado el siguiente recorrido:

ESP32 fisica -> HTTPS + Bearer -> Backend ASP.NET Core
en Vercel -> Supabase PostgreSQL -> Dashboard React.

Resultados:
- Firmware C++ compilado y cargado mediante PlatformIO.
- Conexion Wi-Fi y sincronizacion NTP correctas.
- Autenticacion Bearer y comunicacion HTTPS verificadas.
- Respuestas HTTP 201 del Backend publico.
- Persistencia comprobada mediante consultas SQL en Supabase.
- Visualizacion de mediciones en el dashboard React.

### 8.2. Registros comprobados en Supabase

| Timestamp UTC | Consumo kW | Solar kW | Bateria % |
|---|---:|---:|---:|
| 2026-12-01T16:00:12Z | 1.20 | 2.06 | 68.04 |
| 2026-12-01T16:00:26Z | 2.84 | 0.76 | 67.94 |
| 2026-12-01T16:00:31Z | 0.86 | 3.14 | 68.00 |

### 8.3. Prueba de estabilidad

Se registraron ocho respuestas HTTP 201 consecutivas,
con intervalos de cinco segundos.

Durante los 35 segundos observados no se detectaron
errores de comunicacion ni reinicios de la ESP32.

Esta prueba no garantiza estabilidad a largo plazo.

### 8.4. Limitaciones

- Las mediciones energeticas son simuladas.
- No se realizan conexiones electricas domesticas reales.
- La aplicacion Android permanece pendiente (Issue #16).
- Las mejoras de React estan registradas en #51 y #52.
- El token Bearer permanece privado y fuera de GitHub.
- La proteccion de credenciales en firmware requiere mejoras.

### 8.5. Evidencias

- INT-11: integracion fisica completa verificada.
- INT-12: estabilidad de ocho envios consecutivos.
- INT-13: registro de incidencias pendientes.
- INT-14: balance final del Sprint 3.

Todos los resultados estan documentados en el Issue #19:
https://github.com/rrrarrra9/AhorraTenergia/issues/19

### 8.6. Conclusion definitiva

El Sprint 3 ha finalizado con la integracion principal
ESP32 fisica, ASP.NET Core, Supabase PostgreSQL y React
comprobada satisfactoriamente.

Las funcionalidades Android y las mejoras pendientes
se mantienen documentadas en el backlog del proyecto.
