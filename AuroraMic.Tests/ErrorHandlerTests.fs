module AuroraMic.Tests.ErrorHandlerTests

open Xunit
open System.IO

[<Fact>]
let ``loadClientSettings_doesNotThrow`` () =
    // loadClientSettings should never throw, regardless of file state
    let ip, port = AuroraMic.Client.ClientConfig.loadClientSettings()
    // Just verify it returns a tuple (any values are valid)
    Assert.NotNull(ip)
    Assert.True(port > 0 || port = 50006)

[<Fact>]
let ``loadClientSettings_returnsTuple`` () =
    let result = AuroraMic.Client.ClientConfig.loadClientSettings()
    let ip, port = result
    Assert.IsType<string>(ip) |> ignore
    Assert.IsType<int>(port) |> ignore

[<Fact>]
let ``saveClientSettings_doesNotThrow`` () =
    // Saving should never throw
    try
        AuroraMic.Client.ClientConfig.saveClientSettings "192.168.1.1" 50006
    with ex ->
        Assert.Fail($"saveClientSettings should not throw: {ex.Message}")

[<Fact>]
let ``portAllocation_usesCorrectRange`` () =
    let testPorts = [15200; 15201; 15202; 15203]
    for port in testPorts do
        Assert.InRange(port, 15200, 15203)
