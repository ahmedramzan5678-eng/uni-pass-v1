#requires -Version 7.0
try{$event=[Threading.EventWaitHandle]::OpenExisting('Local\UniPassPortalStop-v1')}
catch [Threading.WaitHandleCannotBeOpenedException]{Write-Host 'No UniPass launcher is running in this Windows session.';return}
try{[void]$event.Set();Write-Host 'Shutdown requested. Wait for the launcher to confirm.'}finally{$event.Dispose()}
