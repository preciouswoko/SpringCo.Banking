-- =====================================================================
--  SpringCo Banking — Reference MySQL 8 Schema
-- =====================================================================
--  This DDL mirrors the EF Core model. In practice the schema is created
--  by EF Core migrations (see bottom of file). It is provided here for
--  review, DBA sign-off, and environments that provision schema manually.
--
--  Conventions:
--    * Money columns: DECIMAL(18,2) — never float/double.
--    * Rates:         DECIMAL(9,4)  (e.g. 0.0250 = 2.50%).
--    * RowVersion:    TIMESTAMP(6) used as optimistic-concurrency token
--                     (Pomelo maps byte[] RowVersion -> rowversion/TIMESTAMP).
--    * Enums stored as INT (matches EF int conversion).
--    * All ids are CHAR(36) GUIDs.
-- =====================================================================

CREATE DATABASE IF NOT EXISTS springco_banking
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

USE springco_banking;

SET FOREIGN_KEY_CHECKS = 0;

-- ---------------------------------------------------------------------
-- Customers
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS Customers (
    Id            CHAR(36)      NOT NULL,
    FirstName     VARCHAR(100)  NOT NULL,
    LastName      VARCHAR(100)  NOT NULL,
    Email         VARCHAR(256)  NOT NULL,
    PhoneNumber   VARCHAR(20)   NOT NULL,
    Bvn           VARCHAR(11)   NOT NULL,
    IsActive      TINYINT(1)    NOT NULL DEFAULT 1,
    CreatedDate   DATETIME(6)   NOT NULL,
    ModifiedDate  DATETIME(6)   NULL,
    CreatedBy     VARCHAR(100)  NULL,
    ModifiedBy    VARCHAR(100)  NULL,
    RowVersion    TIMESTAMP(6)  NOT NULL DEFAULT CURRENT_TIMESTAMP(6)
                                ON UPDATE CURRENT_TIMESTAMP(6),
    CONSTRAINT PK_Customers PRIMARY KEY (Id),
    CONSTRAINT UQ_Customers_Email       UNIQUE (Email),
    CONSTRAINT UQ_Customers_PhoneNumber UNIQUE (PhoneNumber)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- Accounts
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS Accounts (
    Id            CHAR(36)      NOT NULL,
    AccountNumber VARCHAR(10)   NOT NULL,
    AccountType   INT           NOT NULL,         -- 1 FLEX,2 DELUXE,3 VIVA,4 PIGGY,5 SUPA
    Status        INT           NOT NULL,         -- 1 Active,2 Frozen,3 Closed
    Balance       DECIMAL(18,2) NOT NULL DEFAULT 0.00,
    CustomerId    CHAR(36)      NOT NULL,
    CreatedDate   DATETIME(6)   NOT NULL,
    ModifiedDate  DATETIME(6)   NULL,
    CreatedBy     VARCHAR(100)  NULL,
    ModifiedBy    VARCHAR(100)  NULL,
    RowVersion    TIMESTAMP(6)  NOT NULL DEFAULT CURRENT_TIMESTAMP(6)
                                ON UPDATE CURRENT_TIMESTAMP(6),
    CONSTRAINT PK_Accounts PRIMARY KEY (Id),
    CONSTRAINT UQ_Accounts_AccountNumber UNIQUE (AccountNumber),
    CONSTRAINT FK_Accounts_Customers
        FOREIGN KEY (CustomerId) REFERENCES Customers (Id) ON DELETE CASCADE,
    CONSTRAINT CK_Accounts_Balance_NonNegative CHECK (Balance >= 0)
) ENGINE=InnoDB;

CREATE INDEX IX_Accounts_CustomerId ON Accounts (CustomerId);

-- ---------------------------------------------------------------------
-- Transactions
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS Transactions (
    Id                    CHAR(36)      NOT NULL,
    Reference             VARCHAR(40)   NOT NULL,
    Type                  INT           NOT NULL, -- 1 Fund,2 Withdrawal,3 TransferOut,4 TransferIn,5 Interest
    Status                INT           NOT NULL, -- 1 Pending,2 Completed,3 Failed,4 Reversed
    Amount                DECIMAL(18,2) NOT NULL,
    BalanceAfter          DECIMAL(18,2) NOT NULL,
    AccountId             CHAR(36)      NOT NULL,
    CounterpartyAccountId CHAR(36)      NULL,
    Narration             VARCHAR(255)  NULL,
    IdempotencyKey        VARCHAR(80)   NULL,
    CreatedDate           DATETIME(6)   NOT NULL,
    ModifiedDate          DATETIME(6)   NULL,
    CreatedBy             VARCHAR(100)  NULL,
    ModifiedBy            VARCHAR(100)  NULL,
    RowVersion            TIMESTAMP(6)  NOT NULL DEFAULT CURRENT_TIMESTAMP(6)
                                        ON UPDATE CURRENT_TIMESTAMP(6),
    CONSTRAINT PK_Transactions PRIMARY KEY (Id),
    CONSTRAINT UQ_Transactions_Reference UNIQUE (Reference),
    CONSTRAINT FK_Transactions_Accounts
        FOREIGN KEY (AccountId) REFERENCES Accounts (Id) ON DELETE RESTRICT,
    CONSTRAINT CK_Transactions_Amount_Positive CHECK (Amount > 0)
) ENGINE=InnoDB;

CREATE INDEX IX_Transactions_AccountId        ON Transactions (AccountId);
CREATE INDEX IX_Transactions_IdempotencyKey   ON Transactions (IdempotencyKey, Type);

-- ---------------------------------------------------------------------
-- InterestCalculations
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS InterestCalculations (
    Id               CHAR(36)      NOT NULL,
    AccountId        CHAR(36)      NOT NULL,
    PrincipalBalance DECIMAL(18,2) NOT NULL,
    AnnualRate       DECIMAL(9,4)  NOT NULL,
    InterestAmount   DECIMAL(18,2) NOT NULL,
    PeriodStart      DATETIME(6)   NOT NULL,
    PeriodEnd        DATETIME(6)   NOT NULL,
    CreatedDate      DATETIME(6)   NOT NULL,
    ModifiedDate     DATETIME(6)   NULL,
    CreatedBy        VARCHAR(100)  NULL,
    ModifiedBy       VARCHAR(100)  NULL,
    RowVersion       TIMESTAMP(6)  NOT NULL DEFAULT CURRENT_TIMESTAMP(6)
                                   ON UPDATE CURRENT_TIMESTAMP(6),
    CONSTRAINT PK_InterestCalculations PRIMARY KEY (Id),
    CONSTRAINT FK_InterestCalculations_Accounts
        FOREIGN KEY (AccountId) REFERENCES Accounts (Id) ON DELETE CASCADE
) ENGINE=InnoDB;

CREATE INDEX IX_InterestCalculations_AccountId ON InterestCalculations (AccountId);

-- ---------------------------------------------------------------------
-- AuditLogs
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS AuditLogs (
    Id            CHAR(36)      NOT NULL,
    EntityName    VARCHAR(100)  NOT NULL,
    EntityId      VARCHAR(64)   NOT NULL,
    Action        VARCHAR(40)   NOT NULL,
    PerformedBy   VARCHAR(100)  NULL,
    BeforeValue   LONGTEXT      NULL,
    AfterValue    LONGTEXT      NULL,
    IpAddress     VARCHAR(64)   NULL,
    CorrelationId VARCHAR(64)   NULL,
    CreatedDate   DATETIME(6)   NOT NULL,
    ModifiedDate  DATETIME(6)   NULL,
    CreatedBy     VARCHAR(100)  NULL,
    ModifiedBy    VARCHAR(100)  NULL,
    RowVersion    TIMESTAMP(6)  NOT NULL DEFAULT CURRENT_TIMESTAMP(6)
                                ON UPDATE CURRENT_TIMESTAMP(6),
    CONSTRAINT PK_AuditLogs PRIMARY KEY (Id)
) ENGINE=InnoDB;

CREATE INDEX IX_AuditLogs_Entity        ON AuditLogs (EntityName, EntityId);
CREATE INDEX IX_AuditLogs_CorrelationId ON AuditLogs (CorrelationId);

-- ---------------------------------------------------------------------
-- ErrorLogs
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS ErrorLogs (
    Id            CHAR(36)      NOT NULL,
    Code          VARCHAR(80)   NULL,
    Message       LONGTEXT      NULL,
    StackTrace    LONGTEXT      NULL,
    CorrelationId VARCHAR(64)   NULL,
    StatusCode    INT           NOT NULL,
    Path          VARCHAR(512)  NULL,
    CreatedDate   DATETIME(6)   NOT NULL,
    ModifiedDate  DATETIME(6)   NULL,
    CreatedBy     VARCHAR(100)  NULL,
    ModifiedBy    VARCHAR(100)  NULL,
    RowVersion    TIMESTAMP(6)  NOT NULL DEFAULT CURRENT_TIMESTAMP(6)
                                ON UPDATE CURRENT_TIMESTAMP(6),
    CONSTRAINT PK_ErrorLogs PRIMARY KEY (Id)
) ENGINE=InnoDB;

CREATE INDEX IX_ErrorLogs_CorrelationId ON ErrorLogs (CorrelationId);

-- ---------------------------------------------------------------------
-- IdempotencyRecords
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS IdempotencyRecords (
    Id            CHAR(36)      NOT NULL,
    `Key`         VARCHAR(80)   NOT NULL,
    RequestHash   VARCHAR(128)  NOT NULL,
    StatusCode    INT           NOT NULL,
    ResponseBody  LONGTEXT      NULL,
    Status        VARCHAR(20)   NOT NULL,
    CreatedDate   DATETIME(6)   NOT NULL,
    ModifiedDate  DATETIME(6)   NULL,
    CreatedBy     VARCHAR(100)  NULL,
    ModifiedBy    VARCHAR(100)  NULL,
    RowVersion    TIMESTAMP(6)  NOT NULL DEFAULT CURRENT_TIMESTAMP(6)
                                ON UPDATE CURRENT_TIMESTAMP(6),
    CONSTRAINT PK_IdempotencyRecords PRIMARY KEY (Id),
    CONSTRAINT UQ_IdempotencyRecords_Key UNIQUE (`Key`)
) ENGINE=InnoDB;

SET FOREIGN_KEY_CHECKS = 1;

-- =====================================================================
--  EF Core migrations (preferred path — run these instead of the DDL
--  above to keep the model and database in lock-step):
--
--    dotnet tool install --global dotnet-ef
--    dotnet ef migrations add InitialCreate \
--        --project src/SpringCo.Infrastructure \
--        --startup-project src/SpringCo.Api
--    dotnet ef database update \
--        --project src/SpringCo.Infrastructure \
--        --startup-project src/SpringCo.Api
--
--  In Development the API also auto-applies migrations at startup.
-- =====================================================================
