# Contributing to FreeAgent.NET

Thanks for your interest in contributing to FreeAgent.NET.

This project aims to provide a modern, strongly typed .NET SDK for the FreeAgent REST API with a predictable developer experience.

## Before You Start

- Read [GOALS.md](GOALS.md) for project intent and success criteria.
- Read [SCOPE.md](SCOPE.md) to confirm your change is in scope.
- Read [CONVENTIONS.md](CONVENTIONS.md) for architecture and naming conventions.
- Read [VERSIONING.md](VERSIONING.md) for compatibility and release-stage expectations.
- For behaviour and design constraints in the sample app, read [AGENTS.md](AGENTS.md).

## Ways to Contribute

- Report bugs using the bug report template.
- Propose new capabilities using the feature request template.
- Improve documentation, tests, and sample coverage.
- Submit fixes for confirmed defects.

For setup and usage questions, please use [GitHub Discussions](https://github.com/markheydon/freeagent-dotnet/discussions) first.

## Development Setup

See **[docs/contributing-setup.md](docs/contributing-setup.md)** for SDK installation, verifying `dotnet --list-sdks`, and building `FreeAgent.slnx`.

For live sandbox smoke in GitHub Actions, see **[docs/contributing/ci-sandbox-smoke.md](docs/contributing/ci-sandbox-smoke.md)**. Eligible pull requests run scoped console smoke (`--run-all` with `--category` for touched resources); pushes to `main` run the full catalogue. The harness performs live writes in sandbox only. Before opening a pull request that changes `src/`, `samples/`, or `scripts/ci/`, run matching [local category smoke](docs/contributing/ci-sandbox-smoke.md#local-category-smoke) when credentials are available.

Requirements:

- **Dev Container:** .NET 10 image with .NET 8.0 installed via the dotnet feature (see [docs/contributing-setup.md](docs/contributing-setup.md)); rebuild the container after devcontainer config changes.
- **Bare-metal (full TFM parity):** .NET 8.0 and 10.0 SDKs/runtimes so you can run all tests locally.

The SDK package targets both `net8.0` and `net10.0`. CI and release validate both. The sample app is .NET 10.0-only.

Build and test locally (warnings fail the build; same as CI):

```bash
dotnet clean FreeAgent.slnx
dotnet restore FreeAgent.slnx
dotnet build FreeAgent.slnx --no-restore --configuration Release -warnaserror
dotnet test FreeAgent.slnx --no-build --configuration Release
```

Or as a single chain:

```bash
dotnet clean FreeAgent.slnx && \
dotnet restore FreeAgent.slnx && \
dotnet build FreeAgent.slnx --no-restore --configuration Release -warnaserror && \
dotnet test FreeAgent.slnx --no-build --configuration Release
```

`TreatWarningsAsErrors` is also set in [`Directory.Build.props`](Directory.Build.props); `-warnaserror` on the CLI keeps the same behaviour explicit when you run `dotnet build` directly.

To run tests for a single framework, use `dotnet test -f net10.0` or `dotnet test -f net8.0`.

Verify formatting before opening a pull request (same check CI runs):

```bash
dotnet format FreeAgent.slnx --verify-no-changes
```

If formatting changes are reported, run `dotnet format FreeAgent.slnx` and commit the result.

CI also runs [`scripts/verify-no-em-dash.sh`](scripts/verify-no-em-dash.sh) on product-scope paths ([`.github/workflows/no-em-dash.yml`](.github/workflows/no-em-dash.yml)). Run the script locally before large documentation edits.

## Branch and Pull Request Workflow

1. Fork the repository and create a feature branch from `main`. (Git feature branches are a naming convention only; the GitHub `type/feature` label applies to **cluster tracking issues**, not every branch.)
2. Keep changes focused and small where practical.
3. Add or update tests for behavioural changes.
4. Update docs affected by your change.
5. Open a pull request using the PR template.

## Pull Request Expectations

- Follow existing coding conventions and project structure.
- Preserve backwards compatibility unless a breaking change is explicitly discussed.
- Include clear rationale and scope in the PR description.
- Ensure CI is green before requesting final review.

## Endpoint and Sample App Sync

Both sample apps are living references of what the SDK implements today (see [AGENTS.md](AGENTS.md)).

If you add, remove, or rename SDK endpoints under `src/FreeAgent.Client/Services/`, update **both** `samples/FreeAgent.Client.BlazorSample` and `samples/FreeAgent.Client.ConsoleSample` in the same PR. For Blazor, follow [`docs/contributing/sample-probe-pages.md`](docs/contributing/sample-probe-pages.md) (see Company, Contacts, and Categories as references). For the console app, add or update the matching `*Samples.cs` provider and the catalogue in [`samples/FreeAgent.Client.ConsoleSample/README.md`](samples/FreeAgent.Client.ConsoleSample/README.md). Add matching rows to [`scripts/ci/smoke-category-map.txt`](scripts/ci/smoke-category-map.txt) so CI runs the same category on the pull request.

## Testing Guidance

- Prefer unit tests close to changed behaviour.
- Keep tests deterministic and focused.
- For endpoint work, add coverage for success and relevant failure pathways.

## Documentation Guidance

- Use UK English spelling in all documentation and comments.
- Follow the editorial rules in [CONVENTIONS.md](CONVENTIONS.md#documentation) (including no Unicode em dash in product scope; use spaced ASCII ` - ` instead).
- Keep README and plan documents aligned with implemented behaviour, not aspirational behaviour.

## Security

Do not disclose security vulnerabilities in public issues or discussions.

Use the process in [SECURITY.md](SECURITY.md).

## Code of Conduct

By participating in this project, you agree to follow [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md).

## Questions and Support

See [SUPPORT.md](SUPPORT.md) for support routes and expectations.
