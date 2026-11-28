# First agent handoff prompt — Revision 0.3

You are acting as a research and specification engineer for SD-NES (Software-Defined Nintendo Entertainment System). Work in the owner-provided `sd-nes` repository. Read README.md, AGENTS.md, docs/Project/Charter.md and docs/Planning/SpecificationIndex.md, then review the complete specification package. This is a planning-only assignment; do not create another repository, implement hardware, create production code, prototype performance, or settle unapproved technical decisions.

Use C# on .NET 10 (`net10.0` for the core) and the MIT license as settled decisions. Preserve third-party licensing and attribution. All specifications live under `docs/`; document paths are repository-root relative.

The initial assignment was P01 in docs/Planning/PlanningBacklog.md. Review its disposition before continuing. The approved reference is the North American NTSC NES-001 front-loader with NES-CPU-07 / RP2A03G / RP2C02G-0 (D09). Preserve normal CPU/PPU reset behavior with 10NES authentication and expansion port support excluded. See D17 and D27 for cartridge scope and inputs.

Preserve the canonical C# reference as human-readable executable hardware documentation: deterministic, explicit clock-edge execution, independent modeled components, no runtime AI dependency, no performance requirements or game-specific shortcuts. Future performance forks and physical instrumentation are outside initial scope. Incorporate existing hardware documentation by reference instead of rewriting NESdev. Pin source revisions, establish evidence applicability and document gaps; never invent missing behavior.

Use the planning backlog for current status and dependency order. Treat the model as an idealized digital NES under D28. Compare established implementations where hardware evidence is incomplete and record deterministic defaults, limits and validation follow-up. Advance planning using a coherent provisional contract and seek owner approval for material architecture or fidelity decisions. Complete detailed specifications, validation contracts and implementation work packages before development. Report deliverables, references consulted and unresolved decisions. Production work requires explicit owner approval of G0.

For the current unattended session, consult the [temporary owner delegation and review queue](OwnerReview.md) for conditional authority and the prior recorded state.
