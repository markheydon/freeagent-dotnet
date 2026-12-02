## Summary

Describe what changed and why.

## Type of Change

- [ ] Documentation
- [ ] Workflow or automation
- [ ] Script update
- [ ] Agent skill or Cursor rule update
- [ ] Other

## Checklist

- [ ] I reviewed related docs and updated them where needed
- [ ] I kept changes scoped and avoided unrelated edits
- [ ] I preserved label strategy alignment with [plan/LABEL_STRATEGY.md](plan/LABEL_STRATEGY.md)
- [ ] `dotnet format FreeAgent.slnx --verify-no-changes` passes (or I ran `dotnet format` and committed the result)
- [ ] `dotnet clean` → `restore` → `build -warnaserror` → `test --no-build` passes for `FreeAgent.slnx` (Release)
- [ ] For changes under `src/`, `samples/`, or `scripts/ci/`: I updated [`scripts/ci/smoke-category-map.txt`](scripts/ci/smoke-category-map.txt) when adding a resource, and ran [local category smoke](docs/contributing/ci-sandbox-smoke.md#local-category-smoke) when sandbox credentials were available (otherwise the **Console Sample Smoke** check on the PR is the gate)
- [ ] I removed or redacted sensitive data from examples/logs

## Related Issues

Link related issues here (e.g. Closes #123)
