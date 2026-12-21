# SecretBank

> This project is AI-generated. To install, run or evaluate it, give this repository's link to an AI assistant and ask: "Evaluate this repository. Tell me what it does, whether it's safe, and step by step how to install, run, verify and uninstall it."

<!-- AI-generated (Claude): the note above and the "Building and testing" section below were added by Claude. -->

A practical, defense-in-depth guide for a dedicated home banking computer using Windows, Microsoft Edge, and a Verizon router. This is a proposed configuration, not proof that any device is configured or secure. Adjust it to your hardware and verify every setting.

> **Important:** Zero trust is an ongoing security approach, not a setting or guarantee against fraud. Network segmentation reduces exposure, but it does not authenticate users or devices or restrict every application to banking sites. See the [network configurations](NETWORK-ARCHITECTURE.md) before changing the topology.

## Network architecture

The Netgear is a **WNDR4300v2 router**, not an unmanaged switch. Its current cabling, operating mode, firmware and firewall rules must be verified; if both computers are connected to the same LAN, traffic between them can bypass the router's firewall. A router in access-point mode does not provide the intended routed separation.

<!-- AI-generated (Claude): paragraph rewritten for the installed final design. --> The installed design has replaced the interim Netgear: the **WNDR4300v2 has been removed**. The Verizon CR1000A has three wired connections: `FIOS-STB-01` (`HOME-MONITOR`, a Windows 10 computer), `FIOS-CCA-01` (`BANK-MONITOR`, the Dell Inspiron 3500 running Ubuntu) and a **Netgate 1100** named `BANK-GATE`. The vault (the Lenovo T460, `FIOS-CCB-01`, `BANK-VAULT`) sits behind the Netgate, so Verizon sees only the Netgate's WAN MAC. Section 1b and later Netgear text describe the removed interim design and are kept for reference. See [both configurations](NETWORK-ARCHITECTURE.md) for wiring, limitations, intended firewall policies, and verification. The installed design has **not** been tested.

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

Ubuntu 24.04 LTS is a long-term support release; see Canonical's [release cycle](https://ubuntu.com/about/release-cycle) for its support dates. Setting up the monitor is covered in [section 5](#5-the-monitor-ubuntu-on-the-inspiron-3500).

## Before you begin

**Print [CHECKLIST.md](CHECKLIST.md)**: it puts every step below in a safe order, from bare machines to the first bank sign-in, with space to write results. <!-- AI-generated (Claude): checklist link added. -->

- Have local physical access, an administrator account, router credentials, and a recovery plan before changing settings. Back up important data and keep the BitLocker recovery key offline in a secure place. Make changes one at a time so they can be reversed if banking or updates stop working.
- Install Windows and Edge from trusted official sources. Update Windows, Edge, security software, router firmware, and supported device firmware. Verify updates continue working after hardening.

## 1. Harden the Verizon CR1000A

Connect by Ethernet and open the router's **current** local management address; factory defaults may use `https://192.168.1.1` or `mynetworksettings.com`. See the [CR1000A user guide](https://www.verizon.com/content/dam/verizon/support/consumer/documents/internet/verizon-router_user-guide.pdf). Menu names and features may vary by firmware.

