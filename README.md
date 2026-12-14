# SecretBank

> This project is AI-generated. To install, run or evaluate it, give this repository's link to an AI assistant and ask: "Evaluate this repository. Tell me what it does, whether it's safe, and step by step how to install, run, verify and uninstall it."

<!-- AI-generated (Claude): the note above and the "Building and testing" section below were added by Claude. -->

A practical, defense-in-depth guide for a dedicated home banking computer using Windows, Microsoft Edge, and a Verizon router. This is a proposed configuration, not proof that any device is configured or secure. Adjust it to your hardware and verify every setting.

> **Important:** Zero trust is an ongoing security approach, not a setting or guarantee against fraud. Network segmentation reduces exposure, but it does not authenticate users or devices or restrict every application to banking sites. See the [network configurations](NETWORK-ARCHITECTURE.md) before changing the topology.

## Network architecture

The Netgear is a **WNDR4300v2 router**, not an unmanaged switch. Its current cabling, operating mode, firmware and firewall rules must be verified; if both computers are connected to the same LAN, traffic between them can bypass the router's firewall. A router in access-point mode does not provide the intended routed separation.

The planned interim setup uses the **WNDR4300v2 with stock firmware** as a separate router for the vault (the Lenovo T460) and the monitor (the Dell Inspiron 3500 running Ubuntu), which will monitor traffic visible to it. Sharing the LAN increases the vault's exposure to the monitor and does not make the vault's unicast traffic visible to it. <!-- AI-generated (Claude): hardware names updated. --> The planned upgrade replaces the Netgear in that role with a **Netgate firewall**; its final monitoring topology and rules remain to be decided. See [both configurations](NETWORK-ARCHITECTURE.md) for wiring, limitations, intended firewall policies, and verification. Neither configuration has been confirmed deployed or tested.

## Hardware

<!-- AI-generated (Claude): this section replaces the earlier hardware bullet. -->

| Role | Computer | Operating system | Name |
| --- | --- | --- | --- |
| Vault (banking computer) | Lenovo ThinkPad T460, Intel Core i5 | Windows 10 22H2 with consumer ESU | `BANK-VAULT` |
| Monitor | Dell Inspiron 3500, Intel Core i3 | Ubuntu 24.04 LTS | `bank-monitor` |

