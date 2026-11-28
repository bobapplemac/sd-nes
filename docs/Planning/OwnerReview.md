# Owner review and temporary delegation

## Unattended session authorization

On 2026-11-27 the project owner delegated autonomous work for the unattended session. This record carries the authorization across context compactions and subsequent iterations of the same session. It ends when the owner returns and supersedes the delegation, withdraws it, or the unattended work concludes. Standing decision and acceptance authority remains with the project owner.

- Continue remaining planning packages in dependency order without routine approval requests. Apply the established digital fidelity boundary, source quality requirements and evidence policy. Advance independent work when a material question prevents completion of another package.
- The project owner expressly permits the executing agent to give provisional G0 authorization on the owner's behalf only if the existing readiness criteria are substantively satisfied. Record reviewed evidence, decisions, assumptions and remaining owner review items before enabling any production work. Until then, production implementation and scaffolding remain unauthorized.
- After provisional G0, work through the approved implementation packages in dependency order, complete associated automated validation and make incremental local Git commits at meaningful completion boundaries. Follow the repository's MIT and third-party licensing rules, commercial ROM safeguards and runtime AI exclusion.
- Mark an implemented component with sufficient validation as provisionally validated and awaiting owner source review. Dependent work may use it when its contract and automated validation suffice. Final owner VAL-012 source acceptance for major components remains mandatory.
- Continue across package and milestone boundaries while meaningful authorized work remains. Stop when independent work is exhausted, a material owner decision blocks all remaining work, or execution resources prevent further progress. Deliver a consolidated report covering work, validation, commits, remaining work and prioritized review paths.

