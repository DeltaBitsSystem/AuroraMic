# AuroraMic UI design (v3.1)

## Principles

1. **One thing to look at.** Each screen has a single focal element that
   answers "is it working?" at a glance: the status hero on desktop, the mic
   button on the phone.
2. **One primary action per state.** The next step is always the only
   filled, gradient button on screen. Everything else is secondary.
3. **Progressive disclosure.** Daily use needs status, the phone address and
   the virtual mic. Device, port, license, updates and diagnostics live on a
   separate Settings page; packet counters only under "Diagnóstico".
4. **Feedback is live and spatial.** Audio level is shown where the user is
   already looking (segmented meter under the hero, halo around the phone's
   button); toasts float over the content and expire on their own instead of
   pushing the layout.
5. **Nothing clips.** All text wraps; meters size to their container.

## Desktop server

Desktop window (1120×760, min 900×600), so content sits in two columns
instead of one phone-width strip.

```
┌──────────────────────────────────────────────────────────────────────┐
│ (●) AuroraMic                                  [Inicio|Ajustes]  PRO │
├──────────────────────────────────────────────────────────────────────┤
│ ↻ 3.0.2 lista · Reiniciar                                            │ banners span both columns
│ ┌──────────────────────────────┐  ┌────────────────────────────────┐ │
│ │            ╭───╮             │  │ PRIMEROS PASOS  1 · 2 · 3      │ │ until done
│ │            │ 🎤│  orb        │  ├────────────────────────────────┤ │
│ │            ╰───╯             │  │ 192.168.8.74:50006    [Copiar] │ │ idle/waiting
│ │      Recibiendo audio        │  │  — or —  SESIÓN (stat tiles)   │ │ streaming
│ │  ▮▮▮▮▮▮▮▮▮▮▯▯▯▯▯▯  −10 dB    │  ├────────────────────────────────┤ │
│ │  ● Excelente · pérdida · búfer│ │ 🎤 Micrófono virtual       [⏻] │ │
│ │  [     Detener servidor    ] │  │ ⏺ Grabación             [Grabar]│ │
│ └──────────────────────────────┘  └────────────────────────────────┘ │
└──────────────────────────────────────────────────────────────────────┘
                                                        ┌ toast ┐
```

Tokens and styles live in `AuroraMic.Design`, shared by server and phone.

Settings page, two columns: Audio, Red, Grabación on the left; AuroraMic
Pro, Actualizaciones, Diagnóstico on the right.

## Phone client

```
┌──────────────────────┐
│ AuroraMic       v3.0 │
│  Actualización 3.1 → │  (only when available)
│                      │
│        ╭───╮         │
│      ╭─│ 🎤│─╮       │  big round button; halo grows with level
│        ╰───╯         │
│   Enviando a Torre   │
│   192.168.8.74       │
│                      │
│ Servidores en tu red │
│ ◉ 192.168.8.74:50006 │  tap to select
│ ○ Conectar manual  ▾ │  IP/port expander
│ [⏽] Reducción ruido  │
└──────────────────────┘
```

## Tokens

| Token | Value | Use |
|---|---|---|
| `bgMain` | `#0b1020` | window |
| `bgCard` | `#141a2e` | cards |
| `bgElevated` | `#1c2340` | inputs, chips, hover |
| `border` | `#ffffff14` | 1 px card hairline |
| `textPrimary` / `Secondary` / `Muted` | `#eef1fb` / `#a3abc7` / `#6b7393` | |
| `accent` → `accent2` | `#8b5cf6` → `#6366f1` | primary gradient, focus |
| `success` / `warning` / `danger` | `#22c55e` / `#f5a524` / `#f43f5e` | status |
| radius | 8 / 12 / 18 / full | chips / inputs / cards / orbs |
| spacing | 4 · 8 · 12 · 16 · 24 | 8-pt grid |
| type | 24 bold / 15 semibold / 13 / 11 caps | headline / title / body / label |
