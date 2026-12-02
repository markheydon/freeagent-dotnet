#!/usr/bin/env bash
# Resolves sandbox smoke scope for GitHub Actions from event type and changed paths.
# Writes smoke_scope and smoke_categories to GITHUB_OUTPUT when set.
set -euo pipefail

usage() {
  echo "Usage: $0 --event EVENT --base BASE_SHA --head HEAD_SHA [--dispatch-seed true|false]" >&2
  exit 1
}

EVENT=""
BASE_SHA=""
HEAD_SHA=""
DISPATCH_SEED="false"

while [[ $# -gt 0 ]]; do
  case "$1" in
    --event)
      EVENT="${2:-}"
      shift 2
      ;;
    --base)
      BASE_SHA="${2:-}"
      shift 2
      ;;
    --head)
      HEAD_SHA="${2:-}"
      shift 2
      ;;
    --dispatch-seed)
      DISPATCH_SEED="${2:-false}"
      shift 2
      ;;
    *)
      usage
      ;;
  esac
done

[[ -n "$EVENT" && -n "$HEAD_SHA" ]] || usage

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
MAP_FILE="${SCRIPT_DIR}/smoke-category-map.txt"

write_outputs() {
  local scope="$1"
  local categories="$2"
  if [[ -n "${GITHUB_OUTPUT:-}" ]]; then
    {
      echo "smoke_scope=${scope}"
      echo "smoke_categories=${categories}"
    } >>"$GITHUB_OUTPUT"
  else
    echo "smoke_scope=${scope}"
    echo "smoke_categories=${categories}"
  fi
}

emit_scope() {
  local scope="$1"
  shift
  local categories
  categories="$(printf '%s\n' "$@" | sed '/^$/d' | sort -u | paste -sd'|' - || true)"
  write_outputs "$scope" "$categories"
  echo "Resolved smoke scope: ${scope}${categories:+ (${categories//|/, })}" >&2
}

load_map_prefixes() {
  awk -F'|' '!/^[[:space:]]*#/ && NF >= 2 { print length($1) "\t" $1 "\t" $2 }' "$MAP_FILE" | sort -t$'\t' -k1,1nr
}

match_category() {
  local file="$1"
  local line prefix category
  while IFS=$'\t' read -r _ prefix category; do
    if [[ "$file" == "$prefix"* ]]; then
      echo "$category"
      return 0
    fi
  done < <(load_map_prefixes)
  return 1
}

