---
name: implement-endpoint
description: Implement or retrofit one FreeAgent endpoint end-to-end with strict model guardrails, sample app sync, plan-first workflow, and a draft PR for review. Use when adding or updating SDK resource services, models, tests, or sample pages for a FreeAgent API entity.
---

# Implement Endpoint

Implement one FreeAgent endpoint page end-to-end for this repository, including SDK models and wrappers, service methods, tests, sample app page and navigation sync, README/API coverage updates, validation, and a draft pull request for human review.

If the entity already exists, retrofit it to current guardrails in the same run.

## Required Inputs

- `EntityName` (required)
- `DocsUrlOverride` (optional FreeAgent docs URL)

## Step 1 - Validate Entity and Inventory Operations

1. Resolve the docs index: https://dev.freeagent.com/docs/index
2. Validate that `EntityName` maps to a real docs page.
3. If no matching endpoint page exists, stop immediately and report the invalid entity.
4. If `DocsUrlOverride` is provided, validate and use that page.
5. **Fetch the docs page and list every operation heading** (`##` / `###`) before planning - for example "List all categories", "Get a single category", "Create an income category", "Create a cost of sales category", "Update an admin expenses category". The unit of implementation is the **documented operation heading**, not the HTTP route alone.

## Step 2 - Plan First (New or Retrofit)

1. Produce a concise implementation plan before editing code.
2. If the entity already exists, audit existing models and services against these guardrails:
   - Every serialised property has `JsonPropertyName`
   - Date-only API fields use `DateOnly` (not `DateTime`)
   - Timestamp fields use `DateTimeOffset` (not `DateTime`)
   - Constrained string fields are enums or strong value mappings with exact wire values
   - Response payloads use explicit wrapper/envelope models
   - Services validate wrappers and throw `FreeAgentApiException` on missing payload
3. Flag any guardrail violations as retrofit tasks in the plan.
4. Include in the plan:
   - **Operation heading inventory** from Step 1
   - A table mapping **heading → HTTP route → SDK method → request type → allowed fields** (new) or existing service gaps (retrofit)
   - **Documented use-case variants** - when the API docs describe multiple create/update shapes for the same route (for example income vs cost-of-sales categories), list each variant and the typed SDK method/request type it will map to
   - New files vs retrofit files (with specific violations listed)
   - Breaking API-surface changes expected
   - Test, sample app, and documentation changes
   - **Pull request** — branch name, title, labels, linked issue(s), and checklist items from Step 9

Proceed to implementation only after the plan is complete.

## Step 3 - Models and Guardrails

Apply to all new and retrofitted models:

1. Use `System.Text.Json`.
2. Every serialised/deserialised property must have `JsonPropertyName`.
3. Use `DateOnly` for date-only API fields.
4. Use `DateTimeOffset` for timestamp fields (not `DateTime`).
5. Constrained string fields must use enums or strong value mappings with exact wire-value behaviour.
6. API-facing enums must use explicit `JsonStringEnumMemberName` wire values for each enum member.
7. When docs are ambiguous for constrained values, do not silently guess; mark unresolved mapping and add a follow-up issue.
8. Response payloads must use explicit wrapper/envelope models.
9. Missing required payload branches must throw `FreeAgentApiException`.
10. **Linked resource fields:** expose flat read properties (`[Resource]?`, `[Resource]Id`, denormalised display names); use `long? *Id` (and `CategoryNominalCode` for categories) on model write payloads; use `[Resource]Reference` on list filters and inbound URL parsing only; keep internal `ExpandableField<T>` for JSON only; add `*GetOptions` with `Include*` flags on single GET when consumers commonly need linked data; add `*UpdateOptions` with `OmitLineItems` when line items should be excludable from updates. Do not use bare `string` for documented URI links. Do not require `client.Urls` at write call sites. See [adr-0011-linked-resource-identity-and-expandable-references.md](../../adr/adr-0011-linked-resource-identity-and-expandable-references.md) and [docs/explanation/linked-resources.md](../../docs/explanation/linked-resources.md).
11. **Per-variant allowed values:** when allowed wire keys differ by operation variant, use a distinct enum on that request only. When they also differ by a documented discriminator (for example company type), use discriminator-specific enums and factory methods - do not flatten into one enum, do not leave `string` plus "see the API docs", and do not add a runtime validator that fetches Company or account settings. See [adr-0010-documented-operations-to-sdk-methods.md](../../adr/adr-0010-documented-operations-to-sdk-methods.md).

After adding or renaming wire model types, regenerate JSON source metadata:

```bash
./scripts/generate-freeagent-json-context.sh
```

