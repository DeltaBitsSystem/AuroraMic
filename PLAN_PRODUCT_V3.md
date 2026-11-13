# AuroraMic 3.0 — Auditoría y plan de producto

> Fecha: 2026-11-09
> Baseline verificado: SDK 10.0.302, F# / .NET 10, Avalonia 12.1, SoundFlow 1.4.1.
> Estado de partida: `dotnet test` → **87/87 tests pasan**; `dotnet build -c Release` → **fallaba** (NU1903, ver P0-1).
> Regla de trabajo: no se toca trabajo sin commitear; no se hace commit, reset, stash ni descarte.

---

## 1. Diagnóstico real (con evidencia)

### 1.1 Bloqueantes de release

| ID | Hallazgo | Evidencia | Impacto |
|---|---|---|---|
| P0-1 | El build Release fallaba: `Microsoft.DotNet.ILCompiler 10.0.10` tiene vulnerabilidad de severidad alta (GHSA-p3jp-9v83-76w9) y `TreatWarningsAsErrors` la convierte en error | `dotnet build AuroraMic.slnx -c Release` | No se podía publicar ni generar AppImage/instalador |
| P0-2 | La grabación WAV escribía muestras **float32** dentro de una cabecera que declara **PCM S16** | `AudioRecorder.writeSamples` + `writeWavHeader` | Archivos corruptos o con ruido; función vendible inservible |
| P0-3 | “Quit” del system tray no cerraba la app: `Window.Close()` era cancelado por el handler que minimiza a tray | `SystemTray.quit` → `handleWindowClosing` | Proceso zombie, mala experiencia y soporte |
| P0-4 | El servidor no validaba el emisor: cualquier paquete distinto de `RECV` se reproducía, incluso de otra máquina | `NetworkServer` | Inyección de audio en la LAN; riesgo de privacidad |
| P0-5 | Los tests de `SystemTray` eran tautologías (`Assert.True(true)`) y `ClientConfigTests` probaban una copia local, no el módulo real | `SystemTrayTests.fs`, `ClientConfigTests.fs` | Falsa sensación de cobertura |
| P0-6 | `Tick` existía pero **nunca se despachaba** | `Msg.fs` / `AppState.fs`, sin timer en `Program.fs` | Medidores, estado “recibiendo audio” y duración de grabación nunca se actualizaban |
| P0-7 | La configuración se guardaba en el directorio de trabajo (`settings.json`), no en AppData | `Config.fs` | En AppImage/instalaciones de solo lectura no persiste nada |

### 1.2 Audio y red

| ID | Hallazgo | Evidencia | Impacto |
|---|---|---|---|
| A-1 | Cada callback se enviaba como **un datagrama de hasta 1920 bytes** | 480 muestras × 4 bytes | Fragmentación IP; pérdida/reordenamiento en WiFi; clicks |
| A-2 | Protocolo sin secuencia ni timestamp | `Protocol.fs` / `NetworkServer.fs` | No se detecta pérdida, no se reordena, no hay PLC |
| A-3 | El cliente **nunca leía ALIV**: `checkServerReady` usaba el socket y luego solo enviaba | `AndroidMic.fs` | “Connection lost” jamás se detectaba; keepalive decorativo |
| A-4 | El servidor reproduce paquetes sin comprobar longitud múltiplo de 4 | `MemoryMarshal.Cast` | Basura acústica ante paquetes malformados |
| A-5 | El keepalive se inicia aunque no haya cliente y apunta al último endpoint visto | `NetworkServer.start` | Estado falso de conexión |
| A-6 | Cancelación de ruido inexistente pese a que SoundFlow ofrece WebRTC APM | `AuroraMic.Client` | Calidad inferior a competidores (Krisp, RTX Voice, etc.) |

### 1.3 Micrófono virtual y plataformas

| ID | Hallazgo | Impacto |
|---|---|---|
| V-1 | Linux exige dos comandos `pactl` manuales del README | El usuario promedio abandona en el onboarding |
| V-2 | Windows/macOS no detectan VB-Cable/BlackHole ni guían la instalación | No hay camino de activación claro |
| V-3 | macOS no se publica; `UseWayland()` se invoca sin condición de plataforma | Mercado macOS ausente y riesgo de arranque |
| V-4 | iOS no existe como target | Se documenta como fase posterior; requiere macOS/Xcode y no se puede verificar aquí |

