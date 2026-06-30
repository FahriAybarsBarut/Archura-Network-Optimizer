# Archura Network Optimizer

Archura Network Optimizer is a Windows-focused diagnostics and optimization core for:

- low-latency gaming stability
- packet-loss analysis and source separation
- DNS/DoH decision support
- MTU/MSS test-first optimization
- throughput-oriented download/upload profiles
- operator-aware recommendation flows for Turkey

## Realism Rule

This project does **not** claim impossible results.

- It cannot beat physical limits such as distance, ISP backbone routing, server location, or line quality.
- It can optimize local Windows-side issues like wrong DNS choices, unnecessary proxy/tunnel layers, MTU mismatch, local packet-loss factors, and conflicting background services.
- Every optimization is designed as reviewable and reversible (dry-run + rollback plan + command logging).

## Network Optimization Module

The `Ag Optimizasyonu / Gaming & Network Boost` scope is implemented with:

- `NetworkDiagnosticsService` for ping/jitter/loss/DNS/tunnel/proxy/traceroute checks
- `DnsBenchmarkService` for multi-provider DNS performance scoring
- `MtuOptimizerService` for path MTU discovery and reversible MTU updates
- `TcpOptimizerService` for TCP global + multimedia profile planning (safe/aggressive/default)
- `NetworkProfileService` for gaming/throughput/discord/default/custom profile management
- `BufferbloatAnalyzerService` for honest bufferbloat suspicion reports
- `BandwidthMonitorService` for active process network usage summaries
- `GameServerProfileService` for platform-specific server test profiles and TCP fallback

The UI contract model for the tab/cards is exposed in:

- `src/ArchuraNetworkOptimizer/UI/NetworkOptimizerTabViewModel.cs`

## Desktop UI (WPF)

A dedicated desktop interface is available in:

- `src/ArchuraNetworkOptimizer.App`

Design direction:

- no purple-heavy visuals
- technical/structured layout with sharp icon blocks
- clear card-based diagnostics workflow
- high-contrast, operator-friendly readability for long sessions

## Gaming / Low Latency Optimization

- This app cannot push ping or speed beyond physical and ISP limits.
- It can still improve stability by diagnosing and correcting local Windows network settings, DNS choices, MTU issues, proxy/tunnel conflicts, and packet-loss symptoms.
- Ethernet is recommended for best consistency.
- On Wi-Fi, signal quality, channel congestion, and router quality remain critical.
- If packet loss exists up to the gateway, the issue is usually local network/router/Wi-Fi.
- If gateway is clean but external loss exists, ISP/routing or target service/CDN can be the source.
- If bufferbloat is present, router-side SQM/CAKE/FQ-CoDel is usually the main fix.

## Turkiye Operator Profiles

Operator profiles are intentionally **presets**, not guaranteed outcomes.

- Same operator can behave differently by region, infrastructure, congestion hour, CGNAT policy, modem/router quality, and wireless conditions.
- App logic always prioritizes real measurements before suggesting changes.
- VDSL users: MTU + line quality and PPPoE overhead checks are important.
- Fiber users: routing + DNS/CDN path + bufferbloat behavior is usually more impactful.
- Kablonet/DOCSIS users: upload bufferbloat and congestion-hour impact can be significant.
- Mobile users: signal quality, base-station load, 4G/5G state, and CGNAT are critical.
- CGNAT cannot be removed by this app; operator-side public/static IP option may be required.
- DNS changes do not always reduce ping or increase throughput; benchmark consistency must decide.

Profiles are loaded from:

- `src/ArchuraNetworkOptimizer/Config/operator_profiles_tr.json`

Supported presets include:

- Turk Telekom VDSL/Fiber/Mobil
- TurkNet VDSL/GigaFiber
- Superonline Fiber
- Vodafone Net + Vodafone TR Mobil
- Millenicom
- Netspeed
- Comnet
- Kablonet DOCSIS
- Turkcell Mobil

## Testing

Unit tests cover:

- operator profile parsing and validation
- recommendation engine goal/constraint rules
- CGNAT detection logic
- operator keyword mapping

Run tests:

```powershell
dotnet test
```
