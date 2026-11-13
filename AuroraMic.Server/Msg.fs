namespace AuroraMic.Server

open System

#nowarn "44"

type ServerMsg =
    | Start
    | Stop
    | Toggle
    | SetPort of int
    | SetOutputDevice of string
    | SetVolume of float32
    | EnableVirtualMic
    | DisableVirtualMic
    | ToggleVirtualMic
    | RescanVirtualMic
    | RefreshDevices
    | ExportDiagnostics

type RecordingMsg =
    | StartRecording
    | StopRecording
    | ToggleRecording
    | SetAutoRecord of bool
    | ToggleAutoRecord

type LicenseMsg =
    | SetInput of key: string
    | Activate of key: string
    | ActivateCurrent
    | Deactivate
    | Refresh

type UpdateMsg =
    /// `manual` = the user pressed the button, so report "up to date" and
    /// errors as toasts. Background checks stay silent when offline.
    | CheckForUpdate of manual: bool
    | UpdateFound of version: string * manual: bool
    | NoUpdateFound of manual: bool
    | UpdateProgress of version: string * percent: int
    | UpdateDownloaded of version: string
    | UpdateError of message: string * manual: bool
    | RestartToUpdate

type Msg =
    | Server of ServerMsg
    | Recording of RecordingMsg
    | License of LicenseMsg
    | Update of UpdateMsg
    | ShowToast of ToastKind * string
    | DismissToast of DateTime
    /// Drops toasts older than their display time (errors stay longer).
    | ExpireToasts of now: DateTime
    | Navigate of Page
    | ClearError
    | Tick
    | DevicesLoaded of outputs: string list * ips: string list
