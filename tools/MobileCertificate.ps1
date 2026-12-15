#requires -Version 7.0
[CmdletBinding()]
param([Parameter(Mandatory)][ipaddress]$Address,[switch]$Initialize)
$ErrorActionPreference='Stop'
if(!$Initialize -and [IO.Path]::GetFileName($MyInvocation.ScriptName) -notin 'Start-UniPass.ps1','Test-UniPassMobile.ps1'){throw 'Use Start-UniPass.ps1 -Mobile.'}
$private=Join-Path $env:LOCALAPPDATA 'UniPass/Mobile'
[void][IO.Directory]::CreateDirectory($private)
$rootFile=Join-Path $private 'local-issuer.dpapi'
$public=Join-Path $private 'unipass-dev.cer'
$begin=[DateTimeOffset]::UtcNow.AddMinutes(-5)
function New-UniPassRequest([string]$label){
    $rsa=[Security.Cryptography.RSA]::Create(3072)
    $script:leafKey=$rsa
    [Security.Cryptography.X509Certificates.CertificateRequest]::new("CN=$label",$rsa,[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)
}
$binary=[Security.Cryptography.X509Certificates.X509ContentType]::Pfx
$scope=[Security.Cryptography.DataProtectionScope]::CurrentUser
if(!(Test-Path $rootFile)){
    if(!$Initialize){throw 'Run the Android debug build first to initialize the private development issuer.'}
    $r=New-UniPassRequest 'UniPass local development'
    $r.CertificateExtensions.Add([Security.Cryptography.X509Certificates.X509BasicConstraintsExtension]::new($true,$true,0,$true))
    $r.CertificateExtensions.Add([Security.Cryptography.X509Certificates.X509KeyUsageExtension]::new([Security.Cryptography.X509Certificates.X509KeyUsageFlags]::KeyCertSign,$true))
    $ca=$r.CreateSelfSigned($begin,$begin.AddYears(2))
    $bytes=$ca.Export($binary)
    [IO.File]::WriteAllBytes($rootFile,[Security.Cryptography.ProtectedData]::Protect($bytes,$null,$scope))
    [Array]::Clear($bytes)
}else{
    $bytes=[Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes($rootFile),$null,$scope)
    $ca=[Security.Cryptography.X509Certificates.X509Certificate2]::new($bytes,[string]::Empty,[Security.Cryptography.X509Certificates.X509KeyStorageFlags]::EphemeralKeySet)
    [Array]::Clear($bytes)
}
[IO.File]::WriteAllBytes($public,$ca.RawData)
if($Initialize){$ca.Dispose();return}
$leaf=New-UniPassRequest 'UniPass local endpoint'
$names=[Security.Cryptography.X509Certificates.SubjectAlternativeNameBuilder]::new()
$names.AddIpAddress($Address)
if([ipaddress]::IsLoopback($Address)){$names.AddIpAddress([ipaddress]'10.0.2.2')}
$leaf.CertificateExtensions.Add($names.Build())
$leaf.CertificateExtensions.Add([Security.Cryptography.X509Certificates.X509BasicConstraintsExtension]::new($false,$false,0,$true))
$eku=[Security.Cryptography.OidCollection]::new()
[void]$eku.Add([Security.Cryptography.Oid]::new('1.3.6.1.5.5.7.3.1'))
$leaf.CertificateExtensions.Add([Security.Cryptography.X509Certificates.X509EnhancedKeyUsageExtension]::new($eku,$true))
$cert=$leaf.Create($ca,$begin,$begin.AddDays(7),[Security.Cryptography.RandomNumberGenerator]::GetBytes(16))
$signed=[Security.Cryptography.X509Certificates.RSACertificateExtensions]::CopyWithPrivateKey($cert,$script:leafKey)
$result=[Convert]::ToBase64String($signed.Export($binary))
$ca.Dispose()
$signed.Dispose()
$cert.Dispose()
$script:leafKey.Dispose()
$result