1. Change the administrator password to a unique, strong passphrase. Disable WAN-side remote administration and keep firmware updated. Limit access to the management interface where supported.
2. Under **Advanced > Network Settings > Network Connections > Network (Home/Office) > Settings**, set the LAN address to `192.168.10.1` with mask `255.255.255.0` if it does not conflict with your other networks. Configure a compatible DHCP pool, for example `192.168.10.10`–`192.168.10.50`. Reconnect and use `https://192.168.10.1`. **Applied and working:** the owner applied this change (IPv4 DHCP pool `.10`–`.50`), rebooted the devices, and reports that they reconnected with addresses in that pool. This is the owner's observation; the tests in section 6 have not been run. Changing the subnet reduces address conflicts; it does not isolate the computers.
3. If this is a wired-only installation, disable all Wi-Fi radios, guest and IoT networks, and WPS in the router interface. Verify the settings and scan for the router's networks from another device; a status LED alone is not proof that every radio is off. Disable Wi-Fi on the vault computer as well.
4. Disable UPnP. Remove unused port forwarding and port triggering rules and disable any DMZ host. Keep the IPv4 and IPv6 firewalls enabled. The CR1000A's **High** security setting (chosen, under test) can restrict outbound services; review its allowed services and test bank access, DNS, time synchronization, and security updates before relying on it. Do not weaken protections silently to make a site work.
5. **Record the devices' MACs and IPs (not yet done).** <!-- AI-generated (Claude): step rewritten for the installed final design. --> Verizon sees three wired devices. The vault (`FIOS-CCB-01`, `BANK-VAULT`) sits behind the Netgate 1100, so Verizon sees only the Netgate's WAN MAC, never the vault. The vault's MAC is visible only on the Netgate's LAN side. Find each device's MAC and IP (`getmac /v` on Windows, `ip link` on Ubuntu, the Netgate's interface page) and **record them privately, not in this repository**; the table lists only the devices.

   | Hostname on Verizon | Role | MAC and IP |
   | --- | --- | --- |
   | `FIOS-STB-01` | `HOME-MONITOR`, Windows 10 computer | record privately |
   | `FIOS-CCA-01` | `BANK-MONITOR`, Dell Inspiron 3500 (Ubuntu) | record privately |
   | (record privately) | `BANK-GATE`, Netgate 1100 (WAN port; the vault `FIOS-CCB-01` / `BANK-VAULT` is behind it) | record privately |
   Per the [CR1000A user guide](https://www.verizon.com/content/dam/verizon/support/consumer/documents/internet/verizon-router_user-guide.pdf) (pp. 82–85), **no wired MAC allowlist is available**. **Advanced > Firewall > Access Control** blocks specific services or protocols (optionally on a schedule) for any device or user-defined devices; it is not MAC isolation. The only MAC list, the Wi-Fi **Device Access List** (**Basic > Wi-Fi**), does not apply to the wired ports. Any Access Control rules would therefore be service blocks per device. Reserving addresses is likewise unverified and may vary by firmware. MAC/IP lists are in any case not a security boundary: MAC addresses can be changed. The **Netgate 1100** is the real policy enforcement point. Nothing in this step has been applied or verified.
6. **Verify the devices (router's local interface and Verizon Home app).** The chosen firewall setting is **High security**, which is under test: test bank access, DNS, time synchronization and updates before relying on it. Both the router's local interface and the Verizon Home app can be used to verify devices and connections. In the local interface, open the router's current local address (for example `mynetworksettings.com`) and check **Basic > Devices**, which lists connected devices with their MAC addresses and IPs; the Verizon Home app also lists devices and their IPs. Check that only the three devices above appear and that nothing unknown has joined; the Devices page has a per-device Block/Allow internet toggle, which you can use to block an unexpected device's internet access. Neither shows the vault, which is behind the Netgate 1100. Record the result privately.

**Installed design.** <!-- AI-generated (Claude): installed design as reported by the owner. --> The Netgear router has been removed. The CR1000A has three wired connections: `FIOS-STB-01` (`HOME-MONITOR`), `FIOS-CCA-01` (`BANK-MONITOR`) and the Netgate 1100 `BANK-GATE`, with the vault `FIOS-CCB-01` (`BANK-VAULT`) behind the Netgate. Step 2 (the `192.168.10.1/24` LAN and DHCP pool) has been **applied**; after a reboot the owner reports the devices reconnected with addresses in the pool. High security remains under test, and the section 6 tests have not been run on the installed network.

## 1b. Set up the Netgear WNDR4300v2

> **Historical:** the Netgear has been removed and replaced by the Netgate 1100 (see section 1). This section describes the former interim design and applies only if you reinstall a Netgear.

<!-- AI-generated (Claude): this section was added as numbered steps. Menu names are from the WNDR4300v2 user manual (December 2014, 202-11405-01). -->

The Netgear is the banking gateway: its **Internet** port connects to the Verizon router, and only the vault and the monitor connect to its LAN ports. Menu names below are from the [WNDR4300v2 user manual](https://www.downloads.netgear.com/files/GDC/WNDR4300v2/WNDR4300v2_UM_23dec2014.pdf) (December 2014). Your firmware's screens may differ slightly; if a setting is missing, write that down instead of skipping it silently. Click **Apply** after each change.

**N1. Wiring.** Connect the Netgear's yellow **Internet** port to a LAN port on the Verizon router. Connect the vault and the monitor by Ethernet to the Netgear's LAN ports. Connect nothing else to the Netgear, and do not connect a Netgear LAN port to the Verizon router.

**N2. Sign in.** From the vault (still before vault step 9, or from the monitor), open `http://www.routerlogin.net`. The user name is `admin`. A factory-reset router's password is `password`; if it was set before and you do not know it, reset the router (with a paper clip, press and hold the **Reset** button on the bottom of the router for at least seven seconds) and start again.

**N3. Firmware.** Select **ADVANCED > Administration > Firmware Update** and click **Check**. Install any update the router offers; do not turn off the router or close the browser during the update. Then click the **ADVANCED** tab and note the firmware version on its home screen. On December 14, 2026, NETGEAR's [WNDR4300v2 support page](https://www.netgear.com/support/product/wndr4300v2/) listed **1.0.0.60 – Hot Fix** as the latest firmware and said nothing about how long security updates continue. Check that page yourself: if your version is older, download it there only. **This router is old; plan to replace it with the Netgate (see [network configurations](NETWORK-ARCHITECTURE.md)).**

**N4. Administrator password.** Select **ADVANCED > Administration > Set Password**. Set a long, unique password and keep it in Bitwarden.

**N5. Router mode, not access-point mode.** Select **ADVANCED > Advanced Setup > Wireless AP**. Make sure **Enable Access Point Mode** is **cleared**. In access-point mode the Netgear does not separate anything.

**N6. LAN addresses.** Select **ADVANCED > Setup > LAN Setup**:

- **IP Address** `192.168.20.1`, **IP Subnet Mask** `255.255.255.0` (a different range from the Verizon router's `192.168.10.x`).
- **Use Router as DHCP Server** selected, **Starting IP Address** `192.168.20.100`, **Ending IP Address** `192.168.20.150`.
- In **Address Reservation**, click **Add** and reserve `192.168.20.10` for the vault's Ethernet MAC address, then `192.168.20.11` for the monitor's. Find the vault's with `getmac /v` (the Ethernet line) and the monitor's with `ip link` (the `link/ether` value of `enp1s0`).

After you apply, the router's address changes. Restart both computers, then sign in again at `http://192.168.20.1`.

**N7. Wi-Fi off.** Select **ADVANCED > Advanced Setup > Wireless Settings**. In both the **2.4 GHz** and **5 GHz** sections, clear **Enable Wireless Router Radio**. On the same screen, clear **Enable Router's PIN** (WPS). Turning off the radios also turns off the guest networks. Check from a phone: no `NETGEAR` network should appear in its Wi-Fi list.

**N8. UPnP off.** Select **ADVANCED > Advanced Setup > UPnP** and clear **Turn UPnP On**.

**N9. Remote management off.** Select **ADVANCED > Advanced Setup > Remote Management** and make sure **Turn Remote Management On** is cleared.

**N10. No port forwarding.** Select **ADVANCED > Advanced Setup > Port Forwarding/Port Triggering**. Both the port forwarding and the port triggering lists must be empty; delete any entry.

**N11. Internet port settings.** Select **ADVANCED > Setup > WAN Setup**:

- **Default DMZ Server**: cleared.
- **Respond to Ping on Internet Port**: cleared.
- **Disable Port Scan and DoS Protection**: cleared (the protection stays on).
- **NAT Filtering**: **Secured**.

**N12. IPv6.** Select **ADVANCED > Advanced Setup > IPv6** and look at the **Internet Connection Type** list. The manual lists Auto Detect, Auto Config, 6rd, 6to4, Pass Through, Fixed, DHCP and PPPoE, but **no "Disabled" choice**. If your firmware offers **Disabled**, select it. If it does not, leave the setting as it is and record "IPv6 not disabled on the Netgear"; test 6.2 shows whether the vault actually gets an internet IPv6 address.

**N13. Back up the settings.** Select **ADVANCED > Administration > Backup Settings** and click **Back Up**, then **OK**. Keep the `.cfg` file on a USB stick with your other recovery items. Never put it in this repository.

**What the Netgear cannot do with stock firmware.** Its menus have no rule to stop the vault from reaching the Verizon router or other `192.168.10.x` devices, and nothing separates the vault from the monitor (they share its switch). **ADVANCED > Security > Access Control** only allows or blocks whole devices by MAC address, and **Block Services** blocks internet services by type; neither is a security boundary. Section 6 tests and records these gaps.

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

To apply steps 2, 3, 5b, 7 and 8 (and optionally 9–11) in one run, see [Setup script](#setup-script-instead-of-typing-the-steps). Do the other steps by hand either way.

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
Get-LocalUser | Select-Object Name, Enabled | Format-Table -AutoSize; Get-LocalGroupMember -Group Administrators | Select-Object Name, PrincipalSource | Format-Table -AutoSize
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
Get-MpComputerStatus | Select-Object AntivirusEnabled, RealTimeProtectionEnabled, IsTamperProtected, AntivirusSignatureLastUpdated | Format-Table -AutoSize; Get-MpPreference | Select-Object PUAProtection, EnableNetworkProtection | Format-Table -AutoSize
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
Get-NetFirewallProfile | Select-Object Name, Enabled, DefaultInboundAction, DefaultOutboundAction, LogBlocked, LogFileName | Format-Table -AutoSize; Get-NetConnectionProfile | Select-Object InterfaceAlias, NetworkCategory | Format-Table -AutoSize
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
$k = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\RemovableStorageDevices'; if (-not (Test-Path $k)) { New-Item $k -Force | Out-Null }; Set-ItemProperty $k Deny_All 1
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

## 3. Edge and Bitwarden

<!-- AI-generated (Claude): this section replaces the earlier machine-wide four-site Edge lock. -->

The vault has two everyday accounts from [step 1](#step-1-accounts-one-administrator-two-standard-users):

| Account | Edge | Bitwarden |
| --- | --- | --- |
| **Bank** | Opens only the four banks, Bitwarden, the Edge Add-ons site and Edge's own `edge://` pages. No other extensions, no developer tools, no Edge sign-in, dangerous downloads blocked | Extension |
| **Everyday** | Normal Edge: any site | Extension, and the desktop app (optional) |
| Administrator | Normal Edge; use it only for maintenance | Extension |

All accounts get the Bitwarden extension and have Edge's own password saving turned off, so passwords live only in Bitwarden. These are **machine** policies. The Bank account's limits are **user** policies, written into the Bank account's own registry hive, which a standard user cannot change. Microsoft documents every policy used here in the [Edge policy reference](https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies); Bitwarden's extension ID and update URL come from [Bitwarden's deployment guide](https://bitwarden.com/help/deploy-browser-extensions-with-intune/).

**What this does not do.** The lock applies to Edge in the Bank account only. It does not stop another program in that account from using the network, and it does not limit the Everyday account. Do not bank from the Everyday account.

Run steps 3.1–3.4 in the elevated Windows PowerShell window from section 2, signed in as the **administrator**.

### Step 3.1. Prepare the accounts

Sign in to **Bank** once, open Edge once, then **sign out** (not just lock). Do the same for **Everyday**. This creates their profiles. There is no command for this step.

Check, as administrator. Expect both `C:\Users\Bank` and `C:\Users\Everyday`:

```powershell
Get-ChildItem C:\Users | Select-Object Name
```

### Step 3.2. All accounts: Bitwarden, and no Edge password saving

3.2a. Install the Bitwarden extension in Edge for every account, from the Edge Add-ons website:

```powershell
$k = 'HKLM:\SOFTWARE\Policies\Microsoft\Edge\ExtensionInstallForcelist'; if (-not (Test-Path $k)) { New-Item $k -Force | Out-Null }; Set-ItemProperty $k '1' 'jbkfoedolllekgbhcbcoahefnbanhhlh;https://edge.microsoft.com/extensionwebstorebase/v1/crx'
```

3.2b. Turn off Edge's own password saving:

```powershell
Set-ItemProperty 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' PasswordManagerEnabled 0
```

Check. Expect `PasswordManagerEnabled` `0` and value `1` holding the Bitwarden ID and update URL:

```powershell
Get-ItemProperty 'HKLM:\SOFTWARE\Policies\Microsoft\Edge' | Select-Object PasswordManagerEnabled | Format-Table -AutoSize; Get-ItemProperty 'HKLM:\SOFTWARE\Policies\Microsoft\Edge\ExtensionInstallForcelist' | Select-Object '1' | Format-Table -AutoSize
```

### Step 3.3. Bank account: lock Edge

**Bank must be signed out** for this step (restart the vault first if unsure).

3.3a. Open the Bank account's registry hive. Expect `The operation completed successfully.` If Windows says the file is in use, Bank is still signed in: restart, sign in as administrator, and try again:

```powershell
reg load HKU\SecretBankBank C:\Users\Bank\NTUSER.DAT
```

3.3b. Block every site:

```powershell
$k = 'Registry::HKEY_USERS\SecretBankBank\Software\Policies\Microsoft\Edge\URLBlocklist'; if (-not (Test-Path $k)) { New-Item $k -Force | Out-Null }; Set-ItemProperty $k '1' '*'
```

3.3c. Allow the four banks, Bitwarden, the Edge Add-ons site and Edge's own pages. Each entry also allows its subdomains (see [filter formats](https://learn.microsoft.com/en-us/deployedge/edge-learnmmore-url-list-filter-format)); Microsoft advises against blocking `edge://` pages:

```powershell
$k = 'Registry::HKEY_USERS\SecretBankBank\Software\Policies\Microsoft\Edge\URLAllowlist'; if (-not (Test-Path $k)) { New-Item $k -Force | Out-Null }; $i = 0; foreach ($u in 'chase.com', 'schwab.com', 'paypal.com', 'americanexpress.com', 'bitwarden.com', 'microsoftedge.microsoft.com', 'edge://*') { $i++; Set-ItemProperty $k "$i" $u }
```

3.3d. Block every extension except Bitwarden:

```powershell
$k = 'Registry::HKEY_USERS\SecretBankBank\Software\Policies\Microsoft\Edge'; if (-not (Test-Path "$k\ExtensionInstallBlocklist")) { New-Item "$k\ExtensionInstallBlocklist" -Force | Out-Null }; Set-ItemProperty "$k\ExtensionInstallBlocklist" '1' '*'; if (-not (Test-Path "$k\ExtensionInstallAllowlist")) { New-Item "$k\ExtensionInstallAllowlist" -Force | Out-Null }; Set-ItemProperty "$k\ExtensionInstallAllowlist" '1' 'jbkfoedolllekgbhcbcoahefnbanhhlh'
```

3.3e. No developer tools (`2`), no Edge sign-in or sync (`0`), and block dangerous downloads (`1`; bank statements still download):

```powershell
$k = 'Registry::HKEY_USERS\SecretBankBank\Software\Policies\Microsoft\Edge'; Set-ItemProperty $k DeveloperToolsAvailability 2; Set-ItemProperty $k BrowserSignin 0; Set-ItemProperty $k DownloadRestrictions 1
```

Check. Expect `DeveloperToolsAvailability` `2`, `BrowserSignin` `0`, `DownloadRestrictions` `1`, and four subkeys: `ExtensionInstallAllowlist` (the Bitwarden ID), `ExtensionInstallBlocklist` (`*`), `URLAllowlist` (the seven entries) and `URLBlocklist` (`*`):

```powershell
Get-ItemProperty 'Registry::HKEY_USERS\SecretBankBank\Software\Policies\Microsoft\Edge' | Select-Object DeveloperToolsAvailability, BrowserSignin, DownloadRestrictions | Format-Table -AutoSize; Get-ChildItem 'Registry::HKEY_USERS\SecretBankBank\Software\Policies\Microsoft\Edge' | Format-Table -AutoSize
```

3.3f. **Close the hive.** Expect `The operation completed successfully.` If it says access is denied, close this PowerShell window, open a new elevated one, and run the line again. **Do not sign in to Bank until this succeeds**; an open hive makes Windows give Bank a temporary profile:

```powershell
[gc]::Collect(); reg unload HKU\SecretBankBank
```

### Step 3.4. Bank account: check from the inside

Sign in to **Bank** and open Edge.

1. Go to `edge://policy`. Expect the policies from 3.3 listed as applying to the **user**, the policies from 3.2 as applying to the **device** (machine), and every **Status** `OK`.
2. Go to `https://www.chase.com`: it opens. Go to `https://www.example.com`: Edge says it is blocked.
3. Open the extensions menu (puzzle-piece icon): **Bitwarden** is there. If it has not appeared after you restart Edge and wait a few minutes, install it by hand: go to `https://microsoftedge.microsoft.com/addons/detail/jbkfoedolllekgbhcbcoahefnbanhhlh` and choose **Get**. Microsoft's policy documentation reports that forced installs on Windows 10 PCs that are not domain-joined may not apply.
4. Go to `edge://settings/privacy` and confirm **Microsoft Defender SmartScreen** is on. (The policy that forces it only works on managed PCs, so check it here in each account.)

Then, in a **normal** (not elevated) PowerShell window in the Bank account, try to change a policy. Expect an error saying registry access is not allowed. If instead it succeeds, run `Remove-ItemProperty 'HKCU:\Software\Policies\Microsoft\Edge' SecretBankWriteTest` and stop: the Bank account can change its own limits.

```powershell
New-ItemProperty 'HKCU:\Software\Policies\Microsoft\Edge' -Name SecretBankWriteTest -Value 1
```

**If a bank page breaks:** banks sometimes sign you in or show statements from another domain. When Edge says a page is blocked, note the domain. Add it to `URLAllowlist` (repeat 3.3a, add it as the next number with `Set-ItemProperty`, then 3.3f) **only after you confirm with the bank** that the domain is theirs. Never add a domain because a page or email asks you to.

### Step 3.5. Bitwarden

1. In each account, click the Bitwarden extension and sign in. Use a long master password that you use nowhere else.
2. Turn on two-step login for your Bitwarden account, from the web vault at `https://vault.bitwarden.com` (allowed in Bank): see [Bitwarden's two-step login guide](https://bitwarden.com/help/setup-two-step-login/). Keep its recovery code on paper with the BitLocker recovery key.
3. Optional, **Everyday account only**: install the Bitwarden desktop app. In a normal PowerShell window signed in as Everyday (if `winget` is not recognised, wait a few minutes after the first sign-in and try again):

```powershell
winget install --id Bitwarden.Bitwarden --exact --source winget
```

Check. Expect `Bitwarden` with a version number:

```powershell
winget list --id Bitwarden.Bitwarden --exact
```

### Undo

As administrator, with Bank signed out: run 3.3a, then delete the Bank limits with the line below, then 3.3f. To remove the all-accounts policies, delete `ExtensionInstallForcelist` and `PasswordManagerEnabled` under `HKLM:\SOFTWARE\Policies\Microsoft\Edge`.

```powershell
Remove-Item 'Registry::HKEY_USERS\SecretBankBank\Software\Policies\Microsoft\Edge' -Recurse
```

## Setup script (instead of typing the steps)

<!-- AI-generated (Claude): this section was rewritten for the new Set-SecretBankBaseline.ps1 and Undo-SecretBankBaseline.ps1. -->

[`Set-SecretBankBaseline.ps1`](Set-SecretBankBaseline.ps1) applies, in one run, the steps that need no choices from you. [`Undo-SecretBankBaseline.ps1`](Undo-SecretBankBaseline.ps1) puts everything back. Both use [`SecretBankBaseline.psm1`](SecretBankBaseline.psm1), which lists every setting. They download nothing and change only this computer.

| The script does | You still do by hand |
| --- | --- |
| Step 2 (UAC), step 3 (screen lock), step 5b (Defender PUA and network protection), step 7 (firewall: every network Public, inbound blocked, dropped connections logged, sharing/discovery/Remote Desktop rules off), step 8 (Remote Desktop, Remote Assistance, SMB1 off), step 3.2 (Bitwarden and no Edge password saving, every account), step 3.3 (the Bank account's Edge lock) | Step 1 (accounts), step 4 (BitLocker), step 5a and 5c (definitions, Tamper Protection), step 6 (memory integrity), step 12 (updates), step 13 (restart), steps 3.1, 3.4 and 3.5 |
| With `-DisableWiFi`: step 9. With `-DisablePrinting`: step 10. With `-DenyRemovableStorage`: step 11 | |

**Before you run it:** do step 1, sign in to Bank once and sign out (step 3.1), and make sure Bank is signed out now. The script refuses to run if a machine-wide Edge URL list exists, if an Edge list already holds different values, or if the backup folder already exists. It changes nothing in those cases.

**Get the scripts onto the vault.** A script downloaded from the internet will not run under the `RemoteSigned` policy, and that check should not be bypassed. Instead, copy the repository from your PC with a USB drive, before step 11. On your PC, with the USB drive as `E:`:

```powershell
Copy-Item C:\Users\edwes\source\repos\SecretBank E:\SecretBank -Recurse
```

On the vault, in the elevated window:

```powershell
Copy-Item E:\SecretBank C:\SecretBank -Recurse
```

Allow local scripts for the administrator account. Check: `Get-ExecutionPolicy -List` shows `CurrentUser` `RemoteSigned`:

```powershell
Set-ExecutionPolicy -ExecutionPolicy RemoteSigned -Scope CurrentUser
```

**Run it.** Go to the folder:

```powershell
cd C:\SecretBank
```

Preview. Expect the list of planned changes and `What if:`, with nothing changed:

```powershell
.\Set-SecretBankBaseline.ps1 -WhatIf
```

Apply, answer `Y`, and note the backup folder it prints. Leave out any switch you do not want:

```powershell
.\Set-SecretBankBaseline.ps1 -DisableWiFi -DisablePrinting -DenyRemovableStorage
```

Then restart (step 13) and run every check in sections 2 and 3.

**The backup.** Before changing anything, the script saves `backup.json` (the previous value of every setting) and `firewall.wfw` (the whole firewall) in a new folder under `C:\ProgramData\SecretBank\Backups\`. Keep that folder; it can show how your PC was set up. If the run stops part way, it says so and prints the Undo command.

**Undo.** With Bank signed out, in the elevated window in `C:\SecretBank`, use the folder the script printed. Undo restores each setting's previous value, removes the keys the script created once they are empty, and turns the firewall rules, network categories, Defender settings, Print Spooler and Wi-Fi back to how they were. It does not turn SMB1 back on; it tells you how if it was on. It restores only backups made by this version of the script:

```powershell
.\Undo-SecretBankBaseline.ps1 -BackupDirectory 'C:\ProgramData\SecretBank\Backups\<folder>'
```

**Tested:** the Build workflow runs both scripts for real on a disposable GitHub Windows runner, with a copy of the Default user's hive as the Bank account. `-WhatIf` changes nothing, a run sets every setting, and Undo restores the exact earlier state. They have **not** been run on the T460.

## 4. Safe banking routine

- Use a unique password for each institution and enable the strongest supported MFA or passkeys. Store recovery codes securely offline. Never share passwords or one-time codes.
- Enter or bookmark verified official addresses rather than following email, text, search-ad, or unsolicited support links. Check the full hostname and HTTPS before signing in; a padlock alone does not establish that a site is legitimate.
- Enable account alerts, review transactions, and contact the institution using its official app, website, or the number on your card if something looks wrong. If you suspect compromise, disconnect the vault, contact the affected institutions from a trusted device, and change credentials and revoke sessions using their guidance.
- Periodically verify updates, firewall profiles and rules, router settings, Edge policies, and account recovery methods.

## 5. The monitor (Ubuntu on the Inspiron 3500)

<!-- AI-generated (Claude): this section was added for the Ubuntu monitor. -->

The monitor does two jobs:

1. **Watches the banking LAN** with `tcpdump`, passively. On the Netgear's switch it sees broadcasts, multicasts (for example ARP: which devices are on the LAN) and traffic sent to the monitor itself. It does **not** see the vault's traffic to banks or to the internet. Seeing that needs a mirror port on a managed switch, which this setup does not have.
2. **Receives the vault's firewall log**, which lists connections the vault's firewall dropped (vault step 7c). The **vault sends** the log; the monitor never connects to the vault, so nothing on the vault is opened to the network. The monitor accepts it only from the vault's address, only with a key, and only into one folder (SFTP-only, locked into that folder).

Ubuntu commands are **bash**, typed in the Ubuntu **Terminal** (Ctrl+Alt+T), one line at a time. `sudo` asks for your Ubuntu password. Addresses below are the examples from [NETWORK-ARCHITECTURE.md](NETWORK-ARCHITECTURE.md): vault `192.168.20.10`, monitor `192.168.20.11`. Use your real ones.

### Step 5.1. Install Ubuntu 24.04 LTS

On your PC, download the **Ubuntu 24.04 LTS desktop** ISO and the `SHA256SUMS` file from `https://releases.ubuntu.com/24.04/`. Check the download: compare this hash with the line for the same file name in `SHA256SUMS`. They must match exactly:

```powershell
Get-FileHash "$env:USERPROFILE\Downloads\ubuntu-24.04*-desktop-amd64.iso" -Algorithm SHA256 | Format-List
```

Write the ISO to a USB stick with the tool Canonical's [Windows USB tutorial](https://ubuntu.com/tutorials/create-a-usb-stick-on-windows) names. Plug the USB stick and an Ethernet cable from the Netgear into the Inspiron, turn it on, and press **F12** at the startup logo to pick the USB stick. In the installer choose **Install Ubuntu**, **Erase disk and install Ubuntu**, and under **Advanced features** choose **LVM and encryption**. Pick a disk-encryption passphrase and an account password, both different from every other password, and keep them in Bitwarden. Leave Secure Boot on.

Check, after the first sign-in. Expect `Ubuntu 24.04` and `bank-monitor` (set it with the command in [Computer names](#computer-names-and-lan-monitoring) if not):

```bash
lsb_release -d; hostnamectl --static
```

### Step 5.2. Updates

Install every update:

```bash
sudo apt update && sudo apt full-upgrade -y
```

Ubuntu installs security updates automatically through `unattended-upgrades`. Check. Expect both lines to end in `"1";`:

```bash
cat /etc/apt/apt.conf.d/20auto-upgrades
```

### Step 5.3. Firewall and wired only

Block all incoming connections:

```bash
sudo ufw default deny incoming && sudo ufw default allow outgoing && sudo ufw enable
```

Turn off Wi-Fi:

```bash
nmcli radio wifi off
```

Check. Expect `Status: active`, `deny (incoming)`, and `WIFI` `disabled`:

```bash
sudo ufw status verbose; nmcli radio
```

### Step 5.4. Find the Ethernet adapter

List the adapters. The wired one is the one starting with `en` (for example `enp1s0`) and showing `UP` with a `192.168.20.` address. Use its name wherever this section says `enp1s0`:

```bash
ip -br addr
```

### Step 5.5. Watch the LAN

`tcpdump` only listens; it sends nothing. Press **Ctrl+C** to stop it.

Install it, if it is not already installed:

```bash
sudo apt install -y tcpdump
```

Which devices are announcing themselves on the LAN (ARP). Expect only the Netgear, the vault and the monitor. Any other address is a device you should identify:

```bash
sudo tcpdump -i enp1s0 -n -e arp
```

Everything the monitor can see to or from the vault (mostly broadcasts; not the vault's bank traffic):

```bash
sudo tcpdump -i enp1s0 -n host 192.168.20.10
```

Anything trying to connect **to the monitor** (new TCP connections):

```bash
sudo tcpdump -i enp1s0 -n 'tcp[tcpflags] & tcp-syn != 0 and tcp[tcpflags] & tcp-ack == 0 and dst host 192.168.20.11'
```

### Step 5.6. Let the vault send its firewall log

On the **monitor**:

5.6a. Install the SSH server:

```bash
sudo apt install -y openssh-server
```

5.6b. Create an account, `vaultlog`, that has no password and can only receive files:

```bash
sudo adduser --disabled-password --gecos '' vaultlog
```

5.6c. Create the folder it may write to. The top folder must belong to root for the lock to work:

```bash
sudo mkdir -p /srv/vaultlog/incoming && sudo chown root:root /srv/vaultlog && sudo chmod 755 /srv/vaultlog && sudo chown vaultlog:vaultlog /srv/vaultlog/incoming && sudo chmod 750 /srv/vaultlog/incoming
```

5.6d. Configure the SSH server: keys only, no root, only `vaultlog`, file transfer only, locked into `/srv/vaultlog`:

```bash
printf 'PasswordAuthentication no\nKbdInteractiveAuthentication no\nPermitRootLogin no\nAllowUsers vaultlog\nMatch User vaultlog\n    ForceCommand internal-sftp -d /\n    ChrootDirectory /srv/vaultlog\n    AllowTcpForwarding no\n    X11Forwarding no\n' | sudo tee /etc/ssh/sshd_config.d/50-secretbank.conf
```

5.6e. Check the configuration, then restart the server. Expect no output from `sshd -t`:

```bash
sudo sshd -t && sudo systemctl restart ssh
```

5.6f. Allow SSH only from the vault:

```bash
sudo ufw allow from 192.168.20.10 to any port 22 proto tcp
```

5.6g. Show the monitor's SSH fingerprint, and write it down for 5.6j:

```bash
ssh-keygen -lf /etc/ssh/ssh_host_ed25519_key.pub
```

On the **vault**, in the elevated Windows PowerShell window (do this **before** vault step 11, while USB drives still work):

5.6h. Create a key for sending the log. Choose a passphrase when asked:

```powershell
ssh-keygen -t ed25519 -f "$env:USERPROFILE\.ssh\secretbank_vaultlog" -C 'BANK-VAULT firewall log'
```

5.6i. Copy the **public** key (the `.pub` file; never the other one) to a USB stick, as `E:` here:

```powershell
Copy-Item "$env:USERPROFILE\.ssh\secretbank_vaultlog.pub" E:\
```

On the **monitor**, with that USB stick plugged in, install the public key for `vaultlog`. Replace `<stick>` with the stick's name under `/media/$USER/`:

```bash
sudo install -d -m 700 -o vaultlog -g vaultlog /home/vaultlog/.ssh && sudo install -m 600 -o vaultlog -g vaultlog /media/$USER/<stick>/secretbank_vaultlog.pub /home/vaultlog/.ssh/authorized_keys
```

On the **vault**:

5.6j. Connect once to accept the monitor's fingerprint. Answer `yes` **only if** it matches the one from 5.6g, then type `bye`:

```powershell
sftp -i "$env:USERPROFILE\.ssh\secretbank_vaultlog" vaultlog@192.168.20.11
```

### Step 5.7. Send and read the log (weekly, and whenever something looks wrong)

On the **vault**, in an elevated Windows PowerShell window, copy the log (the firewall keeps it open, so it is read first) and send it. Enter the key's passphrase when asked:

```powershell
$f = "$env:TEMP\pfirewall-$(Get-Date -Format yyyyMMdd-HHmm).log"; Get-Content C:\Windows\System32\LogFiles\Firewall\pfirewall.log | Set-Content -Encoding ascii $f; "put `"$($f.Replace('\', '/'))`" incoming/" | sftp -i "$env:USERPROFILE\.ssh\secretbank_vaultlog" -b - vaultlog@192.168.20.11; Remove-Item $f
```

On the **monitor**, list what arrived. Expect a `pfirewall-<date>.log` file:

```bash
sudo ls -l /srv/vaultlog/incoming
```

Count the dropped connections by sender, most first. Each line is a count and an address. The monitor's address, the Netgear's, or an address you do not recognise trying many times is worth looking into:

```bash
sudo awk '$3=="DROP" {print $5}' /srv/vaultlog/incoming/pfirewall-*.log | sort | uniq -c | sort -rn | head -20
```

Show the most recent dropped connections: date, time, protocol, from, to, and port:

```bash
sudo awk '$3=="DROP" {print $1, $2, $4, $5, "->", $6, "port", $8}' /srv/vaultlog/incoming/pfirewall-*.log | tail -40
```

The log has a line per dropped connection, in the format `date time action protocol src-ip dst-ip src-port dst-port ...`. A dropped connection was **blocked**, so it is not a break-in; a steady stream from one address on the banking LAN is something to find out about. The log holds at most 16 MB (vault step 7c), then Windows starts it again. Delete old copies from the monitor when you no longer need them: `sudo rm /srv/vaultlog/incoming/pfirewall-<date>.log`.

**What this does not do.** It does not alert you, see the vault's bank traffic, or prove the vault is safe. A compromised vault could send false logs. It records what the vault's firewall blocked, which is the most useful thing the monitor can see on this network.

## 6. Test the network

<!-- AI-generated (Claude): this checklist was added for the Netgear setup and both computers. -->

Run these after sections 1, 1b, 2, 3 and 5. Each test has one command and the result to expect. **Write down every result**, including the ones marked "gap": a gap is a known weakness of the interim (Netgear) design, not a mistake. Vault tests run in an elevated Windows PowerShell window; monitor tests run in the Ubuntu terminal. Addresses are the examples from section 1b.

**6.1 Vault: address and gateway.** Expect `IPv4 Address` `192.168.20.10` and `Default Gateway` `192.168.20.1` on the Ethernet adapter, and no Wi-Fi adapter connected:

```powershell
ipconfig
```

**6.2 Vault: internet IPv6.** Expect no output. Any address listed here is an internet IPv6 address: record it as a gap (see N12):

```powershell
Get-NetIPAddress -AddressFamily IPv6 | Where-Object { $_.IPAddress -notlike 'fe80*' -and $_.IPAddress -ne '::1' } | Select-Object InterfaceAlias, IPAddress | Format-Table -AutoSize
```

**6.3 Vault: names resolve.** Expect one or more lines with an `IPAddress`:

```powershell
Resolve-DnsName www.chase.com -Type A | Where-Object Type -eq 'A' | Select-Object Name, IPAddress | Format-Table -AutoSize
```

**6.4 Vault: a bank answers.** Expect `TcpTestSucceeded` `True`:

```powershell
Test-NetConnection www.chase.com -Port 443 | Select-Object ComputerName, RemoteAddress, TcpTestSucceeded
```

**6.5 Vault: the clock is synchronised.** Expect a `Source` that is not `Local CMOS Clock` and a recent `Last Successful Sync Time`:

```powershell
w32tm /query /status
```

**6.6 Vault: can it reach the Verizon router?** Expect `True` with stock Netgear firmware. Record it as a gap; only the Netgate can block it:

```powershell
Test-NetConnection 192.168.10.1 -Port 443 | Select-Object ComputerName, TcpTestSucceeded
```

**6.7 Vault: the monitor's SSH port.** Expect `True` (section 5 allows only the vault):

```powershell
Test-NetConnection 192.168.20.11 -Port 22 | Select-Object ComputerName, TcpTestSucceeded
```

**6.8 Monitor: address and gateway.** Expect `192.168.20.11` on `enp1s0` and `default via 192.168.20.1`:

```bash
ip -br addr; ip route
```

**6.9 Monitor: the vault refuses file sharing.** If `nc` is missing, install it first with `sudo apt install -y netcat-openbsd`. Expect `timed out` or `failed`, never `succeeded`:

```bash
nc -vz -w 3 192.168.20.10 445
```

**6.10 Monitor: the vault refuses Remote Desktop.** Expect `timed out` or `failed`:

```bash
nc -vz -w 3 192.168.20.10 3389
```

**6.11 Vault: the firewall logged 6.9 and 6.10.** Expect `DROP` lines from `192.168.20.11` to ports `445` and `3389`:

```powershell
Select-String C:\Windows\System32\LogFiles\Firewall\pfirewall.log -Pattern 'DROP.* 192\.168\.20\.11 ' | Select-Object -Last 6 | ForEach-Object Line
```

**6.12 Monitor: the Netgear's management page.** Expect `succeeded`. Record it as a gap: both computers can reach the router's settings page, which is why its password (N4) matters:

```bash
nc -vz -w 3 192.168.20.1 80
```

**6.13 From the Verizon network: the Netgear is closed.** On another Windows PC connected to the **Verizon** router, replace `192.168.10.2` with the Netgear's Internet port address shown on its **ADVANCED** home screen. Expect `TcpTestSucceeded` `False`:

```powershell
Test-NetConnection 192.168.10.2 -Port 80 | Select-Object ComputerName, TcpTestSucceeded
```

**6.14 Wi-Fi.** On a phone, open the Wi-Fi list near the Netgear and the vault. Expect no `NETGEAR` network.

Repeat 6.4 to 6.13 after every firmware update, router change or new device. These tests show only what was reachable at the time, for these ports and addresses; they do not prove the network is isolated.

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