### 1.4 Producto, licenciamiento y distribución

| ID | Hallazgo | Impacto |
|---|---|---|
| B-1 | Sin onboarding: la app abre en un panel técnico sin “qué hago ahora” | Conversión y retención bajas |
| B-2 | Sin licenciamiento ni trial; README dice MIT y no hay propuesta comercial | No hay mecanismo de ingresos |
| B-3 | Release workflow referencia `packaging/auroramic-256.png` (existe, pero el flujo no valida), no compila macOS y publica carpetas sueltas | Distribución poco profesional |
| B-4 | `ApplicationDisplayVersion` Android es 1.0 y el label es `AuroraMic.Client` | Mala presencia en tiendas |
| B-5 | README/badge de versión (1.1.0) no coincide con el código (2.0) | Confusión y pérdida de confianza |
| B-6 | Logs solo a consola; no hay “exportar diagnóstico” | Soporte caro |

---

## 2. Estrategia de producto

**Posicionamiento:** “Tu teléfono como micrófono inalámbrico profesional, en menos de 60 segundos y sin cables”.

**Propuesta de valor defendible:**
1. Audio confiable (jitter buffer, PLC, métricas visibles), no solo “UDP que a veces suena”.
2. Micrófono virtual en un clic (Linux automatizado; Windows/macOS detectado y guiado).
3. Cancelación de ruido WebRTC APM en el teléfono, antes de enviar (ahorra ancho de banda y mejora la voz).
4. Onboarding de tres pasos y estado comprensible.
5. Licencia Pro offline, sin cuenta obligatoria, con trial de 14 días.

**Modelo comercial propuesto (Free/Pro):**

| Capacidad | Free | Pro |
|---|---|---|
| Streaming de micrófono | Sí | Sí |
| Micrófono virtual | Sí | Sí |
| Cancelación de ruido | Sí | Sí |
| Grabación WAV | 14 días de trial | Sí |
| Perfiles de dispositivo | No | Sí |
| Exportar diagnóstico | No | Sí |
| Uso comercial | No | Sí |
| Precio sugerido | 0 € | 19 € pago único o 29 €/año |

> El código fuente sigue en MIT. Pro se vende como licencia de uso comercial, binarios firmados, actualizaciones y soporte. Ver `PRICING.md`.

---

## 3. Plan priorizado por cortes verticales

Cada corte termina con build + tests + verificación manual. Los criterios son medibles.

### S1 — Release y correctitud (P0)

| Tarea | Criterio de aceptación |
|---|---|
| Actualizar ILCompiler a 10.0.14 | `dotnet build AuroraMic.slnx -c Release` → 0 errores, 0 warnings |
| Corregir WAV a S16 real | Test lee cabecera `fmt` = 16 bits y reproduce duración correcta; archivo válido en `ffprobe`/VLC |
| Quit de tray | Cerrar desde tray termina el proceso en < 2 s, sin zombie |
| Config en AppData + override por entorno | Test de round-trip en ruta temporal; AppImage no escribe junto al binario |
| Handshake endurecido | Solo el endpoint que hizo `RECV` puede enviar audio; paquetes de otra IP se ignoran y se cuentan |
| Tests honestos | Se eliminan tautologías; `ClientConfig` se prueba contra el módulo real |
| Tick de UI | Medidores y estado se actualizan al menos 4 veces/s |

### S2 — Audio confiable (P1)

| Tarea | Criterio de aceptación |
|---|---|
| Protocolo v2 con cabecera (magic, versión, seq, timestamp) | Round-trip encode/decode; paquetes ≤ 1200 bytes |
| Chunking MTU-safe | 480 muestras → paquetes ≤ 1200 bytes; test de límite |
| Jitter buffer + reordenamiento | Test: paquetes 3,1,2 se reproducen 1,2,3 |
| PLC en huecos | Test: pérdida de 10 ms produce 480 muestras, amplitud finita y decreciente |
| Métricas | UI muestra pérdida %, paquetes y estado de calidad |
| Compatibilidad v1 | Cliente viejo (`RECV` + PCM crudo) sigue funcionando |
| ALIV real | Cliente detecta caída a los 6 s y la UI lo muestra; test de timeout |

### S3 — Micrófono virtual one-click (P1)

