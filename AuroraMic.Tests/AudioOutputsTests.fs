module AuroraMic.Tests.AudioOutputsTests

open Xunit
open AuroraMic.Server

[<Fact>]
let ``list_returnsArray_withoutCrashing`` () =
    let outputs = AudioOutputs.list()
    Assert.NotNull(outputs)

[<Fact>]
let ``list_returnsOnlyNonEmptyNames`` () =
    let outputs = AudioOutputs.list()
    Assert.DoesNotContain(outputs, fun name -> System.String.IsNullOrWhiteSpace name)
