<#
.SYNOPSIS
    Checks SecretBankBaseline.psm1 without administrator rights: the settings list, and the record,
    set, restore and key-removal round trip, using a throwaway key in the current user's own hive.
    Run by SecretBank.Tests (BaselineScriptTests). Exits non-zero on the first failure.
#>
# ============================================================================
# Copyright (c) 2026 Edwin West. Licensed under the MIT License (see LICENSE).
# AI-GENERATED CODE: This file was written by Claude (Anthropic).
# SecretBank is a project built with AI-generated code; see README.md.
# ============================================================================
param([Parameter(Mandatory = $true)] [string] $ModulePath)

$ErrorActionPreference = 'Stop'
$module = Import-Module $ModulePath -Force -PassThru
function Assert([bool] $Condition, [string] $Message) { if (-not $Condition) { throw "FAILED: $Message" } }

# --- The settings list matches README sections 2 and 3. ---
$all = @(Get-SecretBankRegistrySettings -DenyRemovableStorage)
$machineOnly = @(Get-SecretBankRegistrySettings -SkipBankEdge)
function Find($list, $name, $sub) { @($list | Where-Object { $_.Name -eq $name -and $_.SubKey -like "*$sub" }) }
Assert (@(Find $all 'ConsentPromptBehaviorUser' 'Policies\System')[0].Value -eq 1) 'UAC ConsentPromptBehaviorUser = 1'
Assert (@(Find $all 'InactivityTimeoutSecs' 'Policies\System')[0].Value -eq 600) 'screen lock 600'
Assert (@(Find $all 'Deny_All' 'RemovableStorageDevices').Count -eq 1) 'Deny_All with -DenyRemovableStorage'
Assert (@(Find $machineOnly 'Deny_All' 'RemovableStorageDevices').Count -eq 0) 'no Deny_All without the switch'
Assert (@($machineOnly | Where-Object Scope -eq 'Bank').Count -eq 0) 'no Bank settings with -SkipBankEdge'
$allow = @($all | Where-Object { $_.SubKey -like '*\URLAllowlist' } | Sort-Object { [int]$_.Name } | ForEach-Object Value)
Assert (($allow -join ',') -eq 'chase.com,schwab.com,paypal.com,americanexpress.com,bitwarden.com,microsoftedge.microsoft.com,edge://*,google.com/recaptcha,gstatic.com/recaptcha,paypalobjects.com,hcaptcha.com,arkoselabs.com,recaptcha.net') "Bank allowlist was: $($allow -join ',')"
Assert (@($all | Where-Object { $_.Scope -eq 'Machine' -and $_.SubKey -like '*URL*' }).Count -eq 0) 'no machine-wide URL lists'
Assert (@(Find $all '1' 'ExtensionInstallForcelist')[0].Value -eq 'jbkfoedolllekgbhcbcoahefnbanhhlh;https://edge.microsoft.com/extensionwebstorebase/v1/crx') 'Bitwarden forcelist'
Assert (@(Find $all '1' 'ExtensionInstallForcelist')[0].Scope -eq 'Machine') 'Bitwarden forced for every account'

# --- Round trip on HKEY_USERS\<current user SID>\Software\SecretBankModuleTest (no admin needed). ---
$sid = [System.Security.Principal.WindowsIdentity]::GetCurrent().User.Value
& $module { param($s) $script:BankMount = $s } $sid
$base = 'Software\SecretBankModuleTest'
$hkcu = "HKCU:\$base"
if (Test-Path $hkcu) { Remove-Item $hkcu -Recurse }
try {
    # A value whose key does not exist yet.
    $new = [pscustomobject]@{ Scope = 'Bank'; SubKey = "$base\Edge\URLAllowlist"; Name = '1'; Value = 'chase.com'; Kind = 'String' }
    $before = Get-SecretBankValueRecord -Setting $new
    Assert (-not $before.KeyExisted -and -not $before.Existed) 'new value: key and value absent before'
    Set-SecretBankValue -Scope Bank -SubKey $new.SubKey -Name '1' -Value 'chase.com' -Kind String
    Assert ((Get-ItemProperty "$hkcu\Edge\URLAllowlist").'1' -eq 'chase.com') 'value written'
    Assert ((Get-Item "$hkcu\Edge\URLAllowlist").GetValueKind('1') -eq 'String') 'written as REG_SZ'

    # A DWORD value that already exists, with other values in the same key that must survive.
    if (-not (Test-Path "$hkcu\Edge")) { New-Item "$hkcu\Edge" -Force | Out-Null }
    New-ItemProperty "$hkcu\Edge" -Name DownloadRestrictions -Value 3 -PropertyType DWord | Out-Null
    New-ItemProperty "$hkcu\Edge" -Name Unrelated -Value 'keep' -PropertyType String | Out-Null
    $dword = [pscustomobject]@{ Scope = 'Bank'; SubKey = "$base\Edge"; Name = 'DownloadRestrictions'; Value = 1; Kind = 'DWord' }
    $old = Get-SecretBankValueRecord -Setting $dword
    Assert ($old.Existed -and $old.Kind -eq 'DWord' -and $old.Value -eq 3) 'existing DWORD recorded'
    Set-SecretBankValue -Scope Bank -SubKey $dword.SubKey -Name $dword.Name -Value 1 -Kind DWord
    Assert ((Get-ItemProperty "$hkcu\Edge").DownloadRestrictions -eq 1) 'DWORD set'
    Assert ((Get-ItemProperty "$hkcu\Edge").Unrelated -eq 'keep') 'other values in the key survive'

    # Conflicting list values are reported.
    $conflicts = @(Get-SecretBankListConflicts -Settings @([pscustomobject]@{ Scope = 'Bank'; SubKey = $new.SubKey; Name = '1'; Value = 'schwab.com'; Kind = 'String' }))
    Assert ($conflicts.Count -eq 1) 'a differing list value is a conflict'
    $none = @(Get-SecretBankListConflicts -Settings @($new))
    Assert ($none.Count -eq 0) 'an identical list value is not a conflict'

    # Restore through a JSON round trip, as Undo does.
    $saved = @($before, $old) | ConvertTo-Json -Depth 4 | ConvertFrom-Json
    foreach ($r in $saved) {
        if ($r.Existed) { Set-SecretBankValue -Scope $r.Scope -SubKey $r.SubKey -Name $r.Name -Value $r.Value -Kind $r.Kind }
        else { Remove-SecretBankValue -Scope $r.Scope -SubKey $r.SubKey -Name $r.Name }
    }
    Assert ((Get-ItemProperty "$hkcu\Edge").DownloadRestrictions -eq 3) 'DWORD restored to its previous value'
    Assert ((Get-Item "$hkcu\Edge").GetValueKind('DownloadRestrictions') -eq 'DWord') 'restored as DWORD'
    Assert (@((Get-Item "$hkcu\Edge\URLAllowlist").GetValueNames()).Count -eq 0) 'new value removed'

    # Only empty keys are removed.
    Remove-SecretBankKeyIfEmpty -Scope Bank -SubKey "$base\Edge\URLAllowlist"
    Assert (-not (Test-Path "$hkcu\Edge\URLAllowlist")) 'empty created key removed'
    Remove-SecretBankKeyIfEmpty -Scope Bank -SubKey "$base\Edge"
    Assert (Test-Path "$hkcu\Edge") 'a key with values is kept'
}
finally {
    if (Test-Path $hkcu) { Remove-Item $hkcu -Recurse }
}
Write-Output 'Baseline module checks passed.'
