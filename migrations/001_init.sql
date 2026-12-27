DROP TABLE IF EXISTS entries, transactions, accounts, account_type CASCADE;

CREATE TABLE IF NOT EXISTS account_type(
id INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
name TEXT UNIQUE NOT NULL);

CREATE TABLE if NOT EXISTS accounts (
id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
name TEXT NOT NULL,
account_type_id INT NOT NULL REFERENCES account_type(id),
currency CHAR(3) NOT NULL CONSTRAINT chk_currency CHECK (currency ~ '^[A-Z]{3}$'),
CONSTRAINT unq_account_currency UNIQUE(id, currency),
CONSTRAINT unq_account_name UNIQUE(name, currency)
    );

CREATE TABLE IF NOT EXISTS transactions (
id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
idempotency_key TEXT UNIQUE NOT NULL,
description TEXT,
created_at timestamptz NOT NULL DEFAULT now()
    );

CREATE TABLE IF NOT EXISTS entries(
entry_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
transaction_id BIGINT NOT NULL CONSTRAINT fk_transaction_id REFERENCES transactions(id),
account_id BIGINT NOT NULL,
currency CHAR(3) NOT NULL CONSTRAINT chk_currency CHECK (currency ~ '^[A-Z]{3}$'),
amount BIGINT NOT NULL CONSTRAINT chk_amount_nonzero CHECK (amount <> 0),
CONSTRAINT fk_account_currency
    FOREIGN KEY (account_id, currency) REFERENCES accounts(id, currency)
    );

INSERT INTO account_type (name) VALUES ('Asset'), ('Liability'), ('Equity'), ('Revenue'), ('Expense');
INSERT INTO accounts (name, account_type_id, currency) VALUES ('Checking', (SELECT id FROM account_type WHERE name = 'Asset'), 'USD');
INSERT INTO accounts (name, account_type_id, currency) VALUES ('Sales Revenue', (SELECT id FROM account_type WHERE name = 'Revenue'), 'USD');

