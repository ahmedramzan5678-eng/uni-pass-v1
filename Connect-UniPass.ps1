#requires -Version 7.0
$ErrorActionPreference='Stop'
$script=Join-Path $PSScriptRoot 'Start-UniPass-Mobile.ps1'
$address=(Read-Host 'Laptop private IPv4 or Enter for emulator').Trim()
if(!$address){& $script;return}
$peer=(Read-Host 'Phone private IPv4').Trim()
$ip='^[0-9]{1,3}([.][0-9]{1,3}){3}$'
if($address -notmatch $ip -or $peer -notmatch $ip -or $address -eq '127.0.0.1'){throw 'Use private IPv4 addresses only.'}
& $script -BindAddress ([ipaddress]$address) -PhoneAddress ([ipaddress]$peer)
