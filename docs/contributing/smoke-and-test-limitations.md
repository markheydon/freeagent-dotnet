---
title: Smoke and test limitations
parent: Contributing
nav_order: 4
---

# Smoke and test limitations

This page records **what the console smoke harness (`--run-all`, with optional `--category`) and unit tests cannot cover today**, and why. Use it when planning follow-up work (Turpinverse seeders, new SDK resources, or manual sandbox setup).

For how CI smoke runs, see [CI sandbox smoke](ci-sandbox-smoke.md). For which examples are menu-only, see [Console sample README](../../samples/FreeAgent.Client.ConsoleSample/README.md).

## How smoke decides what runs

| Mechanism | Effect |
|-----------|--------|
| `MutatesData = true` | Write example. Interactive menu allows writes on **sandbox** only, unless `--allow-production-writes` is set. |
| `ExcludeFromRunAll = true` | Example is **not** included in `--run-all` (including CI). |
| `--category` | Limits `--run-all` to one or more console categories (repeatable flag). Used for local pre-PR smoke and scoped pull request runs in GitHub Actions. |
| [`smoke-category-map.txt`](../../scripts/ci/smoke-category-map.txt) | Maps changed paths under `src/`, `samples/`, and `scripts/ci/` to console categories for pull request scope ([`resolve-smoke-scope.sh`](../../scripts/ci/resolve-smoke-scope.sh)). Unmapped shared paths fall back to full `--run-all`. |
| `SandboxWriteGuard` | `--run-all`, `--seed-turpinverse`, and `--verify-linked-resources` **refuse non-sandbox** environments. There is no production escape hatch for smoke. |

`--allow-production-writes` applies to the **interactive menu only** and cannot be combined with `--run-all`.

## Shared sandbox and the integration harness

The console **`--run-all` batch is the repository’s live SDK integration harness**, not a check that the connected sandbox still matches pristine Turpinverse canon only. GitHub Actions runs scoped console smoke on eligible pull requests (`--run-all` with one or more `--category` flags), full `--run-all` on pushes to `main`, and `--seed-turpinverse --run-all` on the weekly schedule and when Turpinverse seeder code changes; the same executable is used for local smoke.

The CI sandbox is **shared**: Turpinverse seeding is an **idempotent upsert** (stable keys such as `turpinverse:` references and organisation emails), not a wipe. Anyone with access may change data in the FreeAgent product UI, so the harness must not assume a particular global account state.

| Rule | Rationale |
|------|-----------|
| **Mutating examples** create, update, and delete their own probe data where possible | Lifecycle transitions (for example estimate approve/reject) must not depend on arbitrary rows left by manual edits. |
| **Read-only examples** prefer Turpinverse-keyed rows when listing (`turpinverse:` reference prefix) and **skip** when no suitable row exists | Avoids coupling pass/fail to whichever row happens to be first on page 0. |
| **`SampleContext.Skip`** | Documents missing prerequisites (trial limits, payroll UI setup, illegal transitions on drifted seed rows) without false failures. |
| **Turpinverse seed before `run-all` in CI** | Aligns canon fixtures for Blazor probes and read-only samples. With `--seed-turpinverse --run-all`, seed failures are printed but the harness still runs `--run-all`; exit code follows example pass/fail/skip rules. Estimate canon status drift after a successful body upsert is not treated as a seed failure. |

## `--run-all` exit codes

`SampleRunReporter` returns exit code **1** when any example **failed** or when **no example passed** (all skipped). That is intentional: the integration harness must prove at least one live SDK call succeeded on the connected account. Skips alone are not a green CI signal.

## Cannot implement (API, SDK, or external dependency)

These gaps are not fixed by seeding alone; they need API capability, new SDK resources, or out-of-scope integration.

