# Glossary

Terms as used in this project. Market-specific meanings follow general ETRM and wholesale power usage and have **not**
been checked against IESO's current market rules.

| Term | Meaning |
|---|---|
| **Contract** | A commercial agreement with a counterparty: price terms, volume, delivery period. |
| **Trade** | A transaction entered into, usually under a contract. Has a direction, volume, price, delivery period and a status. |
| **Counterparty** | The other party to a contract or trade. |
| **Participant** | An entity that buys or sells in the market. |
| **LMP** | Locational marginal price: the price of one more MWh at a node. In this project, `energy + congestion + loss`. |
| **Day-ahead (DA)** | The market that schedules the next day's hours. Prices are hourly. |
| **Real-time (RT)** | The market during delivery. Prices are for five-minute intervals. |
| **Scheduled volume** | What a participant's cleared day-ahead trades add up to for an hour. |
| **Metered volume** | What was actually drawn or injected, from five-minute meter readings (12 per hour). |
| **Imbalance** | Metered volume minus scheduled volume. Settled at the real-time price. |
| **Swap (contract for differences)** | A financial contract: no delivery, only the cash difference between a fixed strike and the real-time price. |
| **Position** | What is held for a delivery period: the net of trades. |
| **Mark-to-market (MTM)** | The value of a position at current market prices. |
| **Realised / unrealised P&L** | Result already settled / result that depends on prices not yet known. |
| **Basis risk** | The risk that a hedge settles on a different price than the one actually paid. |
| **Delivery period** | The usage being settled: one account at one node for one interval. In the lab it is one hour (twelve five-minute readings). Table `delivery_periods`, with a start and an end. |
| **Settlement statement** | One calculation of what is owed for a delivery period. A recalculation after a correction is a new statement with a higher `statement_version`. Table `settlement_statements`. |
| **Settlement run** | The job that produces a statement. The engine's own code still says `runVersion` for the statement version. |
| **Restatement** | A re-run after revised inputs (for example a corrected meter reading). Only the difference is posted. |
| **Reconciliation** | Comparing our statement with the market operator's and resolving the differences. |
| **Hour-ending** | IESO numbers hours by when they end: hour 18 is 17:00 to 18:00. |

Sign convention (as in the fixtures): a positive amount is what the account **owes**; a negative amount is what it is **owed**.
Positive volume is a buy (load); negative volume is a sell (generator).
