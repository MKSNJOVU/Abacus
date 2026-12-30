CREATE OR REPLACE FUNCTION append_only() RETURNS trigger AS $append_only$
    BEGIN
        --Prohibit UPDATE or DELETE or TRUNCATE on TABLES: entries and transactions
        RAISE EXCEPTION 'Cannot update, delete, or truncate record(s) on %. Operation aborted.', TG_TABLE_NAME;
    END;
$append_only$ LANGUAGE plpgsql;

CREATE OR REPLACE TRIGGER append_only
BEFORE UPDATE OR DELETE OR TRUNCATE ON entries
    FOR EACH STATEMENT EXECUTE FUNCTION append_only();

CREATE OR REPLACE TRIGGER append_only
    BEFORE UPDATE OR DELETE OR TRUNCATE ON transactions
    FOR EACH STATEMENT EXECUTE FUNCTION append_only();
