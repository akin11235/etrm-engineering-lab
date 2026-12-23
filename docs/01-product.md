# Product

**Status:** concept. **Name:** ETRM Engineering Lab (working name; availability not checked).

## Vision

ETRM Engineering Lab is an interactive engineering training environment for developers who build, extend and maintain ETRM systems. It combines realistic energy-market business scenarios with practical software engineering challenges.

It is not primarily an energy market simulator, a programming course or a video course. Its premise is: **teach software engineering through the business problems ETRM systems must solve.**

Learners meet a realistic business situation, investigate the requirements and constraints, design and implement a solution, and prove that it behaves correctly.

## The problem

Engineering education usually teaches technologies apart from the business that uses them: databases, APIs, messaging, concurrency, transactions, architecture. A developer can know all of these and still not see why they matter in a trading system.

ETRM development needs both skills. Developers must understand what follows from:

- a market price change
- trading activity
- physical delivery
- a contract amendment
- a meter reading
- a settlement calculation
- a financial adjustment
- risk exposure
- an audit requirement

ETRM Engineering Lab connects each of these business events to the engineering problem it creates.

## Principles

1. **Business first.** Every lesson starts from a business situation, not a programming concept. The learner must understand what happened, why it matters and what the system must do.
2. **One shared business model.** Participants, assets, markets, prices, trades, contracts, schedules, meter readings and settlements are reused across lessons, so lessons connect.
3. **Independent lessons.** Any lesson can be started without finishing the earlier ones. Each starts from a known database state, an existing codebase, requirements, constraints and verification tests. This is a non-negotiable requirement: every lesson is reproducible from a clean checkout, with no dependence on the learner's earlier work or machine state.
4. **Progressive system.** Lessons still add up to one increasingly capable reference system. The learner is not building disconnected apps.
5. **Engineering over interface.** The focus is business logic, data modelling, databases, backend, processing workflows, architecture, reliability, integration, testing and financial integrity. Frontend work is a supporting concern, but a learner must be able to see what the system holds. A small read-only result viewer is planned for that (see [05-learner-experience.md](05-learner-experience.md)). It shows state and never judges; the tests do.
6. **Verification-driven.** A finished implementation is not enough. The learner must show that it meets the business requirements and the technical constraints, including failure and edge cases.

## Lesson format

| Step | Question |
|---|---|
| Business situation | What happened in the business? |
| Engineering problem | What must the software do? |
| Constraints | What must be preserved or prevented? |
| Investigation | What existing data, logic and dependencies matter? |
| Engineering response | Design and implement the solution |
| Verification | Prove that it works |
| Engineering discussion | Alternatives, trade-offs and architectural decisions |

The learner experience has three stages: **Understand** (situation, problem, constraints), **Engineer** (investigate the code and data, design and implement), and **Prove** (run tests against expected business outcomes). Passing means meeting the business requirements, not compiling.

Lessons favour investigating an existing system over blank-page exercises.

Scenarios are written in the same shape: situation, problem, constraints, response, verification. Eight were first drafted in a separate simulator and are copied into the curriculum as starting points. How a lesson looks to the learner is in [05-learner-experience.md](05-learner-experience.md).

## Audience

- Developers entering the ETRM industry
- Existing ETRM developers who want deeper engineering knowledge
- Software engineers moving from other enterprise domains
- Technical training providers
- ETRM employers building internal engineering skills

Which of these comes first is undecided (see the decisions document). Individual developers and enterprise training are different sales.

## Positioning

**Practical engineering training for developers building Energy Trading and Risk Management systems.**

What would set it apart:

- realistic commodity-market situations
- a shared, evolving ETRM business environment
- practical engineering work in an existing codebase, not isolated exercises
- reproducible lesson environments
- verification based on business outcomes

Commercial viability and competition have not been researched.

## Shared business data model (initial)

Seven areas. The model will change as lessons add requirements.

| Area | Entities |
|---|---|
| Reference data | Participant, Asset, MarketLocation, Commodity, Market, DeliveryPeriod |
| Market data | MarketPrice, MarketPriceVersion, MarketPublication, MarketCurve, MarketDataCorrection |
| Trading | Trade, TradeVersion, Contract, ContractVersion, Schedule, ScheduleVersion |
| Operations | Meter, MeterReading, MeterReadingVersion, Allocation, ReconciliationRun |
| Risk and valuation | Position, ValuationRun, ValuationResult, RiskLimit, RiskBreach |
| Settlement and finance | SettlementRun, SettlementStatement, SettlementLine, SettlementRestatement, LedgerEntry, CashMovement |
| Engineering and audit | ProcessingRun, ProcessingInput, AuditEvent, SourceRecord, IdempotencyRecord |

Design principles: immutable historical versions, exact references to calculation inputs, effective and recorded timestamps, decimal financial arithmetic, append-only financial records.

## Technical direction

| Component | Choice |
|---|---|
| Backend | C# / ASP.NET Core, modular monolith |
| Database | PostgreSQL with Entity Framework Core and EF Core migrations |
| Tests | xUnit; integration tests with Testcontainers |
| API description | OpenAPI |
| Environment | Docker, Dev Containers, GitHub Actions |
| Later | A training web platform (Next.js), AWS, S3, Kafka |
| Market reference | The lab's own sample market data (see `fixtures/golden/`). The separate simulator is optional background |

Modules: Reference Data, Market Data, Trading, Operations, Risk, Settlement, Finance, with clear domain, application and infrastructure boundaries. No microservices or Kubernetes at the start. Messaging and distributed processing arrive only when a lesson needs them.

A C# core, a small result viewer and later a web platform (Next.js) is a lot for one person. Keep the viewer small. The platform is deferred until the pilot works.
