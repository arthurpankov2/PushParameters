# Push Parameters (Revit 2025)

Ribbon: **AWP** tab > **Conduit Tools** panel > **Push** (tooltip "Push Parameters").

## What it does
1. Select **one conduit**, then click **Push**.
2. The add-in walks the conduit's run: every conduit and conduit fitting connected to it
   through connectors. It stops at anything else, such as junction boxes, equipment,
   panels or cable trays.
3. It copies the selected conduit's parameter values to every element in the run:
   - **Shared parameters** are matched by GUID.
   - **Project parameters** (not shared) are matched by exact name.
   - **Comments** is copied too.
   - A value is copied only when the target has the parameter with the same storage type and it isn't read-only.
   - Empty source values are skipped.
   - Built-in parameters are never copied: size, offset, level, system, type, Mark, workset, phase, design option and so on.
   - A fitting family's own non-shared parameters are never copied.
4. Everything happens in one transaction named "Push Parameters", so one **Ctrl+Z** undoes it.
5. In a workshared model, elements owned by another user are skipped.
6. A summary dialog lists what was updated (conduits and fittings), how many values were written, and any skipped elements with the reason.

If the selection isn't exactly one conduit, the add-in shows: `select a parameter first`.

## Files
- `src/PushParameters/`: the add-in (net10.0-windows). It references RevitAPI.dll and RevitAPIUI.dll from `C:\Program Files\Autodesk\Revit 2025`, and doesn't copy them to the output.
  - `App.cs`: builds the ribbon tab, panel and button (the icon is drawn in code).
  - `PushCommand.cs`: the Push command.
  - `Logic/`: the run-walk and parameter-matching rules. They don't depend on Revit, so they can be tested without it.
- `tests/PushParameters.Tests/`: logic tests. Run with `dotnet run --project tests/PushParameters.Tests`.
- `PushParameters.addin`: the manifest. AddInId `e8fbec74-c257-45b0-932a-cdb437ea7d55` (stable, don't change it).

## Build
```
dotnet build src/PushParameters -c Release
```
Requires the .NET 10 SDK. Output goes to `src/PushParameters/bin/Release/net10.0-windows/PushParameters.dll`.

## Install (current Windows user, Revit 2025 only)
```
powershell -ExecutionPolicy Bypass -File install.ps1
```
This copies `PushParameters.addin` to `%APPDATA%\Autodesk\Revit\Addins\2025\` and the DLL to `%APPDATA%\Autodesk\Revit\Addins\2025\PushParameters\`.
Restart Revit 2025 to load it. On first start, Revit asks whether to load the add-in: choose **Always Load**.
To update, close Revit first, because Revit locks the DLL while it runs.

## Remove
Close Revit 2025, then run:
```
powershell -ExecutionPolicy Bypass -File uninstall.ps1
```

## Notes
- Test it on a detached copy or a test model before using it on a live project.
- Project parameters are matched by name. If a fitting has a different project parameter with the same name and storage type, it receives the value.
