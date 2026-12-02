---
title: "ADR-0014: Company Bank Activity Loader"
status: "Accepted"
date: "2026-11-30"
authors: "Mark Heydon (Project Owner)"
tags: ["architecture", "decision", "public-api", "developer-experience", "banking"]
supersedes: ""
superseded_by: ""
---

# ADR-0014: Company Bank Activity Loader

## Status

**Accepted**

## Context

**CTX-001**: FreeAgent exposes bank activity per bank account. Integrators need accounts, statement lines, and categorisation splits without manually fanning out `BankAccounts`, `BankTransactions`, and `BankTransactionExplanations`.

**CTX-002**: List responses often return an empty `bank_transaction_explanations` array while `unexplained_amount` is zero. Full categorisation fields live on the separate explanation list in typical use ([issue #234](https://github.com/markheydon/freeagent-dotnet/issues/234#issuecomment-7292590034)).

**CTX-003**: **G2** and **G4** require discoverable orchestration over existing resource types, not a new accounting model. **G3** requires reusing `ListAutoPagingAsync` for transactions.

**CTX-004**: The name `BankFeed` is already taken for the bank-feed connection resource (`client.BankFeeds`).

## Decision

**DEC-001**: Add `BankTransactionsService.LoadCompanyBankActivityAsync`, returning `CompanyBankActivity` with three collections: `BankAccount`, `BankTransaction`, and `BankTransactionExplanation`.

**DEC-002**: Use `CompanyBankActivityLoadOptions` for explicit `BankAccountIds`, date/`updated_since` filters, `BankTransactionView`, and `CompanyBankActivitySections` flags (`Accounts`, `Transactions`, `Explanations`, `All`).

**DEC-003**: When `BankAccountIds` is omitted, resolve accounts via `BankAccounts.ListAsync` with no `view` (hidden and non-standard accounts included). Callers pass ids to restrict scope.

**DEC-004**: After the transaction walk, populate explanations from nested list payloads only when every loaded transaction has zero `unexplained_amount` and every nested explanation has a complete shape (tracked categorisation fields and type-specific links). Otherwise call `BankTransactionExplanations.ListAsync` once per account. When `View` is set, filter explanation-list rows to `BankTransactionId` values in the loaded transaction set.

**DEC-005**: Fail-fast: any failed account or requested section aborts the whole load; no partial `CompanyBankActivity`.

**DEC-006**: No flattened reporting row, tagged union, bill/invoice hydration, or new FreeAgent endpoints.

## Consequences

### Positive

- **POS-001**: One discoverable call for company banking reads (G2).
- **POS-002**: Reuses existing models and pagination (G3, G4).
- **POS-003**: Section flags limit rate-limit exposure on heavy explanation passes.

### Negative

- **NEG-001**: Full `Sections = All` across every account can be expensive (paginated transactions plus unpaginated explanations per account).
- **NEG-002**: Fail-fast retry repeats work when one account fails.
- **NEG-003**: Explanation HTTP strategy depends on spike evidence; live sandbox should confirm and update the issue comment.

## Alternatives Considered

### Name the result type `BankFeed`

- **ALT-001**: **Description**: Reuse the entity-map label for the composite loader.
- **ALT-002**: **Rejection Reason**: `BankFeed` is the feed-connection API model on `client.BankFeeds`.

### Flattened reporting rows

- **ALT-003**: **Description**: Return one row per statement line plus category split.
- **ALT-004**: **Rejection Reason**: Reshapes the domain beyond pass-through orchestration (G4, issue #234 out of scope).

### Partial results on error

- **ALT-005**: **Description**: Return loaded accounts when a later account fails.
- **ALT-006**: **Rejection Reason**: Inconsistent with project workspace fail-fast (#223).

## Implementation Notes

- **IMP-001**: Place view types at `src/FreeAgent.Client/` root; internal explanation policy in `Services/BankTransactions/`.
- **IMP-002**: Document call cost and field guide under `docs/explanation/company-bank-activity.md`.
- **IMP-003**: Sample apps exercise a single account only.

## References

- **REF-001**: [ADR-0012 List API naming](adr-0012-list-api-naming.md)
- **REF-002**: [GitHub issue #234](https://github.com/markheydon/freeagent-dotnet/issues/234)
- **REF-003**: [plan/PROJECT_WORKSPACE.md](../plan/PROJECT_WORKSPACE.md)