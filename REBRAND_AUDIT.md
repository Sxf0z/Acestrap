# REBRAND AUDIT — Bloxstrap → Acestrap

**Date:** 2026-07-12  
**Source clone:** `https://github.com/bloxstraplabs/bloxstrap` (MIT, unmaintained upstream)  
**Scope:** Full inventory of case-insensitive `bloxstrap` before any renames.

## Summary

| Area | Approx. scale | Notes |
|------|---------------|--------|
| Total text matches (excl. `.git`) | ~3,487 matches / ~3,208 lines / ~293 files | Includes ~35 localization `.resx` files |
| C# `namespace Bloxstrap*` | ~210 files | Root + all sub-namespaces |
| Filenames containing `Bloxstrap` | 11 files | See § Filenames |
| Directories containing `Bloxstrap` | 2 | `Bloxstrap\`, `Bloxstrap\Models\BloxstrapRPC\` |
| `wpfui` submodule tree | 0 hits (not checked out) | URL still points at `bloxstraplabs/wpfui` |
| LICENSE copyright line | Keep | MIT requires original copyright |

---

## Filenames (rename)

| Path | Action |
|------|--------|
| `Bloxstrap.sln` | → `Acestrap.sln` |
| `Bloxstrap\` (project dir) | → `Acestrap\` |
| `Bloxstrap\Bloxstrap.csproj` | → `Acestrap\Acestrap.csproj` |
| `Bloxstrap\Bloxstrap.ico` | → `Acestrap\Acestrap.ico` (pixels unchanged) |
| `Bloxstrap\Resources\IconBloxstrap.ico` | → `IconAcestrap.ico` (pixels unchanged) |
| `Bloxstrap\Resources\IconBloxstrapClassic.ico` | → `IconAcestrapClassic.ico` (pixels unchanged) |
| `Bloxstrap\UI\Elements\Settings\Pages\BloxstrapPage.xaml(.cs)` | → `AcestrapPage.xaml(.cs)` |
| `Bloxstrap\UI\ViewModels\Settings\BloxstrapViewModel.cs` | → `AcestrapViewModel.cs` |
| `Bloxstrap\Models\BloxstrapRPC\` | → `AcestrapRPC\` (namespace rename; wire protocol separate) |
| `Images\Bloxstrap*.png` | → `Images\Acestrap*.png` (pixels unchanged) |

---

## Bucket: Namespaces / class / method / variable identifiers

### Root & sub-namespaces
- Root: `namespace Bloxstrap` (`App.xaml.cs`, `Bootstrapper.cs`, `Installer.cs`, `Paths.cs`, …)
- Sub-namespaces: `Bloxstrap.AppData`, `.Enums`, `.Enums.FlagPresets`, `.Exceptions`, `.Extensions`, `.Integrations`, `.Models*`, `.Properties`, `.Resources`, `.RobloxInterfaces`, `.UI*`, `.Utility`
- Global usings: `Bloxstrap\GlobalUsings.cs` — many `global using Bloxstrap.*`
- XAML: `x:Class="Bloxstrap...."`, `xmlns:*="clr-namespace:Bloxstrap..."` throughout UI
- Project/assembly attributes: `Bloxstrap.Models.Attributes.BuildMetadataAttribute` in `.csproj`

### Named types with product branding
| Type | Path |
|------|------|
| `BloxstrapPage` | `UI\Elements\Settings\Pages\BloxstrapPage.xaml.cs` |
| `BloxstrapViewModel` | `UI\ViewModels\Settings\BloxstrapViewModel.cs` |
| `ConstructBloxstrapWebUrl()` | `App.xaml.cs` |
| Enum members `IconBloxstrap`, `IconBloxstrapClassic` | `Enums\BootstrapperIcon.cs` |
| Resource props `IconBloxstrap`, `IconBloxstrapClassic` | `Properties\Resources.*` |
| Namespace `Bloxstrap.Models.BloxstrapRPC` | `Models\BloxstrapRPC\*.cs` |

### Resource manager names
- `Bloxstrap.Resources.Strings` / `Bloxstrap.Properties.Resources` in `*.Designer.cs`
- Resx data keys: `Menu.Bloxstrap.*`, `Bootstrapper.Status.UpgradingBloxstrap`, `LaunchMenu.BloxstrapWiki`, etc.

---

## Bucket: Visible UI strings

Concentrated in:
- `Bloxstrap\Resources\Strings.resx` (English source)
- `Strings.*.resx` (~35 locales) — product name embedded in translated sentences
- Hardcoded XAML titles (e.g. `CustomDialog.xaml` Title=`Bloxstrap`, `MenuContainer.xaml` version text)
- Tray/notify: `NotifyIconWrapper.cs` uses `IconBloxstrap`
- Installer/About/Settings pages bound via `Strings.*` resource keys

---

## Bucket: Filesystem paths

| Mechanism | Current | Target |
|-----------|---------|--------|
| Default install dir | `%LocalAppData%\Bloxstrap` via `Path.Combine(Paths.LocalAppData, App.ProjectName)` | `%LocalAppData%\Acestrap` |
| Temp | `%TEMP%\Bloxstrap` (`Paths.Temp`) | `%TEMP%\Acestrap` |
| Logs / mods / state | Under install base (`Paths.Base`) | Same layout under new base |
| Executable name | `Bloxstrap.exe` (`Paths.Application`) | `Acestrap.exe` |
| Desktop/Start Menu shortcuts | `{ProjectName}.lnk` | `Acestrap.lnk` |
| Export zip | `Bloxstrap-export-{timestamp}.zip` | `Acestrap-export-...` |
| Legacy start menu folder | `"Bloxstrap"` (pre-2.8 cleanup in `Installer.cs`) | Historical only |

**Migration needed:** one-time offer if old `%LocalAppData%\Bloxstrap` exists and Acestrap data does not.

---

## Bucket: Registry keys/values

| Key / value | Location | Notes |
|-------------|----------|--------|
| Uninstall entry | `HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\{ProjectName}` | Driven by `App.UninstallKey` → becomes `...\Uninstall\Acestrap` |
| DisplayName / Publisher | Set in `Installer.DoInstall` | Publisher currently `App.ProjectOwner` (= `"Bloxstrap"`) |
| HelpLink / URLInfoAbout / URLUpdateInfo | Installer | Use Acestrap placeholders / disable upstream URLs |
| Legacy cleanup | `Registry.CurrentUser.DeleteSubKeyTree("Software\\Bloxstrap", false)` | Pre-2.8 settings; keep as optional Bloxstrap-migration cleanup |
| **Roblox protocols** | `roblox`, `roblox-player`, `roblox-studio`, `roblox-studio-auth`, `Roblox.Place`, `.rbxl`, `.rbxlx` | **DO NOT RENAME** — Roblox-owned |

No MSI ProductCode GUID found (app is single-file publish, not WiX/Inno). Uninstall identity is the registry uninstall key + exe name. New `ProjectName` provides non-collision with side-by-side Bloxstrap.

Custom **app** URI scheme `bloxstrap:`: **not registered** in this codebase. Only Roblox schemes are registered.

---

## Bucket: Runtime identifiers

| Identifier | File(s) | Current value | Target |
|------------|---------|---------------|--------|
| Bootstrapper mutex prefix | `Bootstrapper.cs` | `Bloxstrap-Bootstrapper` | `Acestrap-Bootstrapper` |
| Background updater mutex | `Bootstrapper.cs`, `LaunchHandler.cs` | `Bloxstrap-BackgroundUpdater` | `Acestrap-BackgroundUpdater` |
| Inter-process lock prefix | `InterProcessLock.cs` | `"Bloxstrap-" + name` | `"Acestrap-" + name` |
| Kill event wait handle | `LaunchHandler.cs`, `Utilities.cs` | `Bloxstrap-BackgroundUpdaterKillEvent` | `Acestrap-BackgroundUpdaterKillEvent` |
| Process name checks | `LaunchHandler`, `Bootstrapper` | `Process.GetProcessesByName(App.ProjectName)` | Follows `ProjectName` |
| Roblox singleton mutex | `LaunchHandler.cs` | `ROBLOX_singletonMutex` | **Leave unchanged** (Roblox) |

---

## Bucket: BloxstrapRPC (special case)

| Layer | Current | Decision target |
|-------|---------|-----------------|
| Log marker games print | `[FLog::Output] [BloxstrapRPC]` | **Keep** for third-party game scripts |
| Regex | `\[BloxstrapRPC\] (.*)` | **Keep** + also accept `[AcestrapRPC]` |
| C# models namespace | `Bloxstrap.Models.BloxstrapRPC` | Rename to `Acestrap.Models.AcestrapRPC` |
| Discord RPC comments/types | References to models / “BloxstrapRPC” | Code rename; wire key stays |

See `REBRAND_NOTES.md` § BloxstrapRPC.

---

## Bucket: Update / release / web services

| Item | Current | Risk if left |
|------|---------|----------------|
| `ProjectRepository` | `bloxstraplabs/bloxstrap` | Auto-updater installs **upstream Bloxstrap** builds |
| `GetLatestRelease()` | GitHub Releases API for that repo | Same |
| `ProjectDownloadLink` | `https://bloxstraplabs.com` | Points users at upstream site |
| `ProjectHelpLink` | `https://bloxstraplabs.com/wiki/help/` | Upstream wiki |
| `ProjectSupportLink` | GitHub issues on bloxstraplabs | Upstream issues |
| `ConstructBloxstrapWebUrl()` | `services.bloxstraplabs.com` | Analytics/exception posts to upstream |
| `EnableAnalytics` default | `true` | Ships telemetry to bloxstraplabs |
| `CheckForUpdates` default | `true` | Polls wrong project |
| Winget workflow | `identifier: pizzaboxer.Bloxstrap` | Wrong package id |
| Crowdin project-slug | `bloxstrap` | Upstream Crowdin |
| Release asset names | `Bloxstrap-{tag}.exe` | CI artifact branding |
| Wiki release notes URL | `.../Release-notes-for-Bloxstrap-v...` | Upstream wiki |

