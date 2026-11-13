namespace AuroraMic.Shared

open System
open System.Text.Json

/// Pure release-selection logic for clients that update themselves from
/// GitHub Releases without Velopack (the Android APK). No I/O here: the
/// caller fetches the JSON and performs the download.
module ReleaseFeed =

    /// Semantic version (https://semver.org). Build metadata is ignored.
    type SemVer =
        { Major: int
          Minor: int
          Patch: int
          Prerelease: string list }

        member v.IsPrerelease = not v.Prerelease.IsEmpty

        override v.ToString() =
            let core = $"{v.Major}.{v.Minor}.{v.Patch}"
            if v.Prerelease.IsEmpty then core else core + "-" + String.Join(".", v.Prerelease)

    let tryParse (text: string) : SemVer option =
        if String.IsNullOrWhiteSpace text then
            None
        else
            let text = text.Trim().TrimStart('v', 'V')
            let text = match text.IndexOf '+' with -1 -> text | i -> text.Substring(0, i)
            let core, pre =
                match text.IndexOf '-' with
                | -1 -> text, []
                | i -> text.Substring(0, i), (text.Substring(i + 1).Split('.') |> Array.toList)

            match core.Split('.') with
            | [| major; minor; patch |] ->
                match Int32.TryParse major, Int32.TryParse minor, Int32.TryParse patch with
                | (true, ma), (true, mi), (true, pa) when ma >= 0 && mi >= 0 && pa >= 0
                                                       && pre |> List.forall (fun p -> p <> "") ->
                    Some { Major = ma; Minor = mi; Patch = pa; Prerelease = pre }
                | _ -> None
            | _ -> None

    /// semver §11: numeric identifiers compare numerically and sort before
    /// alphanumeric ones; a release sorts after any of its prereleases.
    let compare (a: SemVer) (b: SemVer) : int =
        let core = compare (a.Major, a.Minor, a.Patch) (b.Major, b.Minor, b.Patch)
        if core <> 0 then
            core
        else
            match a.Prerelease, b.Prerelease with
            | [], [] -> 0
            | [], _ -> 1
            | _, [] -> -1
            | pa, pb ->
                let identifier (x: string) (y: string) =
                    match Int32.TryParse x, Int32.TryParse y with
                    | (true, nx), (true, ny) -> Operators.compare nx ny
                    | (true, _), _ -> -1
                    | _, (true, _) -> 1
                    | _ -> String.CompareOrdinal(x, y) |> sign

                let rec loop xs ys =
                    match xs, ys with
                    | [], [] -> 0
                    | [], _ -> -1
                    | _, [] -> 1
                    | x :: xs, y :: ys ->
                        match identifier x y with
                        | 0 -> loop xs ys
                        | c -> c
                loop pa pb

    type Asset =
        { Name: string
          DownloadUrl: string
          Size: int64 }

    type Release =
        { Tag: string
          Version: SemVer
          IsPrerelease: bool
          Notes: string
          Assets: Asset list }

    /// Parses the GitHub `GET /repos/{owner}/{repo}/releases` response.
    /// Drafts and tags that are not semver are skipped.
    let parseReleases (json: string) : Release list =
        match JsonUtil.tryParseDocument json with
        | None -> []
        | Some document ->
            use document = document
            let root = document.RootElement
            if root.ValueKind <> JsonValueKind.Array then
                []
            else
                [ for release in root.EnumerateArray() do
                      let draft = JsonUtil.tryBool "draft" release |> Option.defaultValue false
                      match JsonUtil.tryString "tag_name" release |> Option.bind tryParse with
                      | Some version when not draft ->
                          let assets =
                              match JsonUtil.getProperty "assets" release with
                              | Some items when items.ValueKind = JsonValueKind.Array ->
                                  [ for asset in items.EnumerateArray() do
                                        match JsonUtil.tryString "name" asset, JsonUtil.tryString "browser_download_url" asset with
                                        | Some name, Some url ->
                                            let size =
                                                match JsonUtil.getProperty "size" asset with
                                                | Some s when s.ValueKind = JsonValueKind.Number -> s.GetInt64()
                                                | _ -> 0L
                                            yield { Name = name; DownloadUrl = url; Size = size }
                                        | _ -> () ]
                              | _ -> []

                          yield
                              { Tag = JsonUtil.tryString "tag_name" release |> Option.defaultValue ""
                                Version = version
                                IsPrerelease = JsonUtil.tryBool "prerelease" release |> Option.defaultValue false
                                Notes = JsonUtil.tryString "body" release |> Option.defaultValue ""
                                Assets = assets }
                      | _ -> () ]

    /// The newest release that is strictly newer than `current` and carries
    /// `assetName`. Prereleases are offered only to users already on one, so
    /// stable users never get a beta by surprise.
    let pickUpdate (current: SemVer) (assetName: string) (releases: Release list) : (Release * Asset) option =
        let allowPrerelease = current.IsPrerelease
        releases
        |> List.filter (fun r -> (allowPrerelease || not r.IsPrerelease) && compare r.Version current > 0)
        |> List.choose (fun r ->
            r.Assets
            |> List.tryFind (fun a -> a.Name.Equals(assetName, StringComparison.OrdinalIgnoreCase))
            |> Option.map (fun a -> r, a))
        |> List.sortWith (fun (a, _) (b, _) -> compare b.Version a.Version)
        |> List.tryHead

    /// Android versionCode for a semver, matching `.github/workflows/release.yml`:
    /// MAJOR*1_000_000 + MINOR*10_000 + PATCH*100 + (beta/rc number, or 99
    /// for a stable release). A stable release always outranks its betas.
    let androidVersionCode (v: SemVer) : int =
        let suffix =
            match v.Prerelease with
            | [] -> 99
            | identifiers ->
                identifiers
                |> List.tryPick (fun p -> match Int32.TryParse p with | true, n -> Some n | _ -> None)
                |> Option.defaultValue 0
                |> min 98
        v.Major * 1_000_000 + v.Minor * 10_000 + v.Patch * 100 + suffix
