$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$dir=Join-Path $env:TEMP ('unipass-test-'+[guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($dir)
javac -d $dir app/src/main/java/com/unipass/app/Endpoint.java EndpointTest.java
if($LASTEXITCODE){throw 'compile'}
java -cp $dir com.unipass.app.EndpointTest
if($LASTEXITCODE){throw 'endpoint test'}
