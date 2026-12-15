#requires -Version 7.0
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Results,[switch]$AccountsOnly,[switch]$ReportsOnly,[switch]$DecisionsOnly,[switch]$ResumeOnly)
$ErrorActionPreference='Stop'
if($env:ASPNETCORE_ENVIRONMENT -cne 'Development' -or $env:DOTNET_ENVIRONMENT -cne 'Development'){throw 'Development only'}
if((@(adb -s emulator-5562 emu avd name)[0]).Trim() -ne 'UniPassTest'){throw 'Expected the dedicated emulator'}
if([Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners().Port -contains 5443){throw 'Stop the retained portal first'}
$env:UNIPASS_MOBILE_RESULT=[IO.Path]::GetFullPath($Results)
Push-Location "$PSScriptRoot/../src/UniPass.Web"
try{
    $cert=& "$PSScriptRoot/MobileCertificate.ps1" -Address '127.0.0.1'
    $mode=if($DecisionsOnly){'--emulator-decisions'}elseif($ResumeOnly){'--emulator-resume'}elseif($ReportsOnly){'--emulator-reports'}elseif($AccountsOnly){'--emulator-accounts'}else{'--emulator-only'}
    $cert|dotnet ./.isolated/bin/WebFixture/debug/WebFixture.dll $mode
    if($LASTEXITCODE){throw 'Mobile fixture failed. See sanitized test labels.'}
}finally{$cert=$null;Pop-Location}