Commit the updated `FreeAgentJsonContext.Types.g.cs` with the model changes.

Common retrofit violations:

- `DateTime` instead of `DateOnly` for date-only fields
- `DateTime` instead of `DateTimeOffset` for timestamps
- String fields that should be enums per API docs
- Missing `JsonPropertyName`
- Response wrappers not validated in service methods
- Generic create/update payload that unions all variant attributes

## Step 4 - Services and Pagination

1. Follow existing service structure under `src/FreeAgent.Client/Services/`.
2. Keep methods async and accept `CancellationToken`.
3. When the API paginates list results, provide `ListAsync` (single page) and `ListAutoPagingAsync` (auto-pagination) on the resource service - Stripe.NET parity per [adr-0012-list-api-naming.md](../../adr/adr-0012-list-api-naming.md). Non-paginated collection endpoints use `ListAsync` only. Do not invent pagination for endpoints that return a complete collection (for example Categories).
4. Where the API accepts `per_page`, respect the FreeAgent maximum of 100 and fail fast if the caller exceeds it.
5. **Documented use-case variants:** when the API docs describe multiple create or update shapes for the same HTTP route, expose a separate public request type and service method per variant (for example `CreateIncomeCategoryAsync`, `CreateCostOfSalesCategoryAsync`). Each request type must include only the attributes allowed for that variant. Fixed wire values such as `category_group` are set by the SDK - callers must not supply them. Do not expose a single generic create/update that forces consumers to read external docs to learn which fields apply.
6. **Documented local contract checks:** fail fast only on constraints the official docs state that do not require account state. Do not invent extra validation, uniqueness checks, or fetches of Company/settings. Categories nominal-code ranges are one documented example, not a pattern to copy onto undocumented fields.

## Step 5 - Tests

Add or update tests to cover:

- URL construction
- Envelope/wrapper deserialisation
- Date handling (`DateOnly`)
- Enum/string wire mapping exactness
- Missing payload branch exceptions
- Pagination behaviour and cancellation **when the API paginates**
- **At least one test per documented write variant** - assert URL, envelope, and which fields are included or excluded in the serialised payload

## Step 6 - Sample Sync

Update **both** sample apps in the same change. See [AGENTS.md](../../AGENTS.md) for the full policy.

### Blazor sample (probe pages)

Follow the probe-page standard documented in [`docs/contributing/sample-probe-pages.md`](../../docs/contributing/sample-probe-pages.md). Use **Company** (single GET), **Contacts** (paginated list + CRUD), and **Categories** (non-paginated list + multi-variant writes) as reference implementations.

1. Add or update page(s) under `samples/FreeAgent.Client.BlazorSample/Components/Pages/`.
2. Update navigation in `samples/FreeAgent.Client.BlazorSample/Components/Layout/MainLayout.razor`.
3. Do not add sample UI for endpoints not implemented in SDK.
4. On each probe page, include:
   - `EndpointProbeHeader` (call under test, `DocsUrl`, environment, endpoint path)
   - `ModelProbeResults` built via `ModelWireDiagnostics.Build(...)` after successful SDK calls
   - `ApiErrorDiagnostics` on failures
   - A readable raw JSON section (provided by `ModelProbeResults`)
5. For **list** endpoints: per-row mapping inspection from the wire array item (see `Contacts.razor`).
6. For **CRUD** endpoints: detail page with `?id=` deep links; fetch wire JSON after create/update; show `MudProgressLinear` while operations run (see `ContactDetail.razor`).
7. When the SDK exposes **multiple write variants** for the same resource, the sample must be able to invoke each public write method - a variant selector on one CRUD page is sufficient; exercising only one variant (for example income-only) is not.
8. Add seed fixtures when demo data helps field coverage (narrative canon and/or a full-detail probe contact); upsert by a stable natural key when re-running should refresh existing records.
9. Only model wire fields that appear in the official FreeAgent API docs.

### Console sample (example providers)

1. Add or update `Samples/<Resource>Samples.cs` with `[ConsoleSamples]` / `[ConsoleSample]` examples (see `ProjectTaskSamples.cs`).
2. Add any required helpers to `Samples/SampleData.cs` when examples need sandbox entities.
3. Update the example catalogue in [`samples/FreeAgent.Client.ConsoleSample/README.md`](../../samples/FreeAgent.Client.ConsoleSample/README.md).
4. Add rows for the resource to [`scripts/ci/smoke-category-map.txt`](../../scripts/ci/smoke-category-map.txt) (service, models, console sample file, Blazor page prefixes) so CI runs the matching `--category` on pull requests.

