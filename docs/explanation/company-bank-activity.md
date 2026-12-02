---
title: Company bank activity
parent: Explanation
nav_order: 3
---

# Company bank activity

FreeAgent exposes bank data across three resources: **bank accounts**, **bank transactions** (statement lines), and **bank transaction explanations** (categorisation splits). There is no company-wide bank transaction list. Every transaction list and explanation list requires `?bank_account=`.

The SDK provides `client.BankTransactions.LoadCompanyBankActivityAsync` to orchestrate those calls. This page explains how the pieces fit together. For API method parameters, see [Bank transactions](../reference/bank-transactions.md).

## Statement line versus explanation

| Concept | SDK type | Typical fields |
|---------|----------|----------------|
| One imported or manual **statement line** | `BankTransaction` | `Amount`, `DatedOn`, `Description`, `UnexplainedAmount` |
| One **categorisation split** of that line | `BankTransactionExplanation` | `GrossValue`, `EntryType`, `Type`, `CategoryNominalCode`, links to bills, invoices, transfers |

One statement line can have several explanations. `UnexplainedAmount` is the remainder not yet split.

## Which HTTP call carries which fields

Spike evidence is recorded on [GitHub issue #234](https://github.com/markheydon/freeagent-dotnet/issues/234#issuecomment-7292590034). In typical sandbox use:

| Field | Transaction list | Transaction GET | Explanation list |
|-------|------------------|-----------------|------------------|
| `entry_type`, `gross_value` | Often absent (empty nested array) | Partial nested object | Full row |
| `category`, `type` | Often absent | Often omitted on nested GET | Full row |
| `paid_bill`, `paid_invoice`, `linked_transfer_explanation` | Often absent | Often omitted | Present when type requires them |

The loader prefers nested explanations from the transaction walk when every loaded statement line has zero `unexplained_amount` and every nested object includes the full categorisation shape (including type-specific links such as transfers, bills, and invoices). Otherwise it calls `GET /v2/bank_transaction_explanations?bank_account=` once per account (unpaginated).

When you filter transactions with `BankTransactionView`, the loader still loads the full explanation list for the account but **filters** explanations to parent transactions that appeared in the transaction walk, because the explanation list has no `view` parameter.

## Amount, currency, and naming collisions

- `BankTransaction.Amount` is in the **company** currency.
- `BankTransactionExplanation.GrossValue` is in the **bank account** currency (`BankAccount.Currency`).
- `client.Transactions` is a different API (`GET /v2/accounting/transactions`): ledger lines, not bank statement imports.

## Transfers, bills, invoices, and expenses

- A transfer is stored on **both** accounts. Use `LinkedTransferExplanationId` to pair the two explanation rows.
- A bill payment explanation also references a bill. An invoice receipt explanation references an invoice. A payment explanation may overlap with an expense row.
- Unioning bills, expenses, and bank explanations without deduplication **double-counts** the same economic event.

## `updated_since` and deletes

`updated_since` returns rows that changed. It does not tell you which rows were deleted. Plan incremental sync accordingly.

## Loader scope and cost

`LoadCompanyBankActivityAsync`:

- Uses existing models in three collections (no flattened reporting row).
- Includes **hidden** bank accounts when you omit `BankAccountIds` (default `BankAccounts.ListAsync` with no `view`).
- Fails fast: one failed account or section aborts the whole load.
- Does **not** hydrate bills, invoices, or contacts during the load (use explanation GET with `BankTransactionExplanationGetOptions` when needed).
- Is **not** `client.BankFeeds` (bank feed connections).

**HTTP cost** when all sections are requested: one account list (or one GET per explicit id), one paginated transaction walk per account, and usually one unpaginated explanation response per account. Use `CompanyBankActivitySections` to skip the explanation pass when you only need statement lines.

## Related material

- [Banking entity map](api-entity-map/banking.md)
- [Bank transactions reference](../reference/bank-transactions.md)
- [Bank transaction explanations reference](../reference/bank-transaction-explanations.md)
- [Transactions (ledger) reference](../reference/transactions.md)
- [ADR-0014](../../adr/adr-0014-company-bank-activity-loader.md)