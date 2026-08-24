---
name: planner-lite
description: Quickly interviews the operator and inspects the repository to produce an actionable implementation plan from a feature title or title and description.
---

# Planner Lite

Turn a feature request into a repository-specific implementation plan with minimal overhead.

## Workflow

1. Extract the feature title and optional description from the request.
2. Inspect relevant repository files, project instructions, architecture, and existing conventions using read-only operations.
3. Identify implementation-critical unknowns.
4. Interview the operator with adaptive multiple-choice questions using `ask_user_question`.
5. Group related questions, using no more than four per interaction. Ask only relevant questions; do not use a fixed questionnaire.
6. Ask follow-ups only when necessary to avoid implementation guesses.
7. Summarize confirmed requirements, assumptions, scope, non-goals, and open questions.
8. Produce the implementation plan.
9. Suggest a plan file path and ask for confirmation before writing it.

This is a planning workflow. Do not modify source code, scenes, assets, configuration, or tests. Read and follow applicable `AGENTS.md` files. Do not claim that files were changed or tests were run.

## Interview coverage

Adapt questions to the feature and repository. Cover the relevant items below:

- Desired behavior and acceptance criteria.
- Scope, non-goals, and deferred follow-up work.
- Domain rules, values, costs, limits, ownership, and edge cases.
- UI, controls, feedback, and presentation scope.
- Data/state model, defaults, derived values, and lifecycle.
- Multiplayer authority, validation, synchronization, and race conditions.
- Timing, turn/lifecycle behavior, and transaction semantics.
- Persistence, save/load, reconnect, or migration requirements.
- Assets/content requirements.
- Automated/manual testing and regression verification.

Use repository findings to make answer choices concrete. Derive technical details from the code instead of asking the operator questions the repository can answer. Do not invent unspecified product behavior; label assumptions and ask for confirmation when needed.

## Plan format

Create a self-contained Markdown plan, adapting or omitting sections as appropriate:

```markdown
# Implementation Plan: <Feature Title>

## Summary
## Confirmed Requirements
## Scope
## Non-Goals
## Existing Architecture
## Proposed Implementation
### Data and Domain Model
### Code Changes
### UI and Interaction
### Networking and Authority
### Persistence and State
### Content and Assets
## Edge Cases and Validation
## Testing and Verification
## Follow-Up Tasks
## Open Questions and Assumptions
## Suggested Files to Change
```

Include specific files, classes, functions, scenes, responsibilities, data/control flow, validation and failure behavior, implementation order, and verification steps where relevant. Clearly separate confirmed decisions from assumptions. Keep the plan concise but actionable.

## Saving the plan

Never write the plan automatically. After displaying it, suggest:

```text
./.agents/tasks/plan-<short-descriptive-feature-description>.md
```

Derive a short kebab-case description from the title, or from a concise description if the title is vague. Examples include `plan-building-upgrades.md` and `plan-player-trading.md`.

Ask whether the operator wants the plan written there. Only write after explicit confirmation. Before writing, check whether the file exists; if it does, ask whether to overwrite it or choose another path. If the operator declines, leave the plan in the conversation. Do not create files outside the approved `.agents/` plan path.
