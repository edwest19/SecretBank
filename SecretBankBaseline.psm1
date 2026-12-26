# ============================================================================
# Copyright (c) 2026 Edwin West. Licensed under the MIT License (see LICENSE).
# AI-GENERATED CODE: This file was written by Claude (Anthropic).
# SecretBank is a project built with AI-generated code; see README.md.
# ============================================================================
#
# Shared by Set-SecretBankBaseline.ps1 and Undo-SecretBankBaseline.ps1.
# Defines every setting the baseline changes (README sections 2 and 3), records the previous
# value of each one, and restores them. Uses the .NET registry API so handles close before
# the Bank account's hive is unloaded. Changes nothing when imported.

Set-StrictMode -Version 2.0

# Where the Bank account's registry hive is mounted while the scripts run.
$script:BankMount = 'SecretBankBank'

# Bitwarden's Edge Add-ons ID and update URL (https://bitwarden.com/help/deploy-browser-extensions-with-intune/).
$script:BitwardenId = 'jbkfoedolllekgbhcbcoahefnbanhhlh'
$script:BitwardenForce = 'jbkfoedolllekgbhcbcoahefnbanhhlh;https://edge.microsoft.com/extensionwebstorebase/v1/crx'

# The Bank account's Edge allowlist (README step 3.3c).
$script:BankAllowlist = @('chase.com', 'schwab.com', 'paypal.com', 'americanexpress.com', 'bitwarden.com', 'microsoftedge.microsoft.com', 'edge://*', 'google.com/recaptcha', 'gstatic.com/recaptcha', 'paypalobjects.com', 'hcaptcha.com', 'arkoselabs.com', 'recaptcha.net')

# Firewall rule groups turned off (README step 7d). English Windows display names.
$script:FirewallGroups = @('File and Printer Sharing', 'Network Discovery', 'Remote Desktop')

function Get-SecretBankRegistrySettings {
    <#
    .SYNOPSIS
        Every registry value the baseline sets: Scope (Machine or Bank), SubKey, Name, Value, Kind.
    #>
    param([switch] $DenyRemovableStorage, [switch] $SkipBankEdge)

    $system = 'SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System'
    $edge = 'SOFTWARE\Policies\Microsoft\Edge'
    $bankEdge = 'Software\Policies\Microsoft\Edge'
    $list = New-Object System.Collections.Generic.List[object]
    function Add([string] $Scope, [string] $SubKey, [string] $Name, $Value, [string] $Kind) {
        $list.Add([pscustomobject]@{ Scope = $Scope; SubKey = $SubKey; Name = $Name; Value = $Value; Kind = $Kind })
    }

    # Step 2: UAC asks for the administrator's password on the secure desktop.
    Add Machine $system EnableLUA 1 DWord
    Add Machine $system ConsentPromptBehaviorAdmin 1 DWord
    Add Machine $system ConsentPromptBehaviorUser 1 DWord
    Add Machine $system PromptOnSecureDesktop 1 DWord
    # Step 3: lock after 10 minutes.
    Add Machine $system InactivityTimeoutSecs 600 DWord
    # Step 8a: Remote Desktop and Remote Assistance off.
    Add Machine 'SYSTEM\CurrentControlSet\Control\Terminal Server' fDenyTSConnections 1 DWord
    Add Machine 'SYSTEM\CurrentControlSet\Control\Remote Assistance' fAllowToGetHelp 0 DWord
    # Step 11 (optional): USB drives off.
    if ($DenyRemovableStorage) {
        Add Machine 'SOFTWARE\Policies\Microsoft\Windows\RemovableStorageDevices' Deny_All 1 DWord
    }
    # Step 3.2: Bitwarden in every account; Edge password saving off.
    Add Machine "$edge\ExtensionInstallForcelist" '1' $script:BitwardenForce String
    Add Machine $edge PasswordManagerEnabled 0 DWord

    if (-not $SkipBankEdge) {
        # Step 3.3: the Bank account's Edge lock, as user policies in its own hive.
        Add Bank "$bankEdge\URLBlocklist" '1' '*' String
        for ($i = 0; $i -lt $script:BankAllowlist.Count; $i++) {
            Add Bank "$bankEdge\URLAllowlist" ([string]($i + 1)) $script:BankAllowlist[$i] String
        }
        Add Bank "$bankEdge\ExtensionInstallBlocklist" '1' '*' String
        Add Bank "$bankEdge\ExtensionInstallAllowlist" '1' $script:BitwardenId String
        Add Bank $bankEdge DeveloperToolsAvailability 2 DWord
        Add Bank $bankEdge BrowserSignin 0 DWord
        Add Bank $bankEdge DownloadRestrictions 1 DWord
    }

    return $list.ToArray()
}

