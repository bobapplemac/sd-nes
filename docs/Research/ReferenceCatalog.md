# RES-001 — Reference research plan
Revision 0.3 | Candidate catalog; links and applicability not audited in this drafting pass

Use existing documentation as normative material only after review for target hardware applicability. Prefer corroborated hardware observations, original schematics and silicon research to emulator consensus; evidence quality and relevance outweigh a rigid ranking. Record contradictions, measurement limitations and unknowns. Do not copy substantial third-party material; preserve references and licenses. Local copies only where permitted.

| Candidate | Starting location | Intended use |
|---|---|---|
| NESdev Wiki | https://www.nesdev.org/wiki/Nesdev_Wiki | System and chip behavior, timing, cartridges, tests |
| Visual6502 | http://www.visual6502.org/ | Internal CPU organization and signal traces |
| Visual 2C02 | https://www.nesdev.org/wiki/Visual_2C02 | PPU reverse engineering |
| Perfect6502 | https://github.com/mist64/perfect6502 | CPU reference traces; verify variant limitations |
| SingleStepTests | https://github.com/SingleStepTests | CPU datasets; verify Ricoh variant, expected coverage and license |
| NESdev test catalog | https://www.nesdev.org/wiki/Emulator_tests | Candidate integration ROMs |
| Mesen 2 | https://github.com/SourMesen/Mesen2 | Secondary corroboration and test comparisons |
| MiSTer NES | https://github.com/MiSTer-devel/NES_MiSTer | Alternative hardware-oriented design, secondary reference |
| Nuked-MD | https://github.com/nukeykt/Nuked-MD | Architectural/philosophical prior art: software reconstruction of digital hardware; not NES timing evidence |
| Nuked-OPL3 | https://github.com/nukeykt/Nuked-OPL3 | Inspiration for portable chip modeling; not a mandatory coding-style or fidelity model |

## Source register schema
ID, title, author/project, URL, exact revision/commit, date accessed, section/line, relevant hardware revision, observation/claim, method, limitations, license, corroborating/conflicting IDs, approval status. Pin article revisions rather than only live URLs where possible. Include direct links to evidence in each implementation spec and in source comments for non-obvious behaviors.

## Required first research outputs
Verify selected NES-001 console family and choose exact board and chip revisions; establish schematic/pinout availability; map clock phases and reset/interrupt relationships; identify independently verifiable test data and legal acquisition procedures; identify exact game editions and cartridge hardware. Record gaps as blocking, bounded/deferred or accepted abstraction (owner approval required). Do not assert that all evidence exists before auditing it.
