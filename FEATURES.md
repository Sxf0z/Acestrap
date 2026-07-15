# Acestrap — Feature Research & Expansion

Research notes and the feature set planned/implemented after the rebrand. Scope is limited to **config, cosmetic assets, and presentation** — the same category as upstream Bloxstrap (ClientAppSettings / FastFlags, content mod files, Discord RPC). No process injection, memory editing, or anti-tamper evasion.

---

## Research summary

### Client configuration surface

| Mechanism | What it does | Risk |
|-----------|--------------|------|
| `ClientSettings/ClientAppSettings.json` under the Roblox version / mods tree | Key/value FastFlags applied when the client starts | Low — Roblox-supported config path; many flags are allowlisted/no-op after Roblox changes |
| Content file mods (`content/…` swaps) | Cursors, sounds, fonts, avatar backgrounds | Low — same as upstream mod presets |
| Discord Rich Presence + log tailing | Reads Roblox log lines; optional game RPC messages | Low |
| Protocol / registry registration | Points `roblox:` / `roblox-player:` at this bootstrapper | Medium if broken — leave Roblox scheme names alone |

Upstream already ships MSAA, texture quality, DPI scale, and a full FastFlag editor. Community forks (e.g. Fishstrap) add UX around the same surface.

### Multi-instance launching

Roblox’s singleton mutex (`ROBLOX_singletonMutex`) and Hyperion-era client behavior still make reliable multi-instance fragile. Upstream removed multi-instance after Roblox patches. **Not re-added** until a stable, non-evasion method is documented.

### Shader / ReShade-style tools (Phase 5)

| Approach | Status (as of research for this fork) | Ship decision |
|----------|----------------------------------------|---------------|
| FFlag / ClientAppSettings visual knobs | Stable relative to injection; allowlist may still no-op flags | **Ship (low-risk tier)** |
| Drop-in ReShade / Bloxshade / RoShade into install tree | Community prior art exists; breaks across Roblox updates; Hyperion makes DLL injection unreliable | **Deferred (experimental tier)** |
| Anything that hides injection from Hyperion | Out of scope / non-goal | **Do not implement** |

**Decision:** ship a **Visual Effects** panel as a friendly UI over legitimate FFlags only. Document experimental shader integration as deferred — see § Experimental shaders.

---

## Candidate features

| Feature | Implementation | Feasibility | Risk | Status |
|---------|----------------|-------------|------|--------|
| Visual Effects panel | FFlag presets + UI on Engine Settings page | High | Low | **Implemented** |
| One-click FastFlag profiles (Perf/Balanced/Quality) | Bundles of ClientAppSettings flags | High | Low | **Removed** (poor UX; use individual controls) |
| FPS unlock dropdown (60–360 / high cap) | `DFIntTaskSchedulerTargetFps` | High | Low | **Implemented** |
| RoShade / inject ReShade F4 | DLL inject into Roblox process | Low (Hyperion) | High (ban/TOS) | **Not shipped** — see Phase 5 |
| Driver overlays (NVIDIA Freestyle / AMD / Intel) | External to process | High | Low | **Guided** on Shaders page |
| F4 Acestrap visual overlay | Global hotkey in watcher only | High | Low | **Implemented** (config for next launch) |
| Mute death sound (oof) | Silent content swap for `ouch.ogg` / `.mp3` | High | Low | **Implemented** |
| Quiet movement sounds | Silent land/fall/swim/water | High | Low | **Implemented** |
| Clean cursor pack | Extra cursor preset | High | Low | **Implemented** |
| Fast Flag editor always available | UI gate removed (allowlist still applies) | High | Low | **Implemented** |
| FPS target | `DFIntTaskSchedulerTargetFps` | High | Low | **Implemented** |
| Lighting technology | Force Voxel / ShadowMap / Future flags | Medium (flags churn) | Low | **Implemented** |
| Graphics API preference | Prefer D3D11 / Vulkan / OpenGL flags | Medium | Low | **Implemented** |
| FRM quality override | `DFIntDebugFRMQualityLevelOverride` | High | Low | **Implemented** |
| Post-FX / shadow intensity | `FFlagDisablePostFx`, `FIntRenderShadowIntensity` | Medium | Low | **Implemented** |
| Flag description map | `FastFlagManager.FlagDescriptions` | High | None | **Implemented** (data; editor UI can expand later) |
| BloxstrapRPC dual wire keys | Accept `[BloxstrapRPC]` + `[AcestrapRPC]` | High | Low | **Implemented** |
| Legacy Bloxstrap migration | Copy settings/mods from `%LocalAppData%\Bloxstrap` | High | Low | **Implemented** |
| Searchable FFlag editor with descriptions | Extend existing editor | Medium | Low | **Proposed** (descriptions ready) |
| Mod-pack manager UX | Install/enable packs with conflict detection | Medium | Low | **Proposed** (upstream mod presets remain) |
| Multi-instance | Unknown stable method | Low | High | **Out** |
| Experimental ReShade integration | Folder drop / third-party installer link | Low–Medium | High | **Deferred** |

