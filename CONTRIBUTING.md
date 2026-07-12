# Contributing to Acestrap

Thanks for your interest in improving Acestrap.

## Ground rules

- Stay within bootstrapper-safe scope: config (`ClientAppSettings` / FastFlags), cosmetic asset mods, and presentation (UI, Discord RPC).
- Do **not** submit features whose purpose is to defeat, hide from, or bypass Roblox client anti-tamper (Hyperion/Byfron).
- Keep Roblox-owned protocol schemes (`roblox:`, `roblox-player:`, etc.) unchanged.
- Preserve MIT license and original Bloxstrap copyright in `LICENSE`.

## Development

1. Clone with submodules: `git clone --recursive …`
2. Open / build `Acestrap.sln` (`.NET 6` TFM; SDK 8+ with roll-forward is fine).
3. Prefer focused commits; update `CHANGELOG.md` for user-visible changes.

## Rebrand notes

See `REBRAND_AUDIT.md` and `REBRAND_NOTES.md` before renaming identity strings, mutexes, or the RPC wire protocol.

## Upstream

Acestrap is a fork of [Bloxstrap](https://github.com/bloxstraplabs/bloxstrap). Credit and license terms are in `NOTICE.md`.
