# AuroraMic v1.1.0 — Production Ready

> **Objetivo:** Dejar AuroraMic digno de producción
> **Versión actual:** 1.0.0
> **Versión objetivo:** 1.1.0
> **Método:** Plan incremental, tests primero
> **Principio:** Simple, confiable, pulido

---

## Resumen de Cambios

| Categoría | v1.0 | v1.1 |
|-----------|------|------|
| Warnings de build | 16 | 0 |
| Tests | 70 | 70+ |
| System Tray | No | Sí |
| Audio Meter Client | No | Sí |
| CI/CD | Básico | Completo |
| Code Quality | Good | Excellent |

---

## Fase 1: Code Health (Sin warnings)

> Objetivo: Zero build warnings, código limpio

### 1.1 Arreglar warnings de nullness en Config.fs

**Archivo:** `AuroraMic.Server/Config.fs`

```fsharp
// Línea 32: Warning FS3261 - string no soporta null
// Problema: OutputDevice puede ser null del JSON
// Solución: Usar option con JsonConverter o pattern matching explícito

// Línea 35: Warning FS3261 - string no soporta null
// Problema: RecordingsPath puede ser null del JSON
// Solución: Igual que arriba
```

**Tarea:** Reemplazar `if isNull x then default else x` con manejo seguro de nullables.

### 1.2 Arreglar warnings de nullness en ClientConfig.fs

**Archivo:** `AuroraMic.Client/ClientConfig.fs`

```fsharp
// Línea 23: Warning FS3261 - ClientSettings null check
// Línea 31: Warning FS3261 - GetString() puede retornar null
// Solución: Usar Option.ofObj y pattern matching
```

**Tarea:** Reestructurar `loadClientSettings` para usar `option` correctamente.

### 1.3 Arreglar warnings de nullness en MainView.fs (Server)

**Archivo:** `AuroraMic.Server/MainView.fs`

```fsharp
// Línea 265: Warning FS3264 - Downcast from obj | null to Visual
// Línea 268: Warning FS3261 - TopLevel y Clipboard nullability
// Solución: Usar pattern matching con null checks
```

**Tarea:** Reescribir el handler del botón Copy con null safety.

### 1.4 Arreglar warnings de nullness en ClientConfigTests.fs

**Archivo:** `AuroraMic.Tests/ClientConfigTests.fs`

```fsharp
// Líneas 22-29: Warnings FS3261 - Null checks en tests
// Solución: Usar Option.ofObj en assertions
```

### 1.5 Arreglar warning en Android (XA0141)

**Archivo:** `AuroraMic.Client.Android/AuroraMic.Client.Android.fsproj`

```xml
<!-- Warning: libSkiaSharp.so no tiene 16KB page size -->
<!-- Solución: Suprimir warning ya que es issue del upstream -->
<NoWarn>XA0141</NoWarn>
```

### Exit Criteria Fase 1
```bash
dotnet build 2>&1 | grep -c "warning"  # Debe ser 0 (excepto XA0141 si se suprime)
```

---

## Fase 2: System Tray (Server)

> Objetivo: Minimizar a bandeja del sistema, no bloquear pantalla

### 2.1 Crear SystemTray.fs

**Nuevo archivo:** `AuroraMic.Server/SystemTray.fs`

**Funcionalidad:**
- Icono en system tray al iniciar
- Menú contextual: Show, Start/Stop Server, Quit
- Click en icono → restaurar ventana
- Close button → minimizar a tray (no cerrar)

**Implementación:**
```fsharp
module AuroraMic.Server.SystemTray

open Avalonia
open Avalonia.Controls
open Avalonia.Controls.ApplicationLifetimes

// Crear TrayIcon con menú contextual
// Integrar con MainWindow lifecycle
```

### 2.2 Modificar MainWindow para Tray

**Archivo:** `AuroraMic.Server/MainView.fs`

**Cambios:**
- Override `Window.Closing` → `e.Cancel <- true; this.Hide()`
- Crear `TrayIcon` con icono y menú
- Agregar `Show()` para restaurar desde tray

