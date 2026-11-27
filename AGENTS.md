# Agent operating instructions — planning phase

Read README.md, docs/Project/Charter.md, docs/Planning/Decisions.md, docs/Planning/Roadmap.md and the assigned work package before taking action. This package is suitable for Paseo/OpenCode, Codex, Claude or another coding agent; it is not tool-specific.

## Current authorization
Research and specification work only. Work in the owner-provided `sd-nes` repository; do not create another repository, production project, implementation, benchmark or UI prototype unless the owner explicitly authorizes it. The canonical machine targets North American NTSC NES-001 with 10NES authentication and expansion support excluded; exact board/chip revisions are provisional. Preserve normal reset behavior. No runtime AI dependency. Do not treat an incomplete planning file as permission to code. Small disposable experiments or hardware measurements require separate approval if needed.

## Work discipline
- Work one bounded package at a time. Read its governing requirements and dependencies; stop if missing or contradictory.
- Consult exact hardware sources; record revision, section, applicability and evidence. Never invent pin behavior, timing, flags, registers or test expectations. Do not treat another emulator's behavior as proof.
- Prefer references over duplicated hardware prose. State the software mapping and implementation-specific decisions explicitly.
- Mark unknowns and conflicts. Distinguish observed facts from inference. Raise architecture decisions to the owner; do not silently settle them.
- Use stable requirement IDs and connect every mandatory requirement to verification and a work package. Update only affected docs; avoid scope creep.
- Keep documentation plain Markdown and structured CSV/JSON only where helpful. Do not add a project management framework.
- Report completed deliverables, evidence consulted, unresolved issues, dependencies, and recommended next work. Do not claim tests were run if they were not.

## Future implementation rules (inactive until readiness gate)
Use ordinary readable C#: classes, primitive integer types, bools, bitwise expressions, switch/case, if/else, direct methods. No performance tuning, event-driven chip execution, hidden hardware shortcuts, generalized HDL framework or gratuitous abstraction. Hardware-facing names should follow the selected reference. Source comments explain why and link to evidence, not duplicate code. Only one canonical state representation per modeled hardware value. Validate on each bounded task; do not modify approved requirements to make tests pass. If evidence contradicts an approved spec, stop the affected work, file a decision/change request, and continue only after review. No game-specific hacks. No ROMs with unclear redistribution rights in project artifacts.

## Executable documentation
Do not translate existing emulator source wholesale or use another emulator as the architecture. Respect source licenses. Use existing hardware references and validation material, and write implementation-specific contracts rather than rewriting NESdev. Source code must remain readable independently of AI, with explicit hardware names and control flow; no generated opaque hardware logic or inference-based substitution. Physical instrumentation is a deferred stretch goal.

## Repository conventions
Use C# and .NET 10 (`net10.0` for the portable core). The project is MIT-licensed; honor third-party license and attribution requirements. Keep specifications in `docs/`, with README.md, AGENTS.md, LICENSE and .gitignore at the repository root. Do not scaffold source/test projects until G0 is approved. All document paths in instructions are repository-root relative unless explicitly stated otherwise.
