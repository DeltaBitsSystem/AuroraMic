module AuroraMic.Tests.ReleaseFeedTests

open Xunit
open AuroraMic.Shared.ReleaseFeed

let private v text =
    match tryParse text with
    | Some version -> version
    | None -> failwith $"not semver: {text}"

[<Theory>]
[<InlineData("3.0.1", 3, 0, 1, "")>]
[<InlineData("v3.0.1", 3, 0, 1, "")>]
[<InlineData("3.1.0-beta.2", 3, 1, 0, "beta.2")>]
[<InlineData("3.0.0+abc123", 3, 0, 0, "")>]
let ``tryParse accepts semver with optional v and build metadata`` (text: string, major: int, minor: int, patch: int, pre: string) =
    let parsed = v text
    Assert.Equal((major, minor, patch), (parsed.Major, parsed.Minor, parsed.Patch))
    Assert.Equal(pre, System.String.Join(".", parsed.Prerelease))

[<Theory>]
[<InlineData("")>]
[<InlineData("3.0")>]
[<InlineData("3.0.x")>]
[<InlineData("latest")>]
[<InlineData("3.0.0-")>]
[<InlineData("-1.0.0")>]
let ``tryParse rejects non-semver tags`` (text: string) =
    Assert.True((tryParse text).IsNone)

[<Fact>]
let ``compare follows semver precedence`` () =
    // From semver.org §11, in ascending order.
    let ordered =
        [ "1.0.0-alpha"; "1.0.0-alpha.1"; "1.0.0-alpha.beta"; "1.0.0-beta"
          "1.0.0-beta.2"; "1.0.0-beta.11"; "1.0.0-rc.1"; "1.0.0"; "1.0.1"; "1.1.0"; "2.0.0" ]
        |> List.map v

    for a, b in List.pairwise ordered do
        Assert.True(compare a b < 0, $"{a} < {b}")
        Assert.True(compare b a > 0, $"{b} > {a}")
        Assert.Equal(0, compare a a)

let private releasesJson =
    """
    [
      { "tag_name": "v3.2.0-beta.1", "draft": false, "prerelease": true, "body": "beta",
        "assets": [ { "name": "AuroraMic-android.apk", "browser_download_url": "https://x/beta.apk", "size": 10 } ] },
      { "tag_name": "v3.1.0", "draft": false, "prerelease": false, "body": "stable",
        "assets": [ { "name": "AuroraMic-android.apk", "browser_download_url": "https://x/310.apk", "size": 20 },
                    { "name": "AuroraMic-win-x64-Setup.exe", "browser_download_url": "https://x/setup.exe", "size": 30 } ] },
      { "tag_name": "v3.3.0", "draft": true, "prerelease": false,
        "assets": [ { "name": "AuroraMic-android.apk", "browser_download_url": "https://x/draft.apk", "size": 1 } ] },
      { "tag_name": "v3.0.5", "draft": false, "prerelease": false,
        "assets": [ { "name": "AuroraMic-win-x64-Setup.exe", "browser_download_url": "https://x/old.exe", "size": 1 } ] },
      { "tag_name": "nightly", "draft": false, "prerelease": true, "assets": [] }
    ]
    """

[<Fact>]
let ``parseReleases skips drafts and non-semver tags`` () =
    let releases = parseReleases releasesJson
    Assert.Equal<string list>([ "v3.2.0-beta.1"; "v3.1.0"; "v3.0.5" ], releases |> List.map _.Tag)

[<Fact>]
let ``parseReleases returns empty for garbage`` () =
    Assert.Empty(parseReleases "not json")
    Assert.Empty(parseReleases """{ "message": "API rate limit exceeded" }""")

[<Fact>]
let ``stable users only get stable releases`` () =
    let picked = parseReleases releasesJson |> pickUpdate (v "3.0.0") "AuroraMic-android.apk"
    match picked with
    | Some (release, asset) ->
        Assert.Equal("v3.1.0", release.Tag)
        Assert.Equal("https://x/310.apk", asset.DownloadUrl)
    | None -> failwith "expected an update"

[<Fact>]
let ``beta users get the newest release including betas`` () =
    let picked = parseReleases releasesJson |> pickUpdate (v "3.1.0-beta.3") "AuroraMic-android.apk"
    Assert.Equal(Some "v3.2.0-beta.1", picked |> Option.map (fun (r, _) -> r.Tag))

[<Fact>]
let ``no update when current is newest or asset is missing`` () =
    let releases = parseReleases releasesJson
    Assert.True((pickUpdate (v "3.1.0") "AuroraMic-android.apk" releases).IsNone)
    Assert.True((pickUpdate (v "3.0.0") "missing.apk" releases).IsNone)

[<Fact>]
let ``androidVersionCode increases across betas and the final release`` () =
    let codes =
        [ "3.0.0"; "3.0.1-beta.1"; "3.0.1-beta.2"; "3.0.1"; "3.1.0-beta.1"; "3.1.0"; "4.0.0" ]
        |> List.map (v >> androidVersionCode)
    Assert.Equal<int list>(List.sort codes, codes)
    Assert.Equal(List.length codes, List.distinct codes |> List.length)
    Assert.Equal(3_000_199, androidVersionCode (v "3.0.1"))
    Assert.Equal(3_000_102, androidVersionCode (v "3.0.1-beta.2"))
