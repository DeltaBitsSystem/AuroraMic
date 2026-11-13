namespace AuroraMic.Server.Views

open System
open Material.Icons
open Material.Icons.Avalonia
open Avalonia.Controls
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Types
open Avalonia.FuncUI.Builder
open Avalonia.Layout

[<AutoOpen>]
module MaterialIcon =
    let create (attrs: IAttr<MaterialIcon> list) : IView<MaterialIcon> = ViewBuilder.Create<MaterialIcon>(attrs)

    type MaterialIcon with
        static member kind<'t when 't :> MaterialIcon>(value: MaterialIconKind) : IAttr<'t> =
            AttrBuilder<'t>.CreateProperty<Nullable<MaterialIconKind>>(MaterialIcon.KindProperty, Nullable(value), ValueNone)

module Icons =
    let icon (kind: MaterialIconKind) (size: float) (color: string) : IView =
        create [
            MaterialIcon.kind kind
            MaterialIcon.width size
            MaterialIcon.height size
            MaterialIcon.foreground color
            MaterialIcon.verticalAlignment VerticalAlignment.Center
        ]

    /// Takes the foreground of its container (e.g. a button's text colour,
    /// which changes on hover).
    let tinted (kind: MaterialIconKind) (size: float) : IView =
        create [
            MaterialIcon.kind kind
            MaterialIcon.width size
            MaterialIcon.height size
            MaterialIcon.verticalAlignment VerticalAlignment.Center
        ]

    let iconSm (kind: MaterialIconKind) (color: string) : IView = icon kind 14.0 color
    let iconMd (kind: MaterialIconKind) (color: string) : IView = icon kind 16.0 color
    let iconLg (kind: MaterialIconKind) (color: string) : IView = icon kind 24.0 color
    let iconXl (kind: MaterialIconKind) (color: string) : IView = icon kind 48.0 color

module TrayIcons =
    let connected = MaterialIconKind.CheckCircle
    let disconnected = MaterialIconKind.CloseCircle
    let recordCircle = MaterialIconKind.RecordCircle
    let warning = MaterialIconKind.Warning
    let info = MaterialIconKind.Information
    let volumeMute = MaterialIconKind.VolumeOff
    let volumeLow = MaterialIconKind.VolumeMedium
    let volumeHigh = MaterialIconKind.VolumeHigh
    let copy = MaterialIconKind.ContentCopy
    let close = MaterialIconKind.Close
    let network = MaterialIconKind.Lan
    let settings = MaterialIconKind.Cog