**Action:** Retarget or disable; do not leave silent polling of upstream.

---

## Bucket: Docs & community

| File | Content |
|------|---------|
| `README.md` | Full Bloxstrap branding, badges, Discord, Crowdin, winget |
| `.github/ISSUE_TEMPLATE/*` | Bloxstrap version/log fields, wiki links |
| `.github/workflows/ci-*.yml` | Paths `.\Bloxstrap\Bloxstrap.csproj`, artifact names |
| `.github/workflows/winget.yml` | `pizzaboxer.Bloxstrap` |
| `.github/dependabot.yml` | May reference paths |
| `Scripts/Translations/find-unused.py` | Mentions `Bloxstrap.csproj` |
| `.gitmodules` | `url = https://github.com/bloxstraplabs/wpfui.git` (external dep — keep URL, document) |

---

## Bucket: License & attribution

| File | Action |
|------|--------|
| `LICENSE` | **Preserve** `Copyright (c) 2022 pizzaboxer` |
| New `NOTICE.md` | Credit Bloxstrap / pizzaboxer / bloxstraplabs; state Acestrap is independent fork |
| README | Short “fork of Bloxstrap” section |

---

## Bucket: CI/CD

- Workflows: `ci-debug.yml`, `ci-release.yml`, `winget.yml`
- Publish paths: `.\Bloxstrap\Bloxstrap.csproj` → `.\Acestrap\Acestrap.csproj`
- Artifacts: `Bloxstrap (Release)`, `Bloxstrap-{ref}.exe` → Acestrap equivalents
- Crowdin steps: disable or leave disabled with note (no Acestrap Crowdin yet)

