-- Open Business Directory - schema (MySQL 8+)
-- Conventions: GUID primary keys (CHAR(36)), UTC timestamps, row_version = optimistic concurrency token.

CREATE DATABASE IF NOT EXISTS open_business_directory
  CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE open_business_directory;

SET NAMES utf8mb4;

CREATE TABLE IF NOT EXISTS users (
  id                  CHAR(36)     NOT NULL,
  email               VARCHAR(256) NOT NULL,
  password_hash       VARCHAR(256) NULL,
  display_name        VARCHAR(100) NOT NULL,
  avatar_url          VARCHAR(500) NULL,
  role                VARCHAR(20)  NOT NULL DEFAULT 'User',
  preferred_language  VARCHAR(5)   NOT NULL DEFAULT 'en',
  is_active           TINYINT(1)   NOT NULL DEFAULT 1,
  last_login_at       DATETIME(6)  NULL,
  created_at          DATETIME(6)  NOT NULL,
  updated_at          DATETIME(6)  NOT NULL,
  row_version         INT          NOT NULL DEFAULT 1,
  PRIMARY KEY (id),
  UNIQUE KEY ux_users_email (email)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS user_external_logins (
  id            CHAR(36)     NOT NULL,
  user_id       CHAR(36)     NOT NULL,
  provider      VARCHAR(20)  NOT NULL,
  provider_key  VARCHAR(200) NOT NULL,
  created_at    DATETIME(6)  NOT NULL,
  updated_at    DATETIME(6)  NOT NULL,
  row_version   INT          NOT NULL DEFAULT 1,
  PRIMARY KEY (id),
  UNIQUE KEY ux_external_provider_key (provider, provider_key),
  KEY ix_external_user (user_id),
  CONSTRAINT fk_external_user FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE CASCADE
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS refresh_tokens (
  id            CHAR(36)     NOT NULL,
  user_id       CHAR(36)     NOT NULL,
  token_hash    VARCHAR(128) NOT NULL,
  expires_at    DATETIME(6)  NOT NULL,
  revoked_at    DATETIME(6)  NULL,
  device_id     VARCHAR(100) NULL,
  created_at    DATETIME(6)  NOT NULL,
  updated_at    DATETIME(6)  NOT NULL,
  row_version   INT          NOT NULL DEFAULT 1,
  PRIMARY KEY (id),
  UNIQUE KEY ux_refresh_hash (token_hash),
  KEY ix_refresh_user (user_id),
  CONSTRAINT fk_refresh_user FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE CASCADE
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS categories (
  id          CHAR(36)     NOT NULL,
  name_en     VARCHAR(100) NOT NULL,
  name_my     VARCHAR(100) NOT NULL,
  icon        VARCHAR(50)  NULL,
  sort_order  INT          NOT NULL DEFAULT 0,
  is_active   TINYINT(1)   NOT NULL DEFAULT 1,
  created_at  DATETIME(6)  NOT NULL,
  updated_at  DATETIME(6)  NOT NULL,
  row_version INT          NOT NULL DEFAULT 1,
  PRIMARY KEY (id),
  UNIQUE KEY ux_categories_name_en (name_en)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS countries (
  id          CHAR(36)     NOT NULL,
  code        CHAR(2)      NOT NULL,
  name_en     VARCHAR(100) NOT NULL,
  name_my     VARCHAR(100) NOT NULL,
  is_active   TINYINT(1)   NOT NULL DEFAULT 1,
  created_at  DATETIME(6)  NOT NULL,
  updated_at  DATETIME(6)  NOT NULL,
  row_version INT          NOT NULL DEFAULT 1,
  PRIMARY KEY (id),
  UNIQUE KEY ux_countries_code (code)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS businesses (
  id              CHAR(36)      NOT NULL,
  owner_user_id   CHAR(36)      NOT NULL,
  category_id     CHAR(36)      NOT NULL,
  name            VARCHAR(200)  NOT NULL,
  local_name      VARCHAR(200)  NULL,
  description     TEXT          NULL,
  phone           VARCHAR(50)   NULL,
  viber_url       VARCHAR(500)  NULL,
  telegram_url    VARCHAR(500)  NULL,
  whatsapp_url    VARCHAR(500)  NULL,
  line_url        VARCHAR(500)  NULL,
  email           VARCHAR(256)  NULL,
  website         VARCHAR(500)  NULL,
  facebook_url    VARCHAR(500)  NULL,
  instagram_url   VARCHAR(500)  NULL,
  tiktok_url      VARCHAR(500)  NULL,
  youtube_url     VARCHAR(500)  NULL,
  address         VARCHAR(500)  NULL,
  city            VARCHAR(100)  NULL,
  state           VARCHAR(100)  NULL,
  country_code    CHAR(2)       NOT NULL,
  latitude        DECIMAL(9,6)  NULL,
  longitude       DECIMAL(9,6)  NULL,
  image_url       VARCHAR(500)  NULL,
  status          VARCHAR(20)   NOT NULL DEFAULT 'Pending',
  like_count      INT           NOT NULL DEFAULT 0,
  favorite_count  INT           NOT NULL DEFAULT 0,
  rating_count    INT           NOT NULL DEFAULT 0,
  rating_avg      DECIMAL(3,2)  NOT NULL DEFAULT 0,
  created_at      DATETIME(6)   NOT NULL,
  updated_at      DATETIME(6)   NOT NULL,
  row_version     INT           NOT NULL DEFAULT 1,
  PRIMARY KEY (id),
  KEY ix_businesses_owner (owner_user_id),
  KEY ix_businesses_category (category_id),
  KEY ix_businesses_status_created (status, created_at),
  KEY ix_businesses_country_city (country_code, city),
  FULLTEXT KEY ft_businesses_search (name, description, city),
  CONSTRAINT fk_businesses_owner FOREIGN KEY (owner_user_id) REFERENCES users (id),
  CONSTRAINT fk_businesses_category FOREIGN KEY (category_id) REFERENCES categories (id)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS business_likes (
  id           CHAR(36)    NOT NULL,
  business_id  CHAR(36)    NOT NULL,
  user_id      CHAR(36)    NOT NULL,
  created_at   DATETIME(6) NOT NULL,
  updated_at   DATETIME(6) NOT NULL,
  row_version  INT         NOT NULL DEFAULT 1,
  PRIMARY KEY (id),
  UNIQUE KEY ux_likes_business_user (business_id, user_id),
  KEY ix_likes_user (user_id),
  CONSTRAINT fk_likes_business FOREIGN KEY (business_id) REFERENCES businesses (id) ON DELETE CASCADE,
  CONSTRAINT fk_likes_user FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE CASCADE
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS business_favorites (
  id           CHAR(36)    NOT NULL,
  business_id  CHAR(36)    NOT NULL,
  user_id      CHAR(36)    NOT NULL,
  created_at   DATETIME(6) NOT NULL,
  updated_at   DATETIME(6) NOT NULL,
  row_version  INT         NOT NULL DEFAULT 1,
  PRIMARY KEY (id),
  UNIQUE KEY ux_favorites_business_user (business_id, user_id),
  KEY ix_favorites_user_created (user_id, created_at),
  CONSTRAINT fk_favorites_business FOREIGN KEY (business_id) REFERENCES businesses (id) ON DELETE CASCADE,
  CONSTRAINT fk_favorites_user FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE CASCADE
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS business_ratings (
  id           CHAR(36)     NOT NULL,
  business_id  CHAR(36)     NOT NULL,
  user_id      CHAR(36)     NOT NULL,
  rating       TINYINT      NOT NULL,
  comment      VARCHAR(2000) NULL,
  created_at   DATETIME(6)  NOT NULL,
  updated_at   DATETIME(6)  NOT NULL,
  row_version  INT          NOT NULL DEFAULT 1,
  PRIMARY KEY (id),
  UNIQUE KEY ux_ratings_business_user (business_id, user_id),
  KEY ix_ratings_business_created (business_id, created_at),
  CONSTRAINT ck_ratings_range CHECK (rating BETWEEN 1 AND 5),
  CONSTRAINT fk_ratings_business FOREIGN KEY (business_id) REFERENCES businesses (id) ON DELETE CASCADE,
  CONSTRAINT fk_ratings_user FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE CASCADE
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS page_activity_logs (
  id            CHAR(36)      NOT NULL,
  user_id       CHAR(36)      NULL,
  page_name     VARCHAR(100)  NOT NULL,
  http_method   VARCHAR(10)   NOT NULL,
  path          VARCHAR(500)  NOT NULL,
  query_string  VARCHAR(1000) NULL,
  device_id     VARCHAR(100)  NULL,
  platform      VARCHAR(30)   NULL,
  app_language  VARCHAR(10)   NULL,
  ip_address    VARCHAR(45)   NULL,
  user_agent    VARCHAR(500)  NULL,
  accessed_at   DATETIME(6)   NOT NULL,
  created_at    DATETIME(6)   NOT NULL,
  updated_at    DATETIME(6)   NOT NULL,
  row_version   INT           NOT NULL DEFAULT 1,
  PRIMARY KEY (id),
  KEY ix_activity_page_time (page_name, accessed_at),
  KEY ix_activity_user_time (user_id, accessed_at)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS audit_logs (
  id          CHAR(36)     NOT NULL,
  table_name  VARCHAR(64)  NOT NULL,
  record_id   CHAR(36)     NOT NULL,
  action      CHAR(1)      NOT NULL, -- I, U, D
  old_values  JSON         NULL,
  new_values  JSON         NULL,
  changed_by  VARCHAR(100) NOT NULL,
  changed_at  DATETIME(6)  NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
  PRIMARY KEY (id),
  KEY ix_audit_table_record (table_name, record_id),
  KEY ix_audit_changed_at (changed_at)
) ENGINE=InnoDB;
