# CorelMate Agent Instructions

## Project

CorelMate is a Windows-first CorelDRAW productivity addon targeting CorelDRAW Graphics Suite 2026/v27 (and compatible v19–v28 suites). It provides three native right-side WPF Dockers (`IDCard`, `Hindi`, `Fonts`) and native navbar modal workflows (`Curves`, `Export`, `Color`) powered by `CorelMate.gms` and `CorelMate.Dialogs.exe`.

## Source Of Truth

Use this order when information conflicts: current implementation, explicit user request, this file, current configuration, `.agent-memory/`, existing project documentation, then assumptions. The existing `.agents/` directory contains detailed CorelDRAW research and project history; consult it for host-specific context. The `.agent-memory/` directory is the persistent agent operating system created by this bootstrap.

Before meaningful work, read this file and the relevant `.agent-memory` files, then inspect the actual code path. Do not reread the entire repository when targeted inspection is sufficient.

## Repository Map

- `src/CorelMate.Core`: host-independent workspace patcher, ID Card template analyzer, ProPanel/PrintFlow/SystemOne models & URL validators, `.cdr` ZIP font inspector, Google Fonts parser, and VBA/WPF modal protocol.
- `src/CorelMate.HindiConverter`: offline Hindi encoding converter (`Unicode`, `DevLys 010`, `Shree Dev 0714`, `Shree Lipi`, `Kruti Dev 010`) and `English ↔ Hindi` phonetic/Hinglish engine.
- `src/CorelMate.UI`: right-side WPF Dockers (`IdCardDockerPanel`, `HindiDockerPanel`, `FontsDockerPanel`), late-bound COM bridge (`CorelDrawDockerBridge`), DPAPI secret store (`ApiSecretStore`), HTTP API clients, and Google Fonts installer targeting `.NET Framework 4.8`.
- `src/CorelMate.Dialogs`: standalone WPF modal runner (`ActionModalWindow`, `ResultModalWindow`, `HindiConverterWindow`) launched by `CorelMate.gms` macros.
- `tests/CorelMate.Tests`: dependency-free `.NET 10` executable test suite.
- `scripts`: developer installation (`Install-Dev.ps1`), uninstallation (`Uninstall-Dev.ps1`), and optional local Decision AI runner (`Start-DecisionAI.ps1`).
- `assets/brand`: canonical project logo and future brand assets.
- `assets/gms` & `assets/vba`: `CorelMate.gms`, `GlobalMacros.gms`, and `CorelMate.bas` VBA workflows.
- `docs`: API and feature documentation (`HINDI_CONVERTER.md`, `PRINTFLOW_API.md`, `PROPANEL_API.md`, `SYSTEMONE_AI.md`).
- `.agents`: existing CorelDRAW/project documentation.
- `.agent-memory`: persistent agent audit, decisions, risks, and task history.

Important files include `CorelMate.sln`, `Directory.Build.props`, `README.md`, `src/CorelMate.Core/CorelWorkspacePatcher.cs`, `src/CorelMate.UI/CorelDrawDockerBridge.cs`, and `assets/vba/CorelMate.bas`.

## How It Works

`scripts/Install-Dev.ps1` builds the solution, deploys `CorelMate.gms`, `CorelMate.UI.dll`, `CorelMate.Dialogs.exe`, and `UserDraw.xslt` to CorelDRAW user AppData, patches `_default.cdws` via `CorelWorkspacePatcher`, and registers the three Dockers when CorelDRAW is running. The Dockers interact with the active CorelDRAW session via late-bound `dynamic` COM in `CorelDrawDockerBridge`, while navbar modal commands (`Curves`, `Export`, `Color`) execute through `CorelMate.gms` + `CorelMate.Dialogs.exe`.

CorelDRAW 2026/v27.1 was verified to host a public parameterless WPF `UserControl`. WinForms controls failed during `ShowDocker`, so do not switch UI technology without a new real-host test and an ADR update.

