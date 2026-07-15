# Changelog

All notable changes for the Acestrap fork are listed here.

## [Unreleased] — Acestrap fork bootstrap

### Phase 1 — Inventory

- Added `REBRAND_AUDIT.md` cataloguing every Bloxstrap occurrence before renames.
- Added `REBRAND_NOTES.md` documenting breaking-change decisions.

### Phase 2 — Rebrand (Bloxstrap → Acestrap)

- Renamed solution, project, namespaces, UI types, resources, and docs to **Acestrap**.
- Runtime identifiers: mutexes, IPC locks, and kill events use `Acestrap-*` prefixes (side-by-side with Bloxstrap).
- Install path defaults to `%LocalAppData%\Acestrap`; uninstall registry key uses `Acestrap`.
- One-time **copy** migration from `%LocalAppData%\Bloxstrap` when Acestrap has no settings yet.
- **BloxstrapRPC** wire protocol kept for third-party games; also accepts `[AcestrapRPC]`. C# models live under `Acestrap.Models.AcestrapRPC`.
- Auto-update and analytics **disabled by default**; no polling of `bloxstraplabs/bloxstrap` or `services.bloxstraplabs.com`.
- Icon/image filenames renamed; **new Acestrap spade logo** applied to `Acestrap.ico`, `IconAcestrap.ico`, and `Images/*` (classic purple mark kept as IconAcestrapClassic).
- CI artifact and publish paths updated; Winget id placeholder `Acestrap.Acestrap`.
- `global.json` updated for modern .NET SDK roll-forward (still targets `net6.0-windows`).

### Phase 3 — Verification

- Release build succeeds (`Acestrap.sln` / `Acestrap` project).
- Remaining case-insensitive `bloxstrap` hits limited to: LICENSE copyright (preserved), attribution/docs, migration paths, and BloxstrapRPC wire markers.

### Phase 4–5 — Features

- Added **Visual Effects** section on Engine Settings: lighting technology, graphics API preference, FRM quality, target FPS, shadow intensity, disable post-FX.
- Documented research and deferred experimental shader integration in `FEATURES.md`.

### Community feature pack (post-rebrand)

- **FPS unlock** dropdown: 60 / 120 / 144 / 240 / 360 / Unlimited (high cap)
- **Mute death sound (oof)** content mod
- **Quiet movement sounds** content mod
- **Clean (Acestrap)** mouse cursor preset
- Fast Flag editor shown even without Studio installed (Roblox allowlist still applies)

### Shaders + cleanup

- **Removed** Quick Profiles (bad UX; individual Engine Settings controls kept)
- **Shaders** tab: multi-pass SkSL realtime effects (glossy SSR, bloom, soft AO/contact shadows, Soft Ray-Trace Look, Deep Shadows)
- Capture reliability: black-frame detection, screen fallback, `WDA_EXCLUDEFROMCAPTURE` on overlay
- **Engine quality visuals** one-click ClientAppSettings pack (Future lighting + shadows + FRM)
- **F4** control menu while Roblox runs — **no ReShade / dxgi inject**
- Documented why RoShade/Bloxshade-style injection is not shipped (Hyperion + ban risk)

### Phase 6 — Docs

- `NOTICE.md` credits upstream Bloxstrap / pizzaboxer.
- README rewritten for Acestrap as an independent fork.
