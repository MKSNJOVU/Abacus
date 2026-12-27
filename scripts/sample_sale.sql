BEGIN;
INSERT INTO transactions (idempotency_key, description) VALUES ('Sale-001', 'Cash sale example');
INSERT INTO entries (transaction_id, account_id, currency, amount) VALUES ((SELECT id from transactions WHERE idempotency_key = 'Sale-001'),(SELECT id from accounts WHERE name = 'Checking'),'USD',1000), ((SELECT id from transactions WHERE idempotency_key = 'Sale-001'),(SELECT id from accounts WHERE name = 'Sales Revenue'),'USD',-1000);
COMMIT;