## Commands

```powershell
dotnet build .\CorelMate.sln -c Release
dotnet run --project .\tests\CorelMate.Tests\CorelMate.Tests.csproj -c Release
powershell -ExecutionPolicy Bypass -File .\scripts\Install-Dev.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\Uninstall-Dev.ps1
```

Host integration requires CorelDRAW and cannot be replaced by unit tests.

## Conventions

- C# uses file-scoped namespaces, explicit framework imports, nullable reference types, and warnings as errors from `Directory.Build.props`.
- Pure modules target `netstandard2.0`; UI/Dialogs target `net48`.
- PowerShell scripts are used for developer host automation.
- Tests are executable smoke/unit tests with explicit assertions; do not claim CorelDRAW behavior from them.
- Keep CorelDRAW COM access in `CorelDrawDockerBridge` / `CorelDrawTextBridge` on the UI context; pure modules (`CorelMate.Core`, `CorelMate.HindiConverter`) must not reference CorelDRAW or UI.
- Do not add dependencies or invent formatting conventions without recording the reason.
- Use `assets/brand/corelmate-logo.png` as the canonical logo path in repository documentation; do not duplicate or rename it casually.

## Safety And Security

Never commit API keys, credentials, tokens, generated secrets, or machine-specific secret files. Encrypt any locally persisted API keys with Windows DPAPI (`ApiSecretStore`) and enforce TLS 1.2 + HTTPS for non-loopback endpoints carrying credentials. Do not add telemetry or background polling to the Docker. Keep CorelDRAW COM access on the host/UI context and do not move document operations to arbitrary background threads. Treat user artwork and API payloads as sensitive.

## Change Workflow: Mandatory GitHub PR Rule

This repository is hosted at `https://github.com/logicbyroshan/CorelMate.git`. **Never make a change directly on `main`.** Every change, including documentation or configuration changes, must follow this workflow:

1. Start from an up-to-date `main`.
2. Create a descriptive `feature/...`, `fix/...`, `bug/...`, `refactor/...`, `docs/...`, or `chore/...` branch.
3. Make the smallest focused change and update relevant memory/changelog files.
4. Build and run focused tests.
5. Commit with a meaningful conventional prefix such as `feat:`, `fix:`, `docs:`, `test:`, or `chore:`.
6. Push the branch to `origin` with upstream tracking.
7. Use `gh pr create` to open a PR; include summary and verification details.
8. Wait for required checks/review, then use `gh pr merge` or the GitHub PR UI to merge the PR. Do not push to `main` as a substitute.
9. Update local `main` only after the PR is merged, then delete the merged branch when appropriate.

Before pushing, inspect `git status`, the diff, secrets, branch name, and remote. Never force-push shared branches, rewrite another contributor's work, or merge a PR with failing required checks. If authentication, repository permissions, required checks, or merge conflicts block the workflow, report the blocker instead of bypassing the rule.

## Implementation Rules

- Read relevant memory and existing code before edits.
- Make the smallest safe change; do not refactor unrelated code.
- Never invent CorelDRAW APIs, registration keys, or packaging behavior.
- Preserve the modular host boundary and document significant architectural decisions.
- Do not implement badge generation, curves, AI, installer, licensing, or automatic addon startup without an explicit task.
- For bugs discovered during audits, record them in `.agent-memory/KNOWN_ISSUES.md`; do not opportunistically fix them.
- Test first at the narrowest useful level, then build the solution when the change is cross-project.
- Mark CorelDRAW-specific behavior unverified unless it was exercised against the installed host.

## Documentation Rules

For meaningful work, update the relevant `.agent-memory` files, append concise task history, and update the existing root `CHANGELOG.md` through the mandatory PR workflow. Do not rewrite historical entries. Keep `CURRENT_STATE.md`, architecture, decisions, known issues, and changelog consistent. Never store secrets in memory. Keep public project documentation, contribution guidance, security policy, license, and branding assets synchronized.