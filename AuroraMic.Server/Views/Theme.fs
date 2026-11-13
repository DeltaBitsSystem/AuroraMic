namespace AuroraMic.Server.Views

module Theme =
    // ── Backgrounds ──────────────────────────────────────────────
    let bgMain      = "#111827"
    let bgCard      = "#1f2937"
    let bgSecondary = "#374151"
    let bgTertiary  = "#4b5563"
    let bgSidebar   = "#0f172a"
    let bgHover     = "#374151"

    // ── Borders ──────────────────────────────────────────────────
    let border     = "#374151"
    let borderLight = "#4b5563"

    // ── Text ─────────────────────────────────────────────────────
    let textPrimary   = "#f3f4f6"
    let textSecondary = "#9ca3af"
    let textMuted     = "#6b7280"

    // ── Brand ────────────────────────────────────────────────────
    let primary    = "#8b5cf6"
    let primaryLight = "#8b5cf633"
    let accent     = primary
    let accentLight = primaryLight
    let textOnPrimary = "#ffffff"

    // ── Status ───────────────────────────────────────────────────
    let success     = "#10b981"
    let successLight = "#10b98133"
    let warning     = "#f59e0b"
    let warningLight = "#f59e0b33"
    let danger      = "#ef4444"
    let dangerLight = "#ef444433"
    let info        = "#3b82f6"
    let infoLight   = "#3b82f633"

    // ── Audio Level ──────────────────────────────────────────────
    let levelLow  = "#10b981"  // 0-30%
    let levelMid  = "#f59e0b"  // 30-70%
    let levelHigh = "#ef4444"  // 70-100%

    let levelColor (level: float32) =
        let pct = level * 100.0f
        if pct < 30.0f then levelLow
        elif pct < 70.0f then levelMid
        else levelHigh

    let formatDb (level: float32) =
        if level > 0.0f then $"{20.0 * System.Math.Log10(float level):F0} dB"
        else "-∞ dB"

    // ── Spacing ──────────────────────────────────────────────────
    let spacingXs = 4.0
    let spacingSm = 8.0
    let spacingMd = 12.0
    let spacingLg = 16.0
    let spacingXl = 20.0
    let spacingXxl = 24.0

    // ── Radius ───────────────────────────────────────────────────
    let radiusSm = 4.0
    let radiusMd = 6.0
    let radiusLg = 8.0
    let radiusXl = 12.0

    // ── Typography ───────────────────────────────────────────────
    let fontHero   = 32.0
    let fontPage   = 18.0
    let fontLarge  = 16.0
    let fontMedium = 14.0
    let fontSmall  = 13.0
    let fontMicro  = 12.0
    let fontTiny   = 11.0
    let fontNano   = 10.0
