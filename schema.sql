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
--    * Soft delete: IsDeleted / DeletedDate / DeletedBy on every table
--                   (inherited from AuditableEntity). Rows are never
--                   physically removed by the application; a global EF
--                   query filter hides IsDeleted = 1 rows from normal reads.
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
    IsDeleted     TINYINT(1)    NOT NULL DEFAULT 0,
    DeletedDate   DATETIME(6)   NULL,
    DeletedBy     VARCHAR(100)  NULL,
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

CREATE INDEX IX_Customers_IsDeleted ON Customers (IsDeleted);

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
    IsDeleted     TINYINT(1)    NOT NULL DEFAULT 0,
    DeletedDate   DATETIME(6)   NULL,
    DeletedBy     VARCHAR(100)  NULL,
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
CREATE INDEX IX_Accounts_IsDeleted  ON Accounts (IsDeleted);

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
    IsDeleted             TINYINT(1)    NOT NULL DEFAULT 0,
    DeletedDate           DATETIME(6)   NULL,
    DeletedBy             VARCHAR(100)  NULL,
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
CREATE INDEX IX_Transactions_IsDeleted        ON Transactions (IsDeleted);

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
    IsDeleted        TINYINT(1)    NOT NULL DEFAULT 0,
    DeletedDate      DATETIME(6)   NULL,
    DeletedBy        VARCHAR(100)  NULL,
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
    IsDeleted     TINYINT(1)    NOT NULL DEFAULT 0,
    DeletedDate   DATETIME(6)   NULL,
    DeletedBy     VARCHAR(100)  NULL,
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
    IsDeleted     TINYINT(1)    NOT NULL DEFAULT 0,
    DeletedDate   DATETIME(6)   NULL,
    DeletedBy     VARCHAR(100)  NULL,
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
    IsDeleted     TINYINT(1)    NOT NULL DEFAULT 0,
    DeletedDate   DATETIME(6)   NULL,
    DeletedBy     VARCHAR(100)  NULL,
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
--  SEED DATA  (idempotent — safe to re-run)
-- =====================================================================
--  Demonstrates: customers each with an auto FLEX account, additional
--  account tiers, funded vs. zero balances, a completed transfer (two
--  legs), an interest accrual, and ONE soft-deleted customer + account
--  so you can verify the global query filter hides them.
--
--  Fixed GUIDs are used so the rows are deterministic and re-runnable.
-- =====================================================================

-- ---- Customers ------------------------------------------------------
INSERT INTO Customers
    (Id, FirstName, LastName, Email, PhoneNumber, Bvn, IsActive, IsDeleted, CreatedDate, CreatedBy)
VALUES
    ('11111111-1111-1111-1111-111111111111', 'Ada',   'Obi',    'ada.obi@example.com',    '+2348030000001', '22200000001', 1, 0, UTC_TIMESTAMP(6), 'seed'),
    ('22222222-2222-2222-2222-222222222222', 'Bola',  'Ade',    'bola.ade@example.com',   '+2348030000002', '22200000002', 1, 0, UTC_TIMESTAMP(6), 'seed'),
    ('33333333-3333-3333-3333-333333333333', 'Chidi', 'Eze',    'chidi.eze@example.com',  '+2348030000003', '22200000003', 1, 0, UTC_TIMESTAMP(6), 'seed'),
    -- soft-deleted customer: should NOT appear via normal (filtered) queries
    ('44444444-4444-4444-4444-444444444444', 'Dora',  'Bello',  'dora.bello@example.com', '+2348030000004', '22200000004', 0, 1, UTC_TIMESTAMP(6), 'seed')
AS new
ON DUPLICATE KEY UPDATE FirstName = new.FirstName;

UPDATE Customers
SET IsDeleted = 1, DeletedDate = UTC_TIMESTAMP(6), DeletedBy = 'seed', IsActive = 0
WHERE Id = '44444444-4444-4444-4444-444444444444';

-- ---- Accounts -------------------------------------------------------
-- Ada: auto FLEX (funded) + a SUPA account (funded, qualifies for interest)
-- Bola: auto FLEX (zero balance)
-- Chidi: auto FLEX (funded) + PIGGY (funded)
-- Dora: auto FLEX belonging to the soft-deleted customer (also soft-deleted)
INSERT INTO Accounts
    (Id, AccountNumber, AccountType, Status, Balance, CustomerId, IsDeleted, CreatedDate, CreatedBy)
