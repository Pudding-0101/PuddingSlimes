# Reporting a problem

> **中文**: [`SUPPORT.md`](SUPPORT.md) · For installation issues start with [`INSTALL.en.md`](INSTALL.en.md); prepare the checklist below for bugs and crashes.

## Before you report

1. **Game build and DLCs**: version shown in the main menu (e.g. 766861) and active DLCs.
2. **Mod version and source**: `version` in `mod/mod_info.yaml`, Workshop or local copy, and any other active mods.
3. **Steps to reproduce**: new colony or old save, what you did, expected vs. actual result.
4. **Screenshots or clips**: build menus, tooltips, broken visuals; name the affected Codex entry if it is a text or icon issue.
5. **Player.log**: copy the log from **after** the problem occurs, **before restarting the game**.

Windows log location:

```
%USERPROFILE%\AppData\LocalLow\Klei\Oxygen Not Included\Player.log
```

Mod log lines are prefixed with `[PuddingSlimes]`; searching for that prefix quickly locates loading and language initialization. Remove personal information such as your username before sharing.

## Where to go

| You want to… | Go to |
|---|---|
| Open a GitHub issue | [Issue template](../.github/ISSUE_TEMPLATE/issue.md) · [Issues](https://github.com/Pudding-0101/PuddingSlimes/issues) |
| Report on Steam | [Workshop page](https://steamcommunity.com/sharedfiles/filedetails/?id=3860300081) discussion |
| Check what changed in a version | [Changelog](CHANGELOG.en.md) |
| Look up a recipe or creature | [Web wiki](https://pudding-0101.github.io/PuddingSlimes-Wiki/) (follows your browser language, contains spoilers) · [Animation gallery](https://pudding-0101.github.io/PuddingSlimes-Wiki/motion.html) |
| Confirm install and upgrade order | [Install guide](INSTALL.en.md) |
| Write a community translation | [Translation guide](../mod/translations/README.md) |

External contributors should open an issue using the template first and wait for scope confirmation before opening a PR; see [CONTRIBUTING.md](../CONTRIBUTING.md).
