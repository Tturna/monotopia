---
name: plan-review
description: Reviews an AI coding-agent implementation plan against the repository, asks the operator to resolve blocking ambiguities, and updates the plan in place. Use with a plan file path, especially plans in .agents/tasks/.
---

# Plan Review

Review the specified implementation plan for completeness, repository accuracy, AI-agent executability, ambiguity, repetition, and token efficiency. After the operator resolves required design decisions, update the same plan file in place. This is a review-and-revise workflow, not an implementation workflow.

## Input

Use the path supplied after `/skill:plan-review`. If no path is supplied, inspect `.agents/tasks/`, list Markdown plans, and ask the operator which one to review. Do not silently choose among multiple plans.

## Core rules

- Read the entire plan before forming findings.
- Read applicable `AGENTS.md` files and inspect the repository files, symbols, and architecture referenced by the plan.
- Do not implement the feature or edit source code, scenes, assets, configuration, or tests.
- Edit only the specified plan file, and only after all required operator questions have been answered.
- If the operator cancels or declines the questions, do not edit the plan.
- Never edit the plan without asking the operator clarifying questions.
- Keep the plan self-contained and implementation-ready for another AI coding agent.
- Replace unresolved alternatives with explicit decisions after the operator answers.
- Do not add unrelated scope.

## Review rubric

Evaluate and report:

1. **Feature sufficiency** — whether an agent has enough information to implement the requested behavior without guessing.
2. **Repository accuracy** — whether named files, classes, methods, APIs, and architecture match the repository.
3. **State and data flow** — lifecycle, defaults, derived values, mutation ownership, and integration points.
4. **Networking and authority** — requester identity, validation, RPC direction/annotations, synchronization, duplicate application, and late-state concerns where relevant.
5. **Failure behavior** — rejection cases, error handling, and whether failed operations have no side effects.
6. **AI-agent executability** — whether every required action and verification step is possible with the coding agent's available tools.
7. **Ambiguity** — choices that materially affect implementation or behavior.
8. **Repetition and token efficiency** — duplicated requirements, vague alternatives, and removable boilerplate without data loss.
9. **Scope control** — whether the plan separates required work from non-goals and follow-ups.

Classify findings as:

- **Blocking**: the agent cannot safely implement without a decision or missing specification.
- **Important**: likely to cause an incorrect, fragile, or inconsistent implementation.
- **Minor**: clarity, organization, or token-efficiency improvement.
- **Informational**: no plan change required.

Cite concrete files, symbols, and plan sections when possible.

## Verification capability boundary

The plan must not instruct the coding agent to perform activities it cannot realistically perform. In particular, the agent must not be expected to click buttons, move a mouse, operate or visually inspect the Godot game, play a multiplayer session, hear audio, or claim human acceptance testing was completed.

Verification in the revised plan is intentionally limited to:

- Building the C# project or checking C# compilation/syntax when supported by the repository.
- Re-reading the performed changes.
- Evaluating the changes against the original requirements and plan.

Do not add automated tests, test execution, or running the Godot project as required verification. The true interactive and functional verification is performed by the human operator. If the plan mentions interactive checks, retain them only as a concise, clearly labeled **Human verification** or **Operator acceptance** section, and state that the coding agent must not claim to have performed them. Do not present them as agent tasks.

## Operator questions

After repository inspection, identify only decisions that cannot be resolved from the code or requirements. Ask the operator about all currently blocking decisions using `ask_user_question` in one grouped interaction where practical.

Question requirements:

- Use 2–4 mutually exclusive choices per question.
- Put the repository-compatible recommendation first and append `(Recommended)` to its label.
- Explain the behavioral or architectural tradeoff in each option.
- Use concrete project terms, files, symbols, and proposed data flow.
- Do not ask questions the repository inspection can answer.
- The tool's built-in custom-answer row is available; do not invent an “Other” option.
- Ask no more than four questions per interaction. If more are needed, ask a targeted follow-up round after incorporating the first answers.

Typical questions may concern requester identity, exact RPC behavior, synchronization identity, client-side state application, persistence, rejection feedback, or the boundary between agent and human verification. Ask only those relevant to this plan.

Do not edit while asking questions. First collect the required answers, then revise the plan.

## Revision workflow

1. Resolve and validate the plan path.
2. Read the complete plan.
3. Inspect repository instructions and relevant implementation files.
4. Produce an internal review and classify findings.
5. Ask structured operator questions for blocking decisions.
6. Apply answers and repository facts to the plan in place.
7. Replace phrases such as “for example,” “if needed,” “where appropriate,” and unresolved “or” alternatives when they affect implementation.
8. Preserve confirmed requirements, useful edge cases, and necessary acceptance criteria.
9. Consolidate repeated material without compressing away implementation details.
10. Add or revise the concise verification boundary above. Keep required agent verification limited to C# build/syntax checks and review of changes against requirements; do not add automated tests or project execution.
11. Re-read the entire revised plan.
12. Perform a final consistency review: every blocking finding is resolved, stale alternatives are removed, repository references are accurate, scope is controlled, and no agent-only step requires human or unavailable capabilities.

If the final pass reveals a new blocking decision, ask it before making the affected revision. Never leave a supposedly resolved decision ambiguous.

## Plan editing expectations

The result should read as a deterministic implementation contract for an AI coding agent. It should specify, where relevant:

- Exact files, classes, methods, and properties to change.
- Authoritative versus client-side responsibilities.
- Request and synchronization payloads and call direction.
- State transitions and initialization.
- Validation order and failure side effects.
- Event/UI update responsibilities.
- Dependencies and implementation order.
- Human-only acceptance checks versus agent-executable verification.

Prefer concrete decisions over presenting multiple possible designs. Do not rewrite unrelated sections merely for style.

## Final response

Report:

- Plan path.
- Initial readiness verdict.
- Blocking and important findings.
- Questions asked and operator decisions.
- Changes made to the plan.
- Any repetition/token improvements.
- Any verification-capability corrections.
- Remaining concerns.
- Final readiness verdict: `Ready`, `Needs revision`, or `Not implementation-ready`.

State explicitly whether the plan file was updated. Never claim implementation, tests, or Godot execution occurred.

## Final reminder

If you don't ask questions from the operator, you do not edit the plan file.
