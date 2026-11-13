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

      Toasts: Toast list }