[G0 criteria and roadmap](Roadmap.md) · [Planning assignments](PlanningBacklog.md) · [VAL-012](../Validation/ValidationStrategy.md#source-review-val-012)

## Review queue

The [G0 assessment](#g0-readiness-assessment) records provisional authorization separately from the delegation. Final acceptance remains with the owner.

| Priority | Review item | Evidence and limits | Disposition |
|---|---|---|---|
| 1 | Confirm provisional G0 assessment and digital conventions | Review the assessment below, particularly PPU edge placement and races, reset phase and the early RP2A03G DMC behavior. | Provisional decision recorded under the delegation. |
| 2 | CPU, PPU and APU source organization | Trace CPU address preparation through bus completion, PPUCTRL through /NMI publication, and pulse timer reload through the output gate in the [illustrative source review](SourceDesignReview.md). | Owner found the direction satisfactory. The local boundary references were checked at P20. |
| 3 | I02 data bus and shared wires | [DataBus8](../../src/SDNES.Core/Hardware/DataBus8.cs), [driver slots](../../src/SDNES.Core/Hardware/DataBusDriver.cs) and [bus tests](../../tests/SDNES.Core.Tests/Hardware/DataBus8Tests.cs). Trace the $E5 → $55 per-bit retention case and compare qualified low dominance with an unqualified conflict. Driver contributions stay pending until resolution. The caller qualifies the rule from the active circuit. Board-level qualification follows in I04/I09/I14. | Provisionally validated. The standard suite passed 7 tests. |
| 4 | I03 SRAM, mask ROM and motherboard logic | Trace a write closing through /CE or /WE in [MB8416A](../../src/SDNES.Core/Hardware/Mb8416A.cs), then ALE closing in [U2](../../src/SDNES.Core/Hardware/Sn74Ls373AddressLatch.cs). [SRAM tests](../../tests/SDNES.Core.Tests/Hardware/Mb8416ATests.cs) change bus data before and after closure to detect premature resolution and duplicate stores. [Board tests](../../tests/SDNES.Core.Tests/Hardware/BoardLogicTests.cs) cover U3, latch transparency and ROM drive. I04 checks board-level reset ordering. | Provisionally validated. The standard suite passed 16 tests. |
| 5 | I04 oscillator, shared reset and memory wiring | Trace a new PPU address through [Motherboard](../../src/SDNES.Core/Hardware/Motherboard.cs) while CIRAM still sees closing write data. [Motherboard tests](../../tests/SDNES.Core.Tests/Hardware/MotherboardTests.cs) supply scripted CPU boundary and PPU pin changes to verify natural WRAM closure and forced CIRAM cancellation. Actual chip dividers and remaining board pins are integration work. | Provisionally validated. The standard suite passed 19 tests. |
| 6 | I05 CPU register and data paths | In the [CPU core](../../src/SDNES.Core/Hardware/Cpu/CpuCore.cs), trace SBC through one's-complement addition and carry/no-borrow, and compare a software status push with hardware interrupt status. [CPU data-path tests](../../tests/SDNES.Core.Tests/Hardware/Cpu/CpuDataPathTests.cs) compare 524,288 arithmetic combinations with an independent signed/unsigned oracle. Opcode sequencing follows in I06/I07. | Provisionally validated. The standard suite passed 28 tests. |
| 7 | I06 official CPU decode and bus cycles | Follow indexed LDA/STA through [bus cycles](../../src/SDNES.Core/Hardware/Cpu/CpuCore.BusCycles.cs), then trace JSR/RTS and BRK/RTI through [stack cycles](../../src/SDNES.Core/Hardware/Cpu/CpuCore.StackCycles.cs). [CPU trace tests](../../tests/SDNES.Core.Tests/Hardware/Cpu/CpuBusCycleTests.cs) enumerate the 151 official timing paths and selected full bus traces. Remaining opcode values and hardware interrupts belong to I07. | Provisionally validated. The standard suite passed 38 tests. |
| 8 | I07 interrupts, reset and undocumented CPU paths | In [interrupt handling](../../src/SDNES.Core/Hardware/Cpu/CpuCore.Interrupts.cs), trace the old-I poll in SEI and an NMI replacing the vector after a BRK begins. In [undocumented operations](../../src/SDNES.Core/Hardware/Cpu/CpuCore.Undocumented.cs), trace the original-value write through a combined shift/ALU instruction and the held SHX read. [Tests](../../tests/SDNES.Core.Tests/Hardware/Cpu/CpuInterruptAndUndocumentedTests.cs) exercise all opcode bytes, exact JAM and reset traces and selected deterministic undocumented results. The external single-step corpus and SoC timing are later validation. | Provisionally validated. The standard suite passed 52 tests. |

## G0 readiness assessment

**Provisionally authorized on 2026-11-27** on the owner's behalf under the recorded temporary delegation. This is a specification readiness decision. Implementation and release gates still require verification, and major hardware components require final owner source acceptance.

| Established criterion | Assessment and evidence |
|---|---|
| Canonical scope and architecture | D09 identifies CPU-07 / RP2A03G / RP2C02G-0 and D17/D27 identify supported NROM hardware and inputs. The owner reviewed D10/D11 and the detailed source design. No major architecture change was introduced in closing the planning packages. |
| Sufficient component and interface detail | P09–P13 define component state and ownership, routed pins, local edge behavior, address/drive rules, and directed cases. CPU instruction tables and PPU timing tables are incorporated by reference. The joint boundary review checked CPU port strobes, old bus samples, APU status isolation, IRQ/NMI capture and reset/DMA ownership. ARC-005–007 and UI-001–008 define lifecycle, observation and host interfaces. |
| Concrete validation plan | The standard suite uses synthetic data, independent expected outcomes and hardware references. Optional external fixtures have a documented provenance and result qualification path. Component tests and integrated tests have distinct scopes. G0 requires those plans. Hardware tests will run during implementation. |
| Ordered implementation and traceability | Checked that all 21 ordered packages name prior prerequisites, and all 55 traceability rows name implementation or gate coverage and verification. Checked local links and ROM exclusions. Owner VAL-012 review is a separate acceptance obligation for major source. |
| Material unknowns | No unresolved issue found that prevents writing the proposed digital model. Residual behavioral uncertainty has explicit baseline behavior and named verification. A significant discrepancy during implementation invokes change control before affected behavior is accepted. |

### Assumptions to revisit with evidence

- The shared 24-transition reset hold supplies the P09 post-release CPU reads, P11 effective frame restart, and P12 register warmup without relying on host dwell. Exact physical startup timing remains outside this claim.
- P12 defines idealized dot-boundary pin placement and a qualified CPU-port race order. Two descriptions of the same-dot status read use different boundary terminology. Compare the returned flag, /NMI line and CPU recognition separately across the four modeled alignments. Directed tests also qualify the Mesen-derived delayed VRAM transfer and rendering access overlap. A meaningful divergence can require revising local semantics.
- Use early RP2A03G DMC behavior as supported by the dated 1988 canonical-configuration evidence. Package markings alone leave late-G variation possible. Use the directed stop and conflict tests.
- The full optional ROM corpus and licensed redistribution are separate from the required synthetic suite. Some external programs need unsupported cartridge hardware. No claim about passing an unrun fixture is made.
- .NET SDK 10.0.401 and MSTest/VSTest are practical foundation choices available locally. UI toolkit and distribution choices affect later packages and remain outstanding.

### P20 review finding

The owner independently approved the source direction earlier. The closing consistency pass traced planned interfaces and work-package inputs against the illustrative source, timing contracts and validation obligations. The CPU still separates prepare/sample/drive, the PPU owns register and raster interactions, and APU state has direct channel ownership. Source review alongside implementation remains the evidence for VAL-012. Routine implementation names may evolve within the approved architecture.

[Decision register](Decisions.md) · [Implementation work packages](ImplementationBacklog.md) · [Traceability](../Validation/RequirementsTraceability.csv) · [Standard suite](../Validation/ValidationStrategy.md#standard-suite-and-external-oracles)
