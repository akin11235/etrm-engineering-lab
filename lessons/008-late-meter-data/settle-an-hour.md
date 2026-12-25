# Settle an hour

> Draft, written in build step 2. Every command below was run against the real app and database.

Settlement means working out what an account owes for one delivery hour. Here you settle one hour yourself and see what the system stores.

## The hour

Account `ACCT-TOR` at node `TORONTO-ZONE` bought 100 MWh day-ahead at a price of 40 for the hour starting 14:00 UTC on 15 July 2026. The meter says it used 100 MWh. So it owes 100 x 40 = **4,000**. [samples/settle-hour.json](samples/settle-hour.json) holds exactly this: the trade, the day-ahead and real-time prices, and twelve five-minute meter readings.

## Run the system

```bash
docker compose up -d --wait
dotnet run --project src/EngineeringLab.Api
```

In Development the app creates its own tables when it starts. Leave it running and open a second terminal.

## Open the page

Go to <http://localhost:5254/>. The page shows **what the system holds**: the delivery periods, the settlement statements for the one you pick, the data model, and a log of the calls the page makes. It is read only apart from one button. At the start it is empty.

## Settle the hour

Click **Run the first settlement**. The page sends the sample file for you (open "The request the button sends" to see it), and statement 1 appears. Or do the same from a terminal, and press **Refresh**:

```bash
curl -i -X POST http://localhost:5254/settlement-statements \
  -H 'Content-Type: application/json' \
  -d @lessons/008-late-meter-data/samples/settle-hour.json
```

You get `201 Created`, a `Location` header and a body. Look for:

- `deliveryPeriodId`: the id of this account, node and delivery period. Copy it.
- `statements`: one statement, `statementVersion` 1, with `netSettlementCad` of `"4000.0000"`.
- `restatementDeltaCad` is `null`: nothing has been restated yet.
- `meterIntervals`: the twelve readings this statement used.

Amounts are strings so that no program reading them turns them into floating point.

## Read it back

```bash
curl http://localhost:5254/settlement-statements/<deliveryPeriodId>
```

## Try to break it

- Send the same file again (click the button a second time). You get `409`: that hour is already settled.
- Remove one reading from the file and send it with a different `accountId`. You get `422`, and the message says twelve were expected. Nothing is stored.
- Change `periodStart` to `14:30:00Z`. You get `422`: a period starts on the hour. Change `periodEnd` to `15:30:00Z` and you get `422` too: this lesson's periods are one hour long.

## Start again

Click **Start again** on the page (it asks first). It deletes every delivery period and statement from your local practice database, so you can repeat the lesson from the beginning. It only works on your own machine: elsewhere it is refused with `403`. From a terminal: `curl -X POST http://localhost:5254/lesson/reset`.

## Look in the database

The statement you just made is a row in `settlement_statements`. See [Look at the tables](look-at-the-tables.md) for how to open it, and look at the `inputs` column.
