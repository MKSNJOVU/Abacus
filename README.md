# Abacus: Ledger, Reconciliation and AI Assistant

Abacus is a double-entry payments ledger built around one question from accounting:
not just "did the transaction go through?" but "can we prove the books are right?"
It models how a financial system keeps money movements correct, from the moment a
transaction is recorded, through balanced posting, to reconciliation against
external statements. An AI assistant explains reconciliation breaks in plain language.

The core is written in **C# / .NET**, with **PostgreSQL** as the system of record.

> **Status: active development.** Abacus is a learning project. The engine was first
> prototyped in Rust and is being rebuilt in C#. The roadmap below shows what is
> built and what is planned.

---

## Why Abacus

I came to software from accounting. Abacus applies accounting controls as
engineering constraints:

- A request that is retried must never be recorded twice.
- Every movement of money must balance: debits equal credits.
- History is never edited, only appended to.
- Internal records are checked against the outside world, and differences are
  explained, corrected or escalated rather than discovered at month end.
- An AI assistant can read and explain, but never change the books.

---

## Roadmap

| Area | Scope | Status |
| :--- | :--- | :--- |
| Schema | Accounts, transactions and entries in PostgreSQL; integer minor units; currency-safe foreign keys | ✅ First migration |
| Ledger core (C#) | Transaction validation, balanced posting, append-only enforcement, derived balances | 🚧 In progress |
| AI assistant (C#) | Agent on Microsoft Agent Framework that explains statement-to-ledger mismatches | 🚧 Phase 1 of 6 done |
| CI | GitHub Actions: build and formatting checks | ✅ Running |
| Testing | PostgreSQL integration tests and ledger invariant tests | 🚧 In progress |
| Reconciliation (Python) | Statement ingestion, matching, break classification, bounded auto-correction | ⏳ Planned |
| API and front end | ASP.NET Core API with idempotency keys; Angular client | ⏳ Planned |
| Deployment | Azure Container Apps via GitHub Actions | ⏳ Planned |

### AI assistant phases

1. ✅ First agent: explains a mismatch between a statement line and a ledger entry (Claude)
2. ⏳ Read-only tools over PostgreSQL through a read-only database role
3. ⏳ Streaming answers over Server-Sent Events, with every answer in an audit table
4. ⏳ Angular front end: list of breaks, streamed explanations
5. ⏳ Azure deployment with keyless authentication
6. ⏳ Evaluation set, token cost tracking and a demo

---

## Architecture

Target architecture (components are built incrementally; see the roadmap):

```mermaid
flowchart LR
    subgraph Clients["Clients & External Systems"]
        ClientApp["Client App"]
        ExternalBank["Bank & Gateway<br/>Statements"]
    end

    subgraph Core["Ledger Core (C# / .NET)"]
        Validator["Transaction Validator"]
        Journal["Double-Entry Journal<br/>(append-only)"]
    end

    subgraph Recon["Reconciliation (Python, planned)"]
        Ingestion["Statement Ingestion"]
        Matcher["Matcher<br/>(matches vs breaks)"]
    end

    subgraph Assistant["AI Assistant (C# / .NET)"]
        Agent["Reconciliation Agent<br/>(Microsoft Agent Framework)"]
        Tools["Read-only Tools"]
    end

    subgraph Storage["Storage"]
        Postgres[("PostgreSQL<br/>accounts · transactions · entries")]
    end

    ClientApp --> Validator
    Validator -- Balanced transactions only --> Journal
    Journal --> Postgres
    ExternalBank -.-> Ingestion
    Ingestion --> Matcher
    Matcher -- Query ledger --> Postgres
    Matcher -- Breaks --> Agent
    Agent --> Tools
    Tools -- Read-only role --> Postgres
```

---

## Design Principles

### 1. Double-entry, in integer minor units
Every transaction is recorded as entries that sum to zero. Amounts are stored as
whole cents in `bigint` columns: positive for debits, negative for credits. There
is no floating-point money anywhere. A 10.00 cash sale:

| Account | amount_minor | Meaning |
| :--- | ---: | :--- |
| Cash | 1000 | Debit 10.00 |
| Sales revenue | -1000 | Credit 10.00 |

Balances are derived from entries rather than stored and overwritten, so any
balance can be traced back to the transactions that produced it.

### 2. The database enforces the rules
Controls live in the schema, not only in application code:

- `UNIQUE` idempotency keys, so a retried request can't create a second transaction
- A composite foreign key on `(account_id, currency)`, so an entry can't be in a
  different currency from its account
- `CHECK` constraints on currency codes and non-zero amounts
- Append-only enforcement and a balance check at commit (in progress)

### 3. Append-only history
Mistakes are corrected with reversing entries, never by editing or deleting
rows. This keeps a complete, defensible record of what happened and when.

### 4. Reconciliation and breaks
External statements are matched against ledger entries. Anything that doesn't
match is a **break**, classified so it can be handled (missing internally, missing
externally, amount mismatch, timing difference, duplicate). Well-understood breaks
are corrected with auditable adjusting entries; anything ambiguous is escalated
for human review.

### 5. An AI assistant that explains, never edits
The assistant reads through a read-only database role and explains why a
statement line doesn't match the ledger, citing the fields involved. A person
decides what to do. Every answer will be logged for audit.

---

## Repository Layout

```
src/
  ABACUSModels/       Domain records (transactions, entries)
  ABACUSInterfaces/   Contracts such as ITransactionValidator
  ABACUSLedger/       Ledger engine: validation and posting
  ABACUSAssistant/    AI reconciliation assistant (Microsoft Agent Framework)
tests/                Automated tests
migrations/           PostgreSQL schema migrations
reconciliation/       Python reconciliation pipeline (planned)
legacy/               Original Rust prototype of the engine
docker/               Docker configuration
scripts/              Development scripts
Documentation/        Design notes
```

---

## Tech Stack

| Layer | Technology |
| :--- | :--- |
| Ledger core and assistant | C# · .NET 10 |
| AI | Microsoft Agent Framework · Claude (Anthropic) |
| Database | PostgreSQL |
| Reconciliation | Python (planned) |
| CI | GitHub Actions · `dotnet format` |
| Infrastructure | Docker Compose |
| Prototype | Rust (see `legacy/`) |

---

## Getting Started

**Prerequisites:** .NET 10 SDK, PostgreSQL 16 or later, and an Anthropic API key
for the assistant.

```bash
# 1. Create the database and apply the schema
createdb abacus
psql -d abacus -f migrations/001_init.sql

# 2. Store the API key with .NET user secrets (never in the repo)
dotnet user-secrets set "Anthropic:ApiKey" "<your-key>" --project src/ABACUSAssistant

# 3. Run the assistant
dotnet run --project src/ABACUSAssistant

# 4. Build and test everything
dotnet build Abacus.slnx
dotnet test Abacus.slnx
```

> API keys are read from user secrets in development and are never committed.
