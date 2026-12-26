# Abacus Task Map

Roadmap details live in `AGENTS.md`. Only the current feature (`L1`) and the next feature (`L2`) are broken down here.

## Housekeeping

- [ ] **H1 Target `net10.0` in `ABACUSInfrastructure`**
  - Files: `src/ABACUSInfrastructure/ABACUSInfrastructure.csproj`
  - Done when: `ABACUSInfrastructure` targets `net10.0` to match CI, and `dotnet build Abacus.slnx` succeeds on .NET 10

- [ ] **H2 Move the three old UUID migrations to `legacy/`**
  - Files: `migrations/20261018014427_Abacus.db.sql`, `migrations/20261018014518_create_idempotency_keys.up.sql`, `migrations/20261018014518_create_idempotency_keys.down.sql`, `legacy/`
  - Done when: we've checked that nothing active depends on them (noting any legacy scripts such as `scripts/init_db.sh`), and only numbered migrations (`001_init.sql` onward) remain in `migrations/`

## Now: L1 Schema leftovers (target Jan 8)

- [ ] **L1.1 Rename `entries.amount` to `amount_minor` in `001_init.sql`**
  - Learn: PostgreSQL column definitions, `CHECK` constraints, and running numbered migrations in order
  - Files: `migrations/001_init.sql`, `README.md`, `.github/workflows/ci.yml`
  - Done when: `001_init.sql` defines `amount_minor BIGINT NOT NULL` (rejecting `0`), runs cleanly with `psql -v ON_ERROR_STOP=1`, later schema changes go in new numbered files, and the README and CI run every migration in order
  - Think about: once a migration has already run against real data, why do later changes go in new numbered files instead of editing `001_init.sql`?

- [ ] **L1.2 Seed a few starter accounts and verify schema constraints in PostgreSQL**
  - Learn: idempotent seed inserts in a new numbered migration and verifying foreign-key and check constraints directly in `psql`
  - Files: `migrations/`
  - Done when: starter USD accounts (such as Cash and Sales Revenue) are seeded via a new numbered migration, a valid entry using `amount_minor` inserts cleanly, and PostgreSQL rejects an entry whose currency does not match its account
  - Think about: how can you seed starter accounts without hard-coding `account_type_id` numbers like `1` or `4`?

- [ ] **L1.3 Add an append-only trigger on `transactions` and `entries`**
  - Learn: PostgreSQL `PL/pgSQL` trigger functions and `BEFORE UPDATE OR DELETE` triggers
  - Files: `migrations/`
  - Done when: running `UPDATE` or `DELETE` on any row in `transactions` or `entries` in `psql` is refused with an error and leaves the row untouched
  - Think about: why should an append-only guard fire `BEFORE` rather than `AFTER`, and what happens if someone runs `TRUNCATE`?

## Next: L2 Post a transaction (target Jan 20)

- [ ] **L2.1 Align the entry record with `entries` and signed-money rules**
  - Learn: encoding invariants in C# `record` types (`long` minor units, signed amounts without a debit/credit side)
  - Files: `src/ABACUSModels/`, `src/ABACUSInterfaces/`, `src/ABACUSLedger/`, `src/ABACUSInfrastructure/`
  - Done when: the entry record uses signed `long` `AmountMinor` (positive = debit, negative = credit) with `AccountSide` removed, `long` `AccountId`, and a 3-letter `Currency`, and `dotnet build Abacus.slnx` passes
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
  - Done when: posting a 10.00 cash sale inserts one row into `transactions` and two rows into `entries` (`amount_minor`) in a single database transaction, and any error rolls back both tables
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

## Later (Roadmap IDs)

- **Ledger core:** `L3`, `L4`, `L5`
- **Reconciliation (Rust):** `R1`, `R2`, `R3`, `R4`, `R5`, `R6`
- **AI assistant (C#):** `A3`, `A4`, `A5`, `A6`, `A2`
- **Later:** `F1`, `F2`, `F3`, `F4`

## Ideas

- (Add mid-task ideas here so we stay focused on the current task.)