| Tarea | Criterio de aceptación |
|---|---|
| Linux: crear/verificar null-sink + remap + default source | Un clic; `pactl list sources short` muestra `AuroraMicMic`; idempotente |
| Selección automática del sink | Al activar, el servidor usa el sink virtual y reinicia el audio si estaba corriendo |
| Desactivar | Descarga módulos y restaura el default source anterior |
| Windows/macOS: detección y guía | Detecta VB-Cable/BlackHole; botón selecciona el dispositivo correcto |
| Tests | Parser de módulos, matcher de dispositivos y flujo con runner falso |

### S4 — Cancelación de ruido (P1)

| Tarea | Criterio de aceptación |
|---|---|
| WebRTC APM en el cliente | NS + HPF + AGC; framing 10 ms; fallback silencioso si falta la librería nativa |
| Toggle persistente | Se guarda en `client-settings.json`; default ON |
| Medición | Nivel RMS mostrado es el procesado; test de framing y de salida finita |
| Android | APK compila con `libwebrtc-apm.so` incluida |

### S5 — Licenciamiento y pricing (P1)

| Tarea | Criterio de aceptación |
|---|---|
| Licencia offline firmada ECDSA P-256 | Verificación de firma, expiración, payload manipulado y clave incorrecta en tests |
| Trial 14 días sin cuenta | Estado persistente, detección de rollback de reloj |
| Activación en UI | Pegar clave → estado Pro; mensaje claro si inválida |
| Gating | Grabación y diagnóstico requieren Pro/trial; el resto sigue libre |
| Herramienta de emisión | `tools/make-license.fsx` firma una licencia con la clave privada local (nunca en el repo) |

### S6 — Onboarding y UX (P2)

| Tarea | Criterio de aceptación |
|---|---|
| Tarjeta “Empezar en 3 pasos” en servidor | Visible si está detenido; botón de micrófono virtual y de inicio |
| Estado de calidad y errores accionables | “Sin audio”, “puerto ocupado”, “sin dispositivo” con siguiente paso |
| Toasts visibles | Los mensajes de éxito/error se muestran y se pueden cerrar |
| Cliente: conexión y reconexión visibles | Nivel de mic, “conectado/perdido”, botones grandes |
| Accesibilidad básica | Etiquetas, tooltips, contraste y foco de teclado en controles |

### S7 — Empaquetado y distribución (P2)

| Tarea | Criterio de aceptación |
|---|---|
| Linux AppImage reproducible | `packaging/build-appimage.sh` produce AppImage que arranca |
| macOS `.app` + `.dmg` | Script y job de release para osx-x64/osx-arm64 |
| Windows ZIP autónomo | Publicación `win-x64` con `AuroraMic.exe` y assets |
| Android APK firmable | `ApplicationDisplayVersion` 3.0.0, label correcto, permisos FGS micrófono |
| Release con checksums | `SHA256SUMS` adjunto y notas generadas |

### S8 — iOS (fase posterior, no verificable en este entorno)

| Tarea | Criterio |
|---|---|
| Proyecto `AuroraMic.Client.iOS` | Compila en macOS con workload iOS; captura AVAudioSession; sin segundo plano prolongado |
| Distribución TestFlight | Build firmado y probado en dispositivo |
| Riesgo | Apple limita background audio; se documenta como “app en primer plano” |

> iOS no se implementa en esta sesión porque requiere Xcode/macOS, workload iOS y un dispositivo; agregarlo “a ciegas” rompería el build. Se deja especificado y fuera del solution hasta poder verificarlo.

---

## 4. Métricas de éxito (post-implementación)

| Métrica | Objetivo | Cómo se mide |
|---|---|---|
| Tiempo hasta primer audio | < 60 s | Cronómetro en prueba de onboarding |
| Latencia extremo a extremo | p95 < 100 ms en LAN | Timestamp de captura vs. reproducción (instrumentación) |
| Pérdida recuperable | 0 clicks audibles con 1 % de pérdida | Test de jitter buffer/PLC + prueba WiFi |
| Arranque del servidor | 100 % en 3 intentos | Test de integración + manual |
| Grabaciones válidas | 100 % | `ffprobe` + reproducción |
| Activación Pro | flujo completo en < 30 s | Prueba manual |
| Build release | 0 warnings / 0 errores | CI |
| Tests | ≥ 120, 0 fallos | `dotnet test` |

---

## 5. Gates

