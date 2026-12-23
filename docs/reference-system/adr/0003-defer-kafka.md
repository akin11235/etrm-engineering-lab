# 3. Defer Kafka

**Status:** accepted, 2026-12-22

## Context

Kafka suits high-volume event streaming between systems. This project has no such volume or integration yet, and it
would add a broker, schemas and operational cost.

## Decision

Add asynchronous messaging only where a business need exists. Use SQS/SNS and EventBridge first, on AWS. Consider Kafka
only if an event-streaming need is clear. Candidate events if and when it happens: `TradeCreated`, `TradeAmended`,
`MarketPriceUpdated`, `PositionRecalculated`, `SettlementCompleted`, `RiskExposureChanged`.

## Consequences

- Nothing is built for messaging in the first milestones.
- Events should be published only after a change has been saved (or through an outbox), so an unsaved change is never announced.
