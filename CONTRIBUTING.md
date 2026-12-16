# Contributing to Consent

Authors and reviewers follow the [RiseOn revision 1 rules](https://github.com/riseongamestudio/upm/blob/6d334afd277a72a5e6a8afefeaa502de2e718e6f/CONTRIBUTING.md). The launcher, lint and release callers are pinned together to `6d334afd277a72a5e6a8afefeaa502de2e718e6f`. Update the SHA and digest only after reviewing the tooling diff.

Use Python 3.11 or newer. Run `python tools/riseon.py bootstrap`, then install the requirements at the path it returns. The launcher verifies the SHA and digest before execution. A local UPM clone at the exact revision can be selected with `--tooling-root <clone-upm>`. Before accepting CI, verify bootstrap from a fresh copy without a cache and verify the pin's public availability.

```text
python tools/riseon.py check --all --worktree --repository riseongamestudio/Consent
python tools/riseon.py check --all --ref HEAD --repository riseongamestudio/Consent
```

Record behavior and migration in `[Unreleased]`. Check links, dependencies and C# byte conventions (UTF-8 BOM, CRLF, no final newline), and retain existing GUIDs. Review Unity logs with and without Odin on Editor, Android and iOS in a [fresh sandbox](https://github.com/riseongamestudio/upm/blob/6d334afd277a72a5e6a8afefeaa502de2e718e6f/docs/sandbox.md). UI or native changes require the relevant screenshots, interaction evidence, builds or device checks. Lint does not replace those checks.

Releases follow the [release procedure](https://github.com/riseongamestudio/upm/blob/6d334afd277a72a5e6a8afefeaa502de2e718e6f/docs/standards/release.md): commit the code, verify dependency closure, and use dry-run before owner-authorized remote operations. Under the lean gate, hosted CI runs once per required OS on the exact candidate SHA; preserve failed receipts, diagnose them, and rerun only affected steps. The lint workflow reads the repository without secrets. Export-ignore excludes the launcher, workflows and tooling configuration from the archive.
