-- Adds messaging app links (Viber, Telegram, WhatsApp, LINE) to businesses. Only needed for databases
-- created before this change (001_schema.sql already contains the columns). After running it, re-run
-- 002_audit_triggers.sql so the audit triggers include the new columns.
USE open_business_directory;

ALTER TABLE businesses
  ADD COLUMN viber_url    VARCHAR(500) NULL AFTER phone,
  ADD COLUMN telegram_url VARCHAR(500) NULL AFTER viber_url,
  ADD COLUMN whatsapp_url VARCHAR(500) NULL AFTER telegram_url,
  ADD COLUMN line_url     VARCHAR(500) NULL AFTER whatsapp_url;
