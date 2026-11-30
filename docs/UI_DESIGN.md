# AuroraMic interface design (v1.0)

## Principles

1. **One focal point.** Each screen has one element that answers this question:
   "Does it operate?" On the computer, this element is the status area. On the
   phone, this element is the microphone button.
2. **One primary action for each state.** The next step is always the only
   button with a filled background. All other buttons are secondary.
3. **Show only the necessary data.** Daily operation needs the status, the
   phone address, and the virtual microphone. The device, the port, the update,
   and the diagnostics are on the Settings page. The packet counters are only
   in the Diagnostics section.
4. **Give immediate and local feedback.** The audio level is near the area that
   the user looks at. On the computer, it is a segmented meter below the status
   area. On the phone, it is a halo around the microphone button. Messages
   float above the content and expire automatically. They do not move the
   layout.
5. **No clipped content.** All text wraps. Each meter uses the width of its
   container.

## Desktop server

The desktop window is 1120 by 760 pixels. The minimum size is 900 by 600
pixels. The content has two columns, not one narrow column.

```
┌──────────────────────────────────────────────────────────────────────┐
│ (●) AuroraMic                                  [Inicio|Ajustes]      │
├──────────────────────────────────────────────────────────────────────┤
│ ↻ 1.0.0 ready · Restart                                             │
│ ┌──────────────────────────────┐  ┌────────────────────────────────┐ │
│ │            ╭───╮             │  │ FIRST STEPS  1 · 2 · 3         │ │
│ │            │ 🎤│  orb        │  ├────────────────────────────────┤ │
│ │            ╰───╯             │  │ 192.168.8.74:50006    [Copy]   │ │
│ │      Receiving audio         │  │  — or —  SESSION (stat tiles)  │ │
│ │  ▮▮▮▮▮▮▮▮▮▮▯▯▯▯▯▯  −10 dB    │  ├────────────────────────────────┤ │
│ │  ● Excellent · loss · buffer │  │ 🎤 Virtual microphone      [⏻] │ │
│ │  [     Stop server          ]│  │ ⏺ Recording             [Record]│ │
│ └──────────────────────────────┘  └────────────────────────────────┘ │
└──────────────────────────────────────────────────────────────────────┘
                                                         ┌ message ┐
```

The tokens and the styles are in `AuroraMic.Design`. The server and the phone
use these files.

The Settings page has two columns. The left column contains Audio, Network,
and Recording. The right column contains Updates and Diagnostics.

## Phone client

```
┌──────────────────────┐
│ AuroraMic       v1.0 │
│  Update 1.1 →        │  (only when an update is available)
│                      │
│        ╭───╮         │
│      ╭─│ 🎤│─╮       │  large round button; the halo grows with the level
│        ╰───╯         │
│   Sending to Tower   │
│   192.168.8.74       │
│                      │
│ Servers on your LAN  │
│ ◉ 192.168.8.74:50006 │  select to use
│ ○ Manual connection ▾│  IP and port fields
│ [⏽] Noise reduction  │
└──────────────────────┘
```

## Tokens

| Token | Value | Use |
|---|---|---|
| `bgMain` | `#0b1020` | window |
| `bgCard` | `#141a2e` | cards |
| `bgElevated` | `#1c2340` | inputs, chips, hover |
| `border` | `#ffffff14` | 1-pixel card border |
| `textPrimary` / `Secondary` / `Muted` | `#eef1fb` / `#a3abc7` / `#6b7393` | text |
| `accent` to `accent2` | `#8b5cf6` to `#6366f1` | primary gradient, focus |
| `success` / `warning` / `danger` | `#22c55e` / `#f5a524` / `#f43f5e` | status |
| radius | 8 / 12 / 18 / full | chips / inputs / cards / orbs |
| spacing | 4 · 8 · 12 · 16 · 24 | 8-point grid |
| type | 24 bold / 15 semibold / 13 / 11 caps | headline / title / body / label |
