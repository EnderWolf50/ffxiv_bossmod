# BossMod Taiwan API 13 maintenance

## Lineage

- Upstream: <https://github.com/awgil/ffxiv_bossmod> (remote `upstream`, default branch `master`). The fork is remote `origin`.
- Base: `f52507c33d013f21d33000d55773ab7d4b6800ec`, no tag, committed 2025-10-06 ("Merge branch 'master' of https://github.com/awgil/ffxiv_bossmod").
- The base is deliberately earlier than upstream's last API 13 revision. That revision is `2eb3b7132ddee2bcb22207d6fb6a317037cf7f42` (2025-12-15), the parent of `837769020` "api 14" (2025-12-16), which moves `DalamudPackager` from 13.0.0 to 14.0.0. `git log f52507c..upstream/master -G'Dalamud.NET.Sdk|DalamudApiLevel'` first finds `4fad660f2` "use regular dalamud sdk" (2025-12-17), which switches to `Dalamud.NET.Sdk/14.0.0`.
- Why the base is earlier: a build of `2eb3b71` packaged as API 13 but failed during plugin construction on the Taiwan client:

	```text
	KeyNotFoundException: Can't find a signature of
	E8 ?? ?? ?? ?? E9 ?? ?? ?? ?? 48 8D 57 10 41 8B CE
	E8 ?? ?? ?? ?? E9 ?? ?? ?? ?? 48 8B D7
	```

	The signature belongs to the mandatory `InventoryAck` hook that upstream `75f9a969f152a8c1dc03d8e564417ec9eb0327c4` "track inventory" (2025-10-20) added. Its constructor-time `HookFromSignature` call failed `WorldStateGameSync` construction and then the plugin constructor. `DalamudApiLevel = 13` proves plugin API compatibility, not compatibility with the Taiwan `ffxiv_dx11.exe` machine code. No replacement signature was guessed. The base predates the hook, so upstream behavior, modules, and fixes after 2025-10-06 are absent.
- Compared against: the BossModReborn `7.3.5.0` line, which shares this official BossMod baseline, as game-version alignment evidence only. No in-game check of BossModReborn `7.3.5.0` is recorded: the claim that it ran on the Taiwan client came from `cycleapple/RotationSolverReborn`, a different plugin. cycleapple's own BossModReborn fork is on the `7.3.8` line with its own `InventoryAck` fix (see the BossModReborn record). All code and history come from awgil/ffxiv_bossmod.

## Changes

