# FreeAgent.Client console sample

A real-world console reference and **live integration test harness** for the FreeAgent .NET SDK. It demonstrates typical integration patterns - OAuth, dependency injection, and typed API calls - through an interactive menu of examples grouped by resource area.

Many examples **create, update, or delete** data in the connected FreeAgent account. The app prints the target environment on startup and enforces sandbox-only writes for `--run-all` and `--seed-turpinverse` runs.

Use the [Blazor sample](../FreeAgent.Client.BlazorSample/) when you need wire-to-model probe pages. Use this console sample when you want to see **how the SDK feels in a normal .NET app**.

The OAuth step uses a **local browser redirect**: the app prints an authorisation URL, opens your browser (when possible), listens on `http://127.0.0.1:8765/callback`, and exchanges the returned code for an access token. If the local listener cannot start (or you are on WSL2), paste the **full redirect URL** manually instead.

---

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- A FreeAgent **sandbox** developer application ([sandbox developer portal](https://dev.sandbox.freeagent.com))
- A FreeAgent **sandbox account** to approve the OAuth request ([sandbox signup](https://signup.sandbox.freeagent.com/signup))

---

## 1. Register the redirect URI

In your sandbox OAuth app settings, add this **exact** redirect URI:

```
http://127.0.0.1:8765/callback
```

Note the `http` scheme, `127.0.0.1` host, port `8765`, and `/callback` path.

---

## 2. Configure credentials

### Option A - user secrets (recommended, shared with the Blazor sample)

This project uses the same user-secrets ID as `FreeAgent.Client.BlazorSample`. If you already configured the Blazor sample, **you only need to share client ID and secret** - the console app ignores the Blazor `RedirectUri` from user-secrets and keeps its own default (`http://127.0.0.1:8765/callback`).

Otherwise, from this directory:

```bash
cd samples/FreeAgent.Client.ConsoleSample

dotnet user-secrets set "FreeAgent:ClientId"     "<your-client-id>"
dotnet user-secrets set "FreeAgent:ClientSecret" "<your-client-secret>"
```

Register `http://127.0.0.1:8765/callback` in your FreeAgent OAuth app (see step 1). You only need to set `FreeAgent:RedirectUri` in user-secrets if you use a non-default console redirect URI.

### Option B - local settings file

```bash
cp appsettings.local.json.example appsettings.local.json
```

Edit `appsettings.local.json` with your sandbox credentials. Never commit this file.

If you create or change this file after building, run `dotnet build` again so it is copied to the output directory.

### Option C - environment variables

```bash
export FREEAGENT_CLIENT_ID="your-client-id"
export FREEAGENT_CLIENT_SECRET="your-client-secret"
export FREEAGENT_REDIRECT_URI="http://127.0.0.1:8765/callback"
```

Optional environment override (defaults to sandbox):

```bash
export FREEAGENT_ENVIRONMENT="Sandbox"   # or Production for read-only interactive runs
```

---

## 3. Run the interactive menu

From the repository root:

```bash
dotnet run --project samples/FreeAgent.Client.ConsoleSample
```

Or from this directory:

```bash
dotnet run
```

### What happens

1. The app completes OAuth (browser flow or token from environment variables).
2. A category menu appears (Company, Account locks, Contacts, Categories, Projects, Tasks, Timeslips, Notes, Users, Email addresses, Invoices, Estimates, Recurring invoices, Credit notes, Credit note reconciliations, Bills, Bank accounts, Bank feeds, Bank transaction explanations, Bank transactions, Hire purchases, Expenses, Attachments, Capital assets, Capital asset types, Journal sets, Payroll, Payroll profiles, Properties, Depreciation profiles, CIS bands, CIS settings, Profit and loss, Balance sheet, Trial balance, Cashflow, Transactions, VAT returns, Corporation tax returns, Income tax returns, Self assessment returns, Final accounts reports, Sales tax periods, EC VAT MOSS, Stock items, Price list items).
3. Pick a category, then an example. Each example runs without further input - IDs and parent resources are resolved automatically from your sandbox data.
4. Examples that cannot run (for example, no projects in the account) report a clear skip message.

### Read-only vs mutating examples

Each example is classified in code via `MutatesData` on `[ConsoleSample]`:

| Classification | Behaviour |
|----------------|-----------|
| Read-only | List, get, and stream operations - safe on any environment |
| Mutating | Create, update, delete, and state transitions - require **sandbox** by default |

On **production**, mutating examples are skipped unless you explicitly opt in:

```bash
dotnet run -- --allow-production-writes
# or
export FREEAGENT_ALLOW_PRODUCTION_WRITES=true
```

This escape hatch applies to the **interactive menu only**. `--run-all` and CI smoke always require sandbox and refuse production environments.

### Example catalogue

Examples marked **(mutates)** write to the connected account.

| Category | Examples |
|----------|----------|
| Company | Get company profile; list business categories; list tax timeline |
| Account locks | List account locks |
| Contacts | List active contacts; stream all contacts; get contact detail; **(mutates)** create probe contact and delete; **(mutates)** update contact organisation name |
| Categories | List category sets; get category by nominal code; **(mutates)** create/update income category and delete; **(mutates)** create/update cost of sales category and delete; **(mutates)** create/update admin expenses category and delete; **(mutates)** create/update current asset category and delete; **(mutates)** create/update liabilities category and delete; **(mutates)** create/update equity category and delete |
| Projects | List projects; stream all projects via ListAutoPagingAsync; list active projects; get project detail; list projects for contact; **(mutates)** create probe project and delete; **(mutates)** update project name |
| Tasks | List tasks; stream all tasks via ListAutoPagingAsync; list tasks for project; get task detail; **(mutates)** create probe task and delete; **(mutates)** update task name |
| Timeslips | List timeslips; stream all timeslips via ListAutoPagingAsync; list unbilled timeslips; list timeslips for task; get timeslip detail; **(mutates)** create probe timeslip and delete; **(mutates)** create probe timeslips batch and delete; **(mutates)** update timeslip hours; **(mutates)** start and stop timeslip timer |
| Notes | List contact notes; list project notes; get note detail; **(mutates)** create contact note; **(mutates)** create project note; **(mutates)** update note; **(mutates)** delete note |
| Users | List users; get current user; get user by ID; **(mutates)** create probe user and delete; **(mutates)** update user last name; **(mutates)** update current user opening mileage |
| Email addresses | List email addresses |
| Invoices | List invoices; stream all invoices via ListAutoPagingAsync; list invoices filtered by contact; list invoice timeline; get invoice by id; **(mutates)** create draft invoice with one line item; **(mutates)** update invoice comments; **(mutates)** duplicate invoice; **(mutates)** send invoice email (template); **(mutates)** mark invoice as sent/scheduled/draft/cancelled; get invoice PDF; get default additional text; **(mutates)** update/delete default additional text |
| Estimates | List estimates; stream all estimates via ListAutoPagingAsync; list estimates filtered by contact; get estimate by id; **(mutates)** create probe estimate and delete; **(mutates)** update estimate comments; **(mutates)** mark estimate as sent/draft/approved/rejected; **(mutates)** send estimate email (template); **(mutates)** create/update/delete estimate item; **(mutates)** duplicate probe estimate and delete; **(mutates)** convert estimate to invoice; get estimate PDF; get estimate default additional text; **(mutates)** update/delete estimate default additional text |
| Recurring invoices | List recurring invoices; stream all recurring invoices via ListAutoPagingAsync; list recurring invoices filtered by contact; get recurring invoice by id |
| Credit notes | List credit notes; stream all credit notes via ListAutoPagingAsync; list credit notes filtered by contact; get credit note by id; **(mutates)** create probe credit note and delete; **(mutates)** update credit note comments; **(mutates)** mark credit note as sent/draft; get credit note PDF; **(mutates)** send credit note email (template) |
| Bills | List bills; stream all bills via ListAutoPagingAsync; list bills filtered by contact; get bill by id; **(mutates)** create probe bill and delete; **(mutates)** create hire purchase probe bill and delete; **(mutates)** update bill line item |
| Hire purchases | List hire purchases; **(mutates)** get hire purchase detail with probe create and delete |
| Expenses | List expenses; stream all expenses; list recent expenses; list expenses for project; get expense detail; get mileage settings; **(mutates)** create probe expense and delete; **(mutates)** create probe mileage expense and delete; **(mutates)** create probe expenses batch and delete; **(mutates)** update expense description and delete |
| Attachments | Get attachment detail; **(mutates)** create expense with attachment, get and delete |
| Capital assets | List capital assets; get capital asset detail with history |
| Capital asset types | List capital asset types; **(mutates)** get capital asset type detail with probe create and delete; **(mutates)** update capital asset type name; **(mutates)** create probe capital asset type and delete |
| Journal sets | List journal sets; get opening balances journal set; **(mutates)** get journal set detail with probe create and delete; **(mutates)** update probe journal set description and delete; **(mutates)** create probe journal set and delete |
| Properties | List properties (skips when company is not `UkUnincorporatedLandlord`); **(mutates)** get property detail with probe create and delete; **(mutates)** update property address; **(mutates)** create probe property and delete |
| Depreciation profiles | Deserialize straight line profile; deserialize reducing balance profile; build no depreciation purchase helper |
| CIS bands | List CIS bands |
| CIS settings | Get CIS settings; **(mutates)** round-trip CIS prior deductions update (skips when prior deductions are not recorded) |
| Payroll | List payroll periods for current tax year end; list payslips for first period; **(mutates)** mark previous liability payment paid then unpaid (skips until at least two periods have payslips - not Turpinverse-seedable; see smoke limitations) |
| Payroll profiles | List profiles for current tax year end; list profile for first user |
| Profit and loss | Get profit and loss summary |
| Balance sheet | Get balance sheet; Get balance sheet opening balances |
| Trial balance | Get trial balance summary; Get trial balance opening balances |
| Cashflow | Get cashflow summary |
| Transactions | List transactions; List transactions for a date range; Get transaction by id |
| VAT returns | List VAT returns; Get VAT return detail; **(mutates, menu-only)** mark as filed/unfiled |
| Corporation tax returns | List corporation tax returns; Get corporation tax return detail; **(mutates, menu-only)** mark as filed/unfiled/paid/unpaid |
| Income tax returns | List income tax returns; Get income tax return detail; **(mutates, menu-only)** mark return/payment transitions (`ExcludeFromRunAll` when sandbox has no SA data) |
| Self assessment returns | List self assessment returns; Get self assessment return detail; **(mutates, menu-only)** mark return/payment transitions (`ExcludeFromRunAll` when sandbox has no SA data) |
| Final accounts reports | List final accounts reports; Get final accounts report detail; **(mutates, menu-only)** mark as filed/unfiled (`ExcludeFromRunAll` when unavailable) |
| Sales tax periods | List sales tax periods; **(mutates)** get detail with probe create/delete; **(mutates)** update rate (skips on non-US/universal companies) |
| EC VAT MOSS | List MOSS sales tax rates for Austria (read-only lookup) |
| Credit note reconciliations | List credit note reconciliations; list credit note reconciliations filtered by date; get credit note reconciliation by id; **(mutates)** create probe credit note reconciliation and delete; **(mutates)** update credit note reconciliation |
| Bank accounts | List bank accounts; list standard accounts; get detail; create variants; update and delete (sandbox) |
| Bank feeds | List bank feeds; get bank feed detail |
| Bank transaction explanations | List explanations; get by id; **(mutates)** create/delete probes in `--run-all` for category, payment/refund, invoice receipt, bill payment, user payments, and transfer (skip when prerequisites missing); **(mutates)** update explanation and delete; **(mutates, menu-only)** stock, capital-asset, landlord, and opening-balance variants |
| Bank transactions | Load company bank activity (one account); list bank transactions; stream all bank transactions via ListAutoPagingAsync; list unexplained transactions; get detail; **(mutates)** upload a statement line and delete; **(mutates)** upload a statement file and delete |
| Stock items | List stock items; get stock item detail |
| Price list items | List price list items; **(mutates)** get price list item detail with probe create and delete; **(mutates)** update price list item description; **(mutates)** create probe price list item and delete |
| Linked resources | **(mutates)** verify linked-resource writes (create, update) - sandbox PUT round-trip checks for issue #134 |

New SDK resource areas should add a matching `*Samples.cs` provider class under `Samples/`.

### WSL2 and manual paste

On **WSL2**, the browser usually runs on Windows while the sample listens inside Linux. A redirect to `http://127.0.0.1:8765/callback` therefore hits Windows loopback, not the WSL listener - **automatic callback capture will usually fail**. Copy the authorisation URL manually, approve access, then paste the **full redirect URL** from the browser address bar into the console when prompted.

On any platform, if the local listener cannot start (port in use, permissions, remote machine), use the same manual paste flow.

---

## 4. Seed Turpinverse canon data

Use `--seed-turpinverse` to populate your sandbox with Turpinverse canon 1.10.0 (contacts, projects, price list items, tasks, sales documents, credit note reconciliations, bills, expenses, notes, timeslips, bank accounts, and bank transaction explanations) in dependency order. Seeding is **idempotent**: existing records are matched by stable keys (email, contract reference, price list `code`, receipt reference, `turpinverse:` prefixes) and updated when canon changes. Permanent consumer-side gaps (stock, recurring invoices, payroll JSON, and similar) are documented in [Smoke and test limitations](../../docs/contributing/smoke-and-test-limitations.md#turpinverse-seeding-canon-1100-and-permanent-shortfalls).

**Sandbox only** - the flag refuses to run when `FREEAGENT_ENVIRONMENT` is not `Sandbox`, matching the `--run-all` write guard.

Non-interactive authentication uses the same tokens as `--run-all` (`FREEAGENT_REFRESH_TOKEN` or `FREEAGENT_ACCESS_TOKEN`).

```bash
dotnet run --project samples/FreeAgent.Client.ConsoleSample -- --seed-turpinverse
```

Seed before a smoke run in one invocation:

```bash
dotnet run --project samples/FreeAgent.Client.ConsoleSample -- --seed-turpinverse --run-all
```

The Blazor workbench exposes the same orchestrator under **Developer Tools → Turpinverse seed** (`/developer/turpinverse-seed`). Individual CRUD probe pages still offer per-resource seed buttons for targeted runs.

---

## 5. Linked-resource sandbox verification (#134)

One-shot live checks for linked-resource PUT semantics. The command prints a summary you can paste into [GitHub issue #134](https://github.com/markheydon/freeagent-dotnet/issues/134).

- Project `ContactId` round-trips on create and scalar PUT.
- Clearing project `ContactId` (null on the wire) is rejected by the API with a contact/blank validation error.
- Invoice scalar updates with `OmitLineItems` preserve `ContactId` and line items.
- Explicit invoice `ProjectId = null` clears an optional project link.

**Sandbox only** - same write guard as `--run-all`. Not included in CI `--run-all` smoke.

```bash
dotnet run --project samples/FreeAgent.Client.ConsoleSample -- --verify-linked-resources
```

Use the same non-interactive token setup as `--run-all` (`FREEAGENT_REFRESH_TOKEN` or `FREEAGENT_ACCESS_TOKEN`). You can also run the same flow from the interactive menu under **Linked resources** (sandbox only - the menu path uses the same sandbox guard and ignores `FREEAGENT_ALLOW_PRODUCTION_WRITES`).

---

## 6. Run all examples (smoke test)

Use `--run-all` to execute every registered example without the interactive menu. Output follows a `dotnet test`-style report with pass, fail, and skip counts.

In GitHub Actions this batch is the **live SDK integration harness**. Eligible pull requests run only the categories touched by the diff; pushes to `main` run the full catalogue; the weekly schedule (and Turpinverse seeder changes) run with `--seed-turpinverse` first. It is not a test that the sandbox account matches Turpinverse canon only: the CI account is shared, seeding upserts by stable keys, and examples use probe data or skip when prerequisites are missing. See [Smoke and test limitations](../../docs/contributing/smoke-and-test-limitations.md#shared-sandbox-and-the-integration-harness).

**`--run-all` performs live writes** (create, update, delete) against the connected sandbox account. It refuses to run when `FREEAGENT_ENVIRONMENT` is not `Sandbox`. There is no production escape hatch for smoke runs.

`--run-all` enables request pacing (600 ms between API calls) and a single rate-limit retry per example so the full batch stays within FreeAgent's 120 requests per minute limit.

```bash
dotnet run --project samples/FreeAgent.Client.ConsoleSample -- --run-all
```

Filter to one or more categories (repeat `--category`):

```bash
dotnet run --project samples/FreeAgent.Client.ConsoleSample -- --run-all --category Contacts
dotnet run --project samples/FreeAgent.Client.ConsoleSample -- --run-all --category Contacts --category Invoices
```

For local credentials and agent setup, use [Local category smoke](../../docs/contributing/ci-sandbox-smoke.md#local-category-smoke). In this repository's Dev Container, run category smoke via `sv run` from the repo root (Solo Vault + `az login`); see [Dev Container with Solo Vault](../../docs/contributing/ci-sandbox-smoke.md#dev-container-with-solo-vault-preferred-for-coding-agents).

### Bootstrap a refresh token (CI setup)

Run interactive OAuth once and print a refresh token for GitHub Actions or local `--run-all`:

```bash
dotnet run -- --bootstrap-refresh-token
```

Complete authorisation in the browser (on WSL, paste the redirect URL manually when prompted). The command prints the refresh token and `gh secret set` instructions.

Full guide: [docs/contributing/ci-sandbox-smoke.md](../../docs/contributing/ci-sandbox-smoke.md).

### Non-interactive authentication

`--run-all` requires a token without browser interaction. Use a **refresh token** for CI and any multi-example run:

```bash
export FREEAGENT_REFRESH_TOKEN="your-refresh-token"
```

An access token is supported for quick one-off runs only; it cannot refresh, so a long `--run-all` batch may fail once the token expires:

```bash
export FREEAGENT_ACCESS_TOKEN="your-access-token"
```

Client ID and secret are still required (user secrets or environment variables).

`--category` requires `--run-all` (for example `--run-all --category Contacts`).

Examples marked `ExcludeFromRunAll` (such as **Stream all contacts**) appear in the interactive menu only. For why some operations stay menu-only or cannot be smoke-tested, see [Smoke and test limitations](../../docs/contributing/smoke-and-test-limitations.md).

### CI integration

The repository **Sandbox smoke** workflow runs scoped or full console smoke when `FREEAGENT_REFRESH_TOKEN` is configured (see [CI sandbox smoke](../../docs/contributing/ci-sandbox-smoke.md)). Failed runs upload `console-smoke.log` as an artefact (see [Console smoke log artefact](../../docs/contributing/ci-sandbox-smoke.md#console-smoke-log-artefact)). Configure these GitHub secrets:

- `FREEAGENT_CLIENT_ID`
- `FREEAGENT_CLIENT_SECRET`
- `FREEAGENT_REFRESH_TOKEN`

On same-repo pull requests, eligible smoke is **required** and fails when secrets are absent. On `main` (and on the weekly schedule), smoke is **required** and fails when secrets are missing or the refresh token is invalid. Fork pull requests do not run live smoke. The workflow refreshes the access token before each run.

---

## SDK source: local project vs NuGet package

This sample is written like a **consumer app** (it imports `FreeAgent.Client` and calls the public API). In the repository it defaults to a **project reference** so contributors can run it against in-progress SDK changes without publishing.

To **smoke-test the published NuGet package** instead, pass `UseLocalFreeAgentClient=false`:

```bash
# From the repository root
dotnet run --project samples/FreeAgent.Client.ConsoleSample -p:UseLocalFreeAgentClient=false

# Or from this directory
dotnet run -p:UseLocalFreeAgentClient=false
```

To switch back to the local SDK (default):

```bash
dotnet run
# or explicitly:
dotnet run -p:UseLocalFreeAgentClient=true
```

The pinned NuGet version is defined in [`Directory.Packages.props`](../../Directory.Packages.props). Bump it when testing a newer published release.

### Copying this sample outside the repository

If you copy the project files into your own solution, remove the `UseLocalFreeAgentClient` property and project-reference block, then add the package:

```bash
dotnet add package FreeAgent.Client --version 0.1.0-beta.3
```

---

## Related documentation

- [Getting started](../../docs/tutorial/getting-started.md)
- [Prerelease and OAuth scope](../../docs/explanation/prerelease-and-oauth.md)
- [Blazor sample](../FreeAgent.Client.BlazorSample/) - interactive SDK probe workbench
