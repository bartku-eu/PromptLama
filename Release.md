# Release.md — Development Phases, Versioning and Releases

## 1. Purpose

This document defines the application lifecycle, version progression, stage acceptance, development packages, RC test packages and final RTM distribution.

The release folder layout is defined in `Structure.md`. Git and GitHub operations are defined in `Github.md`.

The owner chooses the target platforms and package formats for RC and RTM. The agent must ask at the appropriate stage; it must not silently build or publish a larger or smaller release scope than the owner selected.

## 2. Release phases

Use the following lifecycle. A project may have multiple stages within a phase.

| Phase | Meaning | Typical state |
|---|---|---|
| Pre-Alpha | Initial visual template and application shell | UI foundation, navigation, shared controls and themes are being established |
| Alpha | Initial functional application | Main workflows exist but features and behaviour may still be incomplete |
| Beta | Functionally broad and stabilising application | Main features are implemented; integration, reliability and regression work are underway |
| RC (Release Candidate) | Candidate for production testing | Feature scope is frozen; production-like testing, polish and release checks are underway |
| RTM | Final approved production release | Owner has accepted the final product and selected production packages have been prepared |

The owner may approve a different phase assignment when the actual project scope justifies it. Do not label a build RC or RTM merely because it compiles.

## 3. Versioning

Use semantic versioning with a pre-release identifier before RTM.

- The first RTM release is `1.0.0` (displayed as version `1.0` if the UI uses a shorter format).
- Pre-RTM versions progress towards `1.0.0`.
- Use phase identifiers: `pre-alpha`, `alpha`, `beta`, and `rc`.
- Add a monotonically increasing pre-release/build counter so every accepted stage package has a unique, traceable version.

Recommended examples:

- `0.1.0-pre-alpha.1` — first visual-template stage.
- `0.2.0-alpha.1` — first initial-functional stage.
- `0.5.0-beta.1` — stabilisation stage.
- `0.9.0-rc.1` — first production-test candidate.
- `1.0.0` — RTM.

These are examples, not mandatory fixed phase numbers. The agent must maintain a consistent progression for the specific project. Increment the pre-release counter for each new accepted stage build within a phase. When moving to a new phase, update the phase identifier and choose the next sensible version without moving backwards.

Do not invent or reset an existing project's version. Inspect the current version source (project properties, shared build properties, assembly metadata or established version file) and continue it. Keep one authoritative version source wherever practical.

A stage may produce several local test builds while fixes are being made. Those builds must be identifiable, but do not create a new accepted-stage version for every trivial rebuild. The stage's final accepted package receives the stage version.

## 4. Stage completion and approval

A stage is complete only when:

- its agreed scope is implemented;
- acceptance criteria have been checked;
- relevant builds and tests have run;
- UI changes have fresh Avalonia.Headless screenshots, inspected by the agent and presented to the owner;
- known limitations and failed/unavailable checks are reported;
- the local package has been prepared when the application is launchable.

The agent presents the result and waits for explicit owner acceptance. After acceptance, it commits and pushes the stage as defined in `Github.md`. Only then may it start the next stage.

## 5. Development-stage package

For every completed, launchable development stage before RC, prepare a local Windows x64 Release, framework-dependent package.

Requirements:

- Windows 11 development environment.
- Windows x64.
- Release configuration.
- Framework-dependent; do not bundle the .NET runtime before RTM.
- No ZIP archive.
- Place the package under `Releases/<ApplicationName>-<Version>/`.
- The complete contents of that folder must follow the distributable layout in `Structure.md`.
- Do not create a separate `App/` wrapper unless `Structure.md` or a project-specific approved decision explicitly requires one.
- Keep the EXE and files required for normal .NET dependency probing in working locations. Do not move DLLs or runtime files merely to make the folder look cleaner.
- Create a Windows shortcut only if it is part of the agreed package convention or requested by the project. If created, verify it is a real `.lnk` with a correct target and working directory.

Validate that the EXE and required runtime files exist, the package is framework-dependent, and the application launches where possible. State the exact package path, version, architecture, deployment mode, runtime prerequisite and test results. Never claim launch verification if it was not performed.

Do not upload these local stage packages to GitHub Releases unless the owner explicitly asks.

## 6. Phase-specific expectations

### Pre-Alpha — visual foundation

Focus:

- window shell and title bar;
- navigation foundation;
- typography, spacing, colours and shared controls;
- Light, Dark and System themes;
- representative screens and responsive behaviour.

Required visual evidence:

- Avalonia.Headless screenshots of the real application UI;
- screenshots of important initial views and theme variants;
- explicit report of any headless limitations.

This phase is especially important for owner review of the shared visual direction. Do not proceed to substantial feature implementation until the stage is accepted.

### Alpha — initial functionality

Focus:

- core application architecture;
- essential workflows;
- first usable feature set;
- initial persistence and error handling where needed.

Test core happy paths and important failure/empty states. Clearly identify incomplete functionality.

### Beta — stabilisation

Focus:

- remaining planned features;
- integration between modules;
- persistence, settings and localization;
- error handling, accessibility and performance;
- regression testing.

Avoid introducing unnecessary new scope. Fix defects and verify the whole application more broadly.

### RC — production testing candidate

Focus:

- feature completeness and scope freeze;
- production-like use and owner testing;
- regression, usability, performance and reliability;
- localization and theme verification;
- platform/package checks;
- release documentation preparation.

