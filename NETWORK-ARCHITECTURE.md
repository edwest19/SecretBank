# Banking network configurations

<!-- AI-generated (Claude): "Dell" renamed "monitor" (Dell Inspiron 15 3000, Ubuntu); Ubuntu test command added. -->

**Design:** the Verizon CR1000A (`192.168.10.1/24`) has three wired connections: `HOME-MONITOR` (Dell XPS 8300, Windows 10), `BANK-MONITOR` (Dell Inspiron 15 3000, Ubuntu) and `BANK-GATE` (a **Netgate 1100**, WAN `192.168.10.11`). `BANK-MONITOR` is `192.168.10.10`. `BANK-VAULT` (Lenovo T460) is behind the Netgate, so the Verizon router sees only the Netgate's WAN port. Inspect the actual wiring, modes, firmware and rules, and run the tests below, before relying on it.

## What zero trust means here

[NIST SP 800-207](https://csrc.nist.gov/pubs/sp/800/207/final) says network location alone must not grant implicit trust; access decisions should authenticate and authorize the user and device. Segmentation is useful, but by itself does not implement zero trust. A home user cannot control the banks' identity systems or enforce their own device-attestation policies on those services.

Apply the principles where practical: use a supported, patched banking device and gateway; separate the banking and general networks; use a standard account, unique credentials and the strongest institution-supported MFA/passkeys; require TLS; minimize services and privileges; review logs and updates; and verify controls periodically. No option below guarantees safety or makes other applications obey Edge's URL policy.

## Common example

```text
Internet / ONT
    |
Verizon CR1000A: 192.168.10.1/24
    |
    +-- HOME-MONITOR (wired, Dell XPS 8300, Windows 10)
    +-- BANK-MONITOR: 192.168.10.10 (wired, Ubuntu)
    +-- BANK-GATE (Netgate 1100): WAN 192.168.10.11
            LAN 192.168.20.1/24
                |-- BANK-VAULT: 192.168.20.10 (wired)
```

The banking gateway is the Netgate firewall. Addresses are examples; choose non-overlapping ranges and check the actual addresses before applying rules. If the gateway uses DHCP on WAN, reserve its WAN address on the Verizon router; reserve the vault's address on the banking gateway, not the Verizon router. Do not rely on IP or MAC addresses as authentication.

Connect the gateway's **WAN** port to a Verizon LAN port; connect the vault to a gateway **LAN** port. Do not connect the gateway's LAN to the Verizon LAN, and do not use access-point/bridge mode. Disable or disconnect vault Wi-Fi and other alternate network paths. Disable wireless radios on the banking gateway if unused. The router's management interface is an access path too, not the same as forwarded traffic.

**Tradeoff:** `HOME-MONITOR`, `BANK-MONITOR` and `BANK-GATE` share the Verizon LAN, and the Verizon router cannot filter traffic between them. `BANK-VAULT` is behind the Netgate, so the monitor reaches it only through the Netgate's rules. Harden every computer and do not claim full isolation. The monitor normally sees broadcasts, multicasts and its own traffic, **not** the vault's unicast internet traffic. The [passive monitor](tools/SecretBank.LanWatch/README.md) does not change this or identify updates. Full flow visibility requires a different, explicitly designed observation point, such as a properly configured mirror/TAP or endpoint telemetry.

For all choices, disable UPnP, WAN-side administration, port forwards, port triggering, and DMZ unless a specific requirement has been assessed; use strong unique administrator credentials and apply supported firmware updates. Back up configurations securely before changes. Follow the [Verizon guide](https://www.verizon.com/content/dam/verizon/support/consumer/documents/internet/verizon-router_user-guide.pdf) and the Netgate documentation for exact menus. Verizon firewall maximum security can affect outbound services, and placing the gateway behind it introduces double NAT.

## Netgate firewall

The Netgate 1100 connects the Verizon LAN (its WAN port) to the vault (its LAN port). `BANK-MONITOR` is wired directly to the Verizon router, not behind the Netgate. Keeping the monitor outside the Netgate separates it from the vault; the visibility limitations above still apply, and a suitable authorized observation point is needed for full flow visibility. The one flow the Netgate allows from the vault to the Verizon LAN, beyond internet access, is the firewall-log upload to the monitor's TCP port 22. The gateway must be an actively maintained model with at least two Ethernet interfaces; check its actual port assignments. If using VLANs instead of separate physical ports, the switch and all intervening ports must support and correctly enforce VLAN tagging; an ordinary unmanaged switch cannot enforce VLAN separation. Check the vendor's security-update lifetime, IPv4/IPv6 firewall capabilities, rule ordering, logging, local management protections, and ability to block upstream private networks. Review the network diagram and exact port mapping against the device's documentation.

Configure stateful firewall rules and verify both address families:

| Traffic | Intended policy |
| --- | --- |
| General/Verizon LAN to vault | Deny unsolicited inbound and all port forwards; log denied attempts where practical. Permit established return traffic only for explicitly allowed vault-initiated sessions. |
| Vault to general/Verizon LAN | Deny new connections to the Verizon subnet and other nonessential private/local networks. Do not infer this protection from NAT. |
| Vault to Internet | Allow only the services required for banking, DNS, time and updates, subject to the gateway's actual capabilities. Start restrictive, observe and add independently verified requirements; test updates before banking. |
| Access to gateway itself | Separate router-input rules from forwarding rules. Allow only necessary DHCP/DNS and management from a trusted local administrator; deny WAN management. Disable unnecessary services. |

This is a **policy objective**, not a ready-to-import rule set; the tests below check it. DNS may require an explicit exception if the gateway forwards DNS to the Verizon router; preferably use a chosen trusted resolver directly or document the narrow gateway-to-resolver exception. DHCP, NTP, IPv6 neighbor discovery, and gateway management have their own flows. Avoid broad exceptions to `192.168.10.0/24` or arbitrary private networks merely to restore connectivity. A deny on forwarded vault traffic does not itself control connections **from the gateway** or its input services.

Network IP/port rules cannot reliably enforce a four-bank hostname allowlist: banks and updates use changing IPs, shared infrastructure and third-party services. DNS filtering and Edge policies add layers but are not complete device-wide controls. A supported application-control policy and a carefully managed egress filtering solution may further reduce risk; assess maintenance and recovery before enabling them.

## IPv6 and alternate paths

Do not assume IPv4 NAT or IPv4 firewall rules cover IPv6. Enforce equivalent separation with a working IPv6 firewall on both routers, or, if that cannot be configured and verified, deliberately disable IPv6 routing on the banking gateway and verify no global IPv6 connectivity from the vault. Disabling IPv6 on one component does not prevent tunnels or other bypasses, and link-local IPv6 may still exist. Review and restrict transition tunnels and alternate interfaces; if they cannot be controlled, record the gap rather than claim complete isolation. Do not disable IPv6 without assessing the impact on connectivity and updates.

## Verification before relying on a design

Record wiring, firmware versions, rule order, IPv4 and IPv6 addresses, profiles, and results. Test with authorization and non-sensitive traffic; maintain local recovery access. Start a temporary test listener on the vault and on the monitor, bind it to the relevant interface, and **first confirm each listener works locally**. Stop the listeners after testing. Test both families when available; On the vault, Windows `Test-NetConnection` can check a chosen TCP port and address; on the Ubuntu monitor, `nc -vz <address> <port>` does the same. Use real reachable addresses, not just ping, and confirm any failures in firewall logs where available.

1. **Monitor to vault:** From the monitor, attempt the vault's listener over IPv4 and IPv6. The Netgate should block it, and the vault's LAN address is not routable from the Verizon LAN. Review enabled Windows inbound rules and check port forwards and gateway management separately. A failure does not prove which layer blocked it.
2. **Vault to monitor and upstream:** From the vault, attempt the monitor's reachable listener and the Verizon management interface. only the log-upload flow to the monitor's TCP port 22 should succeed; other monitor ports and the Verizon management interface should be blocked by the Netgate. Record any other success as a gap rather than a pass. Confirm that the gateway itself is not able to proxy prohibited access through DNS or another service.
3. **Infrastructure and Internet:** From the vault, verify DHCP, the chosen DNS resolver, correct time, legitimate bank sign-in/MFA and Windows and Edge security updates. Verify blocked Edge sites separately with `edge://policy`. An operational browser does not prove device-wide egress restriction.
4. **IPv6 and bypass:** Inspect global IPv6 addresses, routes and connectivity from the vault; test direct IPv6 to the monitor if an address and route exist. Check alternate adapters, VPNs and tunnels and review both routers' IPv6 rules. If IPv6 is intentionally unavailable, record evidence that global IPv6 traffic cannot route, not merely that the IPv4 test passed.
5. **Maintenance:** Recheck after firmware updates, changed rules or topology. Periodically review logs and alerts, test recovery access, and monitor the gateway's and operating system's update support.

These tests establish only the observed behavior for the tested services, addresses, interfaces and time. They do not prove complete isolation, authenticate devices, or guarantee protection against a compromised vault, router, DNS service, bank session, or social engineering.
