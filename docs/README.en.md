# docs — Navigation

> **中文**: [`README.md`](README.md) · Front pages: [`README.en.md`](../README.en.md) / [`README.md`](../README.md)
>
> One topic, one home: **version history → CHANGELOG, install/sources → INSTALL, support → SUPPORT, Workshop description → workshop/**. The root README is an entry point only.

## Find it by task

| You want to… | Start with | What it covers |
|---|---|---|
| Understand the game in 30 seconds | [Workshop description · English](workshop/Workshop-en.md) · [中文](workshop/Workshop-zh.md) | Illustrated overview: ranching, chemistry, brewing, trade, blast power, interstellar logistics, royal story, rockets, achievements |
| Install, uninstall, choose Workshop vs. local, upgrade safely | [INSTALL.en.md](INSTALL.en.md) · [中文](INSTALL.md) | Sources table, install steps, upgrade notes, Sandbox start, verification |
| See what changed in a version | [CHANGELOG.en.md](CHANGELOG.en.md) · [中文](CHANGELOG.md) | Summaries from 0.8.7 onward, linking to `updates/` originals |
| Read full version-by-version notes | [updates/](updates/) | 0.7.0–0.8.7 bilingual notes, R43 notes, Wet Valley development log |
| Report a bug or crash | [SUPPORT.en.md](SUPPORT.en.md) · [中文](SUPPORT.md) | Game version / DLC / log checklist, GitHub and Steam entry points |
| Build from source | [BUILD.md](../BUILD.md) | Build command, resource manifest and test entry points |
| Contribute, review or release | [CONTRIBUTING.md](../CONTRIBUTING.md) · [governance.md](governance.md) · [RELEASING.md](RELEASING.md) | Scope agreement, PR checks, review checklist, release checklist |
| Browse 0.5.26 and earlier or old progress snapshots | [README.history.md](../README.history.md) · [PROGRESS.md](../PROGRESS.md) | Historical records and development snapshots; not current implementation |
| Check licenses and credits | [NOTICE.md](../NOTICE.md) · [LICENSE_ASSETS.md](../LICENSE_ASSETS.md) · [CREDITS.md](../CREDITS.md) | MPL-2.0 / CC BY-NC-SA 4.0 scope and contributors |
| Write a community translation | [Translation guide](../mod/translations/README.md) · [template](../mod/translations/template.pot) · [Korean example](../tools/Localization/ko.example.po) | `.po` location and format rules |
| Find a release package and checksums | [releases/](releases/) | `SHA256SUMS.txt` and `runtime.json` per release |

## Directory layout

| Location | What lives here | Update rule |
|---|---|---|
| `docs/` top level | Evergreen user docs (CHANGELOG / INSTALL / SUPPORT) and maintenance docs (RELEASING / governance) | Bilingual pairs: `X.md` (zh) and `X.en.md` (en) |
| `docs/workshop/` | Current Steam Workshop descriptions (`Workshop-zh.md`, `Workshop-en.md`) and `images/` | Keep both languages in sync; artwork shared in one directory. Replaced the old `0.7.0/` description (available in git history). |
| `docs/updates/` | Full version notes by release (zh/en) | Add on release; do not rewrite published history |
| `docs/releases/` | Release manifests, SHA256SUMS, runtime.json | Produced by the release process, see RELEASING.md |
| `docs/experiments/` | Interactive experiment page | Independent of the running mod |
| `README.history.md`, `PROGRESS.md` (repo root) | 0.5.26 and earlier history, development snapshots | Read-only history; new content goes to CHANGELOG or updates |

## Writing conventions

- The root README is an **entry point**: no long release lists, install walkthroughs, troubleshooting tables or numeric details. Ask "which document owns this?" before adding anything.
- Versioned changes belong in `CHANGELOG.md` + `updates/`, not repeated on the front page.
- Keep bilingual pairs aligned: `X.md` and `X.en.md` have the same structure and facts.
- Historical snapshots (`README.history.md`, `PROGRESS.md`) state their status up front and are not evidence of current behavior.
