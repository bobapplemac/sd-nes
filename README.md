# SD-NES

*Software-Defined Nintendo Entertainment System — Hardware defined in software.*

**Revision 0.3 · 2026-11-27 · Planning baseline, not implementation authorization**

A software-defined NES, constructed from independently modeled digital hardware components. Think of an FPGA-style reconstruction written in readable C#, with the observability of a front-panel computer and laboratory instruments.

**Platform:** C# / .NET 10 · **License:** [MIT](LICENSE)

## Start here

1. [Project charter](docs/Project/Charter.md) — enduring intent and priorities.
2. [Agent instructions](AGENTS.md) — handoff rules; planning only until approval.
3. [Master specification index](docs/Planning/SpecificationIndex.md) — required design coverage, owners and dependencies.
4. [Architecture baseline](docs/Architecture/SystemArchitecture.md) — proposed software and hardware boundaries.
5. [Execution semantics](docs/Architecture/ExecutionAndSignals.md) — clock, signals, determinism and unresolved decisions.
6. [Hardware specification plan](docs/Hardware/SubsystemPlan.md) — component responsibilities and design questions.
7. [Reference research](docs/Research/ReferenceCatalog.md) — candidate sources and evidence workflow.
8. [Validation strategy](docs/Validation/ValidationStrategy.md) — correctness and traceability.
9. [Frontend contracts](docs/Frontends/FrontendPlan.md) — instruments and game interface.
10. [Roadmap and gates](docs/Planning/Roadmap.md), [planning work packages](docs/Planning/PlanningBacklog.md), [decision register](docs/Planning/Decisions.md).

## Status

This is the seed package, not the completed engineering specification. The project charter captures the discussion; detailed timing, hardware revisions, pinouts, component contracts and test fixtures must be researched and approved. No production implementation, repository creation or performance prototype is authorized by this package. Suggested identifiers and scope divisions may be revised during planning. Project identity: SD-NES; repository `sd-nes`; root .NET namespace `SDNES`; planned core assembly `SDNES.Core.dll`. The owner is creating the repository; agents must not create another one. See [revision history](docs/Planning/RevisionHistory.md).

## Document conventions

- **MUST**: mandatory baseline; **SHOULD**: preferred, deviations justified; **MAY**: permitted.
- **Settled**: owner-directed principle; **Proposed**: draft approach for review; **Open**: requires evidence or decision.
- Each detailed spec carries an ID, status, revision, applicable hardware, evidence references, requirements, interfaces, state, timing, abstractions, verification and dependencies.
- Original hardware behavior is incorporated by reference; do not paraphrase an entire reference manual. Record only necessary implementation interpretation, evidence gaps and design decisions.

## Repository layout

Specifications, research, validation and planning documents live under `docs/`. The root contains the README, agent instructions, license and Git ignore rules. Source and test directories will be introduced only after G0 approval.
