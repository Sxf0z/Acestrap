# Acestrap

**Acestrap** is an independent fork of [Bloxstrap](https://github.com/bloxstraplabs/bloxstrap) — a third-party alternative to the standard Roblox bootstrapper for Windows, with extra configuration and cosmetic options.

> [!IMPORTANT]
> Acestrap is **not** affiliated with Roblox Corporation, pizzaboxer, or bloxstraplabs. Download only from sources you trust.

> [!CAUTION]
> This project does **not** inject into Roblox’s process or bypass client anti-tamper. Features stay in the same category as upstream: FastFlags / `ClientAppSettings`, content mods, and presentation (e.g. Discord Rich Presence).

## Credits

Acestrap is based on **Bloxstrap** by **pizzaboxer** / [bloxstraplabs](https://github.com/bloxstraplabs/bloxstrap), MIT-licensed. See [NOTICE.md](NOTICE.md) and [LICENSE](LICENSE).

## Features

- Discord Rich Presence (with game integration via log RPC; still accepts legacy `[BloxstrapRPC]` messages)
- Content mods (cursors, sounds, fonts, etc.)
- Server region lookup (via [ipinfo.io](https://ipinfo.io))
- Engine settings / FastFlags, including a **Visual Effects** panel (lighting technology, texture/MSAA, FPS target, and related FFlag presets)
- Optional migration of settings and mods from an existing Bloxstrap install directory

See [FEATURES.md](FEATURES.md) for research notes, deferred items (e.g. experimental shaders), and non-goals.

## Requirements

- Windows 10 or later
- [.NET 6 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/6.0) (or newer desktop runtime that can run `net6.0-windows` apps)

## Building

```powershell
git clone --recursive <your-acestrap-repo-url>
cd Acestrap
dotnet restore Acestrap.sln
dotnet build Acestrap.sln -c Release
```

Publish a single-file build:

```powershell
dotnet publish -p:PublishSingleFile=true -r win-x64 -c Release --self-contained false .\Acestrap\Acestrap.csproj
```

Output lands under `Acestrap\bin\Release\net6.0-windows\...`.

## Installing (from a build)

Run the published `Acestrap.exe`. Default install location is `%LocalAppData%\Acestrap`. You can keep Bloxstrap installed at the same time; product names, mutexes, and uninstall keys differ.

If `%LocalAppData%\Bloxstrap` has settings and Acestrap does not, the installer **copies** settings and `Modifications` into the Acestrap folder (it does not delete the Bloxstrap install).

## Configuration notes

| Setting | Default in Acestrap | Why |
|---------|---------------------|-----|
| Check for updates | Off | No Acestrap release host is assumed yet; do not pull upstream Bloxstrap builds |
| Analytics | Off | Do not send metrics to upstream Bloxstrap services |

Point `App.ProjectRepository` at your real GitHub repo before enabling updates.

## Game integration (RPC)

Experiences that print:

```text
[BloxstrapRPC] { ...json... }
```

continue to work. New integrations may use `[AcestrapRPC]` instead. See `REBRAND_NOTES.md`.

## License

MIT — original copyright retained for Bloxstrap (`Copyright (c) 2022 pizzaboxer`). See [LICENSE](LICENSE) and [NOTICE.md](NOTICE.md).

## UI library

Uses [WPF UI](https://github.com/lepoco/wpfui) via the `wpfui` submodule (historically the bloxstraplabs fork).
