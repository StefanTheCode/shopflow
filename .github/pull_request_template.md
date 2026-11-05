## What changed

<!-- One or two sentences. Link the issue: Closes #123 -->

## Why

<!-- The problem this solves or the decision behind it. -->

## How it was tested

<!-- Commands you ran and their result, e.g. `dotnet test` (total and failed count), `npm test`, manual check in the browser. -->

## Risks

<!-- What could break, what reviewers should look at first, anything not covered by tests. -->

## Checklist

- [ ] Tests for the new behaviour (integration test for every new endpoint)
- [ ] EF Core migration included if the model changed
- [ ] `dotnet build` without new warnings, `dotnet test` green
- [ ] `npm run lint` and `npm test` green (web changes)
- [ ] AI-written code reviewed against `REVIEW.md`
