# Abacus Task Map

Roadmap details live in `AGENTS.md`. Only the current feature (`L2`) and the next feature (`L3`) are broken down here.

## Done

- [x] **H1 Target `net10.0` in `ABACUSInfrastructure`**
- [x] **H2 Move the three old UUID migrations to `legacy/`**
- [x] **L1.1 Seed starter accounts and run numbered migrations in order**
- [x] **L1.2 Add an append-only trigger on `transactions` and `entries`**

## Now: L2 Post a transaction (target Jan 20)

- [ ] **L2.1 Align the entry record with `entries` and signed-money rules**
  - Learn: encoding invariants in C# `record` types (`long` minor units, signed amounts without a debit/credit side)
  - Files: `src/ABACUSModels/`, `src/ABACUSInterfaces/`, `src/ABACUSLedger/`, `src/ABACUSInfrastructure/`
  - Done when: the entry record uses signed `long` `Amount` (in minor units: positive = debit, negative = credit) with `AccountSide` removed, `long` `AccountId`, and a 3-letter `Currency`, and `dotnet build Abacus.slnx` passes
  - Think about: what class of bugs becomes impossible when debits and credits share one signed `long` instead of storing a separate debit/credit side?

- [ ] **L2.2 Align the transaction record with `transactions`**
  - Learn: modelling a transaction header and its entries as immutable C# `record` types matching the database schema
  - Files: `src/ABACUSModels/`, `src/ABACUSInterfaces/`, `src/ABACUSLedger/`, `src/ABACUSInfrastructure/`
  - Done when: the transaction record carries an `IdempotencyKey`, an optional `Description`, and its entries (matching `transactions` in `001_init.sql`), and `dotnet build Abacus.slnx` passes
  - Think about: why should the transaction ID come from PostgreSQL rather than being generated as a `Guid` string in C#?

- [ ] **L2.3 Update `TransactionValidator` to enforce all transaction rules**
  - Learn: guard clauses and per-currency zero-sum validation
  - Files: `src/ABACUSLedger/`, `tests/ABACUSLedger.Tests/`
  - Done when: unit tests prove the validator rejects 0 or 1 entries, zero-amount entries, invalid currency codes, missing idempotency keys, and per-currency imbalances, while accepting a 10.00 cash sale (`+1000` / `-1000` USD)
  - Think about: why must a multi-currency transaction sum to zero for each currency separately rather than across all entries combined?

- [ ] **L2.4 Post a transaction and its entries in one database transaction**
  - Learn: `NpgsqlConnection`, `NpgsqlTransaction`, parameterized SQL, and commit/rollback
  - Files: `src/ABACUSLedger/`, `src/ABACUSInterfaces/` (requires adding `Npgsql` — confirm before installing)
  - Done when: posting a 10.00 cash sale inserts one row into `transactions` and two rows into `entries` (`amount`) in a single database transaction, and any error rolls back both tables
  - Think about: what happens if inserting into `transactions` succeeds and inserting the second entry fails without an explicit database transaction?

- [ ] **L2.5 Enforce balanced transactions in PostgreSQL at commit**
  - Learn: PostgreSQL `CONSTRAINT TRIGGER ... DEFERRABLE INITIALLY DEFERRED`
  - Files: `migrations/`
  - Done when: in `psql`, committing a balanced 10.00 cash sale succeeds, while committing a transaction with zero entries, only one entry, or a non-zero sum per currency fails at `COMMIT` and leaves no rows behind
  - Think about: if the constraint trigger only watches `entries`, what happens when someone inserts into `transactions` and commits with zero entries?

- [ ] **L2.6 Write PostgreSQL integration tests for balanced and unbalanced posting**
  - Learn: testing ledger posting and rollback against a real PostgreSQL database with xUnit
  - Files: `tests/ABACUSLedger.Tests/`
  - Done when: `dotnet test Abacus.slnx` proves against PostgreSQL that a 10.00 cash sale persists and an unbalanced transaction is rejected with zero rows left in `transactions` or `entries`
  - Think about: how can integration tests keep their data isolated when the ledger tables are append-only?

## Next: L3 Retry safety and derived balances (target Feb 5)

- [ ] **L3.1 Handle duplicate idempotency keys when posting**
  - Learn: handling PostgreSQL unique-violation errors (`23505`) or `ON CONFLICT` so a retried post records once
  - Files: `src/ABACUSLedger/`, `src/ABACUSInterfaces/`
  - Done when: posting with the same `IdempotencyKey` twice creates one transaction row and its entries once, and returns the existing transaction ID
  - Think about: what should happen if a caller reuses an `IdempotencyKey` with different entries or amounts than the original transaction?

- [ ] **L3.2 Calculate account balances from `entries`**
  - Learn: deriving balances in SQL with `SUM(amount)` and `COALESCE` instead of storing a balance column
  - Files: `src/ABACUSLedger/`, `src/ABACUSInterfaces/`
  - Done when: querying an account balance returns `0` when there are no entries, and after a 10.00 cash sale Checking/Cash returns `1000` and Sales Revenue returns `-1000`
  - Think about: why is `COALESCE(SUM(amount), 0)` needed, and what index helps as `entries` grows?

- [ ] **L3.3 Write PostgreSQL integration tests for retry safety and derived balances**
  - Learn: testing idempotency and balance calculations against real PostgreSQL with xUnit
  - Files: `tests/ABACUSLedger.Tests/`
  - Done when: `dotnet test Abacus.slnx` proves against PostgreSQL that the same key twice yields one transaction and derived balances match the sum of posted entries
  - Think about: what happens if two requests with the same `IdempotencyKey` arrive at the exact same time?

## Later (Roadmap IDs)

- **Ledger core:** `L4`, `L5`
- **Reconciliation (Rust):** `R1`, `R2`, `R3`, `R4`, `R5`, `R6`
- **AI assistant (C#):** `A3`, `A4`, `A5`, `A6`, `A2`
- **Later:** `F1`, `F2`, `F3`, `F4`

## Ideas

- (Add mid-task ideas here so we stay focused on the current task.)
