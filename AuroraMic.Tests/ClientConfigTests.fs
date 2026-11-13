module AuroraMic.Tests.ClientConfigTests

open Xunit
open System.IO
open AuroraMic.Client.ClientConfig

let private tempPath () =
    Path.Combine(Path.GetTempPath(), $"auroramic_client_{System.Guid.NewGuid()}.json")

[<Fact>]
let ``loadFromFile_validJson_returnsIpAndPort`` () =
    let path = tempPath ()
    try
        File.WriteAllText(path, """{"LastServerIp":"192.168.1.5","LastServerPort":50006}""")
        let result = loadFromFile path
        Assert.Equal("192.168.1.5", result.LastServerIp)
        Assert.Equal(50006, result.LastServerPort)
        Assert.True(result.NoiseSuppression)
    finally
        if File.Exists(path) then File.Delete(path)

[<Fact>]
let ``loadFromFile_missingFile_returnsDefaults`` () =
    let result = loadFromFile (tempPath ())
    Assert.Equal("", result.LastServerIp)
    Assert.Equal(50006, result.LastServerPort)
    Assert.True(result.NoiseSuppression)

[<Fact>]
let ``loadFromFile_corruptFile_returnsDefaults`` () =
    let path = tempPath ()
    try
        File.WriteAllText(path, "{invalid!!!")
        let result = loadFromFile path
        Assert.Equal("", result.LastServerIp)
        Assert.Equal(50006, result.LastServerPort)
    finally
        if File.Exists(path) then File.Delete(path)

[<Fact>]
let ``loadFromFile_partialJson_fillsMissingFields`` () =
    let path = tempPath ()
    try
        File.WriteAllText(path, """{"LastServerIp":"10.0.0.7"}""")
        let result = loadFromFile path
        Assert.Equal("10.0.0.7", result.LastServerIp)
        Assert.Equal(50006, result.LastServerPort)
        Assert.True(result.NoiseSuppression)
    finally
        if File.Exists(path) then File.Delete(path)

[<Fact>]
let ``loadFromFile_invalidPort_fallsBackToDefault`` () =
    let path = tempPath ()
    try
        File.WriteAllText(path, """{"LastServerIp":"10.0.0.7","LastServerPort":0}""")
        let result = loadFromFile path
        Assert.Equal(50006, result.LastServerPort)
    finally
        if File.Exists(path) then File.Delete(path)

[<Fact>]
let ``saveToFile_roundTrip_matchesOriginal`` () =
    let path = tempPath ()
    try
        let original =
            { LastServerIp = "10.0.0.1"
              LastServerPort = 9090
              NoiseSuppression = false }
        saveToFile path original
        let loaded = loadFromFile path
        Assert.Equal(original.LastServerIp, loaded.LastServerIp)
        Assert.Equal(original.LastServerPort, loaded.LastServerPort)
        Assert.False(loaded.NoiseSuppression)
    finally
        if File.Exists(path) then File.Delete(path)

[<Fact>]
let ``saveToFile_createsMissingDirectory`` () =
    let directory = Path.Combine(Path.GetTempPath(), $"auroramic_{System.Guid.NewGuid()}")
    let path = Path.Combine(directory, "client-settings.json")
    try
        saveToFile path defaults
        Assert.True(File.Exists path)
    finally
        if Directory.Exists directory then Directory.Delete(directory, true)