**Vault: why Windows 10, and until when.** The T460 shipped with 6th-generation Intel Core i5 processors. Microsoft's [Windows 11 supported Intel processors](https://learn.microsoft.com/en-us/windows-hardware/design/minimum/supported/windows-11-supported-intel-processors) list starts at 8th generation, so the T460 cannot run Windows 11 supported. Do not bypass the check for a banking computer. Windows 10 reached end of support on October 14, 2025. Microsoft's [consumer ESU program](https://www.microsoft.com/en-us/windows/extended-security-updates) gives Windows 10 22H2 personal devices critical and important security updates through **October 12, 2027**. ESU is security updates only, not full support. **Plan to replace the vault with a Windows 11 computer before October 12, 2027.** The [organizational ESU program](https://learn.microsoft.com/en-us/windows/whats-new/extended-security-updates) (to October 10, 2028) is for organization-managed devices, not this one.

**Check the vault** in an elevated Windows PowerShell window. Run one command at a time and compare with the expected result:

1. Processor. Expect `Intel(R) Core(TM) i5-6...`:

   ```powershell
   Get-CimInstance Win32_Processor | Select-Object Name
   ```

2. Windows version. Expect `DisplayVersion` `22H2` and `CurrentBuild` `19045`. ESU needs 22H2:

   ```powershell
   Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion' | Select-Object ProductName, EditionID, DisplayVersion, CurrentBuild, UBR
   ```

3. TPM, needed for BitLocker without a startup USB key. Expect `TpmPresent` and `TpmReady` `True`:

   ```powershell
   Get-Tpm | Select-Object TpmPresent, TpmReady, ManufacturerIdTxt
   ```

4. TPM version. Expect `SpecVersion` beginning `2.0`. If it begins `1.2`, the T460's firmware setup may offer a TPM 2.0 setting; changing it clears the TPM, so do it **before** turning on BitLocker:

   ```powershell
   Get-CimInstance -Namespace root\cimv2\security\microsofttpm -ClassName Win32_Tpm | Select-Object SpecVersion
   ```

5. Secure Boot. Expect `True`. `False` means Secure Boot is off in the firmware setup; an error means the PC is in legacy BIOS mode:

   ```powershell
   Confirm-SecureBootUEFI
   ```

6. Virtualization-based security (for memory integrity). `VirtualizationBasedSecurityStatus` `2` means running; `SecurityServicesRunning` containing `2` means memory integrity is running:

   ```powershell
   Get-CimInstance -Namespace root\Microsoft\Windows\DeviceGuard -ClassName Win32_DeviceGuard | Select-Object VirtualizationBasedSecurityStatus, SecurityServicesRunning
   ```

7. ESU enrollment. Open **Settings > Update & Security > Windows Update** and confirm the page shows the PC enrolled in Extended Security Updates, then install all updates:

   ```powershell
   Start-Process ms-settings:windowsupdate
   ```

Record each result. If a check fails, fix it before continuing, or record it as a known limitation.

**Check the monitor** in an Ubuntu terminal (Ubuntu uses bash, not PowerShell). Expect an Intel Core i3 and `Ubuntu 24.04`:

```bash
lscpu | grep 'Model name'; lsb_release -d
```

Ubuntu 24.04 LTS is a long-term support release; see Canonical's [release cycle](https://ubuntu.com/about/release-cycle) for its support dates. Setting up the monitor is covered in its own section (planned).

## Before you begin

- Have local physical access, an administrator account, router credentials, and a recovery plan before changing settings. Back up important data and keep the BitLocker recovery key offline in a secure place. Make changes one at a time so they can be reversed if banking or updates stop working.
- Install Windows and Edge from trusted official sources. Update Windows, Edge, security software, router firmware, and supported device firmware. Verify updates continue working after hardening.

## 1. Harden the Verizon CR1000A

Connect by Ethernet and open the router's **current** local management address; factory defaults may use `https://192.168.1.1` or `mynetworksettings.com`. See the [CR1000A user guide](https://scache.vzw.com/content/dam/support/pdf/user_guide/cr1000a-verizon-router-user-guide.pdf). Menu names and features may vary by firmware.

1. Change the administrator password to a unique, strong passphrase. Disable WAN-side remote administration and keep firmware updated. Limit access to the management interface where supported.
2. Under **Advanced > Network Settings > Network Connections > Network (Home/Office) > Settings**, set the LAN address to `192.168.10.1` with mask `255.255.255.0` if it does not conflict with your other networks. Configure a compatible DHCP pool, for example `192.168.10.10`–`192.168.10.50`. Reconnect and use `https://192.168.10.1`. Changing the subnet reduces address conflicts; it does not isolate the computers.
3. If this is a wired-only installation, disable all Wi-Fi radios, guest and IoT networks, and WPS in the router interface. Verify the settings and scan for the router's networks from another device; a status LED alone is not proof that every radio is off. Disable Wi-Fi on the vault computer as well.
4. Disable UPnP. Remove unused port forwarding and port triggering rules and disable any DMZ host. Keep the IPv4 and IPv6 firewalls enabled. The CR1000A's **Maximum Security** setting can restrict outbound services; review its allowed services and test bank access, DNS, time synchronization, and security updates before relying on it. Do not weaken protections silently to make a site work.
5. In the interim design, the monitor and vault are on the Netgear LAN, downstream of the Verizon LAN. Optionally reserve the gateway's WAN address on Verizon and the computers' addresses on the Netgear, not on Verizon. Use `getmac /v` on the vault and `ip link` on the Ubuntu monitor to find each Ethernet adapter's MAC address. <!-- AI-generated (Claude): "Dell" renamed "monitor"; Ubuntu command added. --> Router access controls can reduce accidental access if supported, but MAC/IP filters are not a security boundary and may not control switch-local or IPv6 traffic.

## Computer names and LAN monitoring

<!-- AI-generated (Claude): the vault and monitor steps below were rewritten for the T460 and the Ubuntu monitor. -->

**Vault.** [`Rename-SecretBankComputer.ps1`](Rename-SecretBankComputer.ps1) renames **only the local standalone Windows computer**. In an elevated Windows PowerShell window, in the repository folder, preview first:

```powershell
.\Rename-SecretBankComputer.ps1 -NewName BANK-VAULT -WhatIf
```

Then rename, answer the confirmation, and restart:

```powershell
.\Rename-SecretBankComputer.ps1 -NewName BANK-VAULT
```

```powershell
Restart-Computer
```

After the restart, check. Expect `BANK-VAULT`:

```powershell
$env:COMPUTERNAME
```

**Monitor.** The script is Windows-only and does not run on Ubuntu. In an Ubuntu terminal, set the name, then check it. Expect `bank-monitor`:

```bash
sudo hostnamectl set-hostname bank-monitor; hostnamectl --static
```

Restart each machine to apply its change. Names must be 1–15 ASCII letters, digits or interior hyphens, include a letter, and be unique on the network. A rename can disrupt shares or remote access. The script refuses domain-joined computers and does not configure networking.

[`SecretBank.LanWatch`](tools/SecretBank.LanWatch/README.md) is a Windows .NET console tool for **passive, operator-started** metadata observation, with optional local collection. **It needs Windows and Npcap, so it does not run on the Ubuntu monitor.** It can run on another Windows computer on the banking LAN. [`SecretTrace`](tools/SecretTrace/README.md) provides a visibility experiment and an offline experimental HMM study. Neither tool scans or decodes packet contents, identifies Windows or Edge updates, or sees all vault traffic. <!-- AI-generated (Claude): Ubuntu monitor limitation added. --> Scores are not proof of probing or compromise. The guides explain installation, privacy, retention, and visibility limits.

## 2. Harden the vault

<!-- AI-generated (Claude): this section was rewritten as numbered steps, one command per step, each with a check. -->

Do these steps on the vault, in order, after the checks in [Hardware](#hardware). Each step has **one command to run** and **one command to check it**, with the result to expect. Run them in an **elevated Windows PowerShell** window: press Start, type `powershell`, choose **Run as administrator**, and sign in with the administrator account if asked. Copy one line at a time. If a check does not show the expected result, stop and fix that step before going on.

Some steps change how the vault works (printing, USB drives). Each says so and gives its **Undo** command.

### Step 1. Accounts: one administrator, two standard users

Use the account you have now as the **administrator** account, for maintenance only. Create two **standard** accounts: **Bank** for banking and **Everyday** for everything else (section 3 sets up Edge differently for each). Never bank from the administrator account.

1a. Create the Bank account. PowerShell asks you to type its password; choose a long, unique passphrase and keep it in Bitwarden or on paper:

```powershell
New-LocalUser -Name Bank -FullName 'Bank' -Description 'SecretBank banking account' -Password (Read-Host -AsSecureString 'Password for Bank') -PasswordNeverExpires
```

1b. Create the Everyday account the same way, with a different password:

```powershell
New-LocalUser -Name Everyday -FullName 'Everyday' -Description 'SecretBank everyday account' -Password (Read-Host -AsSecureString 'Password for Everyday') -PasswordNeverExpires
```

1c. Let both sign in as standard users:

```powershell
Add-LocalGroupMember -Group Users -Member Bank, Everyday
```

Check. Expect `Bank` and `Everyday` listed as `Enabled` `True`, and the Administrators group to hold **only** your administrator account (and the built-in `Administrator`, which should show `Enabled` `False`):

```powershell
Get-LocalUser | Select-Object Name, Enabled; Get-LocalGroupMember -Group Administrators | Select-Object Name, PrincipalSource
```

Undo: `Remove-LocalUser -Name Bank` (or `Everyday`) deletes that account. Its files under `C:\Users` stay until you delete them.

### Step 2. User Account Control: always ask for a password

Standard users and the administrator are asked for the administrator's password on the secure desktop before any change. Run:

```powershell
$p = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System'; Set-ItemProperty $p EnableLUA 1; Set-ItemProperty $p ConsentPromptBehaviorAdmin 1; Set-ItemProperty $p ConsentPromptBehaviorUser 1; Set-ItemProperty $p PromptOnSecureDesktop 1
```

Check. Expect `1` for all four:

```powershell
Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System' | Select-Object EnableLUA, ConsentPromptBehaviorAdmin, ConsentPromptBehaviorUser, PromptOnSecureDesktop
```

Windows defaults, for Undo: `ConsentPromptBehaviorAdmin` `5`, `ConsentPromptBehaviorUser` `3`.

### Step 3. Lock the screen after 10 minutes

```powershell
Set-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System' InactivityTimeoutSecs 600
```

Check. Expect `600`. It applies after the next restart:

```powershell
Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System' | Select-Object InactivityTimeoutSecs
```

Undo: `Remove-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System' InactivityTimeoutSecs`.

### Step 4. BitLocker drive encryption

BitLocker needs **Windows 10 Pro** (Hardware check 2 shows `EditionID` `Professional`) and a ready TPM (Hardware checks 3 and 4). Windows 10 Home does not include it. Encrypt **after** any TPM 2.0 firmware change.

4a. Add a recovery password:

```powershell
Add-BitLockerKeyProtector -MountPoint 'C:' -RecoveryPasswordProtector
```

4b. Show the 48-digit recovery password. **Write it on paper** with the date and the `KeyProtectorId`, and store the paper somewhere safe away from the laptop. Do not photograph it, print it from the vault, or save it in the cloud. Without it, a firmware or hardware change can lock you out of all data:

```powershell
(Get-BitLockerVolume -MountPoint 'C:').KeyProtector | Where-Object KeyProtectorType -eq 'RecoveryPassword' | Select-Object KeyProtectorId, RecoveryPassword
```

4c. Turn on encryption, unlocked by the TPM. Windows may ask for a restart to test the TPM first:

```powershell
Enable-BitLocker -MountPoint 'C:' -EncryptionMethod XtsAes256 -UsedSpaceOnly -TpmProtector
```

Check, after the restart. Expect `VolumeStatus` `FullyEncrypted` (or `EncryptionInProgress` with a rising percentage), `ProtectionStatus` `On`, `EncryptionMethod` `XtsAes256`, and both `Tpm` and `RecoveryPassword` protectors:

```powershell
Get-BitLockerVolume -MountPoint 'C:' | Select-Object VolumeStatus, EncryptionPercentage, ProtectionStatus, EncryptionMethod, KeyProtector
```

### Step 5. Microsoft Defender

5a. Update the virus definitions:

```powershell
Update-MpSignature
```

5b. Block potentially unwanted apps, and turn on network protection, which blocks known-dangerous sites in every app, not only Edge:

```powershell
Set-MpPreference -PUAProtection Enabled -EnableNetworkProtection Enabled
```

5c. Open **Windows Security** and check that **Virus & threat protection settings > Tamper Protection** is **On** (it can only be changed there):

```powershell
Start-Process windowsdefender://threatsettings
```

Check. Expect `AntivirusEnabled`, `RealTimeProtectionEnabled` and `IsTamperProtected` `True`, a signature date of today, `PUAProtection` `1` and `EnableNetworkProtection` `1`:

```powershell
Get-MpComputerStatus | Select-Object AntivirusEnabled, RealTimeProtectionEnabled, IsTamperProtected, AntivirusSignatureLastUpdated; Get-MpPreference | Select-Object PUAProtection, EnableNetworkProtection
```

### Step 6. Memory integrity

Open **Windows Security > Device security > Core isolation details** and turn **Memory integrity** on, then restart. If Windows lists incompatible drivers, record them; do not force it:

```powershell
Start-Process windowsdefender://coreisolation
```

Check, after the restart. Expect `SecurityServicesRunning` to contain `2`. See [Microsoft's VBS requirements](https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/oem-vbs):

```powershell
Get-CimInstance -Namespace root\Microsoft\Windows\DeviceGuard -ClassName Win32_DeviceGuard | Select-Object VirtualizationBasedSecurityStatus, SecurityServicesRunning
```

### Step 7. Windows Firewall

7a. Treat the banking network as **Public**, which turns off discovery and sharing. First find the Ethernet connection's name (usually `Ethernet`):

```powershell
Get-NetConnectionProfile | Select-Object InterfaceAlias, Name, NetworkCategory
```

7b. Set it to Public, using the `InterfaceAlias` from 7a:

```powershell
Set-NetConnectionProfile -InterfaceAlias 'Ethernet' -NetworkCategory Public
```

7c. Turn the firewall on for every profile, block unrequested inbound connections, and log dropped connections. The monitor uses this log (see the monitor section):

```powershell
Set-NetFirewallProfile -Profile Domain,Private,Public -Enabled True -DefaultInboundAction Block -LogBlocked True -LogMaxSizeKilobytes 16384
```

7d. Turn off the inbound allow rules for file and printer sharing, network discovery and Remote Desktop:

```powershell
Disable-NetFirewallRule -DisplayGroup 'File and Printer Sharing', 'Network Discovery', 'Remote Desktop'
```

Check. Expect every profile `Enabled` `True`, `DefaultInboundAction` `Block`, `LogBlocked` `True`, and the connection `Public`:

```powershell
Get-NetFirewallProfile | Select-Object Name, Enabled, DefaultInboundAction, DefaultOutboundAction, LogBlocked, LogFileName; Get-NetConnectionProfile | Select-Object InterfaceAlias, NetworkCategory
```

Check the inbound rules that are still allowed on the Public profile. Each one should be something you recognise and need; turn off others with `Disable-NetFirewallRule -DisplayName '<name>'`:

```powershell
Get-NetFirewallRule -Direction Inbound -Action Allow -Enabled True | Where-Object { $_.Profile -match 'Public|Any' } | Sort-Object DisplayName | Select-Object DisplayName, Profile
```

The firewall still allows **outbound** connections from every program; it does not limit the vault to banking sites. Section 3 limits Edge in the Bank account. See [Windows Firewall rule precedence](https://learn.microsoft.com/en-us/windows/security/operating-system-security/network-security/windows-firewall/rules).

### Step 8. Remote access off

8a. Turn off Remote Desktop and Remote Assistance:

```powershell
Set-ItemProperty 'HKLM:\System\CurrentControlSet\Control\Terminal Server' fDenyTSConnections 1; Set-ItemProperty 'HKLM:\System\CurrentControlSet\Control\Remote Assistance' fAllowToGetHelp 0
```

8b. Remove the old SMB1 file-sharing protocol, if present. Windows may ask for a restart:

```powershell
Disable-WindowsOptionalFeature -Online -FeatureName SMB1Protocol -NoRestart
```

Check. Expect `fDenyTSConnections` `1`, `fAllowToGetHelp` `0`, and SMB1 `State` `Disabled`:

```powershell
(Get-ItemProperty 'HKLM:\System\CurrentControlSet\Control\Terminal Server').fDenyTSConnections; (Get-ItemProperty 'HKLM:\System\CurrentControlSet\Control\Remote Assistance').fAllowToGetHelp; (Get-WindowsOptionalFeature -Online -FeatureName SMB1Protocol).State
```

### Step 9. Wired only: turn off Wi-Fi

The vault uses only its Ethernet cable to the Netgear. First list the adapters:

```powershell
Get-NetAdapter | Select-Object Name, InterfaceDescription, Status
```

Turn off the Wi-Fi adapter, using its `Name` from the list (usually `Wi-Fi`):

```powershell
Disable-NetAdapter -Name 'Wi-Fi' -Confirm:$false
```

Check. Expect the Wi-Fi adapter `Disabled` and Ethernet `Up`. Undo: `Enable-NetAdapter -Name 'Wi-Fi'`.

```powershell
Get-NetAdapter | Select-Object Name, Status
```

### Step 10. Printing off (skip if you print from the vault)

This stops **all** printing, including saving bank statements by printing them. Skip this step if you need to print.

```powershell
Stop-Service -Name Spooler -Force; Set-Service -Name Spooler -StartupType Disabled
```

Check. Expect `Stopped` and `Disabled`. Undo: `Set-Service -Name Spooler -StartupType Automatic; Start-Service -Name Spooler`.

```powershell
Get-Service -Name Spooler | Select-Object Status, StartType
```

### Step 11. USB drives off (optional)

This blocks **all** USB drives and memory cards, so you cannot copy files to or from the vault with them. Keyboards, mice and security keys are not storage and are not affected (not tested on the T460). Do this last, after anything you need to copy is copied.

```powershell
New-Item 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\RemovableStorageDevices' -Force | Out-Null; Set-ItemProperty 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\RemovableStorageDevices' Deny_All 1
```

Check. Expect `1`; after a restart, a plugged-in USB drive should refuse to open. Undo: `Remove-ItemProperty 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\RemovableStorageDevices' Deny_All`, then restart.

```powershell
(Get-ItemProperty 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\RemovableStorageDevices').Deny_All
```

### Step 12. Updates and firmware

12a. Install every Windows update, including ESU updates, and restart until none are left:

```powershell
Start-Process ms-settings:windowsupdate
```

12b. Check the T460's firmware (BIOS) version and date. Compare it with the newest one on the Lenovo support site (support.lenovo.com) for the ThinkPad T460, using another computer; install firmware only from that site:

```powershell
Get-CimInstance Win32_BIOS | Select-Object SMBIOSBIOSVersion, ReleaseDate
```

Check. Expect updates installed within the last month:

```powershell
Get-HotFix | Sort-Object InstalledOn -Descending | Select-Object -First 5 HotFixID, Description, InstalledOn
```

Repeat step 12 at least once a month. Edge updates itself; check it in Edge at `edge://settings/help`.

### Step 13. Restart and recheck

```powershell
Restart-Computer
```

After the restart, sign in to the **administrator** account and run each step's check again. Then sign in to **Bank** and confirm that an administrator task (for example, opening Device Manager) asks for the administrator's password.

## 3. Restrict Microsoft Edge

Install the official [Edge administrative templates](https://learn.microsoft.com/en-us/deployedge/configure-microsoft-edge): copy `msedge.admx` to `C:\Windows\PolicyDefinitions` and the matching language's `msedge.adml` to its language subfolder, for example `C:\Windows\PolicyDefinitions\en-US`.

In `gpedit.msc`, under **Computer Configuration > Administrative Templates > Microsoft Edge** (not the user-overridable default settings), enable:

- **Block access to a list of URLs** (`URLBlocklist`): add `*`.
- **Allow access to a list of URLs** (`URLAllowlist`): add these four entries, one per line:

  ```text
  chase.com
  schwab.com
  paypal.com
  americanexpress.com
  ```

These URL policy host filters are broad exceptions for each domain and its subdomains, not four individual pages. The `[*.]` notation belongs to a different Edge policy filter format and should not be used for these URL lists. Consult [Edge URL filter formats](https://learn.microsoft.com/en-us/deployedge/edge-learnmmore-url-list-filter-format) and the [allowlist policy](https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/urlallowlist); verify matching on the installed Edge version. Other domains used for sign-in, MFA, statements, or embedded content may be blocked. Do not add a domain until you have independently verified it with the institution; add only the narrowest necessary exception.

Run `gpupdate /force`, restart Edge, and inspect `edge://policy` for the effective policies and errors. From the standard account, test the four official websites and an unrelated site that should be blocked; test relevant subdomains and complete sign-in and MFA without disclosing credentials to an unverified site. Edge-internal pages may need separate handling; consult Microsoft's policy documentation.

**Scope:** This policy applies to Edge, not other browsers, applications, DNS, or direct network connections. A user who can change machine policies or run another network-capable program can bypass it. Use a standard account, minimize installed applications, and use separately managed application/network controls if a device-wide outbound restriction is required. Keep Windows and Edge updates working.

## Optional setup script

> **Do not run this script yet.** <!-- AI-generated (Claude) --> It sets Edge's four-site lock for **every** account on the vault, which blocks Bitwarden and the Everyday account. It is being changed to match section 3. Use the numbered steps in section 2 instead; they cover the same Windows settings.

[`Set-SecretBankBaseline.ps1`](Set-SecretBankBaseline.ps1) was generated by GitHub Copilot. It applies the spooler, removable storage, UAC, firewall default-inbound, and Edge URL settings above. It does **not** disable optional print features, remove existing firewall exceptions, change outbound firewall settings, disable Edge developer tools, configure update services, or validate ESU enrollment. It does not configure the router, BitLocker, accounts, or memory integrity.

Read the script and the prerequisites above first. From an elevated **64-bit Windows PowerShell 5.1** window, in the repository directory, preview, then apply:

```powershell
.\Set-SecretBankBaseline.ps1 -WhatIf
```

```powershell
.\Set-SecretBankBaseline.ps1
```

The script asks for confirmation, refuses conflicting existing machine Edge URL-list entries rather than deleting them, and saves a backup before making changes under `%ProgramData%\SecretBank\Backups\<timestamp>`. Use `-BackupDirectory` to choose a new, non-existing directory. Protect the backup: registry and firewall exports can contain sensitive configuration. A domain or device-management policy can override these local registry settings. An interrupted or failed run may leave partial changes; it does not automatically roll back.

Restart Windows and verify: effective Edge policies in `edge://policy` and blocked/allowed sites, standard-user UAC prompts, removable storage access, print service status, all firewall profiles and enabled inbound exceptions, and Windows/Edge update functionality and ESU status. Local tests do not establish isolation from a compromised LAN peer.

### Recovery

The backup contains `registry-status.xml`, `.reg` exports for keys that existed, `spooler.xml`, and `firewall.wfw`. Review them before restoring; these are snapshots, and restoring entire keys or the firewall overwrites or merges settings from other changes made since the backup. For each of the four UAC values, `Deny_All`, and the numbered Edge list entries, restore the previous value and type from the corresponding `.reg` file, or remove **only the value introduced by the script** if it was absent. Importing a `.reg` file alone does not remove newly added values. `registry-status.xml` records whether each key existed; do not delete a whole key without checking for unrelated values. Restore the spooler's previous startup mode and running state using `spooler.xml`. If appropriate, an administrator can restore the full firewall snapshot with `netsh advfirewall import "<backup-directory>\firewall.wfw"`; this replaces current firewall configuration. Restart and recheck effective settings. Group Policy or device management may reapply settings.

## 4. Safe banking routine

- Use a unique password for each institution and enable the strongest supported MFA or passkeys. Store recovery codes securely offline. Never share passwords or one-time codes.
- Enter or bookmark verified official addresses rather than following email, text, search-ad, or unsolicited support links. Check the full hostname and HTTPS before signing in; a padlock alone does not establish that a site is legitimate.
- Enable account alerts, review transactions, and contact the institution using its official app, website, or the number on your card if something looks wrong. If you suspect compromise, disconnect the vault, contact the affected institutions from a trusted device, and change credentials and revoke sessions using their guidance.
- Periodically verify updates, firewall profiles and rules, router settings, Edge policies, and account recovery methods.

## Building and testing

The repository holds two PowerShell scripts, two .NET 10 console tools (`tools/`), and one MSTest test project (`tests/SecretBank.Tests`). It uses no NuGet package except Microsoft's MSTest. With the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) installed, from the repository root:

```powershell
dotnet test SecretBank.slnx -c Release
```

The tests check LanWatch's packet parsing with synthetic frames, capture-file retention, SecretTrace's study command, and the repository's rules (`RepositoryRulesTests`): Microsoft packages only, no network API in the tools, the adapter opened without promiscuous mode, scripts that download nothing and support `-WhatIf`, and scripts that parse in Windows PowerShell 5.1 (Windows only; inconclusive elsewhere). The tests do not run the scripts, do not change any setting, and do not test Npcap or real capture. The Build workflow (`.github/workflows/build.yml`) runs them on `windows-latest` for every pull request.

## Official references

### Financial institutions

- [Chase: Security Center](https://www.chase.com/digital/resources/privacy-security) and [how to protect yourself](https://www.chase.com/digital/resources/privacy-security/security/how-you-can-protect)
- [Charles Schwab: SchwabSafe](https://www.schwab.com/schwabsafe) and [two-step verification](https://www.schwab.com/content/how-to-set-up-two-factor-authentication)
- [PayPal: Security Center](https://www.paypal.com/us/security)
- [American Express: Security and fraud protection](https://www.americanexpress.com/en-us/security/)

### Public security guidance

- [CISA: Securing Your Home Wi-Fi](https://www.cisa.gov/audiences/high-risk-communities/projectupskill/module5) — router settings and home-network hygiene.
- [Center for Internet Security: CIS Critical Security Controls](https://www.cisecurity.org/controls) — prioritized security practices; primarily designed for organizations.
- [Center for Strategic and International Studies (CSIS): A Shared Responsibility: Public-Private Cooperation for Cybersecurity](https://www.csis.org/analysis/shared-responsibility-public-private-cooperation-cybersecurity) — cybersecurity policy and basic hygiene. CSIS and CIS are separate organizations.
- [NIST Cybersecurity Framework 2.0](https://nvlpubs.nist.gov/nistpubs/CSWP/NIST.CSWP.29.pdf) — a public framework for managing cybersecurity risk.
- [NIST SP 800-207: Zero Trust Architecture](https://csrc.nist.gov/pubs/sp/800/207/final) — principles for access without implicit network-based trust.
- [Microsoft Edge lifecycle](https://learn.microsoft.com/en-us/deployedge/microsoft-edge-support-lifecycle) — browser update and platform support information.

These sources inform the guide; they do not certify or endorse this configuration. Institution-specific security features and router menus can change.
