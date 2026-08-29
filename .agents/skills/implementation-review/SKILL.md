---
name: implementation-review
description: Reviews the current working-tree implementation against a selected plan in .agents/tasks/, repository instructions, and relevant project architecture. Reports categorized findings without modifying source code or plans.
---

# Implementation Review

Review completed or in-progress implementation changes against an implementation plan. This is a report-only workflow: do not modify source files, scenes, assets, configuration, tests, or plan files.

## Input and plan selection

Use the plan path supplied after `/skill:implementation-review` when present. Resolve relative paths from the repository root.

If no plan path is supplied:

- Inspect `.agents/tasks/` for Markdown plan files.
- If there is exactly one plan, use it and state which plan was selected.
- If there are multiple plans, list them and ask the operator to choose; do not silently select one.
- If there are no plans, report that review cannot begin and ask for a plan path.

Read the entire selected plan before forming findings. Read applicable `AGENTS.md` files, including the repository instructions and any instructions in directories containing reviewed files.

## Review scope and Git baseline

The default review scope is the current working tree relative to `HEAD`, including both staged and unstaged changes. Do not treat the previous couple of commits as part of the implementation under review unless the operator explicitly asks for them.

Before reviewing:

1. Inspect repository status and the diff for staged and unstaged changes.
2. Inspect the past couple commits to ensure they are not relevant to the implementation at hand.
3. If previous commits seem relevant to the implementation, list their commit messages to the operator and ask them for confirmation. Keep the commits in the review scope if accepted.
4. If there are no working-tree changes, report that fact rather than claiming the implementation is complete.

Do not assume that every required plan change must appear in the diff. Inspect unchanged integration points, call sites, scenes, resources, configuration, and related architecture when needed to determine whether the changed implementation satisfies the plan.

## Review method

Evaluate the implementation against the plan and repository rules. Inspect concrete files, classes, methods, properties, scenes, resources, and symbols referenced by either the plan or the diff.

Check, where applicable:

1. **Plan coverage** — each requirement is satisfied, partially satisfied, missing, or contradicted.
2. **Repository accuracy** — changes fit the existing Godot/C# architecture, naming, lifecycle, and data flow.
3. **State and data flow** — initialization, defaults, derived values, mutation ownership, persistence, and event/UI updates.
4. **Networking and authority** — requester identity, validation, RPC direction and annotations, synchronization payloads, duplicate application, late-state behavior, and server/client responsibilities.
5. **Failure behavior** — validation order, rejection handling, user feedback, and absence of unintended side effects after failure.
6. **Integration and regressions** — callers, scenes, resources, configuration, serialization, and compatibility with existing behavior.
7. **Code quality and scope** — consistency, avoidable duplication, dead code, accidental unrelated changes, and maintainability.
8. **Verification** — whether the available evidence supports the plan’s acceptance criteria and whether required checks are realistically executable by the coding agent.

Do not invent product requirements. Distinguish a plan violation from a recommendation or an informational observation.

## Finding severity

Classify findings as:

- **Blocking** — the implementation cannot safely be accepted or the plan requirement cannot be considered implemented without correction or a decision.
- **Important** — likely to cause incorrect, fragile, inconsistent, or incomplete behavior.
- **Minor** — limited clarity, maintainability, consistency, or scope issue.
- **Informational** — observation or confirmation requiring no change.

Every non-informational finding should include:

- Severity and concise title.
- Concrete file path and symbol or line range when possible.
- The relevant plan requirement or repository rule.
- What the implementation currently does.
- Why it is a problem.
- A focused recommendation, without applying the fix.

## Operator questions

Ask questions only when a finding exposes a decision that cannot be resolved from the plan, repository, or stated requirements. Group all currently blocking questions in one `ask_user_question` interaction where practical, with concrete project terms and mutually exclusive choices.

Do not edit anything after the operator answers. Answers may be included in the report and used to clarify the verdict, but this skill never updates the plan or implementation.

## Verification boundary

The coding agent may:

- Re-read the plan and performed changes.
- Inspect staged and unstaged diffs and relevant repository context.
- Build the C# project or perform a supported C# compilation/syntax check.
- Evaluate changes against requirements and repository instructions.

Do not claim to have clicked buttons, moved a mouse, visually inspected or played the Godot game, tested a multiplayer session interactively, heard audio, or completed human acceptance testing. If the plan requires such checks, label them **Human verification** or **Operator acceptance** and state that they remain for the operator.

Do not add automated tests or test execution as a required review step unless the repository already defines a specific check and the operator explicitly asks for it.

## Final report

Return a concise but complete structured report containing:

1. **Plan** — selected path and selection method.
2. **Scope** — working-tree baseline, staged/unstaged status, and the operator’s confirmation about recent commits.
3. **Summary** — what was reviewed and overall assessment.
4. **Plan coverage** — a checklist or table marking requirements `Satisfied`, `Partial`, `Missing`, or `Contradicted`, with references.
5. **Findings** — grouped by Blocking, Important, Minor, and Informational.
6. **Verification** — checks actually performed, checks not available, and clearly labeled human-only acceptance work.
7. **Remaining questions or concerns**.
8. **Final verdict** — exactly one of:
   - `Ready` — no blocking or important findings and required agent verification is adequate.
   - `Needs revision` — findings or missing evidence remain, but the implementation can be iterated safely.
   - `Not implementation-ready` — a blocking decision, missing plan detail, absent implementation, or unsafe state prevents meaningful acceptance.

Never claim that source code, scenes, assets, configuration, tests, or plans were modified. This skill only reviews and reports.
