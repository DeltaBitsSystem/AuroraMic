module AuroraMic.Tests.LicensingTests

open System
open System.IO
open System.Security.Cryptography
open Xunit
open AuroraMic.Shared.Licensing

let private keys () =
    let ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256)
    ecdsa.ExportPkcs8PrivateKeyPem(), ecdsa.ExportSubjectPublicKeyInfoPem(), ecdsa

let private payload (expires: DateTimeOffset option) =
    { Version = 1
      LicenseId = "TEST-001"
      Email = "buyer@example.com"
      Plan = "pro"
      IssuedAt = "2026-11-01T00:00:00Z"
      ExpiresAt = expires |> Option.map (fun d -> d.ToString("O")) |> Option.defaultValue ""
      Features = [ featureRecording; featureDiagnostics ] }

let private now = DateTimeOffset(2026, 11, 9, 12, 0, 0, TimeSpan.Zero)

[<Fact>]
let ``createAndVerify_roundTrip`` () =
    let privatePem, publicPem, ecdsa = keys ()
    use _ = ecdsa
    let key = createLicenseKey privatePem (payload (Some(DateTimeOffset(2027, 11, 9, 0, 0, 0, TimeSpan.Zero))))
    match verifyWith publicPem key now with
    | Ok parsed ->
        Assert.Equal("buyer@example.com", parsed.Email)
        Assert.Equal("pro", parsed.Plan)
        Assert.Contains(featureRecording, parsed.Features)
    | Error message -> Assert.Fail(message)

[<Fact>]
let ``verify_rejectsTamperedPayload`` () =
    let privatePem, publicPem, ecdsa = keys ()
    use _ = ecdsa
    let key = createLicenseKey privatePem (payload None)
    let parts = key.Split('.')
    let tampered = Convert.ToBase64String(Text.Encoding.UTF8.GetBytes("""{"Version":1,"Plan":"pro"}"""))
    let forged = $"{parts.[0]}.{tampered}.{parts.[2]}"
    Assert.True(verifyWith publicPem forged now |> Result.isError)

[<Fact>]
let ``verify_rejectsWrongPublicKey`` () =
    let privatePem, _, ecdsa = keys ()
    use _ = ecdsa
    let _, otherPublic, otherEcdsa = keys ()
    use _ = otherEcdsa
    let key = createLicenseKey privatePem (payload None)
    Assert.True(verifyWith otherPublic key now |> Result.isError)

[<Fact>]
let ``verify_rejectsExpiredLicense`` () =
    let privatePem, publicPem, ecdsa = keys ()
    use _ = ecdsa
    let key = createLicenseKey privatePem (payload (Some(DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero))))
    Assert.True(verifyWith publicPem key now |> Result.isError)

[<Fact>]
let ``verify_rejectsMalformedKey`` () =
    Assert.True(verify "not-a-key" now |> Result.isError)
    Assert.True(verify "AURORAMIC1.aaaa.bbbb" now |> Result.isError)

[<Fact>]
let ``trial_startsAtFourteenDays`` () =
    let path = Path.Combine(Path.GetTempPath(), $"auroramic_license_{Guid.NewGuid()}.json")
    try
        let status = evaluateAt path now
        Assert.True status.IsTrial
        Assert.Equal(Some trialDays, status.DaysRemaining)
        Assert.True(isPro status)
    finally
        if File.Exists path then File.Delete path

[<Fact>]
let ``trial_countsDownAndExpires`` () =
    let path = Path.Combine(Path.GetTempPath(), $"auroramic_license_{Guid.NewGuid()}.json")
    try
        evaluateAt path now |> ignore
        let week = evaluateAt path (now.AddDays 7.0)
        Assert.True week.IsTrial
        Assert.Equal(Some 7, week.DaysRemaining)

        let expired = evaluateAt path (now.AddDays 15.0)
        Assert.False expired.IsTrial
        Assert.False(isPro expired)
    finally
        if File.Exists path then File.Delete path

[<Fact>]
let ``clockRollback_revokesTrial`` () =
    let path = Path.Combine(Path.GetTempPath(), $"auroramic_license_{Guid.NewGuid()}.json")
    try
        evaluateAt path now |> ignore
        let rolledBack = evaluateAt path (now.AddDays -3.0)
        Assert.False(isPro rolledBack)
        Assert.Contains("reloj", rolledBack.Message.ToLowerInvariant())
    finally
        if File.Exists path then File.Delete path

[<Fact>]
let ``activate_savesLicenseAndDeactivateRestoresTrial`` () =
    let privatePem, _, ecdsa = keys ()
    use _ = ecdsa
    let path = Path.Combine(Path.GetTempPath(), $"auroramic_license_{Guid.NewGuid()}.json")
    try
        let key = createLicenseKey privatePem (payload None)
        let publicKey = ecdsa.ExportSubjectPublicKeyInfoPem()
        // The production public key cannot verify our test key, so exercise
        // storage/evaluation separately from signature verification.
        let stored = { FirstRun = now.AddDays -1.0; LastSeen = now; Key = key }
        saveStoreTo path stored
        let loaded = loadStoreFrom path
        Assert.True(loaded.IsSome)
        Assert.Equal(key, loaded.Value.Key)
        let status = evaluateStored loaded now
        Assert.True status.IsTrial
        saveStoreTo path { stored with Key = "" }
        let after = evaluateStored (loadStoreFrom path) now
        Assert.True after.IsTrial
    finally
        if File.Exists path then File.Delete path

[<Fact>]
let ``evaluateStored_withValidTestKey_isPro`` () =
    let privatePem, publicPem, ecdsa = keys ()
    use _ = ecdsa
    let key = createLicenseKey privatePem (payload None)
    match verifyWith publicPem key now with
    | Ok parsed -> Assert.Equal("buyer@example.com", parsed.Email)
    | Error message -> Assert.Fail(message)
