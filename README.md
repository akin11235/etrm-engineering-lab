# ETRM Workshop

Practical engineering training for developers building Energy Trading and Risk Management (ETRM) systems.

**Status: concept. Nothing is built.** This repo holds the product thinking only: what it is, who it is for, the environment design, the curriculum, and the open risks. There is no code yet.

**Understand the business. Engineer the solution. Prove it works.**

## The idea in one paragraph

Each lesson starts from a realistic business event (a market price is corrected after settlement; meter data arrives late; two traders use the same risk limit at once). The learner receives a working codebase and database in a known state, investigates the problem, changes the code, and then proves the result with automated tests that check business outcomes. It teaches how to engineer the systems behind energy trading, not how to operate a market.

## Documents

| File | What it is |
|---|---|
| [docs/01-product.md](docs/01-product.md) | Vision, problem, principles, lesson format, audience, positioning |
| [docs/02-curriculum.md](docs/02-curriculum.md) | The lessons by level, the core set, and the three pilot lessons |
| [docs/03-environment.md](docs/03-environment.md) | How a lesson environment is built, started, saved, reset and verified |
| [docs/04-decisions-and-risks.md](docs/04-decisions-and-risks.md) | Decisions made, open questions, and the risks |

## How this relates to the other repos

| Repo | Role |
|---|---|
| `etrm-workshop` (this one) | The product: lessons, environment design, verification |
| `../energytrade` | The C# / ASP.NET Core reference system the lessons are built from |
| `../etrm-settlement` | The Python and React simulator: market reference, teaching scenarios and the golden fixtures that give lessons their expected answers |

The first milestone depends on the C# foundations in `energytrade`. That work is tracked in the Focus list of `../etrm-settlement/docs/05-roadmap.md`, not here.
