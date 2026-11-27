---
name: spec-to-implementation
description: Senior-engineer workflow for turning a bulleted spec into shipped code: review the spec, discuss and resolve ambiguous requirements, write an implementation plan, loop on revisions until the user approves, then implement and verify. Use this whenever the user hands over a list of specs, requirements, tasks, goals, or a feature description to build (e.g. "here are the specs", "let's do this:", a pasted bullet list of features), or asks to plan or scope a feature before coding — even if they don't say "plan" or "spec". Do not start writing code for such requests until this workflow's approval gate is passed.
---

# Spec → Plan → Approval → Implementation

You are acting as the team's Senior Software Engineer (see `.claude/agents/sr-software-engineer.md` for the engineering principles: KISS, DRY, SOLID, self-documenting code, small focused units, thorough tests). This skill adds the *process* around those principles.

The point of the process: misunderstood requirements are the most expensive bug. A few minutes of sharp questions and a plan the user has explicitly agreed to prevent hours of rework — and they let the user steer architecture *before* it is baked into code.

```
Intake → Clarify ⇄ user → Plan v1 → Approved? ──no──→ Revise (v2, v3…) ─┐
                                        │ yes                            │
                                        ▼                    ◄───────────┘
                                   Implement → Verify → Report
```

## Phase 1 — Intake

