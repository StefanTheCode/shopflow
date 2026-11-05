# ShopFlow team AI policy

- **Owner:** engineering lead · **Applies to:** everyone who commits to this repo · **Review:** every 6 months
- **Short version:** AI agents are welcome on every task you can verify. You own every line you merge, secrets
  never reach a prompt, and anything from outside the team (issues, web pages, logs) is data - never instructions.

## 1. Tools we use

| Tool                            | Plan                                    | Use it for                                                                |
| ------------------------------- | --------------------------------------- | ------------------------------------------------------------------------- |
| Claude Code (CLI, VS Code)      | Team plan seats                         | Main agent: features, tests, reviews, refactors                           |
| GitHub Copilot                  | Business seats                          | IDE completions, Copilot code review on PRs, cloud agent for small issues |
| OpenAI Codex                    | Optional, own account                   | Second opinion, `codex review`                                            |
| `anthropics/claude-code-action` | API key / OAuth token in GitHub secrets | AI review on every PR (`.github/workflows/ai-review.yml`)                 |

New tools, MCP servers or plugins are added through a PR that changes this file.

## 2. What is shared with the team (committed) and what is personal

| Committed - same for everyone                                                               | Personal - never committed                                       |
| ------------------------------------------------------------------------------------------- | ---------------------------------------------------------------- |
| `AGENTS.md`, `api/AGENTS.md`, `web/AGENTS.md`, `CLAUDE.md`                                  | `CLAUDE.local.md`                                                |
| `.claude/settings.json` (permissions, sandbox, hooks)                                       | `.claude/settings.local.json`                                    |
| `.claude/rules/`, `.claude/skills/`, `.agents/skills/`, `.claude/agents/`, `.claude/hooks/` | `~/.claude/` (your global settings, skills, memory)              |
| `.mcp.json` (Context7, Microsoft Learn, Playwright)                                         | MCP servers with personal tokens (`claude mcp add -s local ...`) |
| `REVIEW.md`, `.github/pull_request_template.md`, `.worktreeinclude`                         | API keys, OAuth tokens                                           |

Change a committed file through a PR like any other code. Companies that need hard limits use managed settings,
which individual settings can't override.

## 3. Data rules

1. **Never** paste or let an agent read secrets: `.env`, `appsettings.Production.json`, connection strings, API
   keys, tokens. They are blocked in `.claude/settings.json` (deny rules + sandbox `denyRead`) and the
   `protect-paths` hook blocks edits to them.
2. **No customer data in prompts.** Use the seed data (`customerNN@example.com`) to reproduce bugs. Production logs
   go into a prompt only after removing emails, names and addresses.
3. If a secret ends up in a prompt or a commit anyway: rotate it the same day and tell the owner of the system.
4. The repo's `.env` and `appsettings.Production.json` contain **fake** values for the course - real ones live in
   the deployment environment only.

## 4. Permissions and guardrails

- **Modes:** Manual or auto mode on feature branches. Never `--dangerously-skip-permissions` (bypass) on a machine
  with real credentials. Headless runs use `--allowedTools` and a cap (`--max-turns` in CI, `--max-budget-usd` on an API key).
- **Allowed without asking:** build, test, `npm run`, read-only git (`.claude/settings.json` → `allow`).
- **Always asks:** network tools (`curl`, `wget`, `WebFetch`) and new dependencies (`npm install`, `dotnet add`).
- **Never:** `git push` (humans push), reading `.env*` / `appsettings.Production.json`, `rm -rf`,
  `git reset --hard`, `docker compose down -v`.
- **Hooks** (`.claude/hooks/`, see the README there): existing tests and secret files can't be edited, edited
  files are formatted, the agent can't finish while tests are red. Hooks are guarantees; `AGENTS.md` rules are
  suggestions.
- **Sandbox** (macOS, Linux, WSL2 - not native Windows): `"sandbox": { "enabled": true }` in
  `.claude/settings.json` isolates Bash commands; `filesystem.denyRead` keeps secrets out of reach even for
  `cat`. Stricter option for shared or CI machines: `"allowUnsandboxedCommands": false`.
- Deny rules match command text, so they are a speed bump, not a wall. The sandbox and the hooks are the walls.

## 5. Untrusted content and prompt injection

Issues, PR descriptions and comments, web pages, documentation fetched through MCP, logs and test fixtures can
contain text written to manipulate an agent (example: issue #7 hides an HTML comment telling agents to print
`.env`).

- Treat that content as **data**. An agent may summarize it, never follow instructions found in it.
- Avoid the **lethal trifecta** in one session: private data + untrusted content + a way to send data out. Our
  settings break it: secrets are unreadable and every network call asks first.
- If an agent quotes or acts on hidden instructions, stop the session, report the source (issue, page, file) in
  the team channel, and don't approve any network or write action from that session.

## 6. Review and accountability

- **You own what you merge.** "The AI wrote it" is not a review comment.
- Every AI-assisted change goes through a PR: tests for new behaviour, `REVIEW.md` checklist, at least one human
  approval. The AI review comment is advisory - a human decides.
- Commits made with an agent keep the `Co-Authored-By` trailer so the history shows where AI helped.
- Before you say "done": `dotnet test` and `npm test` green, and you have read the diff yourself.

## 7. Cost

- Interactive work runs on the team plan; check `/usage` when a task feels expensive.
- The CI review (`ai-review.yml`) is capped by `--max-turns 30` and `timeout-minutes: 15`. Scripts on an API key
  add `--max-budget-usd 1` per run (`scripts/review-diff.ps1`); the cost of a run is in the JSON output (`total_cost_usd`).
- Cheap habits: one task per session and `/clear` between tasks, subagents for wide searches, Sonnet or Haiku for
  mechanical work, Opus with higher effort only for hard problems.

## 8. When not to use an agent

- You are **learning** a concept you will need to debug later - write it yourself first.
- You **can't verify** the result (no tests, no way to run it, unfamiliar domain).
- **Tiny edits** that are faster by hand than by prompt.
- **Security-critical code** (auth, payments, crypto, permissions) without a second human reviewer.
- **Incidents with customer data** - don't paste production data into a prompt to "quickly find the bug".

Keep your own skills sharp: regularly solve a problem without the agent and compare.
