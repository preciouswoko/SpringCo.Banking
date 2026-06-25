# SpringCo Banking — Sequence Diagrams

All money-movement flows run inside a **serializable EF transaction** wrapped by an
**execution strategy + Polly retry** (transient deadlock / lock-wait / concurrency).
Every mutating endpoint requires an **`Idempotency-Key`** header.

---

## 1. Customer Onboarding (auto-creates FLEX account)

```mermaid
sequenceDiagram
    autonumber
    actor Admin
    participant API as CustomersController
    participant SVC as CustomerService
    participant UoW as UnitOfWork (TX)
    participant CR as CustomerRepository
    participant AR as AccountRepository
    participant GEN as AccountNumberGenerator
    participant DB as MySQL

    Admin->>API: POST /api/v1/customers (CreateCustomerRequest)
    API->>SVC: CreateAsync(request)
    SVC->>CR: EmailExists / PhoneExists
    CR->>DB: SELECT
    alt duplicate email or phone
        SVC-->>API: Result.Fail(EMAIL_TAKEN / PHONE_TAKEN)
        API-->>Admin: 409 Conflict
    else unique
        SVC->>UoW: ExecuteInTransactionAsync(...)
        UoW->>DB: BEGIN (Serializable)
        SVC->>CR: Add(customer)
        SVC->>GEN: NextAsync(FLEX)
        GEN->>AR: AccountNumberExists?
        AR->>DB: SELECT
        SVC->>AR: Add(FLEX account, balance 0)
        UoW->>DB: COMMIT
        SVC-->>API: Result.Ok(CustomerResponse)
        API-->>Admin: 201 Created
    end
```

---

## 2. Fund Account

```mermaid
sequenceDiagram
    autonumber
    actor Customer
    participant API as TransactionsController
    participant IDEM as Idempotency Filter
    participant SVC as TransactionService
    participant STORE as IdempotencyStore
    participant UoW as UnitOfWork (TX)
    participant AR as AccountRepository
    participant DB as MySQL

    Customer->>API: POST /transactions/fund (Idempotency-Key, FundRequest)
    API->>IDEM: require key
    API->>SVC: FundAsync(req, key)
    SVC->>STORE: Get(key)
    alt key already seen
        STORE-->>SVC: cached response
        SVC-->>API: replay stored Result
        API-->>Customer: original status (no re-processing)
    else first time
        SVC->>UoW: ExecuteInTransactionAsync(...)
        UoW->>DB: BEGIN (Serializable)
        SVC->>AR: GetForUpdateAsync(accountId)  %% SELECT ... FOR UPDATE
        AR->>DB: row lock
        SVC->>SVC: account.Credit(amount)  %% positive + active checks
        SVC->>AR: persist + write Transaction(Fund, Completed)
        SVC->>STORE: Save(key, hash, response)
        UoW->>DB: COMMIT
        SVC-->>API: Result.Ok(TransactionResponse)
        API-->>Customer: 200 OK
    end
```

---

## 3. Withdraw (overdraft prevented)

```mermaid
sequenceDiagram
    autonumber
    actor Customer
    participant API as TransactionsController
    participant SVC as TransactionService
    participant UoW as UnitOfWork (TX)
    participant AR as AccountRepository
    participant DB as MySQL

    Customer->>API: POST /transactions/withdraw (Idempotency-Key, WithdrawRequest)
    API->>SVC: WithdrawAsync(req, key)
    SVC->>UoW: ExecuteInTransactionAsync(...)
    UoW->>DB: BEGIN (Serializable)
    SVC->>AR: GetForUpdateAsync(accountId)  %% FOR UPDATE
    AR->>DB: row lock
    alt balance < amount
        SVC->>SVC: account.Debit -> InsufficientFundsException
        UoW->>DB: ROLLBACK
        SVC-->>API: throws (mapped by middleware)
        API-->>Customer: 409 INSUFFICIENT_FUNDS
    else sufficient
        SVC->>SVC: account.Debit(amount)
        SVC->>AR: persist + Transaction(Withdrawal, Completed)
        UoW->>DB: COMMIT
        API-->>Customer: 200 OK
    end
```

---

## 4. Transfer Between Own Accounts (two-leg, deadlock-safe)

```mermaid
sequenceDiagram
    autonumber
    actor Customer
    participant API as TransactionsController
    participant SVC as TransactionService
    participant UoW as UnitOfWork (TX)
    participant AR as AccountRepository
    participant DB as MySQL

    Customer->>API: POST /transactions/transfer (Idempotency-Key, TransferRequest)
    API->>SVC: TransferAsync(req, key)
    SVC->>SVC: validate From != To (SAME_ACCOUNT_TRANSFER)
    SVC->>UoW: ExecuteInTransactionAsync(...)
    UoW->>DB: BEGIN (Serializable)
    Note over SVC,DB: lock BOTH rows in deterministic Guid order to avoid deadlock
    SVC->>AR: GetForUpdateAsync(firstId)
    SVC->>AR: GetForUpdateAsync(secondId)
    SVC->>SVC: ensure same owner (CROSS_OWNER_TRANSFER)
    alt source balance < amount
        SVC->>SVC: source.Debit -> InsufficientFundsException
        UoW->>DB: ROLLBACK
        API-->>Customer: 409 INSUFFICIENT_FUNDS
    else ok
        SVC->>SVC: source.Debit(amount) ; dest.Credit(amount)
        SVC->>AR: Transaction(TransferOut) + Transaction(TransferIn)
        UoW->>DB: COMMIT
        API-->>Customer: 200 OK
    end
```

---

## 5. Interest Calculation

```mermaid
sequenceDiagram
    autonumber
    actor Admin
    participant API as InterestController
    participant SVC as InterestService
    participant AR as AccountRepository
    participant DB as MySQL

    Admin->>API: POST /interest/calculate/account/{id}
    API->>SVC: CalculateForAccount(id)
    SVC->>AR: GetById(id)
    AR->>DB: SELECT
    alt balance < 20,000 (minimum)
        SVC-->>API: Result.Fail(NOT_ELIGIBLE)
        API-->>Admin: 200 (ineligible result)
    else qualifies
        SVC->>SVC: interest = round(Balance * AnnualRate / 12, 2)
        SVC->>DB: INSERT InterestCalculation
        SVC-->>API: Result.Ok(InterestResultDto)
        API-->>Admin: 200 OK
    end
```

### Interest rate table

| Account Type | Annual Rate | Monthly factor |
|--------------|-------------|----------------|
| FLEX         | 2.5 %       | rate / 12      |
| DELUXE       | 3.5 %       | rate / 12      |
| VIVA         | 6.0 %       | rate / 12      |
| PIGGY        | 9.2 %       | rate / 12      |
| SUPA         | 10.0 %      | rate / 12      |

Minimum qualifying balance: **NGN 20,000** (account must also be `Active`).