- Traditional Chinese (Taiwan) interface, framework only (2026-12-01). `BossMod/Loc.cs` (the home repo's catalog template) loads the embedded `BossMod/Localization/zh-TW.json` (448 entries from `docs/zh-TW-inventory.tsv`) and shows it only while Dalamud's `UiLanguage` is `tw`; `Plugin` calls `Loc.Init` after `Service` is created and `Loc.Dispose` on dispose. Literals are wrapped in `Loc.T`/`Loc.F`; `[PropertyDisplay]` and `[ConfigDisplay]` attribute texts stay English in source and are translated where they are drawn (`ConfigUI.DrawNode`/`DrawNodes` and the settings search, `UICombo.EnumString`, `UIMisc.Button`, `UIMisc.HelpMarker`, `UITabs.Draw`, `AboutTab.DrawSection`, `ModuleViewer.DrawFiltersTable`), and slash-command descriptions are translated in `SlashCommandHandler.AddHelp`, so config keys, `/vbm cfg` field names and command tokens are unchanged. Hard-coded: the manifest `Punchline` and `Description` in `BossMod/BossMod.json`. Translated: chat output, command help, `/vbm cfg` output, window titles, the settings tree, the AI window, the autorotation window and preset editor, the cooldown planner's top level, the replay manager, the changelog window and the About tab. Left English for a later round (inventory `P2`, empty `zh`): the encounter modules under `BossMod/Modules/` and `BossMod/QuestBattle/`, the per-job autorotation strategy tables under `BossMod/Autorotation/`, the debug windows and replay analysis views. Translations shared with BossModReborn were copied from its inventory by identical English.
- Traditional Chinese gap round (2026-12-01). The autorotation strategy tables are translated at their draw sites: `Loc.T` wraps each module's `DisplayName` and `Description`, each track's and option's `UIName` (`BossMod/Autorotation/UIPresetEditor.cs`, `UIStrategyValue.cs`, `UIRotationModule.cs`, `BossMod/Timeline/CooldownPlannerColumns.cs`, whose checkbox and menu labels go through `Loc.Label`, so their English IDs stay unchanged), and the module category before it is split on `|`; the option names the Akechi and utility helpers build from the action name (`AkechiTools.cs`, `GenericUtility.cs`) are `Loc.F` templates. Strategy internal names that a display name replaces are `internal-id`; module author names are `preserve`. The planner column header keeps upstream's internal track name. Enum labels the first round missed now have literals: the strategy target and enemy-selection combos (`UIStrategyValue.TargetName`, `EnemySelectionName`), the party-filter preview, and the expansion and category tooltips the game data does not name (`BossMod/Config/ModuleViewer.cs`). The catalog has 1758 entries. Encounter modules under `BossMod/Modules/` stay out of this round.
- Cross-vendor review fixes (2026-12-01). The AkechiTools option templates that were left `review` are now translated rows (shared with BossModReborn). `Loc.FDeferred` keeps the AkechiTools option texts (`Automatically use {0} when optimal`, the weave-slot and `Do NOT use {0}` templates, and the others in `DefineGCD`/`DefineOGCD`/`DefineAllow`) and GenericUtility's `Use {0}` in English, as upstream built them, and `Loc.T`/`Loc.Label` translate them where drawn, so a language switch reaches them; the expansion and category names in `BossMod/Config/ModuleViewer.cs` likewise stay English and are translated at draw. Selectables and menus that drew `Loc.T` text now keep an English ID: `Loc.Label` for module, track, option and baseline names (`UIPresetEditor.cs`, `UIStrategyValue.cs`), `Loc.WithId` (ID = enum member) for `UICombo.Enum` items and the target combo, and the add-module menu is built from the English category, its levels translated at draw. Review fixes: 火靈階段 to 火階段, Detonator 起爆, Chain Saw 迴轉飛鋸, Salt and Darkness 腐穢黑暗, Lion Heart 終結之心, The Wanderer's Minuet 放浪神的小步舞曲, Rend 蠻荒崩裂, Wisdom of the Platebearer 重騎兵的記憶, Ifrit 伊弗利特, Thunderclap 輕身步法, Hide 隱遁, Dance Partner 舞伴, the Phantom job prefixes 獵人/時魔道士/預言士 and Occult Comet 魔彗星, `Macro` and `Mission` kept English as the authors' short names, `Dash` 突進 (Sprint is 衝刺).
- Traditional Chinese encounter modules: framework, pilot and shared text (2026-12-01), ported from BossModReborn `925fd200c`, `35bdf74b5` and `26fc9c8ab`. Module text is translated where it is drawn, so state names, hints and config values stay English in source, in saved replays and in cooldown plans: `Loc.T` wraps the player and global hints (`BossModule.DrawPlayerHints`/`DrawGlobalHints`, `ZoneModule.DrawGlobalHints`, the replay details hint column), the state names in the mechanic timers (`StateMachine.BuildComplexStateNameAndDuration`; `Cur:`, `Then:`, `Inactive` and the ` in {0:f1}s` suffix too), the timeline node labels (`ColumnStateMachine`), the phase sliders (`CooldownPlannerColumns`, `ColumnPlayerDetails`) and the group-assignment column headers (`ConfigUI`; preset menu items through `Loc.Label`); the timeline window's `Settings` header and three checkboxes go through `Loc.Label` (`StateMachineWindow`). `Loc.T` translates the string arguments of a `Loc.FDeferred` state name or hint at draw (`BossMod/Loc.cs`), so modules pass English there. Composed component hints are templates: `CastHint` (`{0} {1:f1}s left`, interrupt/stun) and `Dispel` (`Dispel {0}!`); this fork has no `CleansableDebuff`. Translated: `BossMod/Components/` and `BossMod/Modules/RealmReborn/`, and the 330 English texts that occur in two or more encounter chunks of `scripts/zh_tw/bossmod_chunks.json` in the home repo (2733 rows), with renderings copied from BossModReborn by identical English and raid jargon from the home repo's `docs/zh-tw-bossmod-jargon.tsv`; interpolated module literals go through `Loc.F` (hints) or `Loc.FDeferred` (state names, FRU's stored swap hint), and English hint items built into a list or template (`Out`, `In`, `Stack`, `Spread`, `Fire`, `Ice`, `none`, ...) through `Loc.T`; 56 module files change. `Dive` keeps this fork's English rendering, shared with the DRG autorotation track. The rest of the encounter modules stay English for stage 2. The catalog has 2237 entries.

## Build and package

Target: `net9.0-windows`, `DalamudPackager` 13.0.0, .NET 9, assemblies from `$DALAMUD_HOME`.

Build command, run from the repository root:

```bash
dotnet restore BossMod/BossMod.csproj --locked-mode "-p:DalamudLibPath=$DALAMUD_HOME/" --nologo
dotnet build BossMod/BossMod.csproj -c Release --no-restore "-p:DalamudLibPath=$DALAMUD_HOME/" --nologo -p:TreatWarningsAsErrors=false
```

`-p:TreatWarningsAsErrors=false` is needed because the Taiwan API 13 assemblies mark `IClientState.LocalPlayer` and `IGameObject.DataId` obsolete, and this historical source treats obsolete warnings as errors in Release. No source was changed for those warnings.

Last verified build: 2026-11-29, commit `494ec5968`, through `scripts/build_plugins.py` in the home repo:

- `DalamudApiLevel`: 13.
- `AssemblyVersion`: 0.0.0.0 in the DLL, upstream's own value: awgil/ffxiv_bossmod has no release tag at or before the base (its first, `v0.4.11.3`, is from 2025-12-22). The published manifest says 0.0.0.1 (Taiwan patch 1; see the home repo's `AGENTS.md`, Registry).
- Package: `.local/packages/ffxiv_bossmod/latest.zip` in the home repo, the build's `BossMod/bin/Release/BossMod/latest.zip` with that manifest version.
- `latest.zip` SHA-256: `6c0f1316dff4570a70be4f61719e79194e91793b562b22604580683a17691511`.

This build supersedes the earlier record of 2026-08-08 (`Build succeeded.`, 17 warnings, 0 errors, package SHA-256 `b940fa44…`).

An earlier deploy (date not recorded) copied 34 Release files to `<deployRoot>/BossMod` and hash-verified them. The earlier failed `2eb3b71` build had also deployed `Newtonsoft.Json.dll`, which this base does not emit, so it was removed as stale. The deploy folder then held the same file set as the Release root, without the packager's own `BossMod` subfolder and without a nested `BossMod/BossMod`. It was not redeployed on 2026-11-27. `<deployRoot>` is the machine's plugin collection folder, recorded in the home repo's gitignored `.local/dalamud.json`.
- Traditional Chinese encounter modules: every expansion (2026-12-01). The Endwalker, Dawntrail, Shadowbringers and Stormblood module chunks are translated with BossModReborn's renderings wherever the same English occurs (`--seed-from BossModReborn`), 3832 rows: hints, state names and module settings show Chinese under `tw`. Interpolated hints go through `Loc.F`, state names through `Loc.FDeferred` with English arguments, enum values shown inside hints through literal mappings. Still English: hints with an English plural hole (`Pick up {0} coin{1}!`), timeline developer comments, waymarks and compass letters.

## Runtime verification

Confirmed in game: the `2eb3b71` build failed plugin construction with the `KeyNotFoundException` above (date not recorded). Nothing is confirmed for the `f52507c` build.

Pending:

- With Dalamud's language set to `tw` (`LanguageOverride`), open `/vbm` and check that the settings tree, tabs, tooltips, the AI window (`/vbm ai`), the autorotation window (`/vbm ar`) and preset editor, the replay manager (`/vbm r`) and chat messages show Chinese; switch Dalamud to English and check the same windows return to English without a reload.
- Gap round: with Dalamud's language `tw`, open the `Autorotation Presets` tab and check that the module list, its category menus, the module tooltip, the strategy list, the option combo and the target combo show Chinese; in the cooldown planner, check the module checkboxes; in `Supported Bosses`, hover the Global, Extreme, Savage, Unreal, Alliance and Uncategorized filter icons. Switch Dalamud to English and check the same places show the original English, and that existing presets still load their settings.
- Reload the plugin in the Taiwan client and confirm plugin construction completes.
- Confirm all remaining mandatory signatures resolve.
- Exercise boss modules, autorotation, movement and pathfinding, the inventory-dependent behavior this base has, and disposal and reload.

Pending for the review fixes: with Dalamud's language `tw`, open the autorotation preset editor (add-module menu and its categories, an Akechi module's track and option combos, target combo, priority baseline) and the module viewer's expansion and category filters; check Chinese, then switch Dalamud to English without restarting and check the same places show the English upstream text.

