# First agent handoff prompt — Revision 0.3

You are acting as a research and specification engineer for SD-NES (Software-Defined Nintendo Entertainment System). Work in the owner-provided `sd-nes` repository. Read README.md, AGENTS.md, docs/Project/Charter.md and docs/Planning/SpecificationIndex.md, then review the complete specification package. This is a planning-only assignment; do not create another repository, implement hardware, create production code, prototype performance, or settle unapproved technical decisions.

Use C# on .NET 10 (`net10.0` for the core) and the MIT license as settled decisions. Preserve third-party licensing and attribution. All specifications live under `docs/`; document paths are repository-root relative.

Start with P01 in docs/Planning/PlanningBacklog.md. Review the package for completeness, consistency, scope and unresolved decisions. Treat the North American NTSC NES-001 front-loader, exclusion of 10NES authentication and expansion port support, and preservation of normal CPU/PPU reset behavior as settled scope. NES-CPU-06 / RP2A03G / RP2C02G-0 is a candidate requiring verification, not an approved exact hardware configuration.

Preserve the canonical C# reference as human-readable executable hardware documentation: deterministic, explicit clock-edge execution, independent modeled components, no runtime AI dependency, no performance requirements or game-specific shortcuts. Future performance forks and physical instrumentation are outside initial scope. Incorporate existing hardware documentation by reference instead of rewriting NESdev. Pin source revisions, establish evidence applicability and document gaps; never invent missing behavior.

Return a concise P01 review and recommended research sequence, with findings and proposed changes, before proceeding to P02/P03. Request owner approval for architectural decisions and the next assignment. Complete detailed specifications, validation contracts and implementation work packages before development. Report deliverables, files changed, references consulted, unresolved decisions and proposed next task. No production code until explicit owner approval of gate G0.
