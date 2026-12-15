#requires -Version 7.0
[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$localAddress='192.168.1.39'
$phoneAddress='192.168.1.46'
$root=$PSScriptRoot
if(!(Test-Path "$root/UniPass.slnx")){$root=Join-Path $env:USERPROFILE 'Desktop/unipass'}
$wifi=Get-NetIPAddress -AddressFamily IPv4 -IPAddress $localAddress -ErrorAction SilentlyContinue
if(!$wifi -or $wifi.InterfaceAlias -ne 'WiFi' -or $wifi.AddressState -ne 'Preferred' -or
   (Get-NetConnectionProfile -InterfaceIndex $wifi.InterfaceIndex).NetworkCategory -ne 'Private'){
    throw 'The saved laptop address must be on the trusted Private WiFi connection. For changed addresses use Start-UniPass-Mobile.bat.'
}
$active=[Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners()
if($active.Port -contains 5443){
    $marker=Join-Path $env:LOCALAPPDATA 'UniPass/Mobile/active-endpoint.txt'
    $found=Get-NetTCPConnection -State Listen -LocalAddress $localAddress -LocalPort 5443 -ErrorAction SilentlyContinue
    if($found -and (Test-Path $marker) -and ([string](Get-Content -LiteralPath $marker -Raw)).Trim() -ceq "$localAddress $phoneAddress $($found.OwningProcess)"){
        $signal=[Threading.EventWaitHandle]::OpenExisting('Local\UniPassPortalStop-v1')
        $signal.Dispose()
        if((Invoke-RestMethod 'http://127.0.0.1:5173/api/health/ready' -NoProxy -TimeoutSec 5).status -ne 'ready'){throw 'Check launcher readiness.'}
        Write-Host "UniPass is already running for $phoneAddress. Enter $localAddress in the app."
        Write-Host 'Web http://127.0.0.1:5173  |  Stop with Stop-UniPass.bat.'
        Start-Sleep -Seconds 5
        return
    }
    throw 'Port 5443 is occupied. Check the current launcher. Use Stop-UniPass.bat for your previous UniPass session.'
}
Write-Host "Phone must be $phoneAddress on this WiFi. In UniPass enter $localAddress without a port."
Write-Host 'Use the exact @unipass.test email. Check saved suggestions and the final .test.'
Write-Host 'Keep this window open. Use Stop-UniPass.bat to finish.'
& "$root/Start-UniPass-Mobile.ps1" -BindAddress $localAddress -PhoneAddress $phoneAddress