| Area | Reason |
|------|--------|
| `TakeDirectDebitPaymentAsync` | Requires an invoice and contact with a live direct-debit mandate; not creatable via the public API. |
| `CreateStockBankTransactionExplanationAsync` | Needs a stock item id; [stock items](../reference/stock-items.md) are read-only in the SDK. |
| `CreateCapitalAssetDisposalBankTransactionExplanationAsync` | Needs a disposed capital asset id (`client.CapitalAssets` with `view=disposed`, or dispose in the sandbox UI). Smoke does not create or dispose assets end-to-end. |
| `CreateLandlordPropertyBankTransactionExplanationAsync` | Needs a property URI and a `UkUnincorporatedLandlord` company; kept menu-only (not in `--run-all`). |
| Recurring invoice writes | API is read-only; see [recurring invoices](../reference/recurring-invoices.md). |
| Stock item writes | Read-only API; SDK exposes list and get only. |
| Bank feed connect or refresh | Bank-aggregator OAuth; out of SDK scope; see [bank feeds](../reference/bank-feeds.md). |
| `ConvertEstimateToInvoiceAsync` / `ConvertToCreditNoteAsync` in smoke | Creates converted documents that are not deleted in a simple probe lifecycle; kept menu-only. |
| `SendCreditNoteEmailAsync` on an existing credit note | Sends email for Turpinverse canon data; trial limits; no probe create/delete (unlike invoice send on a draft probe). |
| Payroll RTI periods and payslips | Read-only API; pay runs are created in the FreeAgent UI, not via the SDK. Turpinverse documents a UI playbook only (no payslip JSON). |

**Unit tests:** create variants for bank transaction explanations and `UpdateBankTransactionExplanationAsync` are covered in `BankTransactionExplanationsServiceTests`. Live smoke in `--run-all` exercises category, payment/refund, invoice receipt, bill payment, smart and categorised user payment, transfer, and update probes (with `SampleContext.Skip` when prerequisites are missing). Stock, capital-asset purchase and disposal, landlord property, and opening-balance explanation creates remain menu-only.

**Menu-only by design (not API-blocked):**

- **Stream all …** - full pagination; rate-limit risk on `--run-all`.
- **Linked resources** - use `--verify-linked-resources` instead.
- **Take direct debit payment** - needs a live mandate; see table above.
- **Convert estimate to invoice**, **convert invoice to credit note**, **convert estimate to credit note** - leaves non-deletable converted documents.
- **Send credit note email (template)** on the first existing credit note - no probe lifecycle; trial limits on canon data.
- **Update current user opening mileage** - mutates the CI OAuth user even with restore.
- Estimate and credit note **PDF** downloads - optional; invoice PDF is already in smoke.

## Turpinverse seeding (canon 1.10.0) and permanent shortfalls

Turpinverse bulk seed (`--seed-turpinverse`, Blazor **Developer → Turpinverse seed**) pins upstream canon by commit SHA (`Turpinverse:CanonRef`, currently `203561d1696f`). It upserts, in dependency order: contacts, projects, price list items, tasks, invoices, estimates, credit notes, credit note reconciliations, bills, expenses (including receipt attachments where canon sets `hasReceipt`), notes, timeslips, bank accounts, and bank transaction explanations (each explanation uploads a synthetic statement line because canon has no statement file).

Seeded projects include hourly billing rates, header and line project links on sales documents, hire-purchase bills, bill-level rebill lifted from unambiguous canon line data, Palmer-style **outgoings** via bills, expenses, and at least one project-rebill bank explanation. Seeded projects are still **not** a complete FreeAgent [project workspace](../../plan/PROJECT_WORKSPACE.md) (every tab, every rebill combination, Palmer Summary totals). Use manual fixtures (for example Palmer Identity Vault under `plan/FreeAgent Project Example/`) when you need full UI parity.

The following limits are **permanent on the consumer side** (upstream canon, API constraints, or deliberate seed scope). They are not backlog items for this repository’s Turpinverse orchestrator:

