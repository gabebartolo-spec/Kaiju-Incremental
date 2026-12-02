# Intake Checklist

Started 2026-12-03 on branch intake/2026-12-03 at 170d3d23. One item per command; check an item only
after its verification ran in the same session, and add an indented note with the date, the commit and
the evidence on the lines right below the item.

Scope (director, 2026-12-03): both the Unity port (`unity/`, `tools/unity/`, `unity/native/`) and the Godot
game, Unity first: docs describe the Unity port as the system and the Godot game as the reference it ports
from. `intake:document-codebase` adds docstrings to the Unity C# only; Godot files are not edited (Godot takes
bug fixes only, D-470/D-472). Run goes through Phase 3, attended.

## Phase 1: Document

- [x] Start the findings tracker: `docs/intake-findings.md` with the shape in `references/intake/findings.md`, commit trailer `Intake: intake:findings-tracker`
  - 2026-12-03: tracker created empty with the findings.md shape, header names intake/2026-12-03 170d3d23 (same base as this checklist). Findings: none. Done in the intake session, no agent.
- [x] `intake:existing-docs`: `docs/intake-existing-docs.md`, every doc the project already has, mapped to the intake docs and checked against the code
  - 2026-12-03: docs/intake-existing-docs.md inventories 23 current owner docs in three tiers (A claim by claim, B data-checkable, C historical), maps 13 intake topics with gaps; capture-tools paths not checked (blocked by the capture-gate hook); docs/UNLANDED.md is untracked (main checkout's .git/info/exclude), not audited; guard docs-check "docs consistent", exit 0. Findings: F-001..F-010. Re-rated: none. Skills: fullstack-dev-skills:spec-miner, fullstack-dev-skills:code-documenter, fullstack-dev-skills:csharp-developer, fullstack-dev-skills:game-developer. human-voice: by hand
  - Checkpoint: director confirmed the A/B/C split and F-001..F-005 on 2026-12-03; F-006..F-010 came from the confirmed DESIGN.md data pass and were shown to the director.
- [x] `intake:document-codebase`: docstrings across the code; tests pass before and after, no executable line changed
  - 2026-12-03: `//` comments on 277 Unity C# files (types 44%→63%, public/internal methods 56%→81%, private 43%→68%; Sim/Game is gd2cs output, untouched); SimTests 2428 checks 0 failed, 4 golden runs 3600/3600, 0 ticks differ, native on and off, before = after; comment-stripped token check identical; check_cs.sh exit 0; 24 files at the line-ratchet limit got no comments (director: leave them, keep 10 lines free); tools/unity/typecheck.sh blocked before and after (no unity/Library, HDRP assemblies missing). Findings: F-011 (comment paths corrected in place). Re-rated: none. Skills: fullstack-dev-skills:code-documenter, fullstack-dev-skills:spec-miner, fullstack-dev-skills:csharp-developer, fullstack-dev-skills:game-developer. human-voice: by hand
  - Checkpoint: director ruled 2026-12-03: ratchet files left alone, 10 lines headroom, F-011 corrected, depth public + tricky private.
- [ ] `intake:document-file-tree`
- [ ] `intake:document-data-model`
- [ ] `intake:document-integrations`
- [ ] `intake:document-api`
- [ ] `intake:document-user-model`
- [ ] `intake:document-features`
- [ ] `intake:document-glossary`
- [ ] `intake:document-security`
- [ ] `intake:document-authorization`
- [ ] `intake:document-user-flow`
- [ ] `intake:document-config`
- [ ] `intake:document-analytics`
- [ ] `intake:create-onboarding`: the docs index (`docs/README.md`, or `docs/README-intake.md` beside an owner README) linking every doc above, ending with its `## Accuracy audit`
- [ ] Link the docs index from the project's `CLAUDE.md` so agents find the docs

## Phase 2: Harness

- [ ] `intake:testing-setup`: unit, integration and e2e layers with a smoke test each before any real test, the `test:unit`, `test:integration`, `test:e2e` and `test:all` scripts, and the command's Test paths line in the note

## Phase 3: Test

- [ ] `intake:testing-features`
- [ ] `intake:testing-authorization`
- [ ] `intake:testing-owasp`
- [ ] `intake:testing-user-flows`
- [ ] `intake:create-system-description`: the baseline spec and `docs/system-description.md`

## Phase 4: Gate

- [ ] Wire the PR gate: unit and cheap integration layers on every PR, heavy layers on a schedule
- [ ] Note the gate's environment needs and scope around known pre-existing failures
- [ ] Close out the findings tracker: every finding ticketed, accepted as a risk, fixed or invalid
