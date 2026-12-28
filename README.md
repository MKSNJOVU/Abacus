# Abacus: Ledger, Reconciliation and AI Assistant

**▶ Watch the 2-minute demo: https://youtu.be/8IsmAyikmCU**

Abacus is a double-entry payments ledger built around one question from accounting:
not just "did the transaction go through?" but "can we prove the books are right?"
It models how a financial system keeps money movements correct, from the moment a
transaction is recorded, through balanced posting, to reconciliation against external
statements. An AI agent then explains each reconciliation break in plain language.

The core is written in **C# / .NET**, with **PostgreSQL** as the system of record.

> **Status: active development.** Abacus is a personal project. The engine was first
> prototyped in Rust and is being rebuilt in C#. Rust returns for the planned
> reconciliation pipeline, where memory use matters most. The roadmap below shows what
> is built and what is planned.

---

## What the demo shows

1. **Rules find the breaks.** A deterministic matcher compares sample bank statement
   lines with ledger entries by reference and amount, and flags four kinds of break:
   an amount difference, a possible duplicate payment, a bank charge missing from the
   ledger, and a ledger entry that hasn't cleared the bank.
2. **The agent explains them.** For each break, an agent built on Microsoft Agent
   Framework explains the most likely cause, citing the exact fields, and suggests the
   next step for an accountant.
3. **A person decides.** The agent never decides what counts as a break and never
   changes the books.
4. **The model is interchangeable.** The same agent runs on Anthropic's Claude or
   Google's Gemini, selected with one setting.

---

## Why Abacus

I am bridging my accounting knowledge with software. Abacus applies accounting controls as engineering
constraints:

- A request that is retried must never be recorded twice.
- Every movement of money must balance: debits equal credits.
- History is never edited, only appended to.
- Internal records are checked against the outside world, and differences are
  explained, corrected or escalated rather than discovered at month end.
- An AI assistant can read and explain, but never change the books.

---

## Roadmap

