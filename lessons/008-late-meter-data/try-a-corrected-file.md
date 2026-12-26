# Try a corrected meter file

> Draft, written in build step 3. Every command below was run against the real app and database.

The hour is settled and statement 1 says the account owes 4,000. Later, a corrected meter file arrives. It says the account used **104 MWh**, not 100.

## Send it

Start where [Settle an hour](settle-an-hour.md) ended: the app is running and the hour is settled. On the page, select **METER-2026-07-15-CORRECTED-1** in the sender and click **Send selected file to the receiver**. Or from a terminal (use your own `deliveryPeriodId`):

```bash
curl -i -X POST http://localhost:5254/settlement-statements/<deliveryPeriodId>/revisions \
  -H 'Content-Type: application/json' \
  -d @lessons/008-late-meter-data/samples/corrected-meter-file.json
```

You get `201 Created` and a new statement: version 2, source file `METER-2026-07-15-CORRECTED-1`, net settlement `4200.0000` and a restatement delta of `200.0000`. Look at the page: a v2 column appeared, and the Change column shows what moved. The account used 4 MWh more than it scheduled, and 4 x 50 (the real-time price) is 200.

Check that statement 1 still says 4,000. It must: it may already have been invoiced.

## Now send it again

Send the same file a second time (the same button again, which is what a sender does when it retries after a timeout), or run the same `curl` again.

Look at the statements table, the "rows for the selected delivery period" count in the data model, and the source file of each statement.

Is this what you would want a settlement system to do? Think about who receives these statements, and what a sender does when a request times out.

That question is what the rest of the lesson is about.

## Other things to try

- Edit a copy of `corrected-meter-file.json` and remove one reading. You get `422` and nothing is stored.
- Use a made-up delivery period id. You get `404`.
