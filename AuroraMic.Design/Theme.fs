namespace AuroraMic.Design

open Avalonia
open Avalonia.Media

/// Design tokens. See docs/UI_DESIGN.md.
/// 8-digit colours are #AARRGGBB (Avalonia order), not CSS #RRGGBBAA.
module Theme =
    // ── Surfaces ─────────────────────────────────────────────────
    let bgMain     = "#0b1020"
    let bgCard     = "#141a2e"
    let bgElevated = "#1c2340"
    let bgHover    = "#252d50"
    let border     = "#14ffffff"
    let borderStrong = "#26ffffff"

    // ── Text ─────────────────────────────────────────────────────
    let textPrimary   = "#eef1fb"
    let textSecondary = "#a3abc7"
    let textMuted     = "#6b7393"
    let textOnAccent  = "#ffffff"

    // ── Brand ────────────────────────────────────────────────────
    let accent      = "#8b5cf6"
    let accent2     = "#6366f1"
    let accentSoft  = "#298b5cf6"
    let accentText  = "#c4b5fd"

    // ── Status ───────────────────────────────────────────────────
    let success     = "#22c55e"
    let successSoft = "#2422c55e"
    let warning     = "#f5a524"
    let warningSoft = "#24f5a524"
    let danger      = "#f43f5e"
    let dangerSoft  = "#24f43f5e"
    let info        = "#38bdf8"
    let infoSoft    = "#2438bdf8"

    /// `#RRGGBB` + opacity (0..1) as Avalonia's `#AARRGGBB`.
    let alpha (hex: string) (opacity: float) =
        let a = int (System.Math.Round(System.Math.Clamp(opacity, 0.0, 1.0) * 255.0))
        $"#{a:x2}{hex.TrimStart('#')}"

    // ── Shape & rhythm ───────────────────────────────────────────
    let radiusChip  = 8.0
    let radiusInput = 12.0
    let radiusCard  = 18.0
    let radiusFull  = 999.0

    let space1 = 4.0
    let space2 = 8.0
    let space3 = 12.0
    let space4 = 16.0
    let space5 = 24.0

    // ── Type ─────────────────────────────────────────────────────
    let fontHeadline = 22.0
    let fontTitle    = 15.0
    let fontBody     = 13.0
    let fontCaption  = 12.0
    let fontLabel    = 11.0
    let mono = "JetBrains Mono, Cascadia Mono, Consolas, Menlo, DejaVu Sans Mono, monospace"

    // ── Brushes ──────────────────────────────────────────────────
    let private color (hex: string) = Color.Parse hex

    let gradient (fromHex: string) (toHex: string) : IBrush =
        let brush =
            LinearGradientBrush(
                StartPoint = RelativePoint(0.0, 0.0, RelativeUnit.Relative),
                EndPoint = RelativePoint(1.0, 1.0, RelativeUnit.Relative))
        brush.GradientStops.Add(GradientStop(color fromHex, 0.0))
        brush.GradientStops.Add(GradientStop(color toHex, 1.0))
        brush

    let accentGradient () = gradient accent accent2
    let dangerGradient () = gradient "#f43f5e" "#e11d48"

    /// Soft glow behind the hero orb, tinted by state.
    let radialGlow (hex: string) (opacity: float) : IBrush =
        let c = color hex
        let brush = RadialGradientBrush()
        brush.GradientStops.Add(GradientStop(Color.FromArgb(byte (opacity * 255.0), c.R, c.G, c.B), 0.0))
        brush.GradientStops.Add(GradientStop(Color.FromArgb(0uy, c.R, c.G, c.B), 1.0))
        brush

    // ── Audio ────────────────────────────────────────────────────
    let toDb (level: float32) =
        if level > 0.0001f then 20.0 * System.Math.Log10(float level) else -80.0

    let formatDb (level: float32) =
        if level > 0.0001f then $"{toDb level:F0} dB" else "−∞ dB"

    /// Meter range: speech normally sits around −30..−12 dB.
    let meterFloorDb = -48.0

    /// Green for normal speech, amber when loud, red near clipping.
    let meterColorDb (db: float) =
        if db < -12.0 then success
        elif db < -3.0 then warning
        else danger
