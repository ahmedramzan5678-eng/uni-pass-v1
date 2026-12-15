# Run with -EnableTestLab to explicitly enable this isolated console for one child process.
param(
 [Parameter(Mandatory)][ValidateSet('prepare','inspect','setup','verify','public','serve')][string]$Mode,
 [switch]$EnableTestLab
)
$ErrorActionPreference = 'Stop'
if (!$EnableTestLab) {throw 'Disabled. Use -EnableTestLab for the local test catalog.'}
if ($env:ASPNETCORE_ENVIRONMENT -cne 'Development' -or $env:DOTNET_ENVIRONMENT -cne 'Development') {throw 'Development environment required.'}
$base = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$exe = Join-Path $base '.isolated/role-operator/bin/RoleLab/debug/RoleLab.exe'
if (!(Test-Path -LiteralPath $exe)) {throw 'Build RoleLab with --artifacts-path ./.isolated/role-operator first.'}
$start = [Diagnostics.ProcessStartInfo]::new()
$start.FileName = $exe
$start.WorkingDirectory = $base
$start.UseShellExecute = $false
$start.Arguments = $Mode
$start.EnvironmentVariables['UNIPASS_ROLE_LAB']='enabled'
$start.EnvironmentVariables['ConnectionStrings__UniPass']='Server=.\SQLEXPRESS;Database=UniPassFrontendTest;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
Write-Host "UniPassFrontendTest on .\SQLEXPRESS. Mode $Mode. All passwords remain hidden."
$proc = [Diagnostics.Process]::Start($start)
$proc.WaitForExit()
if ($proc.ExitCode -ne 0) {throw 'Operator stopped. Check the sanitized status log under .isolated/roles.'}
