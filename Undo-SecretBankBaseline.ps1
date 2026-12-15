<#
.SYNOPSIS
    Restores the settings Set-SecretBankBaseline.ps1 changed, from the backup folder that run saved.
.DESCRIPTION
    Reads backup.json and puts back exactly what was there before: each registry value's previous data
    and type (or removes it if it was not there, and removes keys the baseline created once they are
    empty), the firewall profiles, the firewall rules it turned off, each network's category, Defender's
    PUA and network protection, the Print Spooler, and the Wi-Fi adapters.

    It does not turn SMB1 back on (it says how, if SMB1 was on before). It restores only backups made
    by this version of Set-SecretBankBaseline.ps1 (backup.json, format SecretBankBaseline/1).
.NOTES
    Run in an elevated 64-bit Windows PowerShell 5.1 window, from the repository folder, with the Bank
    account signed out.
#>
#Requires -RunAsAdministrator
#Requires -Version 5.1

# ============================================================================
# Copyright (c) 2026 Edwin West. Licensed under the MIT License (see LICENSE).
# AI-GENERATED CODE: This file was written by Claude (Anthropic).
# SecretBank is a project built with AI-generated code; see README.md.
# ============================================================================

[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param(
    # The folder Set-SecretBankBaseline.ps1 printed ("Backup saved: ...").
    [Parameter(Mandatory = $true)]
    [string] $BackupDirectory,

    # The Bank account's registry hive, if it has moved since the backup.
    [string] $BankHive
)

$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT' -or -not [Environment]::Is64BitProcess) {
    throw 'Run this script in 64-bit Windows PowerShell on Windows.'
}
Import-Module (Join-Path $PSScriptRoot 'SecretBankBaseline.psm1') -Force

$file = Join-Path $BackupDirectory 'backup.json'
if (-not (Test-Path -LiteralPath $file)) {
    throw "No backup.json in $BackupDirectory. This script restores only backups made by the current Set-SecretBankBaseline.ps1."
}
$backup = Get-Content -LiteralPath $file -Raw -Encoding UTF8 | ConvertFrom-Json
if ($backup.Format -ne 'SecretBankBaseline/1') {
    throw "Unknown backup format '$($backup.Format)'."
}
if ($backup.Computer -ne $env:COMPUTERNAME) {
    Write-Warning "This backup was made on $($backup.Computer), not $env:COMPUTERNAME."
}
$records = @($backup.Registry)
$needsBank = @($records | Where-Object { $_.Scope -eq 'Bank' }).Count -gt 0
if (-not $BankHive) { $BankHive = $backup.BankHive }

Write-Host "Restoring the settings saved on $($backup.CreatedUtc) (UTC) in $BackupDirectory."
if (-not $PSCmdlet.ShouldProcess($env:COMPUTERNAME, "Restore the settings saved in $BackupDirectory")) {
    return
}

$bankMounted = $false
try {
    if ($needsBank) {
        Mount-SecretBankHive -Path $BankHive
        $bankMounted = $true
    }

    Write-Host 'Registry values...'
    foreach ($r in $records) {
        if ($r.Existed) {
            Set-SecretBankValue -Scope $r.Scope -SubKey $r.SubKey -Name $r.Name -Value $r.Value -Kind $r.Kind
        } else {
            Remove-SecretBankValue -Scope $r.Scope -SubKey $r.SubKey -Name $r.Name
        }
    }
    # Remove keys the baseline created, deepest first, only if they are now empty.
    $created = @($records | Where-Object { -not $_.KeyExisted } | ForEach-Object { "$($_.Scope)|$($_.SubKey)" } | Select-Object -Unique |
        Sort-Object { $_.Length } -Descending)
    foreach ($entry in $created) {
        $scope, $subKey = $entry -split '\|', 2
        Remove-SecretBankKeyIfEmpty -Scope $scope -SubKey $subKey
    }

    if ($null -ne $backup.Defender) {
        Write-Host 'Defender...'
        Set-MpPreference -PUAProtection $backup.Defender.PUAProtection -EnableNetworkProtection $backup.Defender.EnableNetworkProtection
    }

    Write-Host 'Firewall...'
    foreach ($p in @($backup.FirewallProfiles)) {
        Set-NetFirewallProfile -Name $p.Name -Enabled $p.Enabled -DefaultInboundAction $p.DefaultInboundAction -LogBlocked $p.LogBlocked -LogMaxSizeKilobytes $p.LogMaxSizeKilobytes
    }
    foreach ($rule in @($backup.FirewallRules)) {
        if ($rule.Enabled -eq 'True') { Enable-NetFirewallRule -Name $rule.Name -ErrorAction SilentlyContinue }
    }
    foreach ($n in @($backup.NetworkCategories)) {
        if ($n.NetworkCategory -ne 'DomainAuthenticated' -and (Get-NetConnectionProfile -InterfaceIndex $n.InterfaceIndex -ErrorAction SilentlyContinue)) {
            Set-NetConnectionProfile -InterfaceIndex $n.InterfaceIndex -NetworkCategory $n.NetworkCategory
        }
    }

    if ($null -ne $backup.Spooler) {
        Write-Host 'Printing...'
        $mode = @{ Auto = 'Automatic'; Manual = 'Manual'; Disabled = 'Disabled' }[$backup.Spooler.StartMode]
        if ($mode) { Set-Service -Name Spooler -StartupType $mode }
        if ($backup.Spooler.State -eq 'Running') { Start-Service -Name Spooler }
    }

    foreach ($name in @($backup.WiFiDisabled)) {
        if ($name) {
            Write-Host "Wi-Fi adapter $name..."
            Enable-NetAdapter -Name $name -Confirm:$false
        }
    }
}
finally {
    if ($bankMounted) { [void](Dismount-SecretBankHive) }
}

if ($backup.Smb1State -eq 'Enabled') {
    Write-Warning 'SMB1 was on before the baseline and has been left off; it is an old, unsafe protocol. To turn it back on: Enable-WindowsOptionalFeature -Online -FeatureName SMB1Protocol'
}
Write-Host 'Done. Restart Windows, then check the settings.'
