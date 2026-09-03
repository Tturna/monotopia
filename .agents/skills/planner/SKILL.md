---
name: planner
description: Interviews the operator about a feature request, inspects the repository, and produces a repository-specific implementation plan. Use when planning a feature from a title alone or from a title with a description, especially when the operator wants code and architecture decisions clarified before implementation.
---

# Planner

Turn a feature request into a concrete implementation plan through repository inspection and an adaptive operator interview.

## Inputs

The request may provide:

- Only a feature title.
- A title and description.
- A title and description embedded in natural language.

When the operator explicitly asks to use the planner skill, use this workflow. The skill may also be invoked explicitly as `/skill:planner` with the request appended.

Extract or restate the title and description before proceeding. If only a title is given, treat the description and acceptance criteria as unknown and discover them through the interview.

## Core rules

- This is a planning workflow, not an implementation workflow.
- Inspect the repository before asking detailed questions. Use read-only commands and file reads to understand the existing architecture, conventions, relevant systems, and likely files.
- Read applicable `AGENTS.md` files and follow their instructions.
- Do not modify source code, scenes, assets, configuration, or tests while planning.
- Ask questions dynamically. Do not use a fixed questionnaire or ask every category when it is irrelevant.
- Use `ask_user_question` for operator interviews. Prefer multiple-choice questions with concise descriptions and allow the tool's custom-answer row to handle project-specific values.
- Group related questions, with no more than four questions per interaction. Do not ask repetitive questions.
- Distinguish confirmed requirements from assumptions and unresolved questions.
- Do not silently invent balance values, UX behavior, persistence rules, authority rules, or acceptance criteria. If a default is needed, label it as an assumption and ask for confirmation when practical.
- Prefer the simplest architecture consistent with the repository and the requested scope. Call out when a more extensible design would have meaningful cost or benefit.

## Repository inspection

Read AGENTS.md and follow its instructions.

Start by locating and reading the files relevant to the feature. Typical inspection includes:

- Project instructions and documentation.
- Domain/model classes and controllers.
- Existing UI scenes and controllers.
- Networking/RPC or authority code.
- Persistence/serialization code.
- Existing assets or content pipelines when the request affects presentation.

Use search to identify symbols and behavior, then read complete relevant files or enough surrounding context to understand their responsibilities. In the eventual plan, name specific files and symbols rather than describing the repository abstractly.

## Adaptive interview categories

Select only the categories relevant to the feature. Ensure the interview covers enough detail to implement the request without guessing. Potential categories include:

### Intent and acceptance

Clarify the desired outcome, user-visible behavior, measurable acceptance criteria, and what counts as complete.

### Scope and non-goals

Clarify what belongs in this task, what should be deferred, and whether a follow-up task should be defined for omitted work.

### Domain and gameplay rules

Clarify values, formulas, costs, prerequisites, limits, ownership, interactions with existing mechanics, and edge cases.

### User interaction and UI

Clarify entry points, controls, feedback, disabled/error states, accessibility, and whether presentation is in scope or should be a separate task.

### Data and state model

Clarify fields, lifecycle, defaults, derived versus stored values, migration concerns, and whether a simple flag or extensible model is appropriate.

### Multiplayer and authority

Clarify who may request and apply changes, server/client validation, synchronization, race conditions, and late-join/reconnect behavior.

### Timing and lifecycle

Clarify whether behavior is immediate, turn-based, delayed, queued, transactional, or affected by scene/entity lifecycle.

### Persistence

Clarify save/load, match lifetime, reconnect, migration, and reset semantics. Do not assume persistence is required.

### Content and assets

Clarify required sprites, scenes, audio, localization, animation, or whether placeholders/existing assets are acceptable.

### Testing and verification

Clarify automated test expectations, manual verification, multiplayer scenarios, regression coverage, and performance constraints.

Use the repository findings to make answer options concrete. For example, if the code has a server RPC pattern, ask whether the feature should follow it rather than asking generically about networking.

## Interview process

1. Present a brief initial repository-informed assessment and identify the major decisions needed.
2. Ask the first grouped set of multiple-choice questions.
3. Incorporate the answers and inspect additional files if needed.
4. Ask targeted follow-up questions only for unresolved implementation decisions.
5. Summarize the confirmed requirements, assumptions, non-goals, and open questions.
6. If a requirement is internally inconsistent, explain the conflict and ask the operator to resolve it before drafting the final plan.
7. Draft the implementation plan after the requirements are sufficiently specific.

The interview should be conversational but decisive. Do not make the operator answer technical questions that repository inspection can answer. Ask the operator for product decisions; derive implementation details from the code where possible.

## Plan output

Produce a self-contained Markdown implementation plan. Adapt the sections to the feature; omit irrelevant sections rather than filling them with boilerplate. Prefer actionable detail over generic advice.

Use this structure as a guide:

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

The plan must include, where applicable:

- Specific files and classes/functions/scenes to modify or add.
- The responsibility of each change.
- Data flow and control flow from user action through domain logic and synchronization.
- Validation and failure behavior.
- How the design fits existing architecture and conventions.
- Ordering/dependencies of implementation tasks.
- Manual and/or automated verification steps based on the operator's answer.
- Explicitly deferred work as follow-up tasks.
- Assumptions that remain because the operator did not specify them.

Do not claim files were changed or tests were run. This workflow only creates a plan unless the operator later requests implementation.

## Plan file suggestion and confirmation

After displaying the plan, always suggest saving it, but never write it automatically.

Derive a short kebab-case description from the title, or from a concise feature description when the title is vague. Suggest this path:

```text
./.agents/tasks/plan-<short-descriptive-feature-description>.md
```

Examples:

- `./.agents/tasks/plan-building-upgrades.md`
- `./.agents/tasks/plan-player-trading.md`
- `./.agents/tasks/plan-unit-capture-rules.md`

Ask explicitly whether the operator wants the plan written to the suggested path. If they approve, check whether the file already exists before writing. If it exists, ask whether to overwrite it or use another path. If they decline, leave the plan in the conversation only.

Only write the plan file after explicit confirmation. Do not create helper files, source changes, or any files outside the approved `.agents/` plan path as part of this workflow.

## Final response format

End with:

1. A concise statement that the plan is complete.
2. The suggested plan path.
3. A direct confirmation question asking whether to write the plan there.
