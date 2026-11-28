# Revision history

## Source deliverable clarification

- Record human-readable source as a primary deliverable under D01 and PRJ-R010. Add VAL-012 source review to implementation work packages and milestone acceptance.
- Consolidate illustrative CPU, PPU and APU paths for the preliminary pre-G0 review. Advance P10 with DMA conflict, cancellation and reset boundaries and directed validation cases.
- Begin P11 with APU unit ownership, frame and channel clocks, register/DMA boundaries and initial validation cases.
- Refine the P20 source review with shared CPU addressing and data operations, explicit bus-cycle terminology, and named PPU fields and rendering operations. Extend P11 with get/put frame timing, status read and reset coverage.
- Record the owner's architectural review and final source-review authority for major hardware components. Align P08 bus refresh qualification with the D11 per-bit retention policy and add VAL-BUS-001.
- Extend P11 with channel startup defaults, length and frame-clock collisions, inhibited IRQ status timing and DMC direct-load validation.
- Draft P11 reset-to-first-fetch timing and the earlier RP2A03G DMC stop case. Begin the consolidated P12 contract with pin ownership, raster timing and the ordinary NMI path.
- Add precise hardware naming to PRJ-R010 and the VAL-012 acceptance review. Apply it to the P20 CPU and PPU source examples.
- Record the owner's temporary unattended-session delegation, conditional provisional G0 authority and retained final VAL-012 source acceptance.
- Complete the initial component, machine and frontend contracts and directed validation plan. Record I01–I21, traceability and the provisional G0 readiness decision under the unattended-session delegation.

## Startup decisions and local fixtures — 2026-11-27

- Record owner acceptance of the deterministic D10 startup and reset baseline. The one-period reset hold is provisional pending component contracts.
- Verify six optional local commercial containers and document header-derived metadata, whole-file checksums and chip-payload equivalence. Keep standard validation independent of the commercial fixtures.
- Record owner acceptance of the commercial ROM verification. Revise P08 to illustrate chip-owned clock and pin handling for owner review under D10/D11.
- Propose construction-time shared wires and buses, per-output drive slots and explicit shared-output visibility for D10/D11 review.
- Record final owner approval of the D10/D11 execution model and complete P07/P08. Add targeted validation for SRAM write closure against the previous resolved bus value and known mask, same-timestamp reads and warm reset boundaries.
- Complete the P09 CPU planning baseline with interrupt entry, undocumented-opcode conventions and verification coverage. Begin P10 with RP2A03G ownership and DMA arbitration.

## Digital reference policy follow-up — 2026-11-27

- Record the owner-directed idealized digital boundary and the role of existing hardware, emulator and FPGA references.
- Replace P05/P06 measurement dependencies with documented deterministic baseline choices. Draft P07 signal resolution and P08 execution ordering for review.

## P02/P04 follow-up — 2026-11-27

- Record owner approval of NES-CPU-07 / RP2A03G / RP2C02G-0.
- Record initial NROM scope, later MMC1 expansion, image loading requirements, and header-independent demonstration fixture metadata.
- Begin P05/P06 with an edge derivation, motherboard wiring and decode evidence, and explicit gaps in stock reset timing and revision-specific wiring.

## P03 evidence audit — 2026-11-27

- Record audited evidence and fixture provenance in RES-001. Recommend NES-CPU-07 / RP2A03G / RP2C02G-0 for P02 and keep exact selection open for owner approval.
- Carry forward reset and timing evidence gaps, fixture qualification, and permissions checks. No hardware measurements or implementation tests were performed.

## P01 follow-up to 0.3 — 2026-11-27

- Owner approved the P01 findings and the P03-first research sequence. P01 is complete.
- Clarify major-chip modeling and ancillary abstractions, dependencies for final hardware selection, and joint API/frontend review.
- Distinguish G0 specification approval from implementation verification and release conformance. Record owner approval authority, traceability follow-up, and tooling decision points.

## 0.3 — 2026-11-27
- Move all specification directories under `docs/`; update repository-root-relative references and handoff.
- Settle .NET 10 and MIT licensing; add root LICENSE and .gitignore.
- Update D15, add D24–D26 and PRJ-R017; retain all earlier IDs.
- No implementation or hardware research performed.

## 0.2 — 2026-11-27
- Adopt SD-NES identity and repository/namespace naming.
- Settle North American NTSC NES-001 scope; exact CPU-06/G-series candidate remains unverified.
- Exclude CIC authentication and expansion port; preserve normal reset semantics.
- Clarify executable documentation, no runtime AI dependency, and philosophical prior art.
- Explicitly defer physical front panels and remote adapters.
- Update P01 handoff for owner-created repository; retain G0 approval requirement.
- Add PRJ-R015/R016 traceability entries. No production implementation, hardware research or test execution performed in this revision.

## 0.1 — 2026-11-26
Initial planning baseline and twenty planning assignments.
