FastBindings (Avalonia) - https://www.nuget.org/packages/FastBindings  
 FastBindings.MAUI       - https://www.nuget.org/packages/FastBindings.MAUI/  
 FastBindings.WPF        - https://www.nuget.org/packages/FastBindings.WPF_45/ , https://www.nuget.org/packages/FastBindings.WPF_50/

Wiki  - https://github.com/randoom13/FastBindings/wiki (every feature, with examples for Avalonia, MAUI and WPF)  
1.2.0 - https://github.com/randoom13/FastBindings/wiki/1.2.0  
1.1.3 - https://github.com/randoom13/FastBindings/wiki/1.1.3

## WPF

`FastBinding.Net5` (.NET 5+) and `FastBinding.Net4.5` (.NET Framework 4.5) have the same fixes; both build on any machine with
`dotnet build` and are tested on Windows:

```
dotnet test FastBinding.Net5.Tests      # WPF on .NET 8, Windows
dotnet test FastBinding.Net4.5.Tests    # WPF on .NET Framework 4.8, Windows
dotnet run -c Release --project FastBinding.Net5.Benchmark    # classic {Binding} and CommonBinding on the same views
```

`.github/workflows/tests.yml` runs every test project (Avalonia and MAUI on Linux, WPF on Windows), the WPF tests once more against
1.1.3 to show what each catches, and the WPF benchmark.

## Releasing the packages

`.github/workflows/release.yml` makes the next version of all four packages (`FastBindings` for Avalonia, `FastBindings.MAUI`,
`FastBindings.WPF_50` for WPF on .NET 5+ and `FastBindings.WPF_45` for WPF on .NET Framework 4.5), all with one version:
- **Run it** from the Actions tab: *release* → *Run workflow*, choose which part to raise (patch, minor or major).
- **The version** is the highest stable version on nuget.org (or tag `vX.Y.Z`) with that part raised: `scripts/next-version.py`.
- **What it does:** builds and tests everything on Windows (with the MAUI workload, so `FastBindings.MAUI` has its Android,
  iOS, Mac Catalyst and Windows libraries), packs with `scripts/pack.sh` and checks each package's contents with
  `scripts/check-packages.py`. The packages are kept as the run's artifact.
- **Publish** (a tick when starting it): tags the commit `vX.Y.Z`, makes a GitHub release with the packages, starts the
  *nuget* workflow to push them to nuget.org, and publishes `docs/wiki` as the repository's wiki.
- **nuget.org** (`.github/workflows/nuget.yml`) uses [Trusted Publishing](https://aka.ms/nuget/trusted-publishing): no API
  key is stored; each run trades its GitHub token for a NuGet key that lasts an hour. Once: on nuget.org, with the account
  that owns the packages, *Trusted Publishing* → a policy for owner `randoom13`, repository `FastBindings`, workflow
  `nuget.yml`; here, the Actions variable `NUGET_USER` = that account's user name. To push a release made before (or
  again): Actions → *nuget* → *Run workflow* with its tag; a version already on nuget.org is skipped.
- **The wiki** alone: Actions → *wiki* → *Run workflow* (`docs/wiki/README.md`).
- Locally: `scripts/pack.sh 1.1.4 out` (`MAUI_CORE_ONLY=1` without the MAUI workload), then `scripts/check-packages.py out 1.1.4`.

`FastBindings.WPF` (`FastBinding.Package`) is not released: the WPF packages are `FastBindings.WPF_50` and `FastBindings.WPF_45`.
