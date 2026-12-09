# Banking network architecture options

These are designs to evaluate, **not an existing or verified deployment**. The user identified the Netgear as a WNDR4300v2 router; its actual connections, mode, firmware, support status, and rules still need inspection. TP-Link "AC600" does not identify a particular model or even necessarily a router. Get the exact model and hardware version from its label before considering it.

## What zero trust means here

[NIST SP 800-207](https://csrc.nist.gov/pubs/sp/800/207/final) says network location alone must not grant implicit trust; access decisions should authenticate and authorize the user and device. Segmentation is useful, but by itself does not implement zero trust. A home user cannot control the banks' identity systems or enforce their own device-attestation policies on those services.

Apply the principles where practical: use a supported, patched banking device and gateway; separate the banking and general networks; use a standard account, unique credentials and the strongest institution-supported MFA/passkeys; require TLS; minimize services and privileges; review logs and updates; and verify controls periodically. No option below guarantees safety or makes other applications obey Edge's URL policy.

## Common example

```text
Internet / ONT
    |
Verizon CR1000A: 192.168.10.1/24
    |-- Dell: 192.168.10.11 (general network)
    |
    +-- [WAN / Internet port] banking gateway
            [LAN port]: 192.168.20.1/24
                    |
                 Vault: 192.168.20.10 (wired only)
```

The banking gateway can be a dedicated firewall, the Netgear in router mode with stock firmware, or the Netgear with OpenWrt. These are **alternatives**, not devices to install simultaneously. Addresses are examples; choose non-overlapping ranges and check the actual addresses before applying rules. If the gateway uses DHCP on WAN, reserve its WAN address on the Verizon router; reserve the vault's address on the banking gateway, not the Verizon router. Do not rely on IP or MAC addresses as authentication.

Connect the Dell to a Verizon LAN port and the gateway's **WAN** port to another Verizon LAN port; connect the vault only to a gateway **LAN** port. Do not connect its LAN to the Verizon LAN, and do not use access-point/bridge mode. Disable or disconnect vault Wi-Fi and other alternate network paths. Disable wireless radios on the banking gateway if unused. The router's management interface is an access path too, not the same as forwarded traffic.

For all choices, disable UPnP, WAN-side administration, port forwards, port triggering, and DMZ unless a specific requirement has been assessed; use strong unique administrator credentials and apply supported firmware updates. Back up configurations securely before changes. Follow the [Verizon guide](https://scache.vzw.com/content/dam/support/pdf/user_guide/cr1000a-verizon-router-user-guide.pdf) and the [WNDR4300v2 guide](https://www.downloads.netgear.com/files/GDC/WNDR4300v2/WNDR4300v2_UM_23dec2014.pdf) for exact menus. Verizon firewall maximum security can affect outbound services, and placing the gateway behind it introduces double NAT.

## 1. Supported dedicated firewall (recommended)

Use an actively maintained firewall appliance or router with at least two Ethernet interfaces: WAN to the Verizon LAN and a dedicated LAN for the vault. If using VLANs instead of separate physical ports, the switch and all intervening ports must support and correctly enforce VLAN tagging; an ordinary unmanaged switch cannot enforce VLAN separation. Before buying, check the vendor's security-update lifetime, IPv4/IPv6 firewall capabilities, rule ordering, logging, local management protections, and ability to block upstream private networks. Review the network diagram and exact port mapping against the device's documentation.

Configure stateful firewall rules and verify both address families:

| Traffic | Intended policy |
| --- | --- |
| General/Verizon LAN to vault | Deny unsolicited inbound and all port forwards; log denied attempts where practical. Permit established return traffic only for explicitly allowed vault-initiated sessions. |
| Vault to general/Verizon LAN | Deny new connections to the Verizon subnet and other nonessential private/local networks. Do not infer this protection from NAT. |
| Vault to Internet | Allow only the services required for banking, DNS, time and updates, subject to the gateway's actual capabilities. Start restrictive, observe and add independently verified requirements; test updates before banking. |
| Access to gateway itself | Separate router-input rules from forwarding rules. Allow only necessary DHCP/DNS and management from a trusted local administrator; deny WAN management. Disable unnecessary services. |

This is a **policy objective**, not a ready-to-import rule set. DNS may require an explicit exception if the gateway forwards DNS to the Verizon router; preferably use a chosen trusted resolver directly or document the narrow gateway-to-resolver exception. DHCP, NTP, IPv6 neighbor discovery, and gateway management have their own flows. Avoid broad exceptions to `192.168.10.0/24` or arbitrary private networks merely to restore connectivity. A deny on forwarded vault traffic does not itself control connections **from the gateway** or its input services.

Network IP/port rules cannot reliably enforce a four-bank hostname allowlist: banks and updates use changing IPs, shared infrastructure and third-party services. DNS filtering and Edge policies add layers but are not complete device-wide controls. A supported application-control policy and a carefully managed egress filtering solution may further reduce risk; assess maintenance and recovery before enabling them.

## 2. Existing Netgear with stock firmware

Use the common diagram in **router mode**, with its WAN on the Verizon LAN and the vault on the Netgear LAN. First verify the exact WNDR4300v2 support page, firmware and security-update status with NETGEAR; do not assume the WNDR4300 v1 support page describes v2. If the installed firmware is no longer receiving security updates, replace this gateway or evaluate a supported alternative rather than treating it as a long-term security boundary.

With current firmware, configure a distinct LAN subnet, disable wireless if unnecessary, turn off UPnP and remote management, and remove port forwarding, triggering and DMZ. Review the manual and interface for inbound and outbound rules, including IPv6 and access to router services. Do not assume the Verizon router can filter traffic between devices on its own LAN or that stock Netgear firmware can implement the full policy table above.

**Limitation:** A separate WAN/LAN and stateful inbound filtering can reduce unsolicited connections into the vault, but NAT is not zero trust and the vault may still initiate connections to the Dell or Verizon management interface. If the stock firmware cannot explicitly block those flows or enforce IPv6, the two-way policy is **not met**. Use option 1 or 3 for stronger enforcement, subject to verification. No pass/fail claim should be made until the tests below are run.

## 3. Netgear with OpenWrt (experimental)

[OpenWrt lists the WNDR4300 v2](https://openwrt.org/toh/hwdata/netgear/netgear_wndr4300_v2) as supported; check the current stable release and exact hardware revision before acting. Its [model-specific installation page](https://openwrt.org/toh/netgear/wndr4300_v2) documents recovery concerns and a possible brick during factory installation. **Do not flash based on a generic guide or an image for v1.** Review the current model-specific procedure, supported release, image type and checksum, backup and recovery method, and your ability to recover the device first. Flashing can disrupt the network or permanently disable the router; this repository does not flash it or provide a guaranteed recovery procedure.

After a successful installation, configure the common WAN/LAN topology and apply the option 1 policy using the current release's [OpenWrt firewall documentation](https://openwrt.org/docs/guide-user/firewall/firewall_configuration). In particular, distinguish input rules for the router itself from forwarding rules, deny new WAN-to-LAN traffic, deny vault forwarding to the upstream LAN/private networks **before** broader Internet allows, and keep only necessary local infrastructure access. Default LAN-to-WAN forwarding alone permits access to the Verizon network and is insufficient. Verify actual rule precedence and both IPv4 and IPv6; don't assume that adding a rule makes it effective.

Maintain OpenWrt security updates throughout its supported lifecycle. Installation and policy configuration are manual and require local administrative access, a backup and recovery path, and the tests below.

## IPv6 and alternate paths

Do not assume IPv4 NAT or IPv4 firewall rules cover IPv6. Enforce equivalent separation with a working IPv6 firewall on both gateways, or, if that cannot be configured and verified, deliberately disable IPv6 routing on the banking gateway and verify no global IPv6 connectivity from the vault. Disabling IPv6 on one component does not prevent tunnels or other bypasses, and link-local IPv6 may still exist. Review and restrict transition tunnels and alternate interfaces; if they cannot be controlled, record the gap rather than claim complete isolation. Do not disable IPv6 without assessing the impact on connectivity and updates.

## Verification before relying on a design

Record wiring, firmware versions, rule order, IPv4 and IPv6 addresses, profiles, and results. Test with authorization and non-sensitive traffic; maintain local recovery access. Start a temporary test listener on the vault and on the Dell, bind it to the relevant interface, and **first confirm each listener works locally**. Stop the listeners after testing. Test both families when available; Windows `Test-NetConnection` can check a chosen TCP port and address. Use real reachable addresses, not just ping, and confirm any failures in firewall logs where available.

1. **General to vault:** From the Dell, attempt the vault's listener over IPv4 and IPv6. It should fail under the proposed inbound policy. Check port forwards and gateway management separately. A failure from NAT or a host firewall does not prove which layer blocked it.
2. **Vault to general:** From the vault, attempt the Dell's reachable listener and the Verizon management interface. Both should fail if the two-way policy is actually enforced. With stock Netgear these may succeed; record that as a failure, not a pass. Confirm that the gateway itself is not able to proxy the prohibited access through DNS or another service.
3. **Infrastructure and Internet:** From the vault, verify DHCP, the chosen DNS resolver, correct time, legitimate bank sign-in/MFA and Windows and Edge security updates. Verify blocked Edge sites separately with `edge://policy`. An operational browser does not prove device-wide egress restriction.
4. **IPv6 and bypass:** Inspect global IPv6 addresses, routes and connectivity from the vault; test direct IPv6 to the Dell if an address and route exist. Check alternate adapters, VPNs and tunnels and review both gateways' IPv6 rules. If IPv6 is intentionally unavailable, record evidence that global IPv6 traffic cannot route, not merely that the IPv4 test passed.
5. **Maintenance:** Recheck after firmware updates, changed rules or topology. Periodically review logs and alerts, test recovery access, and monitor the gateway's and operating system's update support.

These tests establish only the observed behavior for the tested services, addresses, interfaces and time. They do not prove complete isolation, authenticate devices, or guarantee protection against a compromised vault, router, DNS service, bank session, or social engineering.