Pending for the encounter-module framework, pilot and shared text: with Dalamud's language `tw`, enter an A Realm Reborn duty (Sastasha, the Navel (Extreme)) and an Endwalker or Dawntrail duty with a module, or replay one, and check that the mechanic timers (`目前：`, `接著：`, state names, ` 秒後`), the player and global hints (全體攻擊, 死刑, 分攤) and the timeline node labels show Chinese; open a module's config window and check the party-roles group columns, and a replay's timeline window for its 設定 header and three checkboxes. Switch Dalamud to English without restarting and check the same places show the upstream English, and that a saved cooldown plan and a recorded replay still load with their English state names.

## Rebase policy

Take a newer upstream revision only up to `2eb3b71`, the last one on API 13, and only with evidence that its signatures resolve on the Taiwan client. For every candidate, list the `HookFromSignature` and `ScanText` patterns added since `f52507c` and check each against the Taiwan `ffxiv_dx11.exe` or an in-game load. A manifest that still declares API 13 is not evidence. `75f9a969f` added the `InventoryAck` signature that fails on the Taiwan client, so a candidate that still carries it fails the same way.

Pending for every expansion: with `tw`, run or replay one duty per expansion (an Endwalker savage, a Dawntrail savage, a Shadowbringers or Stormblood ultimate, a deep dungeon floor with the VBM DD minimap) and check the hints, timers and module settings; check the same places in English.
