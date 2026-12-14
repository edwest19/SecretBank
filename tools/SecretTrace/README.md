# SecretTrace: experimental LAN observations

<!-- AI-generated (Claude): the Windows "Dell" is now "the capture computer" (Windows, since LanWatch needs Npcap) and "Lenovo" is "the vault". -->

SecretTrace is an **offline research prototype**, not an intrusion detector, fraud detector, firewall or proof that a network is secure. It trains a small HMM on a previously collected session and prints surprise scores for a later session. It does not automatically alert, block, upload data, or infer whether traffic was malicious or reached a protected application. The collector is [SecretBank.LanWatch](../SecretBank.LanWatch/README.md); see its capture permissions and seven-day cleanup limitations.

The HMM implementation and random generator are copied unmodified from [SecretModel](https://github.com/edwest19/SecretModel/tree/764c3951022c025dbdcd5b47c021638528667f81/src/SecretModel.Core/Hmm) commit `764c3951022c025dbdcd5b47c021638528667f81`. Its MIT license and copyright notice are included in `vendor/SecretModel/LICENSE`. SecretModel's transaction features and fraud results are **not** applicable to network traffic.

## Verify what the capture computer can see

On an ordinary learning switch, frames for a known unicast destination normally go to that destination's port, not every port; see [Cisco's traffic mirroring explanation](https://www.cisco.com/c/en/us/td/docs/iosxr/cisco8000/traffic-mirroring/b-traffic-mirroring-configuration-guide-cisco8k/traffic-mirroring-overview/how-traffic-mirroring-works-on-a-hub-8k.html). This depends on the equipment and its state: broadcasts, multicast, unknown-unicast flooding, mirror ports, VLANs and capture settings can change observations. **The actual home network has not been tested.** The current monitor opens its adapter without promiscuous mode, so even traffic physically mirrored to it may not be delivered to the capture. A future mirror setup would require its own explicit design and testing.

With permission, use the same wiring you plan to use and document the topology, chosen capture adapter, both computers' addresses, and times:

1. Start a bounded capture on the capture computer. Generate an identifiable **positive control directed to the capture computer** from the vault, such as a connection to a temporary listener on the capture computer, if an already-authorized firewall rule allows it. Confirm the listener and connection work and correlate the addresses, port and time. Stop the listener afterward. If the positive control is not visible, troubleshoot the adapter, capture and firewall first.
2. Separately generate a known vault-to-router unicast request, such as opening the Netgear's local administration page without entering credentials. Confirm on the vault that the request occurred. Compare its time and endpoints with the capture. ARP broadcasts may be visible even when the subsequent unicast frames are not.
3. Repeat with IPv6 only if it is actually configured and the target is reachable. Record what you saw and did not see, capture statistics and any errors. These observations apply only to the tested traffic, topology and time. Absence of packets is not proof of safety.

Seeing an incoming SYN on the capture computer or a broadcast is evidence of an observed packet, **not** proof that a vault service accepted it. For evidence of blocked or accepted attempts at the vault, independently inspect its Windows Firewall logs and application/endpoint logs, and compare timestamps and addresses. Firewall logs must first be enabled and configured with appropriate size, retention and access controls; enabling logs can affect privacy and disk usage. Netgate can later provide another observation point if configured. Neither a single-computer capture nor a model can establish what passed a boundary it cannot observe.

## Collect and study

Capture two separate sessions with the same capture interface using the collector's `--output-dir`. Use a representative, reviewed baseline first for at least 10 complete minutes, then a later independent session for at least one complete minute. Longer and varied legitimate activity is needed for meaningful research; ten minutes is only a minimum for running the code. Record authorized test activity and system changes separately. Do not include an uncontrolled attack in the baseline or assume the baseline is clean. Endpoints, timestamps and ports in these files are sensitive.

From the repository root:

```powershell
dotnet run --project .\tools\SecretTrace -- study 'C:\SecretTraceData\<earlier-training-file>.jsonl' 'C:\SecretTraceData\<later-test-file>.jsonl'
```

Use actual distinct file names. The study reads files locally and prints results; it saves no model or results. It requires the same Npcap interface, non-overlapping chronological sessions, an end record and matching packet counts. It rejects size-limited sessions and sessions reporting nonzero Npcap drops. A zero count is **not** proof of complete capture; dropped packets can be unreported, the capture computer can sleep, clocks can change, and the switch may not deliver traffic. Incomplete files and capture errors must not be interpreted as normal behavior.

For each complete minute, the prototype counts observed TCP SYNs without ACK and distinct destination ports among those SYNs across the whole interface. Each count is bucketed as 0, 1, 2–4 or 5+, giving 16 possible symbols. It fits a two-state discrete HMM using SecretModel's training algorithm, then mixes each probability row with 1% uniform probability to avoid impossible unseen symbols. It scores the later session from a fresh initial state and prints per-minute negative log likelihood. A higher number means less expected by this particular model; no threshold, probability of attack, probe attribution, or alert is provided. Partial final minutes are excluded. Background legitimate traffic, retransmissions, floods and protocol blind spots can all affect counts.

## Research plan before relying on alerts

1. Verify visibility and loss as above; use firewall and endpoint evidence where the capture computer cannot observe. Do not weaken the vault firewall to collect data.
2. Collect multiple separate, reviewed normal sessions covering updates and expected changes; keep a chronological holdout separate from training and retain human-readable labels outside the captures.
3. With authorization, create narrowly scoped known test events against a designated test listener, alongside benign controls. Record ground truth, timestamps and endpoint logs. Never scan external or unapproved networks.
4. Compare simple count/rate rules against the HMM on held-out sessions. Measure missed labeled tests, false alerts per day, data loss, and detection delay; include quiet, busy and changed-network periods. A model trained on one 10-minute session and synthetic checks cannot establish these rates.
5. Only consider operational alerting after reviewing results, false positives, drift, model poisoning, privacy, retention and recovery. Periodic review and new validation are required. No result guarantees absence of leaks or fraud.

The current tests use synthetic frames and sessions. Windows/Npcap capture and real-world detection have not been verified by this repository.
