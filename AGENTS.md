# BossMod Taiwan API 13 branch

`api13` keeps awgil/ffxiv_bossmod at an earlier Dalamud API 13 revision than its last one, for the Taiwan client (game 7.3), plus the changes in `docs/TW_API13_CHANGES.md`. Read that record before changing this branch.

## Invariants

- Do not advance the pin only because a later revision still declares Dalamud API 13. The API level and the hard-coded game signatures are separate compatibility checks.
- Before changing the pin or any `HookFromSignature` or `ScanText` pattern, get evidence from the Taiwan `ffxiv_dx11.exe` or an in-game load. Never copy a newer signature on speculation.
- Build against `$DALAMUD_HOME`. Pass `-p:TreatWarningsAsErrors=false` on the command line instead of editing source to silence the obsolete-member warnings.
