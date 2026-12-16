<p align="center">
  <img src="RotomMark/images/icon.png" alt="RotomMark Icon" width="128" />
</p>

# RotomMark

Client-side overhead job icons for Final Fantasy XIV (Dalamud) to easily spot specific jobs at a glance.

## Installation (Custom Plugin Repository)
1. In FFXIV, run `/xlsettings` and open the **Experimental** tab.
2. Under **Custom Plugin Repositories**, add:
   ```
   https://raw.githubusercontent.com/Izlud3/rotom-mark/main/repo.json
   ```
3. Click **+** and **Save and Close**.
4. Open `/xlplugins`, search for **RotomMark**, and install it.

## Features
- **Client-side only:** Renders clean HD job icons locally using Dalamud/ImGui—zero server packets, invisible to other players.
- **Per-job picker:** Toggle exactly which combat jobs to highlight (e.g. **DRK**, **DNC**) from a compact visual icon grid.
- **Enemy & friendly filters:** Independently toggle **Show on enemies**, **Show on friendlies**, **Show on self**, and **Hide dead**.
- **Lightweight:** Single-pass `IObjectTable` rendering suitable for crowded areas and 72-player Frontline matches.

## Commands
- `/rmark` — Open settings window
- `/rmark toggle` — Toggle overhead markers on/off

## Publishing a New Release
1. Bump `<Version>` in `RotomMark/RotomMark.csproj`.
2. Commit and push a version tag:
   ```powershell
   git tag v0.1.0
   git push origin main --tags
   ```
3. GitHub Actions automatically builds `latest.zip`, publishes a GitHub Release, and updates `repo.json` with the new version and timestamp.
