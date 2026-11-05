# Code review guide

Used by humans and by AI reviewers (Claude Code `/code-review`, the Claude GitHub app, Copilot code review,
`@codex review`). Review a change like a PR from a fast junior who never gets tired: assume it compiles,
check that it is **right**.

## How to report

- One finding per item: `file:line` · severity · what is wrong · why it matters · suggested fix.
- Severity: **Blocker** (wrong result, data loss, security hole, missing test for new behaviour) ·
  **Should fix** (convention break, maintainability, performance) · **Nit** (naming, wording).
- Only report what you can point to in the diff. No praise, no summaries of what the code does.
- Don't comment on formatting - prettier and `dotnet format` handle it.

## Checklist (in this order)

1. **Does it do what was asked?** Compare with the issue or spec in `docs/specs/`. Every acceptance criterion
   has code and a test. Edge cases from the spec are handled.
2. **Tests prove behaviour.** A test asserts an outcome (return value, HTTP status + body, saved row), not that
   a mock was called. New endpoint → integration test. Existing tests were not weakened or deleted to get green.
3. **Database.** New entity or column → EF Core migration in the same PR. Reads use `AsNoTracking()` and
   project with `Select`. No N+1 (a query inside a loop). Lists are paged or bounded.
4. **Input and security.** Every request field is validated at the edge (DataAnnotations: ranges, lengths,
   required). Write endpoints: who is allowed to call this? No secrets, connection strings or personal data in
   code, logs or test fixtures. No raw SQL built from strings.
5. **C# conventions (`api/AGENTS.md`).** Controller → service → repository. `CancellationToken` on every async
   method and passed down. `TimeProvider` instead of `DateTime.Now`/`UtcNow`. Invalid input → `ArgumentException`
   → 400, never a 500.
6. **Web conventions (`web/AGENTS.md`).** Server components; uncached data inside `<Suspense>`; all fetches in
   `lib/api.ts`; prices through `formatPrice()`; Tailwind only.
7. **Scope.** No unrelated changes, no new packages without a reason in the PR description, nothing in
   `Legacy/` unless the PR is about it.
