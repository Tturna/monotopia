---
name: implement-plan
description: Selects an implementation plan from .agents/tasks/ using a natural-language request and implements the approved feature in the current project. Use when the user wants a repository plan turned into code.
---

# Implement Plan

Turn one existing plan in `.agents/tasks/` into an implemented feature. This skill is execution-oriented: it may modify project source files, scenes, assets, configuration, and tests required by the selected plan, but it must not modify the plan itself.

## Inputs

The user may provide a natural-language description of the desired plan, for example:

- `/skill:implement-plan implement the trading plan`
- `/skill:implement-plan build the plan about territory claims`
- `/skill:implement-plan .agents/tasks/plan-player-trading.md`

If the user gives an explicit path, validate that it is a Markdown plan under `.agents/tasks/`. Otherwise inspect all relevant Markdown files in `.agents/tasks/` and match the request against filenames, headings, summaries, and feature terminology.

## Non-negotiable constraints

- Work only in the current repository.
- Do not edit, rename, delete, or rewrite anything under `.agents/tasks/`.
- Do not create a git commit.
- Require a clean working tree before implementation. Run `git status --short`; if it reports any changes, stop and ask the user to clean or stash them. Do not proceed based on an assumption that existing changes are unrelated.
- Do not silently select a plan when multiple candidates are plausible.
- Do not guess through blocking product, architecture, networking, persistence, or scope decisions.
- Do not claim that Godot was launched, the game was played, multiplayer was tested, or visual/interactive acceptance was completed.
- Do not expand scope without explicit user approval.

## Workflow

### 1. Resolve the plan

1. Read applicable `AGENTS.md` files before making implementation decisions.
2. Check the working tree with `git status --short`. Stop immediately if it is not clean.
3. Enumerate Markdown plans in `.agents/tasks/`.
4. Read enough of candidate plans to identify their titles and summaries; then read the complete selected plan before implementation.
5. Match the user’s natural-language request to plan filename, title, summary, and feature terms.
6. If exactly one plan is clearly matched, report the selected path. If there are no matches or the match is ambiguous, use `ask_user_question` when possible to show the candidate paths and concise summaries. Do not choose by recency or arbitrarily. If there are no plans, stop and tell the user.

### 2. Assess readiness

Inspect the repository files, symbols, scenes, project configuration, and conventions referenced by the plan. Determine whether the plan is sufficiently concrete to implement without material guessing.

Identify blockers such as:

- contradictory or missing behavior;
- unclear authority, RPC direction, synchronization, or validation in multiplayer code;
- unspecified state ownership, lifecycle, defaults, or persistence;
- missing required assets or external tools;
- inaccurate file, class, method, or scene references;
- verification steps unavailable to this agent.

Ask grouped, concrete questions with `ask_user_question` for all blocking decisions before editing. Put the repository-compatible recommendation first, explain trade-offs, and do not ask questions answerable from repository inspection. If the plan is not implementation-ready and the user does not resolve the blockers, stop without changing files.

### 3. Confirm execution

Before the first edit, present a concise execution summary containing:

- selected plan path;
- intended files and implementation order;
- important assumptions or resolved decisions;
- verification commands you expect to run;
- any human-only acceptance checks.

Ask for explicit confirmation to proceed. Do not edit before confirmation. If the user declines, stop without changing files.

### 4. Implement incrementally

Follow the plan as the implementation contract. Inspect files before editing and preserve established project conventions. Implement in dependency order, keeping each change focused. For this Godot C# project, pay particular attention to authority and validation boundaries, RPC payloads and synchronization, initialization/lifecycle behavior, scene references, and server/client side effects.

Use precise edits for existing files and create new files only when the plan calls for them. After meaningful edits, re-read the changed regions. If implementation reveals a required design change, an unplanned dependency, or missing prerequisite, stop and explain the issue; ask permission before changing the plan’s scope or taking a fallback approach.

Never edit the plan file to track progress or deviations. Keep deviations in the final report.

### 5. Verify and review

Run repository-supported build or C# compilation/syntax checks identified during inspection.

Then:

- inspect `git diff` and `git status`;
- re-read all changed files or relevant changed sections;
- compare the implementation against every applicable requirement and edge case in the selected plan;
- check that no plan file was modified;
- report command results accurately, including failures.

The agent must not launch Godot or claim interactive verification. Include a clearly labeled **Human verification** section describing what the operator should check manually in the game, editor, UI, or multiplayer session.

## Completion report

Report:

- selected plan path;
- files changed and the responsibility of each change;
- implementation decisions and any deviations from the plan (no deviations are allowed unless explicitly accepted by the user);
- build, compilation, or test commands run and their outcomes;
- confirmation that the plan was left unchanged and no commit was created;
- human verification steps;
- remaining concerns (these should not exist unless a concerning plan was accepted by the user in the first place) or follow-up work.

If implementation stops early, state exactly why, which files (if any) were changed, and what decision or prerequisite is needed to continue.
