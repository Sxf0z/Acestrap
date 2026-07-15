# Acestrap

Alternative Roblox bootstrapper for Windows. Fork of [Bloxstrap](https://github.com/bloxstraplabs/bloxstrap) with rebranding, engine/visual settings, and optional external post-process shaders.

Not affiliated with Roblox Corporation, pizzaboxer, or bloxstraplabs.

## What it does

Acestrap sits in front of the official Roblox client the same way Bloxstrap does: it installs/updates the player, applies your mods and FastFlags, then launches the game.

- **FastFlags / ClientAppSettings** — lighting technology, FPS target, MSAA, shadows, graphics API preference, and a full flag editor
- **Content mods** — cursors, death/movement sounds, fonts, avatar background, etc.
- **Discord Rich Presence** — activity tracking; still understands game `[BloxstrapRPC]` messages (and `[AcestrapRPC]`)
- **Server region** — optional lookup via ipinfo.io when activity tracking is on
- **Shaders (optional)** — external capture overlay (refraction / SSR-style / bloom). No DLL inject into `RobloxPlayerBeta`. Use borderless windowed for best results
- **Side-by-side with Bloxstrap** — different install folder, mutexes, and uninstall key (`%LocalAppData%\Acestrap`)

What it does **not** do: inject into the Roblox process, rename the player binary for Ansel, or try to hide from Hyperion.

## Download

Grab the latest build from **[Releases](https://github.com/Sxf0z/Acestrap/releases)**.

| Asset | Notes |
|--------|--------|
| `Acestrap-x64.exe` | Self-contained x64 build. No separate .NET install required. |

Windows 10 or later (64-bit). SmartScreen may warn on first run for new unsigned builds — prefer the release published on this repo.

## Install

1. Download `Acestrap-x64.exe` from Releases.
2. Run it. The first launch walks through install (default path: `%LocalAppData%\Acestrap`).
3. Use **Launch Roblox** from the menu, or open a Roblox place in the browser as usual once Acestrap owns the `roblox-player` protocol.

If you already use Bloxstrap, Acestrap can **copy** settings and `Modifications` from `%LocalAppData%\Bloxstrap` when its own config is empty. It does not remove Bloxstrap.

## Build from source

Requires [.NET 6 SDK](https://dotnet.microsoft.com/download/dotnet/6.0) (or newer with net6 targeting pack) and Windows.

```powershell
git clone --recursive https://github.com/Sxf0z/Acestrap.git
cd Acestrap
dotnet restore Acestrap.sln
dotnet build Acestrap.sln -c Release
```

Single-file self-contained publish (same style as the release asset):

```powershell
dotnet publish .\Acestrap\Acestrap.csproj `
  -c Release -r win-x64 `
  -p:PublishSingleFile=true `
  -p:SelfContained=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true
```

Output: `Acestrap\bin\Release\net6.0-windows\win-x64\publish\Acestrap.exe`

The `wpfui` folder is a git submodule (WPF UI toolkit). `--recursive` clones it; if you forgot:

```powershell
git submodule update --init --recursive
```

## Configuration

Settings live under `%LocalAppData%\Acestrap` (`Settings.json`, mods, logs).

| Default | Reason |
|---------|--------|
| Update checks off | Point updates at this repo before turning them on |
| Analytics off | No telemetry to upstream Bloxstrap services |

## Credits

- **Bloxstrap** by [pizzaboxer](https://github.com/pizzaboxer) / [bloxstraplabs](https://github.com/bloxstraplabs/bloxstrap) — MIT. See [NOTICE.md](NOTICE.md) and [LICENSE](LICENSE).
- [WPF UI](https://github.com/lepoco/wpfui) (via submodule).

## License

MIT. Original Bloxstrap copyright retained (`Copyright (c) 2022 pizzaboxer`).