| Area              | Scope                                                                                                                                                                                              | Status               |
|:------------------|:---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|:---------------------|
| Schema            | Accounts, transactions and entries in PostgreSQL; integer minor units; currency-safe foreign keys                                                                                                  | ✅ First migration   |
| Ledger core (C#)  | Transaction validation, balanced posting, append-only enforcement, derived balances                                                                                                                | 🚧 In progress       |
| AI assistant (C#) | Agent on Microsoft Agent Framework that explains reconciliation breaks; runs on Claude or Gemini                                                                                                   | 🚧 Phase 1 of 6 done |
| CI                | GitHub Actions: build and formatting checks                                                                                                                                                        | ✅ Running           |
| Testing           | PostgreSQL integration tests and ledger invariant tests                                                                                                                                            | 🚧 In progress       |
| Reconciliation    | Demo matcher in C# on sample data (✅); full pipeline in Rust with streaming statement ingestion, matching and break classification, and bounded auto-correction posted through the C# ledger (⏳) | 🚧 Partly built      |
| API and front end | ASP.NET Core API with idempotency keys; Angular client                                                                                                                                             | ⏳ Planned           |
| Deployment        | Azure Container Apps via GitHub Actions                                                                                                                                                            | ⏳ Planned           |

### AI assistant phases

1. ✅ **First agent:** a rule-based matcher finds the breaks, and the agent explains each one. Runs on Claude or Gemini.
2. ⏳ **Read-only tools** over PostgreSQL through a read-only database role
3. ⏳ **Streaming answers** over Server-Sent Events, with every answer recorded in an audit table
4. ⏳ **Angular front end:** a list of breaks with streamed explanations
5. ⏳ **Azure deployment** with keyless authentication
6. ⏳ **Evaluation set** and token cost tracking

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

    subgraph Recon["Reconciliation (Rust, planned)"]
        Ingestion["Statement Ingestion"]
        Matcher["Matcher<br/>(matches vs breaks)"]
    end

    subgraph Assistant["AI Assistant (C# / .NET)"]
        Agent["Reconciliation Agent<br/>(Microsoft Agent Framework)"]
        Models["Claude or Gemini"]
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
    Agent --> Models
    Agent --> Tools
    Tools -- Read-only role --> Postgres
```

---

## Design Principles

### 1. Double-entry, in integer minor units

Every transaction is recorded as entries that sum to zero. Amounts are stored as whole
cents in `bigint` columns: positive for debits, negative for credits. There is no
floating-point money anywhere. A 10.00 cash sale:

| Account       | amount | Meaning      |
|:--------------|-------:|:-------------|
| Cash          |   1000 | Debit 10.00  |
| Sales revenue |  -1000 | Credit 10.00 |

Balances are derived from entries rather than stored and overwritten, so any balance
can be traced back to the transactions that produced it.

### 2. The database enforces the rules

Controls live in the schema, not only in application code:

- `UNIQUE` idempotency keys, so a retried request can't create a second transaction
- A composite foreign key on `(account_id, currency)`, so an entry can't be in a
  different currency from its account
- `CHECK` constraints on currency codes and non-zero amounts
- Append-only enforcement and a balance check at commit (in progress)

### 3. Append-only history

Mistakes are corrected with reversing entries, never by editing or deleting rows. This
keeps a complete, defensible record of what happened and when.

### 4. Reconciliation and breaks

External statements are matched against ledger entries. Anything that doesn't match is
a **break**, classified so it can be handled: missing internally, missing externally,
amount mismatch, timing difference or duplicate. Well-understood breaks are corrected
with auditable adjusting entries; anything ambiguous is escalated for human review.

### 5. Rules decide, the AI explains

Finding breaks is deterministic: the matcher's rules are predictable, testable and
auditable. The agent only explains breaks the matcher has already found, citing the
fields involved, and a person decides what to do. As the assistant grows, it will read
through a read-only database role and every answer will be logged for audit.

### 6. Large statements in bounded memory (planned)

The Rust pipeline is designed to reconcile a statement of any size without loading it
into memory: it streams the file through a reused buffer, reduces each line to a small
fixed-size record, and matches one partition at a time. The target is a 10-million-line
statement in under 64 MB of memory, measured against a simple C# version. That is a
stress test, far larger than a typical bank statement. The pipeline only reports
breaks; any correcting entry is posted through the C# ledger, so one component owns
every write to the books.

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
reconciliation/       Rust reconciliation pipeline (planned)
legacy/               Original Rust prototype of the engine
docker/               Docker configuration
scripts/              Development scripts
Documentation/        Design notes
```

---

## Tech Stack

| Layer                     | Technology                                                       |
|:--------------------------|:-----------------------------------------------------------------|
| Ledger core and assistant | C# · .NET 10                                                     |
| AI                        | Microsoft Agent Framework · Claude (Anthropic) · Gemini (Google) |
| Console output            | Spectre.Console                                                  |
| Database                  | PostgreSQL                                                       |
| Reconciliation pipeline   | Rust (planned)                                                   |
| CI                        | GitHub Actions · `dotnet format`                                 |
| Infrastructure            | Docker Compose                                                   |
| Original engine prototype | Rust (see `legacy/`)                                             |

---

## Getting Started

**Prerequisites:** .NET 10 SDK, PostgreSQL 16 or later, and an API key from Anthropic,
Google AI Studio, or both.

```bash
# 1. Create the database and apply numbered migrations in order
createdb abacus
for f in migrations/[0-9]*.sql; do
  psql -d abacus -v ON_ERROR_STOP=1 -f "$f"
done

# 2. Store API keys with .NET user secrets (never in the repo)
dotnet user-secrets set "Anthropic:ApiKey" "<your-key>" --project src/ABACUSAssistant
dotnet user-secrets set "Gemini:ApiKey" "<your-key>" --project src/ABACUSAssistant

# 3. Run the assistant demo with either provider
dotnet run --project src/ABACUSAssistant -- --Llm:Provider=Claude
dotnet run --project src/ABACUSAssistant -- --Llm:Provider=Gemini

#    Optional: pause before each explanation
dotnet run --project src/ABACUSAssistant -- --Llm:Provider=Claude --Demo:Pause=true

# 4. Build and test everything
dotnet build Abacus.slnx
dotnet test Abacus.slnx
```

> API keys are read from user secrets in development and are never committed. The
> assistant demo uses built-in sample data; it does not need the database yet.
