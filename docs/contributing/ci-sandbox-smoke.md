---
title: CI sandbox smoke
parent: Contributing
nav_order: 3
---

# CI sandbox smoke

The [Sandbox smoke workflow](https://github.com/markheydon/freeagent-dotnet/actions/workflows/sandbox-smoke.yml) runs on pull requests targeting `main`, pushes to `main`, and a weekly schedule. It includes:

- **File-based app smoke** - [`samples/FileBasedQuickStart/CompanyDeserializeSmoke.cs`](../../samples/FileBasedQuickStart/CompanyDeserializeSmoke.cs) (trim-safe JSON fixture deserialise; no sandbox credentials required).
- **Console Sample Smoke** - `samples/FreeAgent.Client.ConsoleSample` against the FreeAgent **sandbox** API when path rules and secrets allow. Scope is **tiered**: eligible pull requests run only the console categories touched by the diff; pushes to `main` run the full `--run-all` catalogue without reseeding; the weekly schedule (and Turpinverse seeder changes) run `--seed-turpinverse --run-all`. This is a **live SDK integration harness**: it proves endpoints with probe lifecycles and explicit skips, not that the account matches seed-only canon.

The [CI workflow](https://github.com/markheydon/freeagent-dotnet/actions/workflows/ci.yml) is limited to formatting, unit tests, and the documentation site build (mocked HTTP in tests only).

## Data mutations

`--run-all` is a **live integration harness**: it creates, updates, and deletes probe data in the connected sandbox account (invoices, contacts, notes, and similar). Use a dedicated CI sandbox identity (recommended below), not a production account.

The console sample refuses `--run-all` and `--seed-turpinverse` when the resolved environment is not sandbox. See [#136](https://github.com/markheydon/freeagent-dotnet/issues/136) for the write-guard contract.

## What you need

| Item | Purpose |
|------|---------|
| Sandbox OAuth app | Client ID and secret from [dev.sandbox.freeagent.com](https://dev.sandbox.freeagent.com) |
| Sandbox user account | Approves OAuth once when you obtain the refresh token ([sandbox signup](https://signup.sandbox.freeagent.com/signup)) |
| Refresh token | Long-lived credential stored as `FREEAGENT_REFRESH_TOKEN` in GitHub Actions |

These are **not** your FreeAgent login password. CI never opens a browser; it reuses a refresh token you obtained earlier.

### Recommended: dedicated CI identity

Create a separate sandbox OAuth application (for example `freeagent-dotnet-ci`) and approve it with a dedicated sandbox user. That keeps CI credentials isolated from day-to-day development.

Register this redirect URI on the OAuth app:

```
http://127.0.0.1:8765/callback
```

## One-time bootstrap (local)

1. Configure client ID and secret (shared with the Blazor sample):

   ```bash
   cd samples/FreeAgent.Client.ConsoleSample
   dotnet user-secrets set "FreeAgent:ClientId"     "<sandbox-client-id>"
   dotnet user-secrets set "FreeAgent:ClientSecret" "<sandbox-client-secret>"
   ```

2. Obtain and print a refresh token:

   ```bash
   dotnet run -- --bootstrap-refresh-token
   ```

   Complete OAuth in the browser. On WSL, copy the authorisation URL manually and paste the full redirect URL back into the terminal when prompted.

3. Before opening a pull request, run scoped smoke locally (see [Local category smoke](#local-category-smoke) below). Use the full catalogue only when validating GitHub secrets.

## Local category smoke

Use this section when a human or coding agent needs to run live smoke on a laptop or dev container. **Quoted instructions:** follow these steps; do not ask the user to paste secrets into chat.

Leave `FREEAGENT_ENVIRONMENT` unset, or set it to `Sandbox`. The sample defaults to sandbox. `--run-all` refuses production. Do not add `--seed-turpinverse` for an ordinary resource change.

A passing run prints `Passed!` and exits `0`. Failures exit non-zero. Skips alone, with nothing passed, also exit non-zero.

### Dev Container with Solo Vault (preferred for coding agents)

This repository's [Dev Container](../../.devcontainer/README.md) installs **Azure CLI** and [**Solo Vault**](https://github.com/markheydon/devcontainer-features) (`sv`). The committed [`solo-vault.json`](../../solo-vault.json) maps sandbox OAuth values to Azure Key Vault secret names for the console sample and Blazor sample configuration keys.

1. From the repository root, check Azure CLI sign-in:

   ```bash
   az account show
   ```

   If that fails, stop and ask the human to run `az login` (browser or device code) and to confirm they can read secrets from the vault named in `solo-vault.json`. Do not ask for client IDs, secrets, or refresh tokens in chat.

2. Run only the categories for your change (repeat `--category` for more than one):

   ```bash
   sv run dotnet run --project samples/FreeAgent.Client.ConsoleSample -- --run-all --category Contacts
   ```

   `sv` loads `solo-vault.json` from the current working directory and injects `FREEAGENT_CLIENT_ID`, `FREEAGENT_CLIENT_SECRET`, `FREEAGENT_REFRESH_TOKEN`, and related `FreeAgent__*` variables for the child process.

3. If `sv run` fails with an Azure authentication or Key Vault access error after `az login`, ask the human to fix vault permissions or use [manual credentials](#manual-credentials-without-solo-vault) below. Missing credentials are not a pass.

### Manual credentials (without Solo Vault)

Use this path on bare metal, in environments without `sv`, or when you do not have Key Vault access.

1. You need a FreeAgent **sandbox** OAuth app and a sandbox user, not a production login. Register the redirect URI `http://127.0.0.1:8765/callback` on that app.
2. From `samples/FreeAgent.Client.ConsoleSample`, store the app credentials as user secrets (same user-secrets id as the Blazor sample): `FreeAgent:ClientId` and `FreeAgent:ClientSecret`. Environment variables `FREEAGENT_CLIENT_ID` and `FREEAGENT_CLIENT_SECRET` override those. A dev container rebuild wipes user secrets that live only inside the container, so set them again or keep the secrets store on the host.
3. Obtain a refresh token once:

   ```bash
   dotnet run --project samples/FreeAgent.Client.ConsoleSample -- --bootstrap-refresh-token
   ```

   On WSL, open the printed authorisation URL yourself and paste the full redirect URL back into the terminal. Export the printed value as `FREEAGENT_REFRESH_TOKEN` in the shell you use for later runs. Do not commit it.
4. From the repository root, run only the categories for your change (repeat `--category` for more than one):

   ```bash
   dotnet run --project samples/FreeAgent.Client.ConsoleSample -- --run-all --category Contacts
   ```

**CI token hand-off:** GitHub Actions stores `FREEAGENT_REFRESH_TOKEN` as a repository secret. The workflow calls [`scripts/ci/refresh-freeagent-access-token.sh`](../../scripts/ci/refresh-freeagent-access-token.sh) to exchange it for a short-lived access token, then starts the console sample with `FREEAGENT_ACCESS_TOKEN` only. Locally there is no separate refresh script: [`AuthBootstrap`](../../samples/FreeAgent.Client.ConsoleSample/AuthBootstrap.cs) performs the exchange when `FREEAGENT_REFRESH_TOKEN` is set. `FREEAGENT_ACCESS_TOKEN` alone works for a short category run but is not renewed if it expires.

**Merge gate:** the scoped **Console Sample Smoke** check on the pull request is authoritative. Local category smoke is the pre-PR check. Coding agents must not treat missing local credentials as a pass. When Solo Vault is available, ask the human to complete `az login` (or vault access) and retry `sv run`; otherwise use the manual steps above and wait, or rely on the pull request check after push.

## Configure GitHub repository secrets

Set three repository secrets (Settings → Secrets and variables → Actions):

| Secret | Value |
|--------|--------|
| `FREEAGENT_CLIENT_ID` | Sandbox OAuth identifier |
| `FREEAGENT_CLIENT_SECRET` | Sandbox OAuth secret |
| `FREEAGENT_REFRESH_TOKEN` | Refresh token from bootstrap |

Or via the GitHub CLI:

```bash
gh secret set FREEAGENT_CLIENT_ID --repo markheydon/freeagent-dotnet
gh secret set FREEAGENT_CLIENT_SECRET --repo markheydon/freeagent-dotnet
gh secret set FREEAGENT_REFRESH_TOKEN --repo markheydon/freeagent-dotnet
```

## Skipping smoke via repository variable

Repository administrators can set an Actions **variable** named `FREEAGENT_BATCH_SKIP_SMOKE` (Settings → Secrets and variables → Actions → Variables):

| Value | Effect |
|-------|--------|
| Unset or `false` | Normal smoke eligibility rules apply (see below). |
| `true` | Forces `run_smoke=false` for every trigger, including weekly schedule and `workflow_dispatch`. |

Use this when you need to land a batch of changes without running live console smoke (for example sandbox rate limits or an emergency docs-only batch). Scoped pull request runs are typically a few minutes; full catalogue and seed runs may approach the 25-minute job timeout. Set the variable back to `false` or delete it before relying on CI smoke again.

```bash
gh variable set FREEAGENT_BATCH_SKIP_SMOKE --repo markheydon/freeagent-dotnet --body true
gh variable set FREEAGENT_BATCH_SKIP_SMOKE --repo markheydon/freeagent-dotnet --body false
```

## How the workflow behaves

Sandbox smoke is a **separate workflow** from [CI](https://github.com/markheydon/freeagent-dotnet/actions/workflows/ci.yml). It runs on the same triggers as CI for integration coverage: **pull requests targeting `main`**, **pushes to `main`**, and a weekly **schedule** (Monday 06:00 UTC). Each push to a PR branch starts **CI** and **Sandbox smoke** as distinct checks on the PR, so you can see smoke pass or fail directly in the PR checks list. CI and smoke build independently (smoke publishes its own console sample artefact).

**Fork pull requests** skip the smoke workflow (same-repo PRs only), so upstream sandbox secrets are never exercised for fork heads.

Manual runs use **workflow_dispatch** on the Sandbox smoke workflow.

The **Console Sample Smoke** job is omitted unless the run is smoke-eligible. Eligibility is decided in the `Detect smoke-relevant changes` job (against the CI commit SHA):

| Condition | Smoke job |
|-----------|-----------|
| Changes under `src/`, `samples/`, or `scripts/ci/` (compared to the PR base or previous commit) | Eligible |
| Documentation-only, tests-only, dependency-only (`.csproj` / lockfile), GitHub Actions-only, or other paths outside the list above | **Not** eligible - job skipped |
| Pull request opened by **Dependabot** | **Not** eligible - unit tests still run; live API smoke is deferred to the next successful CI on `main` |
| **workflow_dispatch** on Sandbox smoke | Always eligible (manual) |

Smoke scope is resolved in the **Detect smoke-relevant changes** job by [`scripts/ci/resolve-smoke-scope.sh`](../../scripts/ci/resolve-smoke-scope.sh) and [`scripts/ci/smoke-category-map.txt`](../../scripts/ci/smoke-category-map.txt). Add a map row when you introduce a new SDK resource (same change as the console sample category).

| Scope | When | Console arguments |
|-------|------|-------------------|
| `categories` | Eligible **pull request**; every changed path under `src/`, `samples/`, or `scripts/ci/` that counts for scope maps to one or more categories (`README.md` and Blazor `Navigation/` catalogue-only edits are ignored) | `--run-all --category …` (repeat per category) |
| `full` | **Push** to `main`, or PR touches shared SDK or sample infrastructure (HTTP client, `SampleData`, unmapped paths) | `--run-all` (no seed) |
| `seed-full` | **Schedule**, `workflow_dispatch` with *Seed Turpinverse* enabled, or diff touches Turpinverse seeder code / `CanonRef` | `--seed-turpinverse --run-all` |

When the job runs, credentials behave as follows:

| Trigger | Secrets configured? | Result |
|---------|---------------------|--------|
| **Pull request** to `main` (eligible) | No | Workflow **fails** (credentials required) |
| **Pull request** to `main` (eligible) | Yes | Console smoke **runs** (scoped) |
| **Push** to `main` (eligible) | No | Workflow **fails** (credentials required when smoke would run) |
| **Push** to `main` (eligible) | Yes | Console smoke **runs** |
| **Push** to `main` (not eligible) | Any | Console smoke job **skipped** |
| **Schedule** (eligible) | No | Workflow **fails** when smoke would run |
| **Schedule** (eligible) | Yes | Console smoke **runs** |
| Manual **workflow_dispatch** on `main` | No | Workflow **fails** when smoke is eligible |
| Manual **workflow_dispatch** on `main` | Yes | Smoke **runs** when eligible |

Before the console sample runs, the job:

1. Resolves smoke scope from the diff (or fixed scope for schedule / manual dispatch)
2. Refreshes the access token via [`scripts/ci/refresh-freeagent-access-token.sh`](../../scripts/ci/refresh-freeagent-access-token.sh)
3. Registers the access token with GitHub Actions log masking (`::add-mask::`) before passing it to the smoke step - repository secrets are masked automatically, but step outputs are not
4. Runs the console sample with the resolved arguments (`--run-all`, optional repeated `--category`, optional `--seed-turpinverse`) using the fresh access token

Seeding upserts contacts, projects, tasks, sales documents, notes, and timeslips by stable keys. It is idempotent but does not remove stale sandbox records - delete unwanted probe data manually when refreshing a CI sandbox.

Turpinverse canon is pinned by commit SHA in the console sample `appsettings.json` (`Turpinverse:CanonRef`) so CI does not drift when upstream `main` changes. Bump the SHA deliberately when adopting new canon fixtures.

The seed step adds many API calls before smoke (list + upsert per canon item, with 600 ms pacing). The job timeout is 25 minutes, which should remain sufficient; watch the first CI run after enabling seed.

Canon `Paid` invoice states are seeded as sent/open where the API requires it; bank receipt for paid invoices is seeded only where canon includes a matching bank transaction explanation (for example invoice receipt explanations). See [Smoke and test limitations](smoke-and-test-limitations.md#turpinverse-seeding-canon-1100-and-permanent-shortfalls).

If FreeAgent returns a new refresh token during that exchange, update the `FREEAGENT_REFRESH_TOKEN` repository secret manually (GitHub Actions cannot rotate secrets with the default `GITHUB_TOKEN`).

## Console smoke log artefact

When the **Console Sample Smoke** job fails, the workflow writes the full console output to `console-smoke.log`, appends the last lines to the job **Summary**, and uploads the log as a workflow artefact named `console-smoke-log-<sha>`. Use the artefact for category totals and `✗` failure lines without re-running smoke locally. Scoped pull request runs are typically a few minutes; full catalogue and seed runs may approach the 25-minute job timeout.

## When smoke breaks

Common causes:

- Refresh token revoked (disconnect the app in FreeAgent, or security revocation)
- OAuth client secret rotated without updating GitHub secrets
- Sandbox rate limits (smoke-eligible pushes to `main`, scoped pull request runs, and the weekly Sandbox smoke schedule, when secrets exist)

Re-run bootstrap (`--bootstrap-refresh-token`) and update the three repository secrets.

## Related

- [Smoke and test limitations](smoke-and-test-limitations.md) - blocked coverage, Turpinverse data gaps, and menu-only examples
- [Console sample README](../../samples/FreeAgent.Client.ConsoleSample/README.md) - interactive examples and `--run-all`
- [#126](https://github.com/markheydon/freeagent-dotnet/issues/126) - post-v1.0 API freshness policy
- [#134](https://github.com/markheydon/freeagent-dotnet/issues/134) - linked-resource PUT sandbox verification