Update [`samples/README.md`](../../samples/README.md), [`docs/reference/api-coverage.md`](../../docs/reference/api-coverage.md), and the resource reference page at [`docs/reference/<resource>.md`](../../docs/reference/) in the same change.

## Step 7 - Documentation

Update the root `README.md`, [`src/FreeAgent.Client/README.md`](../../src/FreeAgent.Client/README.md) (API coverage, usage examples), [`docs/reference/api-coverage.md`](../../docs/reference/api-coverage.md), the matching [`docs/reference/<resource>.md`](../../docs/reference/) page (methods, parameters, models, and samples - follow existing reference pages as templates), and any affected plan or entity-map sequencing docs. The coverage index alone is not sufficient; each implemented resource needs a reference page.

## Step 8 - Validation

Run from repository root (same checks as [CONTRIBUTING.md](../../CONTRIBUTING.md) and CI):

```bash
dotnet format FreeAgent.slnx --verify-no-changes
dotnet clean
dotnet restore FreeAgent.slnx
dotnet build FreeAgent.slnx -warnaserror --configuration Release
dotnet test FreeAgent.slnx --no-build --configuration Release
```

Run local category smoke for the resource when credentials are available. From the repository root, prefer Solo Vault in the Dev Container:

```bash
sv run dotnet run --project samples/FreeAgent.Client.ConsoleSample -- --run-all --category <Name>
```

If Azure CLI is not signed in, ask the human to run `az login` and retry. Without `sv`, use [Local category smoke](../../docs/contributing/ci-sandbox-smoke.md#local-category-smoke) with the human. The pull request **Console Sample Smoke** check must pass before merge.

If `dotnet format --verify-no-changes` fails, run `dotnet format FreeAgent.slnx` and include the result in the same PR.

Highlight any breaking changes applied during retrofit (DateTime → DateOnly, string → enum).

## Step 9 - Pull request (final step)

Open a **draft** PR for human review when implementation and validation are complete. Do not merge — [AGENTS.md](../../AGENTS.md) requires human review.

Follow [CONTRIBUTING.md](../../CONTRIBUTING.md), [`.github/PULL_REQUEST_TEMPLATE.md`](../../.github/PULL_REQUEST_TEMPLATE.md), and [plan/LABEL_STRATEGY.md](../../plan/LABEL_STRATEGY.md).

1. **Branch** — branch from `main` (for example `feature/<resource>-resource`). The `feature/` prefix is git convention only; it does not imply `type/feature`.
2. **Commit** — only when the user has asked you to commit, or as part of an explicit end-to-end implement-endpoint run that includes PR creation. Keep commits focused on the endpoint work.
3. **Push** — `git push -u origin HEAD`.
4. **Title** — `[Story] Implement <Resource> resource (#issue)` when a tracking issue exists; otherwise `[Story] Implement <Resource> resource`. Use the issue's `type/*` label prefix when it differs (for example `[Chore]`).
5. **Labels** — match the tracking issue being closed: usually `type/story`, plus `status/in-review`, and the issue's `priority/*` label.
6. **Body** — use [`.github/PULL_REQUEST_TEMPLATE.md`](../../.github/PULL_REQUEST_TEMPLATE.md) and [solo-dev-board PR policy](https://github.com/markheydon/solo-dev-board/blob/main/plan/PULL_REQUEST_POLICY.md):
   - **Summary**: what changed and why (SDK + tests + sample sync + docs); note G1/G2 when relevant
   - **Type of Change**: tick the applicable checkboxes (SDK work is not documentation-only)
   - **Checklist**: tick all items after Step 8 passes
   - **Related Issues**: `Closes #NNN` for the `type/story` implementation issue; **Related** link to the parent feature cluster (`type/feature`, for example `#65`) without `Closes` unless closing the cluster tracker
   - Call out breaking retrofit API changes in the summary when applicable
7. **Create** — `gh pr create --draft` with the title, labels, and body above.

Return the PR URL when done.

## References

- `adr/adr-0010-documented-operations-to-sdk-methods.md`
- `adr/adr-0011-linked-resource-identity-and-expandable-references.md`
- `docs/contributing/sample-probe-pages.md`
- `plan/IMPLEMENTING_ENDPOINTS.md`
- `plan/API_TYPE_MAPPING_POLICY.md`
- `plan/API_TO_SDK_ALIGNMENT.md`
- `CONVENTIONS.md`
- `AGENTS.md`
- `plan/LABEL_STRATEGY.md` — [Backlog shape in this repository](../../plan/LABEL_STRATEGY.md#backlog-shape-in-this-repository)
