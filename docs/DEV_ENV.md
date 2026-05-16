# PostSteel Dev Environment

This file documents machine-local values used by build and deploy.

## Required path

- `VINTAGE_STORY`: `D:\Games\Vintagestory`

The directory must contain:

- `VintagestoryAPI.dll`
- `Lib/cairo-sharp.dll`

## Optional deploy path override

- `VS_MODS_TEST`: absolute path to your test Mods folder root.

If set, deploy target copies to:

- `%VS_MODS_TEST%\poststeel`

If not set, deploy target copies to:

- `%AppData%\VintagestoryData\Mods\poststeel`

## Current project behavior

- `dotnet build -c Release` automatically deploys the built mod folder.
- You can also run manual script: `scripts/deploy-poststeel.ps1`.
