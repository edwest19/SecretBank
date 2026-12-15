<#
.SYNOPSIS
    End-to-end check of Set-SecretBankBaseline.ps1 and Undo-SecretBankBaseline.ps1 on a disposable
    machine: -WhatIf changes nothing; a real run sets every setting; Undo restores the exact snapshot.
.DESCRIPTION
    CHANGES THIS COMPUTER'S SETTINGS. BaselineScriptTests runs it only on GitHub-hosted Windows runners,
    which are thrown away after each job. The Bank hive is a copy of the Default user's NTUSER.DAT.
    Exits non-zero on the first failure.
#>
# ============================================================================
# Copyright (c) 2026 Edwin West. Licensed under the MIT License (see LICENSE).
# AI-GENERATED CODE: This file was written by Claude (Anthropic).
# SecretBank is a project built with AI-generated code; see README.md.
# ============================================================================
#Requires -RunAsAdministrator
param([Parameter(Mandatory = $true)] [string] $RepoRoot, [Parameter(Mandatory = $true)] [string] $WorkDirectory)

$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $RepoRoot 'SecretBankBaseline.psm1') -Force
function Assert([bool] $Condition, [string] $Message) { if (-not $Condition) { throw "FAILED: $Message" } }

$hive = Join-Path $WorkDirectory 'NTUSER.DAT'
Copy-Item -LiteralPath (Join-Path $env:SystemDrive 'Users\Default\NTUSER.DAT') -Destination $hive -Force
(Get-Item -LiteralPath $hive -Force).Attributes = 'Normal'
$settings = @(Get-SecretBankRegistrySettings -DenyRemovableStorage)

function Get-State {
    Mount-SecretBankHive -Path $hive
    try {
        $registry = @($settings | ForEach-Object { $r = Get-SecretBankValueRecord -Setting $_; "$($r.Scope)|$($r.SubKey)|$($r.Name)|$($r.Existed)|$($r.Kind)|$($r.Value)" })
        $bankKeys = @('URLBlocklist', 'URLAllowlist', 'ExtensionInstallBlocklist', 'ExtensionInstallAllowlist') | ForEach-Object { "$_=" + (Test-Path "Registry::HKEY_USERS\$BankMount\Software\Policies\Microsoft\Edge\$_") }
    }
    finally { [void](Dismount-SecretBankHive) }
    $defender = $null
    try { $defender = Get-MpPreference | ForEach-Object { "PUA=$($_.PUAProtection) NP=$($_.EnableNetworkProtection)" } } catch { $defender = 'unavailable' }
    [ordered]@{
        Registry = $registry
        BankKeys = $bankKeys
        MachineEdgeLists = @('ExtensionInstallForcelist') | ForEach-Object { "$_=" + (Test-Path "HKLM:\SOFTWARE\Policies\Microsoft\Edge\$_") }
        Profiles = @(Get-NetFirewallProfile | Sort-Object Name | ForEach-Object { "$($_.Name) $($_.Enabled) $($_.DefaultInboundAction) $($_.LogBlocked) $($_.LogMaxSizeKilobytes)" })
        Rules = @(Get-NetFirewallRule -DisplayGroup $FirewallGroups -ErrorAction SilentlyContinue | Sort-Object Name | ForEach-Object { "$($_.Name) $($_.Enabled)" })
        Categories = @(Get-NetConnectionProfile | Sort-Object InterfaceIndex | ForEach-Object { "$($_.InterfaceIndex) $($_.NetworkCategory)" })
        Defender = $defender
        Spooler = (Get-CimInstance Win32_Service -Filter "Name='Spooler'" | ForEach-Object { "$($_.StartMode) $($_.State)" })
    }
}
function ConvertTo-StateText($State) { $State | ConvertTo-Json -Depth 4 }

$set = Join-Path $RepoRoot 'Set-SecretBankBaseline.ps1'
$undo = Join-Path $RepoRoot 'Undo-SecretBankBaseline.ps1'
$before = ConvertTo-StateText (Get-State)
Write-Output "State before:`n$before"

# 1. -WhatIf changes nothing and writes no backup.
$whatIfBackup = Join-Path $WorkDirectory 'whatif-backup'
& $set -BankHive $hive -DisablePrinting -DenyRemovableStorage -DisableWiFi -BackupDirectory $whatIfBackup -WhatIf | Out-Null
Assert (-not (Test-Path $whatIfBackup)) '-WhatIf created a backup folder'
Assert ((ConvertTo-StateText (Get-State)) -eq $before) '-WhatIf changed settings'

# 2. A real run sets everything.
$backupDir = Join-Path $WorkDirectory 'backup'
& $set -BankHive $hive -DisablePrinting -DenyRemovableStorage -DisableWiFi -BackupDirectory $backupDir -Confirm:$false
Assert (Test-Path (Join-Path $backupDir 'backup.json')) 'backup.json written'
Assert (Test-Path (Join-Path $backupDir 'firewall.wfw')) 'firewall.wfw written'
Mount-SecretBankHive -Path $hive
try {
    foreach ($s in $settings) {
        $r = Get-SecretBankValueRecord -Setting $s
        Assert ($r.Existed -and [string]$r.Value -eq [string]$s.Value -and $r.Kind -eq $s.Kind) "after apply: $($s.Scope) $($s.SubKey) $($s.Name) = $($r.Value) ($($r.Kind)), expected $($s.Value) ($($s.Kind))"
    }
}
finally { [void](Dismount-SecretBankHive) }
foreach ($p in Get-NetFirewallProfile) {
    Assert ($p.Enabled -eq 'True' -and $p.DefaultInboundAction -eq 'Block' -and $p.LogBlocked -eq 'True') "after apply: firewall profile $($p.Name)"
}
Assert (@(Get-NetFirewallRule -DisplayGroup $FirewallGroups -ErrorAction SilentlyContinue | Where-Object Enabled -eq 'True').Count -eq 0) 'after apply: sharing/discovery/Remote Desktop rules off'
Assert (@(Get-NetConnectionProfile | Where-Object { $_.NetworkCategory -ne 'Public' -and $_.NetworkCategory -ne 'DomainAuthenticated' }).Count -eq 0) 'after apply: networks Public'
$spooler = Get-CimInstance Win32_Service -Filter "Name='Spooler'"
Assert ($spooler.StartMode -eq 'Disabled' -and $spooler.State -eq 'Stopped') 'after apply: spooler disabled and stopped'
Assert (-not (Test-Path "Registry::HKEY_USERS\$BankMount")) 'after apply: Bank hive unloaded'

# 3. A second run refuses an existing backup folder.
$refused = $false
try { & $set -BankHive $hive -BackupDirectory $backupDir -Confirm:$false } catch { $refused = $_.Exception.Message -like '*already exists*' }
Assert $refused 'a second run into the same backup folder was refused'

# 4. Undo restores the exact snapshot.
& $undo -BackupDirectory $backupDir -BankHive $hive -Confirm:$false
$after = ConvertTo-StateText (Get-State)
if ($after -ne $before) {
    Write-Output "State after undo:`n$after"
    throw 'FAILED: Undo did not restore the state from before the baseline.'
}
Write-Output 'Baseline apply/undo checks passed.'
