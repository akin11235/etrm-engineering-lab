# Decisions, open questions and risks

Status of the whole project lives here. Add a line when you decide something someone might undo.

## Where things stand

Concept only. Nothing is built. The first milestone depends on the C# reference system, which is at the foundations stage in `../energytrade` and tracked in the Focus list of `../etrm-settlement/docs/05-roadmap.md`.

## Milestones

1. **Foundation.** The shared business model, PostgreSQL, the C# application, sample market and settlement data, the first reference workflows. This is the same work as Phases A to B of the simulator roadmap.
2. **Prove the format.** One pilot lesson by hand, then the three pilots, a standard lesson structure, automated verification, reproducible starting environments, and a check that lessons work independently. Give a pilot to two or three developers and watch where they get stuck.
3. **Make it sustainable.** Manifests, generated baselines, the red-green CI check, release tags.
4. **Platform and expansion.** Catalogue, provisioning, progress tracking, the remaining core lessons, then the extension lessons.

Do not start milestone 3 or 4 before milestone 2 has told you the format works.

## Decisions made

- **Shared business model and independent, bootable lessons,** with a progressive reference system behind them.
- **Business-first lessons** in the format Understand, Engineer, Prove.
- **C# / ASP.NET Core and PostgreSQL** as the core stack. A modular monolith first.
- **Three pilot lessons before any platform.**
- **Learner state is scoped to the learner.** Each learner has their own copy of mutable data, started from a central baseline. Saves are separate from baselines. Start fresh never touches saves.
- **Git is the source of truth for lesson content.** Environments are built from it, never hand-edited.
- **Build with a Dev Container, not a custom hosted editor.** A Dev Container supplies the environment and git supplies the code. They are not alternatives.
- **Core is lessons 1 to 19.** Market optimization (28) is out of scope for now.
- **Vocabulary:** Level (curriculum), Milestone (product plan), Understand / Engineer / Prove (lesson steps). Avoid Stage and Phase, which the simulator roadmap uses.

## Open questions

- **Where does the reference system live?** Stay as `../energytrade` with this repo pulling from it, or move a copy into this repo. Leave open until the pilot shows which works better.
- **Final schema and domain boundaries.**
- **Local or hosted editing?** Learners editing locally in a Dev Container is the pilot default.
- **How automated assessment handles different valid solutions** beyond testing behaviour at the API and database level.
- **How learners get fixes mid-lesson,** and whether old saves are migrated.
- **Pricing, and whether the first customer is an individual developer or an enterprise training buyer.**
- **Name.** "ETRM Workshop" is a working name. Trademark and domain availability are unchecked.

## Risks

| Risk | Why it matters | What to do |
|---|---|---|
| Per-lesson snapshots rot | Every schema change breaks old frozen states | Generate baselines from one reference system, with a CI red-green check |
| Verifying different valid solutions | Hardest unsolved problem | Test behaviour through the API and database, use the golden fixtures, run tests outside the learner's workspace |
| Concurrency tests are flaky | Pilot 3 depends on them | Build a deterministic harness before pilot 3 |
| Spoilers | A full clone contains the solution | Export the start state as a repo with no history |
| Tests can be weakened | Tests inside the learner's tree are editable | Run verification from outside, or from a checked copy |
| Scope | Levels 4 and 5 are separate disciplines | Core 19 first; optimization deferred |
| Three stacks for one person | C#, Python, Next.js | Defer the web platform until the pilot works |
| Unchecked market claims | Lessons could teach wrong rules | Verify against the operator's published rules before writing lesson text |
| Data terms | Redistributing operator data in a product | Check the operator's data licence before distributing any |
| Hosting cost and isolation | Dev Containers are not a security boundary | Defer hosting; isolate per learner when it comes |
| Audience unvalidated | The ETRM niche is small | Talk to a few ETRM developers before building beyond the pilot |
| Maintenance | Each lesson costs a patch, tests, seed data and text for as long as the core changes | Keep the core set small |

## Unchecked claims

None of these has been verified against the operator's own documents:

- How the operator republishes or corrects prices, and how corrections affect settlement.
- How 23 and 25 hour days are handled.
- When late or revised meter data is accepted, and how it is restated.
- The operator's data licence and what may be redistributed.
- Anything about competitors, pricing or demand.
