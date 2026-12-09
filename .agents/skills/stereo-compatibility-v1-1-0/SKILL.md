---
name: stereo-compatibility-v1-1-0
description: Use for version 1.1.0 environment setup, dependency recovery, and build compatibility work on the stereo reconstruction repository's legacy Windows Forms applications.
---

# Stereo reconstruction compatibility for 1.1.0

Read the repository's `AGENTS.md` and `docs/known-issues.md`. Use the immutable `v1.0.0` archive tag as the historical reference. Reserve mathematical corrections, algorithm modernization, architectural changes, and AI integration for version 2.0.0.

1. Identify the affected solution. The C# automatic application uses `legacy/automatic/WindowsFormsApplication7.sln`. The VB.NET semi-automatic application uses `legacy/semi-automatic/WindowsApplication18.sln`. Inspect its project references, target framework, platform, and build configuration before choosing a fix.
2. Capture the failing build or launch step and its diagnostic when possible. Prefer recovering the referenced dependency version or matching the original environment. If a substitution or project setting change is necessary, record the original value, replacement, and reason. Preserve reconstruction formulas, parameters, and algorithm source.
3. Build each affected solution in the intended Windows environment. Record the toolchain, platform, configuration, and outcome. When inputs and a working baseline are available, exercise the affected reconstruction path with identical inputs and settings and compare outputs. Report build, launch, and output comparison results separately, including any checks that could not run.
4. Review the diff against the starting state and check algorithm files against the archive. Verify that generated build outputs are excluded. Record discovered issues in `docs/known-issues.md`. Keep original findings in `docs/original-results.md` intact and identify any reproduced or newly obtained measurements by their origin.
5. Summarize modified files and remaining limitations. Follow the authorization and commit rules in `AGENTS.md`.
