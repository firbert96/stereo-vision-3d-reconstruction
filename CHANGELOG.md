# AGENTS.md

## Project Overview

This repository contains the original 2018 undergraduate thesis implementation for stereo vision-based 3D object reconstruction.

The project includes two legacy Windows Forms applications:

- `legacy/automatic/`: C# automatic reconstruction application.
- `legacy/semi-automatic/`: Visual Basic .NET semi-automatic reconstruction application.

## Version Policy

### Version 1.0.0

Version 1.0.0 is a historical research archive.

The original source code, mathematical formulas, algorithms, project configurations, and reported experimental results must be preserved.

### Version 1.1.0

Version 1.1.0 is reserved for environment and dependency compatibility improvements.

Algorithmic behavior must remain as close as possible to the original implementation.

### Version 2.0.0

Version 2.0.0 is reserved for mathematical corrections, algorithm modernization, architectural improvements, and AI integration.

## Rules for Version 1.0.0

### Allowed Changes

- Add or improve repository documentation.
- Add Git configuration files.
- Document known bugs and limitations.
- Organize the original applications into repository directories.
- Remove generated build artifacts from version control.
- Add research citation metadata.
- Add documentation for original experimental results.

### Prohibited Changes

- Modify original algorithm implementations.
- Correct mathematical formulas.
- Change original algorithm parameters.
- Upgrade target frameworks.
- Upgrade dependency versions.
- Refactor application source code.
- Modify experimental results.
- Automatically repair compilation errors.
- Replace original reconstruction methods.
- Introduce AI-based algorithms.

## Research Integrity

Never fabricate experimental results.

Clearly distinguish original findings, reproduced results, and newly obtained results.

Do not silently correct historical implementation errors.

Document any discovered issue in `docs/known-issues.md`.

## Dependency Management

Do not restore, replace, or upgrade dependencies during the preparation of version 1.0.0.

Dependency recovery belongs to version 1.1.0.

## Git Workflow

Use Conventional Commits.

Keep commits focused on a single purpose.

Do not automatically commit, push, publish releases, or create tags without explicit authorization.

Never rewrite the original archive tag.

## Validation

Before completing a task:

1. Confirm that original algorithm source files remain unchanged.
2. Confirm that generated artifacts are excluded.
3. Check that documentation accurately represents the original research.
4. Report any limitations or unverified assumptions.
5. Provide a summary of modified files.