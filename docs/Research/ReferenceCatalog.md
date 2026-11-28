# RES-001 — Reference research plan
Revision 0.3 | P03 audit completed 2026-11-27

[P03 evidence audit](P03EvidenceAudit.md) records the reviewed sources, their applicability and limits, and the reference configuration recommended for P02. The list below remains a discovery index for later subsystem work.

Start with applicable schematics, chip documentation, published hardware findings and established validation suites. Where these leave a gap, compare credible accuracy-oriented emulators, FPGA implementations or hardware reference models. Agreement can establish a reasonable initial baseline at the resolution the references cover. Record the agreement and any shared provenance or known limitations. An implementation can corroborate observable behavior at its own resolution. Claims about silicon or finer timing require evidence at that resolution.

For analog-dependent or otherwise underspecified behavior, record the deterministic default, alternatives if they materially affect behavior, supporting references, and a test or observation that would trigger a review. Distinguish hardware observations, reverse-engineered findings, implementation practice and SD-NES assumptions. Resolve conflicts that affect the contract and document residual uncertainty. Original measurements are outside initial scope. Consider them later only for a significant unresolved discrepancy, after exhausting applicable documentation, implementations and suites. Respect licenses and refer to third-party material by link where possible.

| Candidate | Starting location | Intended use |
|---|---|---|
| NESdev Wiki | https://www.nesdev.org/wiki/Nesdev_Wiki | System and chip behavior, timing, cartridges, tests |
| Visual6502 | http://www.visual6502.org/ | Internal CPU organization and signal traces |
| Visual 2C02 | https://www.nesdev.org/wiki/Visual_2C02 | PPU reverse engineering |
| Perfect6502 | https://github.com/mist64/perfect6502 | CPU reference traces; verify variant limitations |
| SingleStepTests | https://github.com/SingleStepTests | CPU datasets; verify Ricoh variant, expected coverage and license |
| NESdev test catalog | https://www.nesdev.org/wiki/Emulator_tests | Candidate integration ROMs |
| Mesen 2 | https://github.com/SourMesen/Mesen2 | Accuracy-oriented behavioral reference and baseline defaults |
| Nintendulator | https://github.com/quietust/nintendulator | Independent implementation comparison for CPU startup/reset and other cycle-visible behavior |
| MiSTer NES | https://github.com/MiSTer-devel/NES_MiSTer | FPGA implementation reference where hardware-facing timing or wiring is relevant |
| Nuked-MD | https://github.com/nukeykt/Nuked-MD | Architectural/philosophical prior art: software reconstruction of digital hardware; not NES timing evidence |
| Nuked-OPL3 | https://github.com/nukeykt/Nuked-OPL3 | Inspiration for portable chip modeling; not a mandatory coding-style or fidelity model |

## Source register schema
ID, title, author/project, URL, exact revision/commit, date accessed, section/line, relevant hardware revision, observation/claim, method, limitations, license, corroborating/conflicting IDs, approval status. Pin article revisions rather than only live URLs where possible. Include direct links to evidence in each implementation spec and in source comments for non-obvious behaviors.

## Follow-up research outputs
P02 uses the P03 audit for exact board and chip selection. P04 identifies the game editions and cartridge hardware. P05/P06 establish clock, reset and wiring contracts, and P17 qualifies specific fixtures and expected results. Record gaps as blocking, bounded/deferred or accepted abstraction with owner approval as applicable.
