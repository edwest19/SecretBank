# SecretBank checklist

<!-- AI-generated (Claude): this checklist was written by Claude from README.md. -->

From bare machines to the first bank sign-in. Print it, tick each box, and write results on the lines. Every item points to the step in [README.md](README.md) that says exactly what to do and what to expect; this page adds only the order. Where the order matters, the item says why.

Date started: ____________    Date finished: ____________

## A. Before you start (on your PC)

- [ ] Have: the T460 (vault), the Inspiron 3500 (monitor), the Netgear WNDR4300v2, three Ethernet cables, two USB sticks, paper and pen, and a phone.
- [ ] Read [Before you begin](README.md#before-you-begin) and [Network architecture](README.md#network-architecture).
- [ ] Copy this repository to USB stick 1 for the [setup script](README.md#setup-script-instead-of-typing-the-steps) (first `Copy-Item` command there). Needed only if you use the script.
- [ ] Download the Ubuntu 24.04 ISO and check its hash ([step 5.1](README.md#step-51-install-ubuntu-2404-lts)). Write it to USB stick 2.

## B. Check the vault hardware

- [ ] [Hardware](README.md#hardware) checks 1–7 on the T460. Processor ________ Build ________ TPM ________ Secure Boot ________ ESU enrolled ________

## C. Verizon router

- [ ] [Section 1](README.md#1-harden-the-verizon-cr1000a), items 1–4: password, LAN `192.168.10.1`, Wi-Fi decisions, UPnP and forwards.

## D. Netgear

- [ ] N1 wiring ([section 1b](README.md#1b-set-up-the-netgear-wndr4300v2)): Netgear Internet port to Verizon; vault and monitor to Netgear LAN ports.
- [ ] N2 sign in.
- [ ] N3 firmware. Version: ________
- [ ] N4 administrator password (in Bitwarden later; on paper until then).
- [ ] N5 router mode (Enable Access Point Mode cleared).
- [ ] N6 LAN `192.168.20.1`, DHCP `.100`–`.150`, reservation for the vault (`getmac /v`). The monitor's reservation comes in part F, once Ubuntu is installed.
- [ ] N7 radios and router PIN off. N8 UPnP off. N9 remote management off. N10 no port forwarding.
- [ ] N11 WAN Setup. N12 IPv6: Disabled offered? ________
- [ ] N13 backup `.cfg` saved to a USB stick (never to this repository).

## E. Vault

- [ ] Rename to `BANK-VAULT` ([Computer names](README.md#computer-names-and-lan-monitoring)).
- [ ] [Step 1](README.md#step-1-accounts-one-administrator-two-standard-users) accounts Bank and Everyday.
- [ ] [Step 3.1](README.md#step-31-prepare-the-accounts) sign in to Bank and Everyday once each, open Edge, sign out. **Before the Edge lock or the setup script:** they need these profiles.
- [ ] [Step 4](README.md#step-4-bitlocker-drive-encryption) BitLocker. Recovery key written on paper and stored safely.
- [ ] [Step 5](README.md#step-5-microsoft-defender) Defender. [Step 6](README.md#step-6-memory-integrity) memory integrity.
- [ ] **Before step 11 (USB drives off):** make the log key and copy the public key to a USB stick ([step 5.6](README.md#step-56-let-the-vault-send-its-firewall-log), 5.6h and 5.6i). If you use the script, also copy the repository from USB stick 1 now.
- [ ] Choose **one** route:
  - [ ] By hand: [step 2](README.md#step-2-user-account-control-always-ask-for-a-password), [step 3](README.md#step-3-lock-the-screen-after-10-minutes), [step 7](README.md#step-7-windows-firewall), [step 8](README.md#step-8-remote-access-off), [step 3.2](README.md#step-32-all-accounts-bitwarden-and-no-edge-password-saving), [step 3.3](README.md#step-33-bank-account-lock-edge), then [step 9](README.md#step-9-wired-only-turn-off-wi-fi), [step 10](README.md#step-10-printing-off-skip-if-you-print-from-the-vault), [step 11](README.md#step-11-usb-drives-off-optional) as you choose.
  - [ ] Or the [setup script](README.md#setup-script-instead-of-typing-the-steps): `-WhatIf` first, then the real run. Backup folder: ______________________
- [ ] [Step 12](README.md#step-12-updates-and-firmware) updates and firmware. BIOS version: ________
- [ ] [Step 13](README.md#step-13-restart-and-recheck) restart and recheck every step's check.
- [ ] [Step 3.4](README.md#step-34-bank-account-check-from-the-inside) from inside Bank: `edge://policy`, chase.com opens, example.com blocked, Bitwarden present, SmartScreen on, policy write refused.
- [ ] [Step 3.5](README.md#step-35-bitwarden) Bitwarden signed in, in each account; two-step login on; recovery code on paper.

## F. Monitor

- [ ] [Step 5.1](README.md#step-51-install-ubuntu-2404-lts) install Ubuntu with disk encryption. Passphrase and password in Bitwarden.
- [ ] Name `bank-monitor` ([Computer names](README.md#computer-names-and-lan-monitoring)).
- [ ] [Step 5.2](README.md#step-52-updates) updates. [Step 5.3](README.md#step-53-firewall-and-wired-only) firewall and Wi-Fi off. [Step 5.4](README.md#step-54-find-the-ethernet-adapter) adapter name: ________
- [ ] Back on the Netgear (N6): reserve `192.168.20.11` for the monitor's MAC address, then restart the monitor.
- [ ] [Step 5.5](README.md#step-55-watch-the-lan) ARP shows only the Netgear, the vault and the monitor.
- [ ] [Step 5.6](README.md#step-56-let-the-vault-send-its-firewall-log) 5.6a–5.6g on the monitor. Fingerprint: ______________________
- [ ] 5.6, install the vault's public key from the USB stick on the monitor.
- [ ] 5.6j on the vault: the fingerprint matches.
- [ ] [Step 5.7](README.md#step-57-send-and-read-the-log-weekly-and-whenever-something-looks-wrong) first log sent and read.

## G. Test the network

[Section 6](README.md#6-test-the-network). Write each result; a gap is recorded, not fixed here.

- [ ] 6.1 ________ 6.2 ________ 6.3 ________ 6.4 ________ 6.5 ________
- [ ] 6.6 (gap) ________ 6.7 ________
- [ ] 6.8 ________ 6.9 ________ 6.10 ________ 6.11 ________
- [ ] 6.12 (gap) ________ 6.13 ________ 6.14 ________

## H. First bank sign-in

- [ ] Signed in to **Bank** (never Everyday or the administrator).
- [ ] Typed the bank's address, or used a bookmark you made from a typed address ([section 4](README.md#4-safe-banking-routine)).
- [ ] Bitwarden filled the password; the bank's strongest MFA or passkey is on.
- [ ] Account alerts turned on at the bank.
- [ ] If a bank page was blocked: the domain was confirmed with the bank before adding it ([step 3.4](README.md#step-34-bank-account-check-from-the-inside)). Domains added: ______________________

## I. Keep on paper, stored safely

- [ ] BitLocker recovery key. Bitwarden recovery code. The Netgear backup `.cfg` (on USB). The setup script's backup folder name.
- [ ] Replace the vault before **October 12, 2027** ([Hardware](README.md#hardware)). Plan the Netgear's replacement ([network configurations](NETWORK-ARCHITECTURE.md)).
