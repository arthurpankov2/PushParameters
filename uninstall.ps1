# Removes Push Parameters from Revit 2025 for the current Windows user.
# Close Revit 2025 first: the DLL is locked while Revit runs.
$addins = Join-Path $env:APPDATA 'Autodesk\Revit\Addins\2025'
Remove-Item (Join-Path $addins 'PushParameters.addin') -Force -ErrorAction SilentlyContinue
Remove-Item (Join-Path $addins 'PushParameters') -Recurse -Force -ErrorAction SilentlyContinue
Write-Host 'Push Parameters removed. Restart Revit 2025.'
