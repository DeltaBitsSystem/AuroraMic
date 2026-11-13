namespace AuroraMic.LicenseTool

open System
open System.IO
open AuroraMic.Shared.Licensing

module Program =

    let private usage () =
        Console.WriteLine(
            """AuroraMic license tool

Usage:
  auroramic-license sign <email> <plan> <expires> [license-id]
  auroramic-license verify <key>
  auroramic-license show-key

  plan: pro | team
  expires: yyyy-MM-dd (use 9999-12-31 for perpetual)

The ECDSA private key is read from AURORAMIC_LICENSE_PRIVATE_KEY or
licensing/keys/auroramic-private.pem. Never commit or ship the private key.""")
        0

    let private privateKeyPath () =
        match Environment.GetEnvironmentVariable "AURORAMIC_LICENSE_PRIVATE_KEY" with
        | null | "" -> Path.Combine("licensing", "keys", "auroramic-private.pem")
        | custom -> custom

    let private sign args =
        match args with
        | (email: string) :: (plan: string) :: (expires: string) :: rest ->
            let path = privateKeyPath ()

            if not (File.Exists path) then
                Console.Error.WriteLine($"Private key not found: {path}")
                Console.Error.WriteLine("Set AURORAMIC_LICENSE_PRIVATE_KEY or run from the repository root.")
                2
            else
                match DateTimeOffset.TryParse expires with
                | false, _ ->
                    Console.Error.WriteLine("Invalid expiration date. Use yyyy-MM-dd.")
                    2
                | true, (expiration: DateTimeOffset) ->
                    let licenseId =
                        match rest with
                        | id :: _ -> id
                        | [] -> "AM-" + Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant()

                    let payload =
                        { Version = 1
                          LicenseId = licenseId
                          Email = email
                          Plan = plan
                          IssuedAt = DateTimeOffset.UtcNow.ToString("O")
                          ExpiresAt = expiration.ToString("O")
                          Features = [ featureRecording; featureDiagnostics; featureProfiles ] }

                    let key = createLicenseKey (File.ReadAllText path) payload
                    let expirationText = expiration.ToString("yyyy-MM-dd")
                    Console.WriteLine(key)
                    Console.Error.WriteLine($"License {licenseId} for {email}, expires {expirationText}.")
                    0
        | _ -> usage ()

    let private verify args =
        match args with
        | key :: _ ->
            match AuroraMic.Shared.Licensing.verify key DateTimeOffset.Now with
            | Ok payload ->
                Console.WriteLine($"Valid: {payload.Plan} for {payload.Email} ({payload.LicenseId})")
                if not (String.IsNullOrWhiteSpace payload.ExpiresAt) then
                    Console.WriteLine($"Expires: {payload.ExpiresAt}")
                0
            | Error message ->
                Console.Error.WriteLine($"Invalid: {message}")
                1
        | _ -> usage ()

    [<EntryPoint>]
    let main argv =
        match argv with
        | [| "sign" |] -> usage ()
        | [| "sign"; email; plan; expires |] -> sign [ email; plan; expires ]
        | [| "sign"; email; plan; expires; id |] -> sign [ email; plan; expires; id ]
        | [| "verify"; key |] -> verify [ key ]
        | [| "show-key" |] ->
            Console.WriteLine(publicKeyPem)
            0
        | _ -> usage ()
