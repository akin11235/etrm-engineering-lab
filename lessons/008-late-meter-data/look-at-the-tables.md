# Look at the tables

> Draft, written in build step 1. It will become a section of the lesson text. Every command below was run on a clean checkout.

The system keeps every settlement it ever calculates in PostgreSQL. Before you change anything, open the database and see what it holds.

## Start the database

```bash
docker compose up -d --wait
dotnet tool restore
dotnet ef database update --project src/EngineeringLab.Infrastructure
```

The first command starts PostgreSQL in Docker. The last builds the tables from the migration checked into the repo. When you are finished, `docker compose down` stops it (your data stays in a Docker volume).

## Open it

```bash
docker compose exec postgres psql -U engineeringlab -d engineeringlab
```

Then list the tables and look at one:

```
\dt
\d settlement_statements
```

## The data model

```mermaid
erDiagram
    delivery_periods ||--o{ settlement_statements : "has statements"

    delivery_periods {
        uuid id PK
        text account_id
        text node_id
        timestamptz period_start "unique with account and node"
        timestamptz period_end "one hour after the start"
    }

    settlement_statements {
        uuid id PK
        uuid delivery_period_id FK
        int statement_version "unique with the period"
        text source_file_id "null for the first statement"
        text idempotency_key
        numeric da_scheduled_mwh
        numeric rt_actual_mwh
        numeric imbalance_mwh
        numeric da_lmp
        numeric rt_lmp
        numeric da_charge_cad
        numeric imbalance_charge_cad
        numeric fin_swap_pnl_cad
        numeric net_settlement_cad "what the account owes"
        numeric restatement_delta_cad "change from the prior statement"
        jsonb inputs "trades, prices, meter readings used"
        timestamptz recorded_at
    }
```

One delivery period has many settlement statements. Statement 1 is the first calculation, statement 2 is the one after a corrected meter file, and so on. A delivery period is the usage being settled: one account at one node for one interval, here one hour (twelve five-minute readings). A settlement statement is one calculation of it.

## What you are looking at

There are two tables.

- **`delivery_periods`** has one row for each account, node and delivery period, with its start and end. It is the thing being settled.
- **`settlement_statements`** has one row for each time that period was calculated. A corrected meter file produces a new row. Nothing is ever overwritten, so the first calculation can always be explained later.

Each statement row holds the statement figures (`net_settlement_cad` is what the account owes) and an `inputs` column with the exact trades, prices and meter readings that were used. Money columns are `numeric(18,4)`: exact decimals with four places, never floating point.

Each delivery period can have only one statement for each version number, and the database refuses a second.
