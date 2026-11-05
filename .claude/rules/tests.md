---
paths: ["api/tests/**", "web/**/*.test.ts"]
---

# Writing tests

- A test checks behaviour you can see from the outside: a return value, a response, a saved row. A test that only verifies a mock was called proves nothing.
- One behaviour per test. Name it `Method_Scenario_ExpectedResult` (C#) or `it("does X when Y")` (vitest).
- Arrange / Act / Assert with a blank line between the parts. No logic (`if`, loops) in tests.
- Assert exact values (`Should().Be(45.00m)`), not just "not null" or "greater than zero".
- Never change an existing test to make it pass. If you think the test is wrong, stop and ask.
- C#: AwesomeAssertions + Moq, `FakeTimeProvider` for time, `ProductsApiFactory` for integration tests (real Postgres).
- TypeScript: vitest, test files next to the code (`lib/format.ts` → `lib/format.test.ts`).