### 2.3 Agregar Icono

**Archivo:** Usar icono existente en `Screenshots/` o crear uno simple

### 2.4 Tests para System Tray

**Nuevo archivo:** `AuroraMic.Tests/SystemTrayTests.fs`

```fsharp
// Test: TrayIcon se crea correctamente
// Test: Menú tiene las opciones correctas
// Test: Show/Hide funciona
```

### Exit Criteria Fase 2
```bash
dotnet test --filter "FullyQualifiedName~SystemTray"
# Todos los tests pasan
# App se minimiza a tray, no se cierra
```

---

## Fase 3: Audio Level Meter (Client)

> Objetivo: Feedback visual del micrófono en Android

### 3.1 Agregar LevelMeterAnalyzer a AndroidMic

**Archivo:** `AuroraMic.Client/AndroidMic.fs`

**Cambios:**
```fsharp
// Agregar analyzer al recorder pipeline
let analyzer = LevelMeterAnalyzer(format, null)
recorder.AddAnalyzer(analyzer)

// Exponer niveles
let rmsLevel() = ...
let peakLevel() = ...
```

### 3.2 Actualizar MainView.fs (Client)

**Archivo:** `AuroraMic.Client/MainView.fs`

**Cambios:**
- Agregar timer para leer niveles cada 50ms
- Mostrar barra horizontal con nivel RMS
- Color: verde (bajo) → amarillo (medio) → rojo (alto)

**UI:**
```
┌─────────────────────────────┐
│ 🔴 Mic Level: ████████░░ 80%│
└─────────────────────────────┘
```

### 3.3 Tests para Audio Meter

**Archivo:** `AuroraMic.Tests/AudioMeterTests.fs`

```fsharp
// Test: Analyzer retorna valores en rango [0, 1]
// Test: Level actualiza cuando hay audio
// Test: Peak es >= RMS siempre
```

### Exit Criteria Fase 3
```bash
dotnet test --filter "FullyQualifiedName~AudioMeter"
# Meter muestra niveles en tiempo real
# Colores cambian según intensidad
```

---

## Fase 4: Test Coverage

> Objetivo: Tests robustos para features nuevas

### 4.1 Tests para System Tray

```fsharp
[<Fact>]
let ``tray icon creates with correct menu`` () = ...

[<Fact>]
let ``show window from tray works`` () = ...
```

### 4.2 Tests para Audio Meter

```fsharp
[<Fact>]
let ``rms level returns value between 0 and 1`` () = ...

[<Fact>]
let ``peak level is greater or equal than rms`` () = ...
```

### 4.3 Tests para Null Safety

```fsharp
[<Fact>]
let ``config handles null output device`` () = ...

[<Fact>]
let ``config handles null recordings path`` () = ...

[<Fact>]
let ``client config handles missing file`` () = ...

[<Fact>]
let ``client config handles corrupt json`` () = ...
```

### Exit Criteria Fase 4
```bash
dotnet test
# Passed: 80+ (o más)
# Skipped: 1 (AudioOutputs requires hardware)
# Failed: 0
```

---

## Fase 5: CI/CD Improvements

> Objetivo: Build completo, release automatizado

### 5.1 Mejorar ci.yml

**Archivo:** `.github/workflows/ci.yml`

**Cambios:**
- [ ] Agregar step de `dotnet format --verify-no-changes`
- [ ] Agregar step de análisis de warnings
- [ ] Mejorar cache keys

### 5.2 Mejorar release.yml

**Archivo:** `.github/workflows/release.yml`

**Cambios:**
- [ ] Agregar validación de versión semver
- [ ] Agregar changelog automático
- [ ] Verificar que tests pasan antes de release

### 5.3 Agregar .editorconfig Rules

**Archivo:** `.editorconfig`

```ini
# Agregar reglas para null safety
dotnet_diagnostic.FS3261.severity = warning
dotnet_diagnostic.FS3264.severity = warning
```

### Exit Criteria Fase 5
```bash
# CI corre en Ubuntu + Windows
# Push a tag v1.1.0 crea release automáticamente
# Release incluye: Linux, Windows, Android, AppImage
```

