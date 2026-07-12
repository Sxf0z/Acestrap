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
| One-click FastFlag profiles (Perf/Balanced/Quality) | Bundles of ClientAppSettings flags | High | Low | **Implemented** |
| FPS unlock dropdown (60–360 / high cap) | `DFIntTaskSchedulerTargetFps` | High | Low | **Implemented** |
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

## Deferred: Experimental shader integration

**Why deferred**

1. Reliable ReShade-style injection into the live Roblox process has been unreliable under Hyperion/Byfron since ~2023.
2. Making it “reliably work” often implies techniques that look like anti-tamper evasion — explicitly out of scope for this project.
3. Community tools (RoShade, Bloxshade / NVIDIA Ansel-based approaches) exist as separate opt-in projects; linking users there is safer than shipping a half-working injector.

**If revisited later**

- Opt-in only, labeled **Experimental — may stop working after a Roblox update**.
- Prefer transparent user-visible install into the Roblox content tree (same honesty as mod packs), not concealment.
- If the only workable path requires hiding from Hyperion → **do not ship**.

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
