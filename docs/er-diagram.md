# SpringCo Banking — Entity Relationship Diagram

```mermaid
erDiagram
    CUSTOMERS ||--o{ ACCOUNTS : "owns (max 5)"
    ACCOUNTS  ||--o{ TRANSACTIONS : "records"
    ACCOUNTS  ||--o{ INTEREST_CALCULATIONS : "accrues"
    ACCOUNTS  |o--o{ TRANSACTIONS : "counterparty (transfer)"

    CUSTOMERS {
        char36   Id PK
        varchar  FirstName
        varchar  LastName
        varchar  Email UK
        varchar  PhoneNumber UK
        varchar  Bvn
        bool     IsActive
        datetime CreatedDate
        datetime ModifiedDate
        varchar  CreatedBy
        varchar  ModifiedBy
        timestamp RowVersion
    }

    ACCOUNTS {
        char36   Id PK
        varchar  AccountNumber UK
        int      AccountType  "1FLEX 2DELUXE 3VIVA 4PIGGY 5SUPA"
        int      Status       "1Active 2Frozen 3Closed"
        decimal  Balance      "DECIMAL(18,2) >= 0"
        char36   CustomerId FK
        timestamp RowVersion
    }

    TRANSACTIONS {
        char36   Id PK
        varchar  Reference UK
        int      Type   "1Fund 2Withdrawal 3TransferOut 4TransferIn 5Interest"
        int      Status "1Pending 2Completed 3Failed 4Reversed"
        decimal  Amount       "DECIMAL(18,2) > 0"
        decimal  BalanceAfter "DECIMAL(18,2)"
        char36   AccountId FK
        char36   CounterpartyAccountId FK "nullable"
        varchar  Narration
        varchar  IdempotencyKey
        timestamp RowVersion
    }

    INTEREST_CALCULATIONS {
        char36   Id PK
        char36   AccountId FK
        decimal  PrincipalBalance "DECIMAL(18,2)"
        decimal  AnnualRate       "DECIMAL(9,4)"
        decimal  InterestAmount   "DECIMAL(18,2)"
        datetime PeriodStart
        datetime PeriodEnd
    }

    AUDIT_LOGS {
        char36   Id PK
        varchar  EntityName
        varchar  EntityId
        varchar  Action
        varchar  PerformedBy
        longtext BeforeValue
        longtext AfterValue
        varchar  IpAddress
        varchar  CorrelationId
    }

    ERROR_LOGS {
        char36   Id PK
        varchar  Code
        longtext Message
        longtext StackTrace
        varchar  CorrelationId
        int      StatusCode
        varchar  Path
    }

    IDEMPOTENCY_RECORDS {
        char36   Id PK
        varchar  Key UK
        varchar  RequestHash
        int      StatusCode
        longtext ResponseBody
        varchar  Status
    }
```

## Notes

- **Customers → Accounts**: one-to-many, cascade delete. Business rule caps ownership at **5 accounts**; the first account (FLEX) is created automatically during onboarding inside the same transaction.
- **Accounts → Transactions**: one-to-many, `RESTRICT` delete (financial history is immutable; accounts with movement cannot be hard-deleted).
- **Transfers** produce **two** transaction rows — a `TransferOut` leg on the source and a `TransferIn` leg on the destination — linked via `CounterpartyAccountId`.
- `AuditLogs`, `ErrorLogs`, and `IdempotencyRecords` are standalone ledgers (no FK coupling) so they survive even if business rows are removed.
- `RowVersion` on every business table provides **optimistic concurrency**; money mutation additionally takes a **pessimistic `SELECT … FOR UPDATE`** row lock.
