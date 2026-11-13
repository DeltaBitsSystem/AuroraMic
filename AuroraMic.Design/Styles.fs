namespace AuroraMic.Design

#nowarn "3261" // boxed setter values are never null

open System
open Avalonia
open Avalonia.Controls
open Avalonia.Controls.Presenters
open Avalonia.Media
open Avalonia.Styling
open Avalonia.Themes.Fluent

/// App-wide styles. Button variants are CSS-like classes so every state
/// (hover, pressed, disabled) is defined in one place instead of each call
/// site fighting Fluent's template styles.
module Styles =

    let private brush (hex: string) : IBrush = SolidColorBrush(Color.Parse hex)

    /// Avalonia calls the selector factory with `null` for a top-level
    /// style, so the first builder in each chain must accept null.
    let private style (selector: Selector | null -> Selector) (setters: (AvaloniaProperty * obj) list) =
        let s = Style(Func<Selector | null, Selector>(selector))
        for property, value in setters do
            s.Setters.Add(Setter(property, value))
        s

    // Selector builders (static calls: the receiver may be null).
    let private button (cls: string) (x: Selector | null) = Selectors.Class(Selectors.OfType<Button>(x), cls)
    let private state (pseudo: string) (x: Selector) = Selectors.Class(x, pseudo)
    let private presenter (x: Selector) = Selectors.OfType<ContentPresenter>(Selectors.Template(x))

    let private bg = ContentPresenter.BackgroundProperty :> AvaloniaProperty
    let private fg = ContentPresenter.ForegroundProperty :> AvaloniaProperty
    let private borderBrush = ContentPresenter.BorderBrushProperty :> AvaloniaProperty

    /// normal / hover / pressed presenter colours for one variant.
    let private variant (cls: string) (normal: IBrush, hover: IBrush, pressed: IBrush) (text: string) (hoverText: string) (border: string) =
        [ style (button cls >> presenter) [ bg, box normal; fg, box (brush text); borderBrush, box (brush border) ]
          style (button cls >> state ":pointerover" >> presenter) [ bg, box hover; fg, box (brush hoverText); borderBrush, box (brush border) ]
          style (button cls >> state ":pressed" >> presenter) [ bg, box pressed; fg, box (brush hoverText); borderBrush, box (brush border) ] ]

    let private buttonBase =
        [ style (fun x -> Selectors.OfType<Button>(x))
            [ Button.CornerRadiusProperty, box (CornerRadius Theme.radiusInput)
              Button.PaddingProperty, box (Thickness(16.0, 10.0))
              Button.FontWeightProperty, box FontWeight.SemiBold
              Button.FontSizeProperty, box Theme.fontBody
              Button.BorderThicknessProperty, box (Thickness 1.0) ]
          style (fun x -> Selectors.OfType<Button>(x) |> state ":disabled")
            [ Button.OpacityProperty, box 0.45 ] ]

    let private variants =
        [ yield! variant "primary"
                (Theme.gradient "#8b5cf6" "#6366f1", Theme.gradient "#9b72f9" "#7477f4", Theme.gradient "#7c4ee6" "#5558dc")
                Theme.textOnAccent Theme.textOnAccent "#00000000"
          yield! variant "soft-danger"
                (brush Theme.dangerSoft, brush "#38f43f5e", brush "#4df43f5e")
                Theme.danger "#ff8aa0" "#40f43f5e"
          yield! variant "secondary"
                (brush Theme.bgElevated, brush Theme.bgHover, brush "#2d3660")
                Theme.textPrimary Theme.textPrimary Theme.borderStrong
          yield! variant "ghost"
                (brush "#00000000", brush Theme.bgElevated, brush Theme.bgHover)
                Theme.textSecondary Theme.textPrimary "#00000000"
          yield! variant "nav"
                (brush "#00000000", brush "#0dffffff", brush "#14ffffff")
                Theme.textSecondary Theme.textPrimary "#00000000"
          yield! variant "nav-active"
                (brush Theme.bgHover, brush Theme.bgHover, brush Theme.bgHover)
                Theme.textPrimary Theme.textPrimary "#00000000"
          // Selectable list rows (phone server picker).
          yield! variant "choice"
                (brush Theme.bgElevated, brush Theme.bgHover, brush Theme.bgHover)
                Theme.textPrimary Theme.textPrimary Theme.border
          yield! variant "choice-selected"
                (brush "#1f8b5cf6", brush "#2e8b5cf6", brush "#3d8b5cf6")
                Theme.textPrimary Theme.textPrimary "#998b5cf6"
          yield! variant "record"
                (brush Theme.danger, brush "#ff5a76", brush "#e11d48")
                Theme.textOnAccent Theme.textOnAccent "#00000000" ]

    let private compact =
        [ style (button "compact") [ Button.PaddingProperty, box (Thickness(12.0, 6.0)); Button.FontSizeProperty, box Theme.fontCaption ]
          style (button "nav") [ Button.PaddingProperty, box (Thickness(14.0, 6.0)); Button.CornerRadiusProperty, box (CornerRadius 9.0) ]
          style (button "nav-active") [ Button.PaddingProperty, box (Thickness(14.0, 6.0)); Button.CornerRadiusProperty, box (CornerRadius 9.0) ]
          style (button "icon") [ Button.PaddingProperty, box (Thickness 8.0); Button.CornerRadiusProperty, box (CornerRadius 10.0) ]
          style (button "choice") [ Button.CornerRadiusProperty, box (CornerRadius 14.0) ]
          style (button "choice-selected") [ Button.CornerRadiusProperty, box (CornerRadius 14.0); Button.BorderThicknessProperty, box (Thickness 1.5) ]
          style (button "round") [ Button.CornerRadiusProperty, box (CornerRadius Theme.radiusFull); Button.PaddingProperty, box (Thickness 0.0) ] ]

    /// Dark Fluent with the AuroraMic accent, so sliders, toggles, combo
    /// boxes and focus rings match the custom controls.
    let fluentTheme () =
        let theme = FluentTheme()
        let palette =
            ColorPaletteResources(
                Accent = Color.Parse Theme.accent,
                RegionColor = Color.Parse Theme.bgMain,
                AltHigh = Color.Parse Theme.bgMain,
                ChromeMediumLow = Color.Parse Theme.bgElevated,
                BaseHigh = Color.Parse Theme.textPrimary,
                BaseMedium = Color.Parse Theme.textSecondary)
        theme.Palettes[ThemeVariant.Dark] <- palette
        theme

    let install (app: Application) =
        app.RequestedThemeVariant <- ThemeVariant.Dark
        app.Styles.Add(fluentTheme ())
        for s in buttonBase @ variants @ compact do
            app.Styles.Add s
