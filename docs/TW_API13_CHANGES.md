# BossMod Taiwan API 13 maintenance

## Lineage

- Upstream: <https://github.com/awgil/ffxiv_bossmod> (remote `origin`, default branch `master`).
- Base: `f52507c33d013f21d33000d55773ab7d4b6800ec`, no tag, committed 2025-10-06 ("Merge branch 'master' of https://github.com/awgil/ffxiv_bossmod").
- The base is deliberately earlier than upstream's last API 13 revision. That revision is `2eb3b7132ddee2bcb22207d6fb6a317037cf7f42` (2025-12-15), the parent of `837769020` "api 14" (2025-12-16), which moves `DalamudPackager` from 13.0.0 to 14.0.0. `git log f52507c..origin/master -G'Dalamud.NET.Sdk|DalamudApiLevel'` first finds `4fad660f2` "use regular dalamud sdk" (2025-12-17), which switches to `Dalamud.NET.Sdk/14.0.0`.
- Why the base is earlier: a build of `2eb3b71` packaged as API 13 but failed during plugin construction on the Taiwan client:

	```text
	KeyNotFoundException: Can't find a signature of
	E8 ?? ?? ?? ?? E9 ?? ?? ?? ?? 48 8D 57 10 41 8B CE
	E8 ?? ?? ?? ?? E9 ?? ?? ?? ?? 48 8B D7
	```

	The signature belongs to the mandatory `InventoryAck` hook that upstream `75f9a969f152a8c1dc03d8e564417ec9eb0327c4` "track inventory" (2025-10-20) added. Its constructor-time `HookFromSignature` call failed `WorldStateGameSync` construction and then the plugin constructor. `DalamudApiLevel = 13` proves plugin API compatibility, not compatibility with the Taiwan `ffxiv_dx11.exe` machine code. No replacement signature was guessed. The base predates the hook, so upstream behavior, modules, and fixes after 2025-10-06 are absent.
- Compared against: the BossModReborn `7.3.5.0` line, which was previously runtime-validated on the Taiwan client and shares this official BossMod baseline. It served as game-version alignment evidence only. All code and history come from awgil/ffxiv_bossmod.

## Changes

None. The branch is the upstream base unchanged.

## Build and package

Target: `net9.0-windows`, `DalamudPackager` 13.0.0, .NET 9, assemblies from `$DALAMUD_HOME`.

Build command, run from the repository root:

```bash
dotnet restore BossMod/BossMod.csproj --locked-mode "-p:DalamudLibPath=$DALAMUD_HOME/" --nologo
dotnet build BossMod/BossMod.csproj -c Release --no-restore "-p:DalamudLibPath=$DALAMUD_HOME/" --nologo -p:TreatWarningsAsErrors=false -p:Version=0.0.0.1
```

`-p:TreatWarningsAsErrors=false` is needed because the Taiwan API 13 assemblies mark `IClientState.LocalPlayer` and `IGameObject.DataId` obsolete, and this historical source treats obsolete warnings as errors in Release. No source was changed for those warnings.

Last verified build: 2026-11-27, commit `858750c90`:

- `DalamudApiLevel`: 13.
- `AssemblyVersion`: 0.0.0.1.
- Package: `BossMod/bin/Release/BossMod/latest.zip`.
- `latest.zip` SHA-256: `a6c8684098c9a8542a289fb4a2bc6934bc7deef4d116f6119dee46f9262f08fd`.

This build supersedes the earlier record of 2026-08-08 (`Build succeeded.`, 17 warnings, 0 errors, package SHA-256 `b940fa44…`).

An earlier deploy (date not recorded) copied 34 Release files to `<deployRoot>/BossMod` and hash-verified them. The earlier failed `2eb3b71` build had also deployed `Newtonsoft.Json.dll`, which this base does not emit, so it was removed as stale. The deploy folder then held the same file set as the Release root, without the packager's own `BossMod` subfolder and without a nested `BossMod/BossMod`. It was not redeployed on 2026-11-27. `<deployRoot>` is the machine's plugin collection folder, recorded in the home repo's gitignored `.local/dalamud.json`.

## Runtime verification

Confirmed in game: the `2eb3b71` build failed plugin construction with the `KeyNotFoundException` above (date not recorded). Nothing is confirmed for the `f52507c` build.

Pending:

- Reload the plugin in the Taiwan client and confirm plugin construction completes.
- Confirm all remaining mandatory signatures resolve.
- Exercise boss modules, autorotation, movement and pathfinding, the inventory-dependent behavior this base has, and disposal and reload.

## Rebase policy

Take a newer upstream revision only up to `2eb3b71`, the last one on API 13, and only with evidence that its signatures resolve on the Taiwan client. For every candidate, list the `HookFromSignature` and `ScanText` patterns added since `f52507c` and check each against the Taiwan `ffxiv_dx11.exe` or an in-game load. A manifest that still declares API 13 is not evidence. `75f9a969f` added the `InventoryAck` signature that fails on the Taiwan client, so a candidate that still carries it fails the same way.