is_full_scope_path() {
  local file="$1"
  case "$file" in
    src/FreeAgent.Client/Infrastructure/*) return 0 ;;
    src/FreeAgent.Client/Models/Shared/*) return 0 ;;
    src/FreeAgent.Client/FreeAgentClient.cs|src/FreeAgent.Client/IFreeAgentClient.cs|src/FreeAgent.Client/FreeAgentEnvironment.cs) return 0 ;;
    src/FreeAgent.Client/AssemblyInfo.cs|src/FreeAgent.Client/GlobalUsings.cs) return 0 ;;
    samples/FreeAgent.Client.ConsoleSample/Program.cs) return 0 ;;
    samples/FreeAgent.Client.ConsoleSample/ConsoleSampleRunner.cs) return 0 ;;
    samples/FreeAgent.Client.ConsoleSample/ConsoleRunOptions.cs) return 0 ;;
    samples/FreeAgent.Client.ConsoleSample/SampleRunReporter.cs) return 0 ;;
    samples/FreeAgent.Client.ConsoleSample/SandboxWriteGuard.cs) return 0 ;;
    samples/FreeAgent.Client.ConsoleSample/AuthBootstrap.cs) return 0 ;;
    samples/FreeAgent.Client.ConsoleSample/RunAllHttpClientOptions.cs) return 0 ;;
    samples/FreeAgent.Client.ConsoleSample/Samples/SampleData.cs) return 0 ;;
    samples/FreeAgent.Client.ConsoleSample/Samples/SampleContext.cs) return 0 ;;
    samples/FreeAgent.Client.ConsoleSample/Samples/ConsoleSampleAttributes.cs) return 0 ;;
    samples/FreeAgent.Client.Samples.Shared/Seeding/*) return 0 ;;
    samples/FreeAgent.Client.BlazorSample/Components/Pages/SandboxRateLimitTest.razor) return 0 ;;
    samples/FreeAgent.Client.BlazorSample/Components/Pages/Home.razor) return 0 ;;
    samples/FreeAgent.Client.BlazorSample/Components/Pages/Error.razor) return 0 ;;
    samples/FreeAgent.Client.BlazorSample/Components/Layout/*) return 0 ;;
    tests/*) return 0 ;;
    docs/*) return 0 ;;
    .github/*) return 0 ;;
  esac
  return 1
}

is_seed_full_path() {
  local file="$1"
  case "$file" in
    samples/FreeAgent.Client.Samples.Shared/Turpinverse/*) return 0 ;;
    samples/FreeAgent.Client.BlazorSample/Components/Pages/TurpinverseSeed.razor) return 0 ;;
  esac
  return 1
}

canon_ref_changed() {
  local file="samples/FreeAgent.Client.ConsoleSample/appsettings.json"
  if [[ -z "$BASE_SHA" || "$BASE_SHA" == "0000000000000000000000000000000000000000" ]]; then
    return 1
  fi
  if ! git diff --name-only "$BASE_SHA" "$HEAD_SHA" -- "$file" | grep -q .; then
    return 1
  fi
  git diff "$BASE_SHA" "$HEAD_SHA" -- "$file" | grep -q 'CanonRef'
}

resolve_from_diff() {
  local default_on_unmapped="$1"
  local -a changed=()
  local file category
  local need_seed="false"
  local need_full="false"
  local -a categories=()

  if [[ -n "$BASE_SHA" && "$BASE_SHA" != "0000000000000000000000000000000000000000" ]]; then
    mapfile -t changed < <(git diff --name-only "$BASE_SHA" "$HEAD_SHA" || true)
  else
    mapfile -t changed < <(git diff --name-only HEAD^ HEAD 2>/dev/null || git ls-files)
  fi

  for file in "${changed[@]}"; do
    case "$file" in
      src/*|samples/*|scripts/ci/*) ;;
      *) continue ;;
    esac

    case "$file" in
      */README.md) continue ;;
      samples/FreeAgent.Client.BlazorSample/Navigation/*) continue ;;
    esac

    if is_seed_full_path "$file" || { [[ "$file" == "samples/FreeAgent.Client.ConsoleSample/appsettings.json" ]] && canon_ref_changed; }; then
      need_seed="true"
      continue
    fi

    if is_full_scope_path "$file"; then
      need_full="true"
      continue
    fi

    if category="$(match_category "$file")"; then
      categories+=("$category")
    else
      need_full="true"
    fi
  done

  if [[ "$need_seed" == "true" ]]; then
    emit_scope "seed-full"
    return
  fi

  if [[ "$need_full" == "true" || ${#categories[@]} -eq 0 ]]; then
    emit_scope "full"
    return
  fi

  if [[ "$default_on_unmapped" == "full" && ${#categories[@]} -gt 0 ]]; then
    # Push to main: full catalogue even when the diff maps to categories.
    emit_scope "full"
    return
  fi

  emit_scope "categories" "${categories[@]}"
}

case "$EVENT" in
  schedule)
    emit_scope "seed-full"
    ;;
  workflow_dispatch)
    if [[ "$DISPATCH_SEED" == "true" ]]; then
      emit_scope "seed-full"
    else
      emit_scope "full"
    fi
    ;;
  push)
    resolve_from_diff "full"
    ;;
  pull_request)
    resolve_from_diff "categories"
    ;;
  *)
    echo "::error::Unsupported event for smoke scope: $EVENT" >&2
    exit 1
    ;;
esac