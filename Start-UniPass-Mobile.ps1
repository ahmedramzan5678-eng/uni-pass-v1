#requires -Version 7.0
[CmdletBinding()]
param([ipaddress]$BindAddress='127.0.0.1',[ipaddress]$PhoneAddress)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
if(!(Test-Path "$root/UniPass.slnx")){$root=Join-Path $env:USERPROFILE 'Desktop/unipass'}
$launcher=Join-Path $root 'Start-UniPass.ps1'
if(!(Test-Path "$root/UniPass.slnx") -or !(Test-Path $launcher)){throw 'Use the prepared UniPass checkout.'}
& $launcher -Station -BuiltUI -Mobile @PSBoundParameters