```bash
dotnet build AuroraMic.slnx -c Release          # 0 warnings, 0 errors
dotnet test AuroraMic.Tests/ -c Release          # 0 failed
dotnet publish AuroraMic.Server.Desktop/... -c Release -r linux-x64
packaging/build-appimage.sh 3.0.0               # opcional, requiere herramientas
```

No se avanza de corte si falla un gate. No se hace commit en esta sesión.

---

## 6. Estado de implementación (2026-11-09)

| Corte | Estado | Evidencia |
|---|---|---|
| S1 Release/correctitud | **Implementado** | `dotnet build` 0 warnings/0 errors; WAV validado con `ffprobe`; quit de tray; config en AppData; handshake por endpoint |
| S2 Audio confiable | **Implementado** | Protocolo v2, jitter buffer, PLC, MTU ≤1200, ALIV cliente; 151 tests; e2e cliente→servidor 504 paquetes/0 pérdidas; ALIV pasa de healthy a lost en 7 s |
| S3 Micrófono virtual | **Implementado** | Linux enable/disable real verificado con `pactl` (AuroraMicMic creado y eliminado, default restaurado); detección VB-Cable/BlackHole |
| S4 Cancelación de ruido | **Implementado y verificado en dispositivo** | APK incluye `libwebrtc-apm.so` **y** `libc++_shared.so` por ABI; en un Realme RMX5020 (Android 16) la UI muestra `NS ON` (APM nativo) sin errores de dlopen; fallback DSP propio si una plataforma no carga la librería |
| S5 Licenciamiento | **Implementado** | ECDSA P-256, trial 14 días, UI de activación, `AuroraMic.LicenseTool`; clave real emitida/verificada |
| S6 Onboarding/UX | **Implementado (MVP)** | 3 pasos, calidad de red, toasts, medidores con timer, estado de conexión, Pro/free; probado en teléfono real con descubrimiento automático y streaming. Lista de servidores con altura fija, orden estable y filtro de 5 s para evitar saltos de layout. |
| S7 Empaquetado | **Parcial** | AppImage 45 MB generado y ejecutado; scripts macOS/Windows y workflow listos; CI/CD no ejecutado en GitHub desde este entorno |
| S8 iOS | **Especificado** | `docs/iOS.md`; requiere macOS/Xcode y no se puede verificar aquí |

### Gates ejecutados

```text
dotnet test AuroraMic.Tests/ -c Release
  Passed: 151, Failed: 0, Skipped: 0

dotnet build AuroraMic.slnx -c Release
  0 Warning(s), 0 Error(s)

dotnet publish Server.Desktop -c Release -r linux-x64
  self-contained single file (NativeAOT opt-in)

packaging/build-appimage.sh 3.0.0 x86_64
  AppImage 45 MB, arranca con --appimage-extract-and-run

WAV e2e: pcm_s16le, 48 kHz, mono, 2.000 s, reproducido por ffprobe

Android real (RMX5020, Android 16, WiFi debugging):
  - MainActivity abre la UI (bug de splash corregido)
  - APK 3.0.0, label AuroraMic, libc++_shared.so arm64/x64 incluida
  - UI: "Enviando a 192.168.8.75:50006", "NS ON", 5.304 paquetes enviados
  - Servidor: sink-input "AuroraMic" activo en PipeWire
  - Captura de PhoneMic: mean_volume -29.8 dB, max_volume -13.5 dB
  - "Detener servidor" corregido: el botón conservaba el handler viejo de
    FuncUI y enviaba Start; ahora usa mensajes Toggle y libera el puerto 50006.
  - `AURORAMIC_AUTOSTART=1` para arrancar el servidor sin clic.
  - Layout Android revisado en 720x1604: sin scroll horizontal, barra
    responsiva, tarjetas compactas, footer fijo y lista de servidores estable.
```

### Pendiente recomendado (siguiente iteración)

1. Ejecutar CI/CD real en GitHub y firmar los binarios (Windows Authenticode,
   Apple Developer ID, Android keystore de producción).
2. Publicar página de compra y automatizar la entrega de claves.
3. Perfiles de dispositivo (Pro) y exportación de diagnóstico (Pro).
4. Pruebas en hardware Android real con WiFi congestionada y llamada entrante.
5. iOS con TestFlight, según `docs/iOS.md`.
6. Sustituir la clave pública si se rota la privada; custodiar la privada fuera
   del repositorio.
