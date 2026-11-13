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

type Msg =
    | Server of ServerMsg
    | Recording of RecordingMsg
    | License of LicenseMsg
    | ShowToast of ToastKind * string
    | DismissToast of DateTime
    | ClearError
    | Tick
    | DevicesLoaded of outputs: string list * ips: string list
