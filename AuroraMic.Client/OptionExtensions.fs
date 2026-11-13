namespace AuroraMic.Client

[<AutoOpen>]
module OptionExtensions =
    /// Safe TryGetProperty wrapper that returns Option<JsonElement>
    let tryGetProperty (name: string) (element: System.Text.Json.JsonElement) =
        match element.TryGetProperty(name) with
        | true, prop -> Some prop
        | false, _ -> None