---

## Bucket: Icons & resources (names only)

- `Bloxstrap.ico`, `IconBloxstrap.ico`, `IconBloxstrapClassic.ico`
- `Images/Bloxstrap*.png`
- Embedded resource includes in `.csproj` and `Resources.resx` file refs
- `// TODO: swap artwork` where logo is product-facing

---

## App identity constants (`App.xaml.cs`)

```
ProjectName        = "Bloxstrap" / "Bloxstrap-QA"
ProjectOwner       = "Bloxstrap"
ProjectRepository  = "bloxstraplabs/bloxstrap"
ProjectDownloadLink= "https://bloxstraplabs.com"
ProjectHelpLink    = "https://bloxstraplabs.com/wiki/help/"
ProjectSupportLink = "https://github.com/bloxstraplabs/bloxstrap/issues/new"
UninstallKey       = Software\Microsoft\Windows\CurrentVersion\Uninstall\{ProjectName}
```

These are the primary “knobs” for install path, process name, and updater.

---

## Explicit non-touch list

1. **Roblox protocol schemes** (`roblox:`, `roblox-player:`, etc.)
2. **Roblox process/mutex names** (`RobloxPlayerBeta`, `ROBLOX_singletonMutex`)
3. **LICENSE** original copyright line
4. **Wire protocol tag** `[BloxstrapRPC]` (compat) — see notes
5. **Image pixel data** (rename files only)
6. **wpfui library source** (third-party UI toolkit; no product branding hits when present)

---

## Phase 1 complete

This document is the checklist for Phase 2. No renames were performed before this audit was written.
