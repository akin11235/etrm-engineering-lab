# 1. A new repository, in C#

**Status:** accepted, 2026-12-22. The separate `energytrade` repository was superseded by [0004](0004-reference-system-inside-the-lab.md): the C# decision stands, the repository moved here.

## Context

The simulator (then named `etrm-settlement`, now `etrm-simulator`) started as a learning project in Python and React. The intended main project is an
ETRM application on C# and ASP.NET Core, deployed on AWS. Adding a second language to the simulator would leave one
codebase with two toolchains, and the main project should not inherit the simulator's shortcuts (a browser-side auction,
JSON snapshots per session, no authentication).

## Decision

Build the main project in a new repository, `energytrade`, in C# on .NET 10. Keep the simulator as a learning tool and
as the reference implementation for settlement, tied to the new project by golden fixtures.

## Consequences

- Two repositories to maintain; the simulator is otherwise frozen apart from learning labs and fixes.
- The settlement engine is ported, not rewritten from scratch, and checked against the fixtures.
- The frontend is duplicated or ported later; it is not part of the first milestone.
