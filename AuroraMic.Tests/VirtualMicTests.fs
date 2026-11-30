module AuroraMic.Tests.VirtualMicTests

open Xunit
open AuroraMic.Server.VirtualMic

let private modulesText =
    String.concat
        "\n"
        [ "536870916\tmodule-null-sink\tsink_name=PhoneInput sink_properties=device.description=Phone_Microphone"
          "536870917\tmodule-remap-source\tmaster=PhoneInput.monitor source_name=PhoneMic source_properties=device.description=Phone_Mic"
          "536870918\tmodule-null-sink\tsink_name=PhoneInput2 sink_properties=device.description=Other" ]

[<Fact>]
let ``parseModuleIds_findsExactSinkName`` () =
    let ids = parseModuleIds modulesText "module-null-sink" "sink_name" "PhoneInput"
    Assert.Equal<int list>([ 536870916 ], ids)

[<Fact>]
let ``parseModuleIds_doesNotMatchPrefix`` () =
    let ids = parseModuleIds modulesText "module-null-sink" "sink_name" "Phone"
    Assert.Empty(ids)

[<Fact>]
let ``parseModuleIds_findsRemapSource`` () =
    let ids = parseModuleIds modulesText "module-remap-source" "source_name" "PhoneMic"
    Assert.Equal<int list>([ 536870917 ], ids)

[<Fact>]
let ``sourceExists_matchesSecondTabField`` () =
    let sources =
        String.concat
            "\n"
            [ "58\tPhoneInput.monitor\tPipeWire\tfloat32le 2ch 48000Hz\tSUSPENDED"
              "59\tPhoneMic\tPipeWire\tfloat32le 2ch 48000Hz\tSUSPENDED" ]
    Assert.True(sourceExists sources "PhoneMic")
    Assert.False(sourceExists sources "Phone")
    Assert.False(sourceExists "" "PhoneMic")

[<Fact>]
let ``findPlaybackDevice_prefersAuroraSink`` () =
    let outputs = [ "CABLE Input (VB-Audio)"; sinkDescription; "Speakers" ]
    Assert.Equal(Some sinkDescription, findPlaybackDevice outputs)

[<Fact>]
let ``findPlaybackDevice_matchesPipeWireShortName`` () =
    Assert.Equal(Some "AuroraMic", findPlaybackDevice [ "Phone_Microphone"; "Speakers"; "AuroraMic" ])

[<Fact>]
let ``findPlaybackDevice_fallsBackToDriver`` () =
    Assert.Equal(Some "CABLE Input (VB-Audio)", findPlaybackDevice [ "Speakers"; "CABLE Input (VB-Audio)" ])
    Assert.Equal(Some "BlackHole 2ch", findPlaybackDevice [ "BlackHole 2ch" ])
    Assert.Equal(None, findPlaybackDevice [ "Speakers"; "Headphones" ])

[<Fact>]
let ``isVirtualDeviceName_recognizesDrivers`` () =
    Assert.True(isVirtualDeviceName sinkDescription)
    Assert.True(isVirtualDeviceName "CABLE Input (VB-Audio Virtual Cable)")
    Assert.True(isVirtualDeviceName "BlackHole 2ch")
    Assert.False(isVirtualDeviceName "Speakers (Realtek)")

[<Fact>]
let ``enableWith_createsModulesAndReturnsPreviousSource`` () =
    let calls = ResizeArray<string>()

    let runner (file: string) (args: string list) =
        calls.Add(file + " " + System.String.Join(" ", args))
        let command = System.String.Join(" ", args)
        match command with
        | "info" -> { ExitCode = 0; StdOut = "Server Name: PulseAudio"; StdErr = "" }
        | "get-default-source" -> { ExitCode = 0; StdOut = "alsa_input.default\n"; StdErr = "" }
        | "list short modules" -> { ExitCode = 0; StdOut = ""; StdErr = "" }
        | command when command.StartsWith "load-module module-null-sink" ->
            { ExitCode = 0; StdOut = "700\n"; StdErr = "" }
        | command when command.StartsWith "load-module module-remap-source" ->
            { ExitCode = 0; StdOut = "701\n"; StdErr = "" }
        | "set-default-source AuroraMicMic" -> { ExitCode = 0; StdOut = ""; StdErr = "" }
        | "list short sources" ->
            { ExitCode = 0
              StdOut = "70\tAuroraMicInput.monitor\tPipeWire\tfloat32le 2ch 48000Hz\n71\tAuroraMicMic\tPipeWire\tfloat32le 2ch 48000Hz\n"
              StdErr = "" }
        | _ -> { ExitCode = 1; StdOut = ""; StdErr = "unexpected" }

    if not (System.OperatingSystem.IsLinux()) then
        () // This branch is Linux-only; the parser tests above cover other platforms.
    else
        match enableWith runner [ "Speakers" ] with
        | Ok (status, previous) ->
            Assert.True status.Enabled
            Assert.Equal(Some "alsa_input.default", previous)
            Assert.Contains(calls, fun call -> call.Contains "module-null-sink")
            Assert.Equal(Some sourceDescription, status.SourceName)
        | Error message -> Assert.Fail(message)

[<Fact>]
let ``disableWith_unloadsModulesAndRestoresDefault`` () =
    if not (System.OperatingSystem.IsLinux()) then
        ()
    else
        let calls = ResizeArray<string>()
        let runner (_: string) (args: string list) =
            calls.Add(System.String.Join(" ", args))
            if System.String.Join(" ", args) = "list short modules" then
                { ExitCode = 0
                  StdOut = "700\tmodule-null-sink\tsink_name=AuroraMicInput\n701\tmodule-remap-source\tsource_name=AuroraMicMic\n"
                  StdErr = "" }
            else
                { ExitCode = 0; StdOut = ""; StdErr = "" }

        match disableWith runner "alsa_input.default" with
        | Ok () ->
            Assert.Contains(calls, fun call -> call = "unload-module 700")
            Assert.Contains(calls, fun call -> call = "unload-module 701")
            Assert.Contains(calls, fun call -> call = "set-default-source alsa_input.default")
        | Error message -> Assert.Fail(message)

[<Fact>]
let ``virtualInputName_mapsWindowsCable`` () =
    Assert.Equal("CABLE Output", virtualInputName "CABLE Input (VB-Audio Virtual Cable)")

[<Fact>]
let ``virtualInputName_mapsBlackHole`` () =
    Assert.Equal("BlackHole 2ch", virtualInputName "BlackHole 2ch")

[<Fact>]
let ``virtualInputName_usesFriendlyAuroraSource`` () =
    Assert.Equal(sourceDescription, virtualInputName "AuroraMic Virtual Microphone")