An RC is a candidate, not an automatic final release. Critical or high-impact defects must be resolved and retested. Additional RC builds may be issued with incremented identifiers.

#### 6.1 RC platform selection

When entering the RC phase, the agent must ask the owner which test package set to prepare. Present these choices:

1. **Windows only** — Windows x64, framework-dependent and self-contained.
2. **Debian only** — Debian x64, framework-dependent and self-contained.
3. **Fedora only** — Fedora x64, framework-dependent and self-contained.
4. **Flatpak only** — Flatpak test package.
5. **Full Linux** — Debian and Fedora (framework-dependent and self-contained variants) plus Flatpak.
6. **Full set** — Windows x64 (framework-dependent and self-contained) plus the full Linux set above.

Do not assume that every RC must include every platform. Build only the option selected by the owner. If a selected target cannot be built or tested in the available environment, explain the limitation and do not silently substitute another target.

RC packages are test deliverables in folders. Do not create ZIP archives for RC by default.

### RTM — final release

RTM requires explicit owner approval.

Before preparing RTM, the agent must ask the owner to select the release scope:

- **Windows only**;
- **Linux only**;
- **Full set** (Windows and Linux).

This selection controls which platform releases are prepared for this RTM. The owner may release one platform publicly while continuing to test another platform; the later platform can receive its own separately prepared and approved RTM release. Do not hold back a selected platform merely because another platform is not ready, and do not imply that an unselected platform has been released.

If Linux is selected, ask which Linux package scope to prepare:

1. **Flatpak only** — the default and recommended option because of its broad distribution potential.
2. **Debian only** — `.deb`.
3. **Fedora only** — `.rpm`.
4. **Full Linux** — `.deb`, `.rpm` and Flatpak.

If Windows is selected, ask which Windows installer format to create:

1. `.exe` installer;
2. `.msi` installer;
3. both `.exe` and `.msi`.

The installer should remain simple and basic. Do not add unnecessary screens, bundled offers, telemetry, launchers or unrelated components.

In addition to the selected installers, prepare portable packages for the selected platform(s):

- Windows x64 portable;
- Linux x64 portable for the selected Linux target scope.

Portable packages should default to self-contained deployment so the user does not need to install the .NET runtime separately. Package each portable distribution as a `.zip` archive. Clearly label the operating system, architecture, version and deployment mode. Do not treat a portable ZIP as an installer.

Before RTM:

1. Confirm all agreed features and acceptance criteria are complete.
2. Run the full available test suite and regression checks.
3. Run and inspect the headless UI screenshot suite.
4. Verify startup, shutdown, settings persistence, localization, themes, About information and error handling.
5. Verify the selected target platforms in suitable environments where available. Clearly identify unverified environments.
6. Build the installer formats selected by the owner.
7. Build self-contained portable ZIP packages for the selected platform scope.
8. Verify each package in an appropriate clean target environment where possible.
9. Prepare final release notes, prerequisites and known issues.
10. Prepare the final GitHub presentation and release assets following `Github.md`.
11. Obtain the owner's explicit approval before publishing the GitHub Release or changing repository visibility.

RTM is version `1.0.0` unless the owner explicitly approves another initial production version.

## 7. Installer behaviour and RTM package validation

Use a consistent, simple installation experience across applications and supported installer formats. Where the platform supports the relevant behaviour, installers should provide:

- installation to a user-selected destination folder;
- a Start menu entry on Windows;
- an optional desktop shortcut on Windows;
- a proper uninstall mechanism;
- preservation of the user's settings and data when the application is uninstalled;
- the ability to install a newer version over an existing installation to update the application.

Do not remove user settings or data as part of normal uninstallation. If an installer or platform cannot provide one of these behaviours in the expected way, document the platform-specific limitation rather than silently changing the policy.

For every RTM installer and portable variant, verify and report:

- application version and build;
- operating system and architecture;
- package format and deployment mode;
- package contents and expected executable/launcher;
- runtime and native system prerequisites;
- installation, update and uninstall behaviour where applicable;
- whether user settings/data are preserved on uninstall;
- successful launch result, if tested;
- test environment and any limitations.

For Linux, document genuine system package/runtime prerequisites concisely. Do not claim Debian/Fedora support based solely on a successful build. Flatpak packaging and runtime requirements must be verified for the actual Flatpak artifact.

## 8. Cleanup

Clean conservatively.

- Remove only regenerable temporary files and stale outputs that are not needed for active work.
- Preserve source, assets, configuration, tests, useful screenshots, user data and required third-party notices.
- Keep the latest useful local test package(s).
- Never delete the current package under test.
- Do not delete global SDKs, NuGet caches or files outside the current repository as routine cleanup.
- Use a preview/dry-run for broad cleanup and report destructive scope before execution.
- After RTM, remove obsolete build intermediates and temporary test outputs only when safe; preserve final RTM installers, portable ZIP packages and any prior releases the owner wants retained.

## 9. Release report

Every completed stage report must include:

- phase and version;
- selected target platforms and package formats, where applicable;
- summary of implemented work;
- acceptance criteria and their status;
- build and test results;
- screenshots generated and inspected, when applicable;
- known issues and unverified behaviour;
- local package paths and prerequisites, or why packaging was not possible;
- Git status and whether owner acceptance is pending.

Do not mark a stage accepted on the owner's behalf.
