---
name: record-decision
description: Record an architecture/design decision as an ADR (Architecture Decision Record) in docs/decisions so the team's reasoning is never lost. Use whenever a technical decision is made or changed — choosing a library, pattern, data model, protocol, security rule, API shape, trade-off or convention — including when the user says "note this", "remember why we…", "write that down", "record the decision", or after a plan is approved in the spec-to-implementation workflow. Also use to supersede or look up an earlier decision ("why did we choose X?").
---

# Record a decision (ADR)

Decisions live in `docs/decisions/` as numbered markdown files, one decision per file, indexed in `docs/decisions/README.md`. They are the team's memory of *why* the code is the way it is — someone reading one a year from now, without this conversation, should understand the problem, what was chosen, what was rejected, and what it costs.

## When to record

Record a decision when it would be expensive to rediscover or easy to accidentally undo: architecture and layering, libraries and versions, data model and invariants, protocols and APIs, security and authorization rules, delivery/consistency guarantees, and conventions the team agreed on. Skip trivial choices (a variable name, a log message).

One decision per ADR. If an approved plan contains several real decisions, write several ADRs.

## How to record

1. **Check for an existing ADR first.** Read `docs/decisions/README.md`. If the decision refines an existing one, update that ADR; if it reverses or replaces one, write a new ADR and mark the old one superseded (below). Never silently rewrite history.
2. **Pick the next number:** highest existing `NNNN` + 1, zero-padded to 4 digits. File name: `NNNN-short-kebab-title.md`.
3. **Write it with the template below.** Keep it short — roughly 15–40 lines. Prefer concrete facts (type names, endpoints, numbers) over generalities; link code paths where they help.
4. **Add a row to the index table** in `docs/decisions/README.md` (number, title link, status, date).
5. **Tell the user** in one line which ADR(s) you wrote or updated.

Use today's date. Write for a reader without context: name the problem, not "as discussed".

## Template

```markdown
# NNNN. <Decision as a short statement>

- **Status:** Accepted
- **Date:** YYYY-MM-DD
- **Related:** [0007](0007-some-title.md) (optional)

## Context
The problem or force that required a decision, and the constraints that mattered.

## Decision
What we chose, stated plainly. Include the key specifics (names, values, rules).

## Options considered
- **<Chosen option>** — why it won.
- **<Alternative>** — why not.

## Consequences
What becomes easier, what becomes harder, risks accepted, and follow-ups this creates.
```

## Changing a past decision

- Write a new ADR for the new decision, with `**Related:** supersedes [NNNN](…)`.
- In the old ADR change the status to `Superseded by [MMMM](MMMM-title.md)` and leave the rest intact — the history of why we once chose otherwise is valuable.
- A decision that was proposed but rejected can be recorded with status `Rejected` when the reasoning is worth keeping.

## Answering "why did we…?"

Search `docs/decisions/` (index first, then the files) and answer from the ADR, citing it. If no ADR covers it, say so and offer to record one.
