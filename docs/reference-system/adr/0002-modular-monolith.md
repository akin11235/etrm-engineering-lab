# 2. A modular monolith

**Status:** accepted, 2026-12-22

## Context

ETRM covers many capabilities (trades, positions, settlement, risk). Microservices would add network boundaries,
distributed transactions and deployment overhead before the boundaries between capabilities are understood.

## Decision

One deployable application, with the code grouped into modules by capability. The modules are namespaces inside four
layered projects. They become separate projects only once their boundaries have held for a while.

## Consequences

- Financial operations can share one database transaction.
- Module boundaries are enforced by convention and review at first, so they need care.
- Splitting a module out later stays possible.
