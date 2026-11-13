namespace AuroraMic.Server

open System
open AuroraMic.Shared

type ServerStatus =
    | Stopped
    | Running of clientIp: string option

type RecordingStatus =
    | NotRecording
    | Recording of startedAt: DateTime

type ToastKind =
    | ToastSuccess
    | ToastError
    | ToastWarning
    | ToastInfo

type Toast =
    { Kind: ToastKind
      Message: string
      Timestamp: DateTime }

/// Self-update lifecycle. Pure data: the Velopack objects live in `Updater`.
type UpdateStatus =
    /// Dev build or extracted zip: Velopack did not install this copy.
    | UpdatesUnsupported
    | UpToDate
    | CheckingForUpdate
    | DownloadingUpdate of version: string * percent: int
    /// Downloaded; applied on restart or automatically on the next launch.
    | UpdateReady of version: string
    | UpdateFailed of message: string

type Page =
    | HomePage
    | SettingsPage

type State =
    { Status: ServerStatus
      Port: int
      SelectedOutput: string
      Volume: float32
      ErrorMsg: string

      RmsLevel: float32
      PeakLevel: float32
      Network: NetworkStats

      RecordingStatus: RecordingStatus
      RecordingFileSize: int64
      AutoRecord: bool
      RecordingsPath: string

      VirtualMic: VirtualMic.Status
      VirtualMicEnabled: bool
      PreviousDefaultSource: string

      License: Licensing.Status
      LicenseKeyInput: string

      LocalIps: string list
      AvailableOutputs: string list

      AppVersion: string
      Update: UpdateStatus

      Page: Page

      Toasts: Toast list }
