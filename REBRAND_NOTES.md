# REBRAND NOTES — Decisions & Ambiguities

Living document for ambiguous / breaking choices during the Bloxstrap → Acestrap rebrand.

---

## 1. BloxstrapRPC compatibility (Phase 2.7)

**Decision: keep wire-protocol / log markers backward compatible; rename C# surface.**

| Layer | Choice |
|-------|--------|
| Game log marker | Still accept `[BloxstrapRPC]` (what existing experiences print) |
| Also accept | `[AcestrapRPC]` for new integrations |
| C# namespace / folder | `Acestrap.Models.AcestrapRPC` |
| User-facing docs | Prefer “AcestrapRPC” / “Rich Presence game integration” language |

**Rationale:** Renaming only the product while breaking every game that already does `print("[BloxstrapRPC] ...")` would be a silent functional regression. Dual acceptance is low risk.

**Allowed residual greps:** log marker constants and comments explaining compat.

---

## 2. Auto-update & ProjectRepository

**Decision: do not poll `bloxstraplabs/bloxstrap`.**

- `ProjectRepository` set to placeholder `acestrap/acestrap` (no real remote assumed).
- Default `CheckForUpdates = false` until a real release host exists.
- `GetLatestRelease()` still uses `ProjectRepository` when checks are enabled.
- Download / help / support URLs: placeholders (`#` / empty docs path) or local README guidance — **not** bloxstraplabs.com.

**TODO:** When the Acestrap GitHub (or other) host exists, set `ProjectRepository` and re-enable update checks carefully.

---

## 3. Analytics / services.bloxstraplabs.com

**Decision: disable by default; do not send data to upstream.**

- `EnableAnalytics` default → `false`
- `ConstructBloxstrapWebUrl` → renamed `ConstructWebUrl`; returns placeholder host that is unused when analytics is off
- Do not register Crowdin/Discord of the original project as “ours”

---

## 4. Mutex / IPC renames

**Decision: full rename to `Acestrap-*` prefixes.**

Users can run Bloxstrap and Acestrap side-by-side without sharing bootstrapper mutexes or kill events. Roblox’s own `ROBLOX_singletonMutex` is untouched (confirm-launch behavior unchanged).

---

## 5. Install path migration

**Decision: new default `%LocalAppData%\Acestrap`; optional one-time migration from `%LocalAppData%\Bloxstrap`.**

On install / first settings load path:
- If Acestrap install dir has no `Settings.json` and Bloxstrap’s does, copy `Settings.json`, `State.json`, `Modifications\`, and related state files when the user accepts (or when running implicit upgrade from known Bloxstrap folder).

Prefer not to silently steal an active Bloxstrap install’s files; copy, don’t move, unless uninstalling Bloxstrap.

---

## 6. Registry / “ProductCode”

No MSI ProductCode in-tree. Identity is:
- Uninstall registry key under `Uninstall\Acestrap`
- Process / exe name `Acestrap.exe`

Sufficient for side-by-side with Bloxstrap. Winget id (if published later) should be a **new** id (not `pizzaboxer.Bloxstrap`).

Legacy `Software\Bloxstrap` delete in upgrade path kept only as harmless historical cleanup when migrating from ancient Bloxstrap installs.

---

## 7. Custom URI scheme

No first-party `bloxstrap:` protocol registration found. Only Roblox schemes are registered — left unchanged.

---

## 8. Artwork

File renames only. Pixel content of `.ico` / `.png` unchanged.  
`// TODO: swap artwork` added at primary icon resource declarations.

---

## 9. Localizations

All `Strings.*.resx` product-name occurrences renamed Bloxstrap → Acestrap via bulk replace. Community Crowdin pipeline for Bloxstrap is **not** rehosted; translation workflow script updated to `Acestrap.csproj`. Quality of non-English strings may still say “Acestrap” inside previously natural Bloxstrap-centric phrasing — acceptable for fork bootstrap.

---

## 10. wpfui submodule

URL remains `https://github.com/bloxstraplabs/wpfui.git` (UI toolkit fork). Not product branding. Documented here so it is not “accidental leftover branding.”

---

## 11. LICENSE

Original MIT copyright line for pizzaboxer preserved. New Acestrap-authored files may use an Acestrap copyright; do not remove the original LICENSE notice.

---

## 12. Installer “GUID”

N/A for single-file .NET publish. Documented for auditors who expect WiX GUIDs.

---

## Open / deferred

| Item | Status |
|------|--------|
| Real GitHub org/repo for releases | Placeholder |
| Real website / Discord | Removed / placeholder |
| Crowdin project | Disabled in CI naming |
| Full logo redesign | Explicitly out of scope |
| Experimental ReShade / shader injection | Research in Phase 5; ship low-risk Visual Effects first |
