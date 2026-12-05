-- Adds social media links to businesses. Only needed for databases created before this change
-- (001_schema.sql already contains the columns). After running it, re-run 002_audit_triggers.sql
-- so the audit triggers include the new columns.
USE open_business_directory;

ALTER TABLE businesses
  ADD COLUMN facebook_url  VARCHAR(500) NULL AFTER website,
  ADD COLUMN instagram_url VARCHAR(500) NULL AFTER facebook_url,
  ADD COLUMN tiktok_url    VARCHAR(500) NULL AFTER instagram_url,
  ADD COLUMN youtube_url   VARCHAR(500) NULL AFTER tiktok_url;
