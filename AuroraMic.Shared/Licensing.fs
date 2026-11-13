namespace AuroraMic.Shared

open System
open System.IO
open System.Security.Cryptography
open System.Text
open System.Text.Json

/// Offline licensing for AuroraMic Pro.
///
/// Keys are signed with ECDSA P-256 and verified locally, so activation works
/// without an account or an internet connection. The private key lives outside
/// the repository (licensing/keys/*-private.pem is git-ignored); only the
/// public key is compiled into the app.
module Licensing =

    let trialDays = 14
    let prefix = "AURORAMIC1"

    let featureRecording = "recording"
    let featureDiagnostics = "diagnostics"
    let featureProfiles = "profiles"

    let publicKeyPem =
        """-----BEGIN PUBLIC KEY-----
MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAERRCGvnhLL32IqoLpptR5xJ+oIrXM
maGeLlYR44Bl0KO5KRyhr1JX2wwiFZd82n/oGJBWduo8eJC7D6/JsaRVRg==
-----END PUBLIC KEY-----"""

    [<CLIMutable>]
    type LicensePayload =
        { Version: int
          LicenseId: string
          Email: string
          Plan: string
          IssuedAt: string
          ExpiresAt: string
          Features: string list }

    [<CLIMutable>]
    type StoredLicense =
        { FirstRun: DateTimeOffset
          LastSeen: DateTimeOffset
          Key: string }

    type Tier =
        | Free
        | Pro

    type Status =
        { Tier: Tier
          IsTrial: bool
          DaysRemaining: int option
          Email: string option
          ExpiresAt: DateTimeOffset option
          Message: string }

    let freeStatus message =
        { Tier = Free
          IsTrial = false
          DaysRemaining = None
          Email = None
          ExpiresAt = None
          Message = message }

    let isPro (status: Status) = status.Tier = Pro
    let hasFeature (status: Status) (_feature: string) = status.Tier = Pro

    let private b64urlEncode (bytes: byte[]) =
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_')

    let private b64urlDecode (text: string) =
        let padded = text.Replace('-', '+').Replace('_', '/')
        let padding = (4 - padded.Length % 4) % 4
        Convert.FromBase64String(padded + String('=', padding))

    let private signatureFormat = DSASignatureFormat.Rfc3279DerSequence

    let private payloadToJson (payload: LicensePayload) =
        let features =
            payload.Features
            |> List.map JsonUtil.quote
            |> String.concat ","

        String.concat
            ""
            [ "{"
              $"\"Version\":{payload.Version},"
              $"\"LicenseId\":{JsonUtil.quote payload.LicenseId},"
              $"\"Email\":{JsonUtil.quote payload.Email},"
              $"\"Plan\":{JsonUtil.quote payload.Plan},"
              $"\"IssuedAt\":{JsonUtil.quote payload.IssuedAt},"
              $"\"ExpiresAt\":{JsonUtil.quote payload.ExpiresAt},"
              $"\"Features\":[{features}]"
              "}" ]

    let private parsePayload (bytes: byte[]) : LicensePayload option =
        let json = Encoding.UTF8.GetString bytes

        match JsonUtil.tryParseDocument json with
        | None -> None
        | Some document ->
            use document = document
            let root = document.RootElement

            match JsonUtil.tryInt "Version" root with
            | None -> None
            | Some version ->
                Some
                    { Version = version
                      LicenseId = JsonUtil.tryString "LicenseId" root |> Option.defaultValue ""
                      Email = JsonUtil.tryString "Email" root |> Option.defaultValue ""
                      Plan = JsonUtil.tryString "Plan" root |> Option.defaultValue ""
                      IssuedAt = JsonUtil.tryString "IssuedAt" root |> Option.defaultValue ""
                      ExpiresAt = JsonUtil.tryString "ExpiresAt" root |> Option.defaultValue ""
                      Features = JsonUtil.tryStringList "Features" root |> Option.defaultValue [] }

    let createLicenseKey (privateKeyPem: string) (payload: LicensePayload) =
        let payloadBytes = payloadToJson payload |> Encoding.UTF8.GetBytes
        use ecdsa = ECDsa.Create()
        ecdsa.ImportFromPem privateKeyPem
        let signature = ecdsa.SignData(payloadBytes, HashAlgorithmName.SHA256, signatureFormat)
        $"{prefix}.{b64urlEncode payloadBytes}.{b64urlEncode signature}"

    let verifyWith (publicKeyPem: string) (key: string) (now: DateTimeOffset) : Result<LicensePayload, string> =
        if String.IsNullOrWhiteSpace key then
            Error "La clave está vacía."
        else
            let parts = key.Trim().Split('.')
            if parts.Length <> 3 || parts.[0] <> prefix then
                Error "Formato de clave inválido."
            else
                try
                    let payloadBytes = b64urlDecode parts.[1]
                    let signature = b64urlDecode parts.[2]
                    use ecdsa = ECDsa.Create()
                    ecdsa.ImportFromPem publicKeyPem

                    if not (ecdsa.VerifyData(payloadBytes, signature, HashAlgorithmName.SHA256, signatureFormat)) then
                        Error "La firma de la licencia no es válida."
                    else
                        match parsePayload payloadBytes with
                        | None -> Error "La licencia no contiene datos."
                        | Some payload ->
                            if payload.Version <> 1 then
                                Error "Versión de licencia no soportada."
                            elif not (String.Equals(payload.Plan, "pro", StringComparison.OrdinalIgnoreCase)
                                      || String.Equals(payload.Plan, "team", StringComparison.OrdinalIgnoreCase)) then
                                Error "La licencia no corresponde al plan Pro."
                            elif not (String.IsNullOrWhiteSpace payload.ExpiresAt) then
                                match DateTimeOffset.TryParse payload.ExpiresAt with
                                | true, expires when expires < now ->
                                    Error(sprintf "La licencia expiró el %s." (expires.ToString("yyyy-MM-dd")))
                                | true, _ -> Ok payload
                                | _ -> Error "La fecha de expiración de la licencia es inválida."
                            else
                                Ok payload
                with ex ->
                    Error $"No se pudo leer la licencia: {ex.Message}"

    let verify (key: string) (now: DateTimeOffset) = verifyWith publicKeyPem key now

    let private getTrialDaysRemaining (firstRun: DateTimeOffset) (now: DateTimeOffset) =
        let elapsed = (now - firstRun).TotalDays
        max 0 (min trialDays (trialDays - int (Math.Floor elapsed)))

    let evaluateStored (stored: StoredLicense option) (now: DateTimeOffset) : Status =
        match stored with
        | None ->
            { Tier = Pro
              IsTrial = true
              DaysRemaining = Some trialDays
              Email = None
              ExpiresAt = None
              Message = $"Prueba Pro: {trialDays} días restantes." }
        | Some state ->
            // A clock moved backwards by more than a day is a strong signal of
            // tampering. Do not grant Pro indefinitely by resetting the clock.
            if now < state.LastSeen.AddDays(-1.0) then
                freeStatus "El reloj del sistema cambió. Vuelve a una fecha correcta o activa una licencia."
            else
                let trialRemaining = getTrialDaysRemaining state.FirstRun now
                let key = if obj.ReferenceEquals(state.Key, null) then "" else state.Key

                if not (String.IsNullOrWhiteSpace key) then
                    match verify key now with
                    | Ok payload ->
                        let expires =
                            match DateTimeOffset.TryParse payload.ExpiresAt with
                            | true, value -> Some value
                            | _ -> None

                        { Tier = Pro
                          IsTrial = false
                          DaysRemaining = None
                          Email = Some payload.Email
                          ExpiresAt = expires
                          Message = "AuroraMic Pro activo. Gracias por tu apoyo." }
                    | Error message ->
                        if trialRemaining > 0 then
                            { Tier = Pro
                              IsTrial = true
                              DaysRemaining = Some trialRemaining
                              Email = None
                              ExpiresAt = None
                              Message = $"{message} Prueba Pro: {trialRemaining} días restantes." }
                        else
                            freeStatus message
                elif trialRemaining > 0 then
                    { Tier = Pro
                      IsTrial = true
                      DaysRemaining = Some trialRemaining
                      Email = None
                      ExpiresAt = None
                      Message = $"Prueba Pro: {trialRemaining} días restantes." }
                else
                    freeStatus "La prueba Pro terminó. Activa una licencia para desbloquear grabación y diagnóstico."

    let configDirectory () =
        match Environment.GetEnvironmentVariable "AURORAMIC_CONFIG_DIR" with
        | null | "" ->
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "AuroraMic")
        | custom -> custom

    let defaultStorePath = Path.Combine(configDirectory (), "license.json")

    let loadStoreFrom (path: string) : StoredLicense option =
        try
            if not (File.Exists path) then
                None
            else
                let json = File.ReadAllText path

                match JsonUtil.tryParseDocument json with
                | None -> None
                | Some document ->
                    use document = document
                    let root = document.RootElement

                    let firstRun =
                        JsonUtil.tryString "FirstRun" root
                        |> Option.bind (fun value ->
                            match DateTimeOffset.TryParse value with
                            | true, parsed -> Some parsed
                            | _ -> None)

                    let lastSeen =
                        JsonUtil.tryString "LastSeen" root
                        |> Option.bind (fun value ->
                            match DateTimeOffset.TryParse value with
                            | true, parsed -> Some parsed
                            | _ -> None)

                    match firstRun, lastSeen with
                    | Some first, Some last ->
                        Some
                            { FirstRun = first
                              LastSeen = last
                              Key = JsonUtil.tryString "Key" root |> Option.defaultValue "" }
                    | _ -> None
        with ex ->
            printfn "License load error: %s" ex.Message
            None

    let saveStoreTo (path: string) (state: StoredLicense) =
        try
            match Path.GetDirectoryName path |> Option.ofObj with
            | Some directory when not (String.IsNullOrWhiteSpace directory) ->
                Directory.CreateDirectory(directory) |> ignore
            | _ -> ()

            let firstRun = state.FirstRun.ToString("O")
            let lastSeen = state.LastSeen.ToString("O")

            let json =
                String.concat
                    "\n"
                    [ "{"
                      $"  \"FirstRun\": {JsonUtil.quote firstRun},"
                      $"  \"LastSeen\": {JsonUtil.quote lastSeen},"
                      $"  \"Key\": {JsonUtil.quote state.Key}"
                      "}" ]

            let tmp = path + ".tmp"
            File.WriteAllText(tmp, json)
            File.Move(tmp, path, true)
        with ex -> printfn "License save error: %s" ex.Message

    let private touch (path: string) (now: DateTimeOffset) =
        let state =
            match loadStoreFrom path with
            | Some existing ->
                { existing with
                    LastSeen = if now > existing.LastSeen then now else existing.LastSeen }
            | None ->
                { FirstRun = now
                  LastSeen = now
                  Key = "" }
        saveStoreTo path state
        state

    let evaluateAt (path: string) (now: DateTimeOffset) : Status =
        let state = touch path now
        evaluateStored (Some state) now

    let evaluate () = evaluateAt defaultStorePath DateTimeOffset.Now

    let activateAt (path: string) (key: string) (now: DateTimeOffset) : Result<Status, string> =
        match verify key now with
        | Error message -> Error message
        | Ok _ ->
            let state = touch path now
            let state = { state with Key = key.Trim(); LastSeen = now }
            saveStoreTo path state
            Ok(evaluateStored (Some state) now)

    let activate (key: string) = activateAt defaultStorePath key DateTimeOffset.Now

    let deactivateAt (path: string) (_now: DateTimeOffset) : Status =
        match loadStoreFrom path with
        | Some state ->
            let updated = { state with Key = "" }
            saveStoreTo path updated
            evaluateStored (Some updated) DateTimeOffset.Now
        | None -> freeStatus "No hay una licencia activa."

    let deactivate () = deactivateAt defaultStorePath DateTimeOffset.Now
