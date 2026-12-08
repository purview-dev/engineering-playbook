---
name: purview-estate-catalogue
description: >-
  Use when choosing which purview-dev agent skills to install into a repository, or when asking what
  skills and NuGet or npm packages the purview-dev estate publishes - listing every project with its
  skills, their triggers and its packages from purview.dev's inventory, marking what this repository
  already installs, and installing the skills of the projects the user selects. Selection is per
  project, never per skill.
license: MIT
metadata:
  author: Purview-Dev
  version: "1.0"
  repository: purview-dev/engineering-playbook
---

# The purview-dev estate catalogue

Every public purview-dev project can publish agent skills, NuGet packages, npm packages, or all three.
This skill lists them in one place and installs the skills of the projects a person chooses.

The unit of choice is the **project**, not the skill. A project's skills are written as a set — a
quickstart names its diagnostics skill, a modelling skill hands over to its interop skill — and the
skills CLI installs them from one clone of one repository. Installing three of a project's five skills
leaves the other two named in prose and missing on disk, and the agent that follows the reference finds
nothing. So the script has `--select <project>` and deliberately has no per-skill option.

## Where the data comes from

**purview.dev, and nowhere else.** The site rebuilds from every project's own catalogue record and its
`skills/` folder — nightly, whenever anything upstream changed — and publishes the result. This skill
keeps no copy, because a copy is a second source of truth refreshed on a different schedule, and it is
the copy that drifts.

The script finds the data the way any client should, through the origin's RFC 9727 API catalog:

| Step | Read | For |
| -- | -- | -- |
| 1 | `https://purview.dev/.well-known/api-catalog` | the origin entry's `service-desc` titled "Purview inventory…" |
| 2 | the inventory it lists (`/inventory.json`) | every project's packages (id, registry, primary, description) and skills (name, description) |
| 3 | `skills-lock.json` at the repository root | which projects this repository already installs from |

If the API catalog lists no inventory — an origin that predates it — the script falls back to
`/skills.json` and `/discover.json` and **says so**: that pair names each project's primary package
only, so the listing marks packages as "primary only" rather than presenting one package as all of them.

Package versions are deliberately absent. A version is a lookup, not a claim: read it from the registry
URL the inventory gives, or use a registry badge.

## Workflow

### 1. List the estate

Run from the repository the skills are for — the CLI installs into the repository root.

```bash
node scripts/catalogue.mjs
```

`*` marks a project this repository already installs from. `--json` gives the same data to read
programmatically, and `--where` prints which documents would be read. If purview.dev cannot be reached,
stop and say so: there is no offline copy to fall back to, by design.

### 2. Ask which projects

Present the projects that publish skills — what each one is for and how many skills it has — and ask
the user to choose **projects**. Use a multi-select question when the agent has one. Do not choose on
their behalf, and do not offer individual skills.

Two kinds of project need a word:

- **A project that publishes packages but no skills** has nothing to install through the skills CLI.
  Say so, and list its packages instead.
- **A project already installed** is re-installed by selecting it again, which updates its skills to
  the newest commit. Say that this is an update, not a first install.

If the user is unsure, show the detail for the projects they are considering:

```bash
node scripts/catalogue.mjs --show results,unions
```

That prints every skill with the trigger its description states, and every package the project
publishes.

### 3. Confirm, then install

Print the commands first and confirm them with the user — an install writes into the repository:

```bash
node scripts/catalogue.mjs --select results,unions --agent claude-code
```

Then run them:

```bash
node scripts/catalogue.mjs --select results,unions --agent claude-code --install
```

Each project becomes `npx skills add purview-dev/<project> --skill '*' -y`, plus one `-a <agent>` per
`--agent`. Omit `--agent` to let the CLI target every agent it detects.

### 4. Record it

The CLI writes `skills-lock.json`. Commit it, so the same set is restored elsewhere with
`npx skills install`. Commit the installed skill folders only if the repository's own convention
commits them; this playbook's convention is that `.agents/skills/` is gitignored.

## Rules

1. **Per project, always.** Never install a subset of a project's skills. If a single skill is truly
   all that is wanted, that is a conversation about the project's design, not a flag to add.
2. **Never install without asking.** Listing is safe; installing changes the repository.
3. **purview.dev is the source.** Do not reconstruct the list from GitHub, NuGet or npm yourself, and do
   not add a project to it by hand. A project missing from the inventory is missing from the site's
   catalogue — that is where to fix it, in the project's own `.config/purview-docs.yml`.
4. **Say when the data is partial.** On the fallback, tell the user the packages are primary only.

## Checks before you answer

- Did the script read the inventory, or the fallback — and did you say which?
- Did the user choose the projects, from the list, without being offered individual skills?
- Did you confirm the commands before running `--install`?
- Did you tell the user to commit `skills-lock.json`?

## See also

- `purview-org-harvest` — which project owns which concern, read at `main`
- `purview-engineering-principles` — the conventions the playbook's own skills state
- [Agent Skills Distribution](https://github.com/purview-dev/engineering-playbook/blob/main/docs/wiki/agents/Agent-Skills-Distribution.md) — how skills are published and installed
