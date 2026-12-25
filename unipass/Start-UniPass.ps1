#requires -Version 7.0
[CmdletBinding()]
param([ValidateSet(5173,5189)][int]$WebPort=5173,[switch]$BuiltUI,[switch]$Station,[switch]$Smoke,[switch]$Mobile,[ipaddress]$BindAddress="127.0.0.1",[ipaddress]$PhoneAddress,[guid]$ReaderId,[guid]$CameraId,[guid]$ClerkId,[ValidateRange(0.00001,1)][double]$Threshold)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$web = Join-Path $root 'src/UniPass.Web'
$api = Join-Path $root 'src/UniPass.Api'
$face = Join-Path $root 'src/UniPass.FaceService'
$python = Join-Path $root '.venv/Scripts/python.exe'
$connection = 'Server=.\SQLEXPRESS;Database=UniPassFrontendTest;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
$origin = 'http://127.0.0.1:5186'
$ui = "http://127.0.0.1:$WebPort"
$private = 'http://127.0.0.1:5001'
foreach($key in @('ASPNETCORE_ENVIRONMENT','DOTNET_ENVIRONMENT')){
    if([Environment]::GetEnvironmentVariable($key) -cnotin @('Development',$null,'')){throw 'Choose a Development shell.'}
}
foreach($tool in 'node','dotnet','sqlcmd'){[void](Get-Command $tool -ErrorAction Stop)}
foreach($item in @($python,"$web/node_modules/vite/bin/vite.js","$api/bin/Debug/net10.0/UniPass.Api.dll","$root/models/face/face_detection_yunet_2023mar.onnx","$root/models/face/face_recognition_sface_2021dec.onnx")){
    if(!(Test-Path -LiteralPath $item -PathType Leaf)){throw "Required local file missing. See LOCAL_STARTUP_GUIDE.md for $item"}
}
if([Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners().Port | Where-Object {$_ -in 5001,$WebPort,5186}){throw "Port 5001, $WebPort or 5186 is already occupied. No processes were stopped."}
$check=@'
SET NOCOUNT ON;
IF LOWER(CONVERT(nvarchar(256),SERVERPROPERTY('MachineName')))<>LOWER(HOST_NAME()) OR SERVERPROPERTY('InstanceName')<>'SQLEXPRESS'
 OR DB_NAME() COLLATE Latin1_General_100_BIN2<>N'UniPassFrontendTest'
 OR NOT EXISTS(SELECT * FROM __EFMigrationsHistory WHERE MigrationId='20261214184554_CampusLinks')
 OR NOT EXISTS(SELECT * FROM __EFMigrationsHistory WHERE MigrationId='20261225191056_InvitationDispatch')
 OR (SELECT COUNT(*) FROM __EFMigrationsHistory)<>8 THROW 50001,'Review test target and migrations',1;
SELECT DB_NAME() AS IsolatedCatalog;
'@
& sqlcmd -b -S '.\SQLEXPRESS' -E -C -W -d UniPassFrontendTest -Q $check
if($LASTEXITCODE){throw 'Test database check failed. This script never migrates or seeds.'}

$stopSignal=$null
$ownedJob=$null
$marker=$null
$logPath=$null
if($IsWindows -and !('UniPass.Local.ChildJob' -as [type])){
    Add-Type -Path (Join-Path $root 'tools/UniPassChildJob.cs')
}
function Save-UniPassState([string]$description){
    if($logPath){
        try { Add-Content -LiteralPath $logPath -Value "$(Get-Date -Format o) $description" -ErrorAction Stop }
        catch { Write-Warning 'Local launcher status unavailable.' }
    }
}
function Test-UniPassChildren {
    foreach($c in $children){
        if($c.HasExited){
            $index=$children.IndexOf($c)
            $label=@('verifier','API','web')[$index]
            throw "UniPass $label exited with code $($c.ExitCode). Check free space and dependencies before restarting."
        }
    }
}
$children=[Collections.Generic.List[Diagnostics.Process]]::new()
if($Mobile){
    if([Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners().Port -contains 5443){throw 'Mobile HTTPS port in use.'}
    if($BindAddress.ToString() -eq '127.0.0.1'){$PhoneAddress=$BindAddress}
    else{
        $privatePattern='^(10[.]|192[.]168[.]|172[.](1[6-9]|2[0-9]|3[01])[.])'
        if(!$PhoneAddress -or $BindAddress.ToString() -notmatch $privatePattern -or $PhoneAddress.ToString() -notmatch $privatePattern){throw 'Specify private IPv4 addresses for both devices.'}
        $nic=Get-NetIPAddress -IPAddress $BindAddress.ToString() -AddressFamily IPv4
        if((Get-NetConnectionProfile -InterfaceIndex $nic.InterfaceIndex).NetworkCategory -notin 'Private','DomainAuthenticated'){throw 'Use a trusted private network. Public profiles are refused.'}
    }
}
function Start-UniPassChild([string]$program,[string]$folder,[string[]]$arguments,[hashtable]$settings){
    $info=[Diagnostics.ProcessStartInfo]::new($program)
    $info.UseShellExecute=$false
    $info.CreateNoWindow=$true
    $info.WorkingDirectory=$folder
    foreach($arg in $arguments){$info.ArgumentList.Add($arg)}
    foreach($name in @($info.Environment.Keys)){
        if($name -match '^(UniPassMobile__|Demo__|FaceService__|UNIPASS_|ConnectionStrings__|DOTNET_URLS|ASPNETCORE_URLS|Kestrel__|ASPNETCORE_Kestrel__|ASPNETCORE_HOSTINGSTARTUPASSEMBLIES)'){[void]$info.Environment.Remove($name)}
    }
    foreach($name in $settings.Keys){$info.Environment[$name]=[string]$settings[$name]}
    $child=[Diagnostics.Process]::Start($info)
    $children.Add($child)
    if($ownedJob){$ownedJob.Track($child)}
}
function Wait-UniPassEndpoint([string]$url,[string]$status,[hashtable]$headers=@{}){
    for($try=0;$try -lt 60;$try++){
        Test-UniPassChildren
        try{
            $reply=Invoke-RestMethod -Uri $url -Headers $headers -NoProxy -MaximumRedirection 0 -TimeoutSec 3
            if($reply.status -eq $status){Write-Host "$url · $status";return}
        }catch{}
        Start-Sleep -Milliseconds 500
    }
    throw "Readiness failed for $url"
}
$secret=[Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
$settings=@{ASPNETCORE_ENVIRONMENT='Development';DOTNET_ENVIRONMENT='Development';ConnectionStrings__UniPass=$connection;FaceService__ApiKey=$secret;FaceService__Port=5001;Demo__Enabled=$Station.IsPresent;Logging__LogLevel__Default='Warning'}
if($Station){
    foreach($id in 'ReaderId','CameraId','ClerkId'){
        $settings["Demo__$id"]=if($PSBoundParameters.ContainsKey($id)){$PSBoundParameters[$id]}else{''}
    }
    $settings.Demo__MinimumSimilarity=if($PSBoundParameters.ContainsKey('Threshold')){$Threshold.ToString([Globalization.CultureInfo]::InvariantCulture)}else{''}
}
try{
    $created=$false
    $stopSignal=[Threading.EventWaitHandle]::new($false,[Threading.EventResetMode]::ManualReset,'Local\UniPassPortalStop-v1',[ref]$created)
    if(!$created){throw 'A UniPass launcher is already active.'}
    if($IsWindows){$ownedJob=[UniPass.Local.ChildJob]::new()}
    if($Mobile){
        $folder=Join-Path $env:LOCALAPPDATA 'UniPass/Mobile'
        $logPath=Join-Path $folder 'launcher-status.log'
        $available=[math]::Round((Get-PSDrive C).Free/1GB,2)
        Save-UniPassState "mobile start · disk C $available GiB"
        if($available -lt 3){Write-Warning "Only $available GiB free on C. Keep build tools and large caches on D."}
        $settings.UniPassMobile__LocalStatus='true'
        $settings.UniPassMobile__Certificate=& "$root/tools/MobileCertificate.ps1" -Address $BindAddress
        $settings.UniPassMobile__Address=$BindAddress.ToString()
        $settings.UniPassMobile__Peer=$PhoneAddress.ToString()
    }
    Start-UniPassChild $python $face @('-m','waitress','--listen=127.0.0.1:5001','--call','app:create_app') @{UNIPASS_FACE_SERVICE_KEY=$secret}
    Wait-UniPassEndpoint "$private/health" 'healthy' @{'X-UniPass-Service-Key'=$secret}
    Start-UniPassChild 'dotnet' $api @('bin/Debug/net10.0/UniPass.Api.dll','--urls',$origin,('--ConnectionStrings:UniPass='+$connection)) $settings
    Wait-UniPassEndpoint "$origin/api/health/live" 'alive'
    Wait-UniPassEndpoint "$origin/api/health/ready" 'ready'
    $vite=@('node_modules/vite/bin/vite.js')
    if($BuiltUI){$vite+='preview'}
    $vite+=@('--host','127.0.0.1','--port',[string]$WebPort,'--strictPort')
    Start-UniPassChild 'node' $web $vite @{UNIPASS_API_ORIGIN=$origin}
    Wait-UniPassEndpoint "$ui/api/health/ready" 'ready'
    if((Invoke-WebRequest -Uri $ui -NoProxy).StatusCode -ne 200){throw 'Frontend unreachable.'}
    Write-Host "Portal $ui · API $origin · private verifier $private"
    if($Station){
        if((Invoke-WebRequest -Uri "$origin/station.html" -NoProxy).StatusCode -ne 200){throw 'Station unreachable.'}
        Write-Host "Demo reader $origin/station.html#reader · camera $origin/station.html"
        Write-Host 'Use separate clean browser profiles. Devices, authorized consent and a configured threshold are required to record a mark.'
    }
    if($Mobile){
        $service="https://$($BindAddress.ToString()):5443"
        $anchor=[Security.Cryptography.X509Certificates.X509Certificate2]::new((Join-Path $env:LOCALAPPDATA 'UniPass/Mobile/unipass-dev.cer'))
        $sockets=[Net.Http.SocketsHttpHandler]::new()
        $sockets.UseProxy=$false
        $sockets.AllowAutoRedirect=$false
        $policy=[Security.Cryptography.X509Certificates.X509ChainPolicy]::new()
        $policy.TrustMode='CustomRootTrust'
        [void]$policy.CustomTrustStore.Add($anchor)
        $policy.RevocationMode='NoCheck'
        $sockets.SslOptions.CertificateChainPolicy=$policy
        $client=[Net.Http.HttpClient]::new($sockets)
        try{
            if(($client.GetStringAsync("$service/api/health/ready").GetAwaiter().GetResult()|ConvertFrom-Json).status -ne 'ready'){throw 'Mobile HTTPS check failed'}
            $marker=Join-Path $folder 'active-endpoint.txt'
            Set-Content -LiteralPath $marker -Value "$BindAddress $PhoneAddress $($children[1].Id)"
            Save-UniPassState "mobile ready · $BindAddress · approved device $PhoneAddress"
            Write-Host "$service · trusted mobile HTTPS ready"
            if([ipaddress]::IsLoopback($BindAddress)){
                Write-Host 'Android emulator · enter 10.0.2.2 in UniPass. HTTPS https://10.0.2.2:5443'
            }else{
                Write-Host "UniPass app · enter $BindAddress on the approved phone $PhoneAddress. HTTPS $service"
            }
        }finally{$client.Dispose();$anchor.Dispose()}
    }
    if(!$Smoke){
        Write-Host 'Press Ctrl+C here to stop the three child processes.'
        while($true){
            Test-UniPassChildren
            if($stopSignal.WaitOne(1000)){Save-UniPassState 'stop requested';return}
        }
    }
}catch{
    $detail=if($_.Exception.Message -match '^UniPass (verifier|API|web) exited with code -?[0-9]+[.]'){ $Matches[0] }else{$_.Exception.GetType().Name}
    Save-UniPassState "launch or service error · $detail"
    throw
}finally{
    if($marker -and (Test-Path $marker)){Clear-Content -LiteralPath $marker -ErrorAction SilentlyContinue}
    if($ownedJob){$ownedJob.Dispose()}
    for($i=$children.Count-1;$i -ge 0;$i--){
        $child=$children[$i]
        if($ownedJob -and !$child.HasExited){[void]$child.WaitForExit(3000)}
        if(!$child.HasExited){
            try{$child.Kill($true)}catch [InvalidOperationException]{if(!$child.HasExited){throw}}
            [void]$child.WaitForExit(10000)
        }
        $child.Dispose()
    }
    Save-UniPassState 'launcher closed'
    if($stopSignal){$stopSignal.Dispose()}
    $secret=$null
    $settings.Clear()
    Write-Host 'UniPass child processes stopped.'
}