| Data or behaviour | Why it stays outside automated seeding |
|-------------------|----------------------------------------|
| `stock-items.json` | [Stock items](../reference/stock-items.md) API is read-only; opening quantity and balance need the sandbox UI or accept skip on get-by-id. |
| `recurring-invoices.json` | [Recurring invoices](../reference/recurring-invoices.md) API is read-only. |
| Payroll periods and payslips | No canon JSON. Follow the Turpinverse [FreeAgent payroll playbook](https://github.com/markheydon/turpinverse/blob/203561d1696f/docs/freeagent-payroll-playbook.md) (two filed periods and one unpaid liability between the previous and latest period). CI still needs UI-filed payroll before **Mark previous liability payment paid then unpaid**. |
| `cap-002` disposal (`disposedOn`) | No disposal explanation in canon; capital assets are read-only after purchase. `bte-006` can seed purchase via bank explanation; disposal cannot. |
| Bank statement lines | Canon explains lines only; the seeder synthesises one upload line per explanation row. Failed explanation creates roll back the probe upload where the API allows delete. |
| Capital purchase explanations (`bte-006`) | Canon supplies `capitalAssetId` only; the seeder uses a fixed `assetLifeYears` of 5 because upstream JSON has no life field. |
| Bank explanation list markers | Idempotency scans explanations and bank transactions from the company minimum document date. The explanations list has no SDK auto-pagination; very large shared accounts may need manual tidy. |
| Header `contactId` persona vs account | FreeAgent uses one contact per organisation; named members are not second contacts. Persona splits on the same account (Turpinverse PR #118) are expected, not seed failures. |
| Expense and timeslip `personaId` | Employee submitter, mapped to the **current OAuth user** (not `CreateUserAsync`). Persona id is traceable in comment/description. |
| Timeslip `invoiceId` | `billed_on_invoice` is read-only on create/update. |
| Mixed rebill on `bill-001` | FreeAgent bill header rebill applies to every line; canon mixes rebilled and non-rebilled lines on one bill. |
| Price-list `stockItemId` | Canon ids are not FreeAgent stock ids; not sent on create/update. |
| Paid invoice bank receipts (general) | Out of scope except where a canon bank explanation is an invoice receipt (for example `bte-003`). No separate “mark paid” pass. |
| Leftover synthetic tasks and persona-era contacts | Re-seed updates matching keys only; it does not delete `turpinverse:{projectId}:general` tasks or old persona-only contacts. |
| Bank feeds | Aggregator OAuth; out of SDK scope; list-only smoke. |
| `CreateStockBankTransactionExplanationAsync` | Needs a real stock item id (read-only catalogue). |
| `CreateCapitalAssetDisposalBankTransactionExplanationAsync` | Needs a disposed asset (see `cap-002` above). |

## Conditional skips (account configuration)

Some examples run in `--run-all` but may **skip** when the sandbox account lacks configuration:

| Example | Skip reason |
|---------|-------------|
| List sales tax periods | Company is not a US or universal company type (UK and other types receive `404` from the API) |
| List CIS bands | Company not enrolled in CIS for subcontractors (`cis_subcontractor` and `cis_enabled` are not true) |
| Get CIS settings | CIS not enabled for the company (`cis_enabled` is not true) |
| Send invoice email (template) | FreeAgent free-trial email limit |
| Send estimate email (template) | FreeAgent free-trial email limit |
| Mark invoice as scheduled | Missing invoice email template or account cannot schedule |
| Update credit note reconciliation | Probe gross value ≤ 1 (cannot decrement for update test) |
| Update/delete estimate item | Created item has no id in API response |
| Mark estimate status (sent/draft/approved/rejected) | API rejected transition (`Forbidden`) or rebill/project validation on create (probe lifecycle still runs) |
| Turpinverse estimate seed status | Console `--run-all` estimate examples skip illegal transitions; bulk seed leaves estimate status unchanged when the API rejects a canon transition after body upsert |
| Mark previous liability payment paid then unpaid | Fewer than two payroll periods with payslips, or no unpaid liability payment due between the previous and latest of those periods |
| List payslips for first payroll period | No payroll periods returned for the current UK tax year end |
| Bank transaction explanation create variants (payment/refund, invoice receipt, bill payment, user payments, transfer) | Missing project, invoice, bill, user, or second bank account |
| Update bank transaction explanation | Could not upload a probe bank transaction |
| Round-trip CIS prior deductions update | Subcontractor prior deductions not recorded on the company |
| Get or update sales tax period (probe) | Company is not a US or universal company type |

## Credit note reconciliation update

When probe gross value is 1 or less, the update example cleans up the created reconciliation and skips with `probe gross value cannot be decremented for update test`.