---

## Fase 6: Polish & Documentation

> Objetivo: Documentación completa, último paso antes de release

### 6.1 Actualizar README.md

**Cambios:**
- [ ] Actualizar versión a 1.1.0
- [ ] Agregar sección "System Tray"
- [ ] Agregar sección "Audio Level Meters"
- [ ] Actualizar screenshots si es necesario

### 6.2 Actualizar CHANGELOG.md

**Nuevo archivo:** `CHANGELOG.md`

```markdown
# Changelog

## [1.1.0] - 2026-XX-XX

### Added
- System tray support (minimize to background)
- Audio level meters (client + server)
- Zero build warnings

### Fixed
- Null safety warnings across codebase
- Improved error handling

### Changed
- Improved CI/CD pipeline
```

### 6.3 Actualizar PLAN_V2.md

**Archivo:** `PLAN_V2.md`

- [ ] Marcar fases completadas
- [ ] Actualizar métricas de éxito

### Exit Criteria Fase 6
```bash
# README actualizado
# CHANGELOG existe
# Todas las docs están al día
```

---

## Orden de Ejecución

```
Fase 1 (Code Health)
    ↓
Fase 2 (System Tray) ←─────────────────┐
    ↓                                   │
Fase 3 (Audio Meter) ──────────────────┤
    ↓                                   │
Fase 4 (Tests) ────────────────────────┤
    ↓                                   │
Fase 5 (CI/CD) ← Puede correr en paralelo
    ↓                                   │
Fase 6 (Polish) ←──────────────────────┘
    ↓
Release v1.1.0
```

**Tiempo estimado:** 2-3 horas

---

## Archivos a Modificar

### Nuevos
- `AuroraMic.Server/SystemTray.fs`
- `AuroraMic.Tests/SystemTrayTests.fs`
- `AuroraMic.Tests/AudioMeterTests.fs`
- `CHANGELOG.md`

### Modificados
- `AuroraMic.Server/Config.fs`
- `AuroraMic.Server/MainView.fs`
- `AuroraMic.Client/ClientConfig.fs`
- `AuroraMic.Client/MainView.fs`
- `AuroraMic.Client/AndroidMic.fs`
- `AuroraMic.Tests/ClientConfigTests.fs`
- `AuroraMic.Server/AuroraMic.Server.fsproj` (add SystemTray.fs)
- `.github/workflows/ci.yml`
- `.github/workflows/release.yml`
- `.editorconfig`
- `Readme.md`

---

## Verificación Final

Antes de crear tag v1.1.0:

```bash
# 1. Build limpio
dotnet clean && dotnet build
# Expected: 0 warnings (excepto Android si se suprime)

# 2. Tests pasan
dotnet test
# Expected: 80+ passed, 0 failed

# 3. Formato correcto
dotnet format --verify-no-changes
# Expected: No changes needed

# 4. Publish funciona
dotnet publish AuroraMic.Server.Desktop/AuroraMic.Server.Desktop.fsproj -c Release
# Expected: Executable created

# 5. Manual test
# - Ejecutar server
# - Verificar tray icon aparece
# - Verificar audio meter funciona
# - Minimizar a tray
# - Restaurar desde tray
```

---

## Success Metrics

| Métrica | v1.0 | v1.1 |
|---------|------|------|
| Build warnings | 16 | 0 |
| Test count | 70 | 80+ |
| System Tray | No | Sí |
| Audio Meter Client | No | Sí |
| CI platforms | 2 | 2 |
| Release automation | Manual | Automático |

---

## Notas para Implementación

1. **F# Compilation Order:** Los archivos en `.fsproj` deben estar en orden correcto
2. **TrayIcon:** No hay wrapper FuncUI, usar API raw de Avalonia
3. **Audio Meter:** LevelMeterAnalyzer es SIMD-optimized, no afecta performance
4. **Null Safety:** Usar `Option.ofObj` y pattern matching, no `isNull`
5. **Android:** SkiaSharp warning es upstream, suprimirlo es seguro