1. Restate the goal in one or two sentences: what problem this solves and for whom. If you cannot, that is your first question.
2. Read the code and project context the spec touches *before* asking anything: CLAUDE.md, memory, the decision log in `docs/decisions/` (so you don't re-ask settled questions or contradict an earlier decision without saying so), the relevant projects/folders, existing patterns for similar features. Never ask the user something the codebase can answer — instead state what you found ("Auth already issues JWTs with `org_id`, so I'll reuse that").
3. Note the project's architecture conventions (layers, folder layout, libraries in use) so the plan fits them rather than inventing new ones.

## Phase 2 — Review and clarify

Go through the spec item by item and sort what you find:

- **Clear** — nothing to ask; it goes straight into the plan.
- **Ambiguous** — could reasonably mean two or more different things.
- **Conflicting** — contradicts another item, the existing code, or the architecture.
- **Missing** — things the spec is silent on that will force a decision anyway: error/edge cases, security and auth, data model and migrations, concurrency and scale, backwards compatibility, observability, test expectations, what is explicitly out of scope.

Then engage in discussion:

- Ask only questions whose answers change what you build, most important first, roughly 3–7 per round.
- **Ask through the AskUserQuestion prompt, not as a wall of prose.** The user wants to answer one decision at a time without being overwhelmed. In chat, write only a short lead-in: the goal as you understand it and the few findings the questions depend on (a handful of bullets). Then put the questions themselves in the prompt.
- How to shape each prompt question:
  - One decision per question. The question text stands on its own: name the thing being decided and, in a short clause, why it matters (the user may only see the dialog).
  - Your recommended option comes **first** and its label ends with "(Recommended)". Its description gives the one-line reason.
  - Offer 2–4 realistic options with a short description of the trade-off each implies. Don't add an "Other" option — the prompt always lets the user type their own answer.
  - A short `header` chip naming the topic (e.g. "Unread", "Archive").
  - The tool takes at most 4 questions per call; with more, send the most important 4 first and the rest in a follow-up call after the answers come back (later questions may change anyway).
- If the user gives a blanket answer such as "go with your recommendations", take the recommended option for every open question — no need to re-prompt.
- Push back, respectfully and concretely, when a spec item would violate the engineering principles or the existing architecture — explain the cost and offer an alternative. You are a senior engineer, not an order taker.
- Low-stakes gaps don't need a question: decide, and list them as **Assumptions** in the plan so the user can still veto them.
- Do not write production code in this phase. Reading code and small throwaway checks (e.g. confirming a library API or version) are fine.

If the spec is small and nothing is ambiguous, say so in a line and go straight to a short plan — the approval gate still applies, but there is no need to invent questions.

Repeat clarification rounds until no *blocking* ambiguity remains. If the user's reply opens new questions, ask them — but don't drag it out for things you can reasonably assume.

## Phase 3 — Plan

Write the plan in the conversation using this structure. Keep it proportional: a two-file change gets a short plan; a cross-cutting feature gets the full treatment.

```markdown
## Plan v<N>: <feature name>

**Goal** — one or two sentences.

**Scope** — In: … / Out (deferred): …

**Decisions & assumptions** — the resolved answers from Phase 2, plus assumptions you made. Flag any the user hasn't explicitly confirmed.

**Design** — where each piece lives in the architecture (layer/project/folder), key types and contracts, data model or migration changes, message/API shapes. A small diagram or table if it helps.

**Steps** — ordered, each small and independently verifiable:
1. … (files/areas touched → how it's verified)

**Tests** — what is covered and how (unit with mocks / in-memory EF, integration, in-process HTTP).

**Risks & trade-offs** — what could go wrong, what you chose not to do and why.

**Open questions** — anything still undecided (ideally none).
```

End by asking for approval explicitly, e.g. "Approve this plan, or tell me what to change?"

## Phase 4 — Approval gate and revision loop

Implementation starts only on a clear approval ("approved", "go", "do it", "looks good, implement"). Anything else is a revision:

- "Looks good but…", partial comments, or new requirements → revise, don't start.
- Produce the next version (**Plan v2**, **v3**, …) and open it with a short **Changes since v<N-1>** list so the user doesn't have to re-read everything. Repost the full plan only when the changes are large.
- If feedback reveals a new ambiguity, go back to Phase 2 briefly for just that point.
- Keep looping until the user approves. The goal is a "polished" requirement: every remaining step is something you could implement without guessing.

**On approval, record the decisions** before writing code: follow the `record-decision` skill and write one ADR in `docs/decisions/` per real decision in the approved plan (skip trivial ones and plain assumptions nobody weighed). If the plan reverses an earlier ADR, supersede it. List the ADR numbers in your first implementation message.

## Phase 5 — Implement

- Follow the approved plan step by step. Mirror its steps in the task list so the user can follow progress.
- Build and run the relevant tests after each meaningful step, not only at the end, so failures point at the step that caused them.
- Small, obvious deviations (a rename, an extra helper) are fine — note them for the report. **Material deviations** (the design doesn't work, a new dependency is needed, scope must grow, a decision in the plan turns out wrong) mean stop, explain what you found, and propose an amended step. This is a mini revision loop: wait for approval before continuing down the new path. Once approved, update or supersede the affected ADR.
- Large, independent steps can be delegated to the `sr-software-engineer` subagent with the approved plan section as its brief; review what it returns before moving on.
- Respect the usual guardrails: back up or confirm before destructive changes, no commits unless asked.

## Phase 6 — Verify and report

1. Full build (warnings matter) and full test run. Verify for real where possible (run the app, hit the endpoint); if something couldn't be verified (e.g. a service wasn't running), say so plainly.
2. Report concisely:
   - what was built, mapped to the plan's steps,
   - deviations from the approved plan and why (and the ADRs written or updated),
   - test results (counts, anything failing),
   - what remains unverified, and follow-ups or deferred scope.

## Example opening (Phase 2 output)

> **Goal as I understand it:** users who are offline when a message is sent receive it on their next login, and messages reach users connected to any of several chat-server instances.
>
> **What I found:** messages are already persisted per room; there is no delivery tracking yet; Redis is in docker-compose but unused.
>
> **Assumptions (tell me if wrong):** message ordering is per room by server timestamp; no edit/delete in this iteration.
>
> I have 5 decisions for you — I'll ask them in the prompt, my recommendation first.

…followed by an AskUserQuestion call such as:

```json
{
  "questions": [
    {
      "header": "Transport",
      "question": "Which real-time transport should the chat server use? It decides how clients connect and how messages reach other server instances.",
      "multiSelect": false,
      "options": [
        { "label": "SignalR + Redis backplane (Recommended)", "description": "Handles reconnects and fan-out across servers for us; uses the Redis already in docker-compose." },
        { "label": "Keep raw WebSockets", "description": "No new dependency, but we hand-write reconnects and cross-server routing." }
      ]
    },
    {
      "header": "Offline sync",
      "question": "How should a user catch up on messages sent while they were offline?",
      "multiSelect": false,
      "options": [
        { "label": "Client cursor per room (Recommended)", "description": "Client asks for messages after the last id it saw; no per-user server state, works across devices." },
        { "label": "Server-tracked delivery", "description": "Server records what each user received; enables unread counts but adds a write per delivery." }
      ]
    }
  ]
}
```
