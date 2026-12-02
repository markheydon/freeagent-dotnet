---
title: API entity map
parent: Explanation
nav_order: 1
has_children: true
---

# FreeAgent API entity map

This is an **unofficial reconstruction** of how FreeAgent API resources link to each other. FreeAgent does not publish an entity-relationship diagram; the graphs here are inferred from [official API documentation](https://dev.freeagent.com/docs) - attribute tables where kind is **URI**, nested child resources, and list filters that take a resource URI (`?contact=`, `?project=`, and so on).

Use this map to understand object relationships when integrating with FreeAgent, and to choose a sensible order when adding resources to the SDK. For what the SDK implements today, see [API coverage](../reference/api-coverage.md).

When implementing SDK models, map documented URI links using the [linked resources](linked-resources.md) pattern - see [ADR-0011](../../adr/adr-0011-linked-resource-identity-and-expandable-references.md).

## How to read the diagrams

| Line style | Meaning |
|------------|---------|
| Solid arrow (`-->`) | Documented **required** URI on create, or a list endpoint that requires a parent URI (for example bank transactions require `bank_account`) |
| Dashed arrow (`-.->`) | Optional URI, nested line-item URI, or a link that appears **after** the record exists (for example `rebilled_on_invoice`, `billed_on_invoice`) |

Edge labels use the **wire field name** from the API (`contact`, `paid_invoice`, `project`, and so on).

**Caveats:**

- Optional URIs may be absent on any given record.
- Some links apply only to certain company types (for example `property` on `UkUnincorporatedLandlord` companies).
- Nested line items (invoice items, bill items) are documented on the parent resource page unless they have their own docs URL (estimate items do).
- `Currencies` are ISO codes on resources, not URI references to a `/currencies` resource.
- The [Accountancy Practice API](https://dev.freeagent.com/docs/accountancy_practice_api) is a separate product surface and is not mapped here.

## Cluster overview

Resources are grouped into clusters so no single diagram becomes unreadable. Each cluster has its own page with a focused diagram and a resource catalogue.

```mermaid
flowchart LR
  hub[Hub_overview]
  foundations[Foundations]
  projectsTime[Projects_and_time]
  sales[Sales]
  purchases[Purchases]
  banking[Banking]
  assetsJournals[Assets_and_journals]
  reports[Reports]
  hub --> foundations
  hub --> projectsTime
  hub --> sales
  hub --> purchases
  hub --> banking
  hub --> assetsJournals
  hub --> reports
```

| Cluster | Page | What it covers |
|---------|------|----------------|
| Foundations | [Foundations](api-entity-map/foundations.md) | Company, contacts, users, categories |
| Projects and time | [Projects and time](api-entity-map/projects-and-time.md) | Projects, tasks, timeslips, notes |
| Sales | [Sales](api-entity-map/sales.md) | Invoices, estimates, recurring invoices, credit notes, credit note reconciliations, stock items, price list items |
| Purchases | [Purchases](api-entity-map/purchases.md) | Bills, expenses, hire purchases, attachments |
| Banking | [Banking](api-entity-map/banking.md) | Bank accounts, transactions, explanations, feeds |
| Assets and journals | [Assets and journals](api-entity-map/assets-and-journals.md) | Capital assets, journal sets, properties, payroll |
| Reports | [Reports](api-entity-map/reports.md) | P&amp;L, balance sheet, trial balance, tax returns - weak URI graphs |

## Using this map to sequence SDK work

Each cluster below corresponds to a `type/feature` GitHub tracker; each resource in a cluster is typically a `type/story` - see [Backlog shape in this repository](../../plan/LABEL_STRATEGY.md#backlog-shape-in-this-repository).

Layers describe **dependency pressure**, not a mandatory backlog. A resource in a later layer can still be implemented first if its only upstream links are optional URIs you are willing to pass as opaque strings until typed services exist.

| Layer | Resources | Rationale |
|-------|-----------|-----------|
| **0 - Done** | Company, Contacts, Categories, Users, Email addresses, OAuth helpers | Company context, contacts, chart-of-accounts categories, and users are referenced across many resources |
| **2 - Done** | Projects, Tasks, Timeslips, Notes | Client work structure: projects require `contact`; tasks require `project`; timeslips require `task`, `project`, and `user`; notes hang off contacts or projects |
| **3 - Done** | Invoices, Estimates, Recurring invoices, Credit notes, Credit note reconciliations, Stock items, Price list items | Invoices require only `contact` on create; `project`, `bank_account`, and item `category` URIs are optional. Stock items are catalogue list/get reads; price list items are full CRUD catalogue entries used on sales lines |
| **4 - Done** | Bills, Expenses, Hire purchases, Attachments | Bills require `contact`; expenses require `user` and `category`. Hire purchases are read-only and created via Bills. Attachments are fetched by identifier |
| **5 - Done** | Bank accounts, Bank transactions, Bank transaction explanations, Bank feeds | Explanations link back to invoices, bills, contacts, projects, users, and stock. Company-wide reads use [`LoadCompanyBankActivityAsync`](../reference/bank-transactions.md#loadcompanybankactivityasync) - see [Company bank activity](company-bank-activity.md) |
| **6 - Done** | Capital assets, Capital asset types, Journal sets, Properties, Payroll, Payroll profiles | Properties are landlord-only; capital assets map from expenses and bank explanations |
| **7 - Done** | P&amp;L, Balance sheet, Trial balance, Cashflow, Transactions, VAT returns, Corporation tax returns, Income tax returns, Self assessment returns, Final accounts reports, Sales tax periods, EC VAT MOSS | Mostly date-bounded reads with few URI dependencies |

### What is left

Cluster sequencing above reflects **implemented** SDK resources as of [API coverage](../reference/api-coverage.md). Remaining or future endpoints are tracked via [GitHub Issues](https://github.com/markheydon/freeagent-dotnet/issues), not in this layering table.

When you add or retrofit an SDK endpoint, check the relevant cluster page and update it if the official docs expose a URI link not yet shown. For cross-cluster SDK patterns on sales documents, see [Sales cluster SDK patterns](api-entity-map/sales.md#sales-cluster-sdk-patterns).

## Related documentation

- [Company bank activity](company-bank-activity.md) - statement lines, explanations, currencies, and loader HTTP cost
- [API coverage](../reference/api-coverage.md) - implemented SDK resources
- [Implementing endpoints](../../plan/IMPLEMENTING_ENDPOINTS.md) - contributor checklist
- [FreeAgent API documentation](https://dev.freeagent.com/docs) - authoritative contract