---

## Implemented: Visual Effects (low-risk tier)

Location: **Settings → Engine Settings (Fast Flags)** under **Visual Effects**.

Controls map to `ClientAppSettings.json` via existing `FastFlagManager` / mods pipeline:

| UI control | Flag(s) |
|------------|---------|
| Lighting technology | `DFFlagDebugRenderForceTechnologyVoxel`, `FFlagDebugForceFutureIsBrightPhase2/3` |
| Preferred graphics API | `FFlagDebugGraphicsPreferD3D11` / `Vulkan` / `OpenGL` |
| FRM quality | `DFIntDebugFRMQualityLevelOverride` |
| Target FPS | `DFIntTaskSchedulerTargetFps` |
| Shadow intensity | `FIntRenderShadowIntensity` |
| Disable post-processing | `FFlagDisablePostFx` |

Plus existing presets: MSAA, texture quality, DPI scale fix.

**Caveats:** Roblox periodically allowlists or removes flags. Empty/Automatic clears the override. Users should treat these as best-effort.

---

## Phase 5: Shaders — what ships vs what does not

### Research (2024–2026)

| Approach | How it works | Current status |
|----------|--------------|----------------|
| **ReShade / RoShade** | Injects a DLL into Roblox; F4/Home in-game menu | Frequently broken by Hyperion; not whitelisted as a first-party path |
| **Bloxshade (classic)** | Renamed RobloxPlayerBeta to spoof e.g. `eurotrucks2` for NVIDIA Ansel | Roblox blocked rename-based workarounds |
| **NVIDIA Freestyle / driver filters** | Driver post-processing outside the Roblox process | Best “live filter” option for NVIDIA; not F4-inside-Roblox |
| **AMD Adrenalin / Intel Arc Control** | Same idea — vendor control panels | Safe from an injection standpoint |

### Shipped in Acestrap

1. **Shaders** settings tab: WMI GPU vendor detection (NVIDIA / AMD / Intel) + vendor-specific guidance.
2. **Realtime multi-pass shaders** (capture → SkSL → click-through overlay):
   - Glossy reflections / crystal glass / wet rainy / chrome bloom
   - Cinematic SSR + **Soft Ray-Trace Look** (multi-sample *screen-space* reflections — not hardware RTX)
   - **Deep Shadows** (soft AO + contact-shadow approximation)
   - Dual-resolution bloom + fresnel-style specular
   - Overlay uses `WDA_EXCLUDEFROMCAPTURE` when available so capture does not feed back into itself
3. **F4 overlay** (optional, default on): while the Acestrap watcher runs with Roblox, F4 toggles a floating control menu.
4. **Engine quality visuals** button: ClientAppSettings pack (Future lighting, shadow intensity, FRM, post-FX) — real in-engine shadows/lighting; requires relaunch.
5. **Engine Settings Visual Effects** remain available as individual FastFlag controls.

### Explicitly not shipped

- Injecting `dxgi.dll` / ReShade into `RobloxPlayerBeta`
- Renaming the Roblox executable to spoof another game
- Any technique whose purpose is to hide from Hyperion
- True hardware ray tracing inside the Roblox client (not available without engine support)

**Ban honesty:** No third-party filter can promise “cannot ban.” External capture overlays and ClientAppSettings are the low-risk category. Injectors are the category most associated with modified-client risk; Acestrap refuses them.

---

## Proposed next increments (not blocking)

1. Surface `FlagDescriptions` in the FastFlag editor (search + tooltip).
2. Packaged mod presets (community cursor/sound packs) with enable/disable and conflict warnings.
3. Diagnostics: richer crash-log viewer; keep server region lookup (already upstream).
4. Real release host + re-enable `CheckForUpdates` against Acestrap’s own repo only.

---

## Non-goals (reiterated)

- Defeating, hiding from, or bypassing Hyperion/Byfron
- Reading/writing Roblox process memory for gameplay advantage
- Shadowing Roblox protocol schemes under different names
- Silent auto-update from `bloxstraplabs/bloxstrap`
