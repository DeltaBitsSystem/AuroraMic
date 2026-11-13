namespace AuroraMic.Shared

open System.Text.Json

/// Minimal, NativeAOT-safe JSON helpers.
///
/// NativeAOT disables reflection-based System.Text.Json serialization. The
/// settings/licensing payloads are small and fixed, so writing and reading
/// them explicitly keeps Release/AOT builds working without source generators
/// (which the F# compiler does not run).
module JsonUtil =

    let private escapeString (value: string) =
        if obj.ReferenceEquals(value, null) then ""
        else JsonEncodedText.Encode(value).ToString()

    let quote (value: string) = "\"" + escapeString value + "\""

    let getProperty (name: string) (element: JsonElement) =
        match element.TryGetProperty name with
        | true, value -> Some value
        | false, _ -> None

    let tryString (name: string) (element: JsonElement) =
        getProperty name element
        |> Option.bind (fun value ->
            if value.ValueKind = JsonValueKind.String then
                value.GetString() |> Option.ofObj
            else
                None)

    let tryInt (name: string) (element: JsonElement) =
        getProperty name element
        |> Option.bind (fun value ->
            if value.ValueKind = JsonValueKind.Number then
                match value.TryGetInt32() with
                | true, parsed -> Some parsed
                | _ -> None
            else
                None)

    let tryFloat (name: string) (element: JsonElement) =
        getProperty name element
        |> Option.bind (fun value ->
            if value.ValueKind = JsonValueKind.Number then
                match value.TryGetSingle() with
                | true, parsed -> Some parsed
                | _ -> None
            else
                None)

    let tryBool (name: string) (element: JsonElement) =
        getProperty name element
        |> Option.bind (fun value ->
            match value.ValueKind with
            | JsonValueKind.True -> Some true
            | JsonValueKind.False -> Some false
            | _ -> None)

    let tryStringList (name: string) (element: JsonElement) =
        getProperty name element
        |> Option.bind (fun value ->
            if value.ValueKind = JsonValueKind.Array then
                Some(
                    value.EnumerateArray()
                    |> Seq.choose (fun item ->
                        if item.ValueKind = JsonValueKind.String then
                            item.GetString() |> Option.ofObj
                        else
                            None)
                    |> Seq.toList)
            else
                None)

    let tryParseDocument (json: string) =
        try
            if System.String.IsNullOrWhiteSpace json then None
            else Some(JsonDocument.Parse json)
        with _ -> None