VALUES
    ('a1111111-1111-1111-1111-111111111111', '1000000001', 1, 1,  50000.00, '11111111-1111-1111-1111-111111111111', 0, UTC_TIMESTAMP(6), 'seed'),
    ('a1111111-1111-1111-1111-111111111112', '5000000001', 5, 1, 250000.00, '11111111-1111-1111-1111-111111111111', 0, UTC_TIMESTAMP(6), 'seed'),
    ('a2222222-2222-2222-2222-222222222221', '1000000002', 1, 1,      0.00, '22222222-2222-2222-2222-222222222222', 0, UTC_TIMESTAMP(6), 'seed'),
    ('a3333333-3333-3333-3333-333333333331', '1000000003', 1, 1,  15000.00, '33333333-3333-3333-3333-333333333333', 0, UTC_TIMESTAMP(6), 'seed'),
    ('a3333333-3333-3333-3333-333333333332', '4000000001', 4, 1, 120000.00, '33333333-3333-3333-3333-333333333333', 0, UTC_TIMESTAMP(6), 'seed'),
    -- soft-deleted account under the soft-deleted customer
    ('a4444444-4444-4444-4444-444444444441', '1000000004', 1, 3,      0.00, '44444444-4444-4444-4444-444444444444', 1, UTC_TIMESTAMP(6), 'seed')
AS new
ON DUPLICATE KEY UPDATE Balance = new.Balance;

UPDATE Accounts
SET IsDeleted = 1, DeletedDate = UTC_TIMESTAMP(6), DeletedBy = 'seed', Status = 3
WHERE Id = 'a4444444-4444-4444-4444-444444444441';

-- ---- Transactions ---------------------------------------------------
-- Ada funds her FLEX, then transfers 30,000 FLEX -> SUPA (two legs).
INSERT INTO Transactions
    (Id, Reference, Type, Status, Amount, BalanceAfter, AccountId, CounterpartyAccountId, Narration, IdempotencyKey, IsDeleted, CreatedDate, CreatedBy)
VALUES
    -- initial fund of Ada's FLEX
    ('b1111111-0000-0000-0000-000000000001', 'SC-SEED-FUND-0001', 1, 2,  80000.00,  80000.00, 'a1111111-1111-1111-1111-111111111111', NULL,                                   'Initial funding',  'seed-fund-0001',     0, UTC_TIMESTAMP(6), 'seed'),
    -- transfer out leg: FLEX -> SUPA
    ('b1111111-0000-0000-0000-000000000002', 'SC-SEED-TRFOUT-01', 3, 2,  30000.00,  50000.00, 'a1111111-1111-1111-1111-111111111111', 'a1111111-1111-1111-1111-111111111112', 'Transfer to SUPA', 'seed-transfer-0001', 0, UTC_TIMESTAMP(6), 'seed'),
    -- transfer in leg: SUPA <- FLEX
    ('b1111111-0000-0000-0000-000000000003', 'SC-SEED-TRFIN-01',  4, 2,  30000.00, 250000.00, 'a1111111-1111-1111-1111-111111111112', 'a1111111-1111-1111-1111-111111111111', 'Transfer from FLEX','seed-transfer-0001', 0, UTC_TIMESTAMP(6), 'seed'),
    -- Chidi funds PIGGY
    ('b3333333-0000-0000-0000-000000000001', 'SC-SEED-FUND-0002', 1, 2, 120000.00, 120000.00, 'a3333333-3333-3333-3333-333333333332', NULL,                                   'Initial funding',  'seed-fund-0002',     0, UTC_TIMESTAMP(6), 'seed')
AS new
ON DUPLICATE KEY UPDATE Amount = new.Amount;

-- ---- InterestCalculations ------------------------------------------
-- Ada's SUPA (250,000 >= 20,000 min) accrues one month at 10% / 12.
INSERT INTO InterestCalculations
    (Id, AccountId, PrincipalBalance, AnnualRate, InterestAmount, PeriodStart, PeriodEnd, IsDeleted, CreatedDate, CreatedBy)
VALUES
    ('c1111111-0000-0000-0000-000000000001',
     'a1111111-1111-1111-1111-111111111112',
     250000.00, 0.1000, 2083.33,
     DATE_SUB(UTC_TIMESTAMP(6), INTERVAL 1 MONTH), UTC_TIMESTAMP(6),
     0, UTC_TIMESTAMP(6), 'seed')
AS new
ON DUPLICATE KEY UPDATE InterestAmount = new.InterestAmount;

-- =====================================================================
--  Verification queries (run manually after seeding)
-- =====================================================================
--  Normal app reads (EF applies the IsDeleted = 0 filter automatically):
--      SELECT * FROM Customers WHERE IsDeleted = 0;     -- 3 rows (Dora hidden)
--      SELECT * FROM Accounts  WHERE IsDeleted = 0;     -- 5 rows
--
--  Audit / admin reads (equivalent to EF .IgnoreQueryFilters()):
--      SELECT * FROM Customers;                          -- 4 rows (Dora shown)
--      SELECT * FROM Accounts;                           -- 6 rows
-- =====================================================================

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
--  NOTE: when using migrations, prefer seeding via HasData in the
--  DbContext (or a seeder service) rather than this SQL block, so the
--  seed travels with the model.
-- =====================================================================
