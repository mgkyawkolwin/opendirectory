-- Adds an optional local-language name to businesses. Only needed for databases created before this change
-- (001_schema.sql already contains the column). After running it, re-run 002_audit_triggers.sql
-- so the audit triggers include the new column.
USE open_business_directory;

ALTER TABLE businesses
  ADD COLUMN local_name VARCHAR(200) NULL AFTER name;