function Get-SecretBankRootKey {
    param([Parameter(Mandatory)] [ValidateSet('Machine', 'Bank')] [string] $Scope)
    if ($Scope -eq 'Machine') { return [Microsoft.Win32.Registry]::LocalMachine }
    return [Microsoft.Win32.Registry]::Users
}

function Get-SecretBankFullSubKey {
    param([string] $Scope, [string] $SubKey)
    if ($Scope -eq 'Bank') { return "$script:BankMount\$SubKey" }
    return $SubKey
}

function Get-SecretBankValueRecord {
    <#
    .SYNOPSIS
        Reads one registry value's current state: whether its key and value exist, its kind and data.
    #>
    param([Parameter(Mandatory)] $Setting)
    $root = Get-SecretBankRootKey $Setting.Scope
    $key = $root.OpenSubKey((Get-SecretBankFullSubKey $Setting.Scope $Setting.SubKey), $false)
    try {
        $record = [ordered]@{
            Scope = $Setting.Scope; SubKey = $Setting.SubKey; Name = $Setting.Name
            KeyExisted = ($null -ne $key); Existed = $false; Kind = $null; Value = $null
        }
        if ($null -ne $key -and ($key.GetValueNames() -contains $Setting.Name)) {
            $record.Existed = $true
            $record.Kind = [string]$key.GetValueKind($Setting.Name)
            $record.Value = $key.GetValue($Setting.Name, $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
        }
        return [pscustomobject]$record
    }
    finally {
        if ($null -ne $key) { $key.Dispose() }
    }
}

function Set-SecretBankValue {
    <#
    .SYNOPSIS
        Writes one registry value, creating its key only if it is missing.
    #>
    param([Parameter(Mandatory)] [string] $Scope, [Parameter(Mandatory)] [string] $SubKey,
          [Parameter(Mandatory)] [string] $Name, [Parameter(Mandatory)] [AllowEmptyString()] $Value,
          [Parameter(Mandatory)] [string] $Kind)
    $root = Get-SecretBankRootKey $Scope
    $key = $root.CreateSubKey((Get-SecretBankFullSubKey $Scope $SubKey))
    try {
        $data = $Value
        if ($Kind -eq 'DWord') { $data = [int]$Value }
        elseif ($Kind -eq 'QWord') { $data = [long]$Value }
        elseif ($Kind -eq 'MultiString') { $data = [string[]]@($Value) }
        $key.SetValue($Name, $data, [Microsoft.Win32.RegistryValueKind]$Kind)
    }
    finally {
        $key.Dispose()
    }
}

function Remove-SecretBankValue {
    param([Parameter(Mandatory)] [string] $Scope, [Parameter(Mandatory)] [string] $SubKey, [Parameter(Mandatory)] [string] $Name)
    $root = Get-SecretBankRootKey $Scope
    $key = $root.OpenSubKey((Get-SecretBankFullSubKey $Scope $SubKey), $true)
    if ($null -eq $key) { return }
    try { $key.DeleteValue($Name, $false) } finally { $key.Dispose() }
}

function Remove-SecretBankKeyIfEmpty {
    <#
    .SYNOPSIS
        Deletes a key the baseline created, but only if it now holds no values and no subkeys.
    #>
    param([Parameter(Mandatory)] [string] $Scope, [Parameter(Mandatory)] [string] $SubKey)
    $root = Get-SecretBankRootKey $Scope
    $full = Get-SecretBankFullSubKey $Scope $SubKey
    $key = $root.OpenSubKey($full, $false)
    if ($null -eq $key) { return }
    $empty = $false
    try { $empty = ($key.ValueCount -eq 0 -and $key.SubKeyCount -eq 0) } finally { $key.Dispose() }
    if ($empty) { $root.DeleteSubKey($full, $false) }
}

function Get-SecretBankListConflicts {
    <#
    .SYNOPSIS
        Names of values in the baseline's list keys (URL and extension lists) that differ from what
        the baseline would write. The scripts refuse to run when there are any, rather than mix lists.
    #>
    param([Parameter(Mandatory)] [object[]] $Settings)
    $conflicts = New-Object System.Collections.Generic.List[string]
    $listKeys = $Settings | Where-Object { $_.Name -match '^\d+$' } | Group-Object Scope, SubKey
    foreach ($group in $listKeys) {
        $first = $group.Group[0]
        $root = Get-SecretBankRootKey $first.Scope
        $key = $root.OpenSubKey((Get-SecretBankFullSubKey $first.Scope $first.SubKey), $false)
        if ($null -eq $key) { continue }
        try {
            foreach ($name in $key.GetValueNames()) {
                $expected = $group.Group | Where-Object { $_.Name -eq $name }
                if ($null -eq $expected -or [string]$key.GetValue($name) -cne [string]$expected.Value) {
                    $conflicts.Add("$($first.Scope) $($first.SubKey) value '$name'")
                }
            }
        }
        finally { $key.Dispose() }
    }
    return $conflicts.ToArray()
}

function Test-SecretBankMachineEdgeLock {
    <#
    .SYNOPSIS
        True if a machine-wide Edge URL list exists (for example from the earlier baseline script),
        which would lock Edge for every account and defeat the Bank-only design.
    #>
    foreach ($sub in 'SOFTWARE\Policies\Microsoft\Edge\URLBlocklist', 'SOFTWARE\Policies\Microsoft\Edge\URLAllowlist') {
        $key = [Microsoft.Win32.Registry]::LocalMachine.OpenSubKey($sub, $false)
        if ($null -ne $key) {
            $count = $key.ValueCount
            $key.Dispose()
            if ($count -gt 0) { return $true }
        }
    }
    return $false
}

function Mount-SecretBankHive {
    param([Parameter(Mandatory)] [string] $Path)
    if (Test-Path -LiteralPath "Registry::HKEY_USERS\$script:BankMount") {
        throw "HKEY_USERS\$script:BankMount is already loaded. Run: reg unload HKU\$script:BankMount"
    }
    if (-not (Test-Path -LiteralPath $Path)) {
        throw "The Bank account's registry hive was not found: $Path. Sign in to the Bank account once, sign out, and try again (README step 3.1)."
    }
    $output = & reg.exe load "HKU\$script:BankMount" $Path 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "Could not load $Path ($output). If the Bank account is signed in, restart Windows, sign in as the administrator, and try again."
    }
}

function Dismount-SecretBankHive {
    [gc]::Collect()
    [gc]::WaitForPendingFinalizers()
    $output = & reg.exe unload "HKU\$script:BankMount" 2>&1
    if ($LASTEXITCODE -ne 0) {
        Write-Warning "Could not unload HKU\$script:BankMount ($output). Do NOT sign in to the Bank account. Close this window, open a new elevated Windows PowerShell, and run: reg unload HKU\$script:BankMount"
        return $false
    }
    return $true
}

Export-ModuleMember -Function * -Variable BankMount, BitwardenId, BitwardenForce, BankAllowlist, FirewallGroups
