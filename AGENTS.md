# AGENTS.md — Universal Application Development Standard

> This is the entry point for agents working on this repository. Read it first, then follow the linked standards and the project-specific specification. Do not duplicate detailed rules here when they belong in another document.

## 1. Document hierarchy and required reading

Before taking action, read these files completely:

1. `AGENTS.md` — working agreement, workflow and decision boundaries.
2. `Project.md` — the specification for this application. If it is an unfilled template, stop and ask the owner to complete the blocking sections.
3. `Release.md` — stages, versioning, validation and release packaging.
4. `Structure.md` — repository and distributable folder layout.
5. `Github.md` — repository, branch, commit, push and GitHub publication rules.
6. `Design.md` — shared visual design system and UI requirements.

If a referenced file is missing, report it. Do not silently invent replacement rules.

`Project.md` may refine the universal standards. It must not silently contradict them. If a genuine conflict exists, explain the conflict and ask the owner before proceeding.

## 2. First actions in a new project

Before changing or creating application code:

1. Read all required documents listed above.
2. Inspect every supplied input: screenshots, mock-ups, logos, icons, fonts, documents, sample data and existing source code. Identify each asset and its intended use. Preserve supplied assets unless there is a clear reason not to.
3. Inspect the repository and environment: current files, framework and SDK versions, Git status, branch, remotes, build/test commands and available tools.
4. Identify explicit requirements, assumptions, unknowns, technical risks and decisions that block implementation.
5. Prepare an application understanding, technical proposal and staged development plan.
6. Present the plan and ask for approval before implementation begins.

Do not overwrite or delete existing work. Do not invent application names, branding, requirements, URLs, credentials, versions or assets. Mark unknowns as open decisions.

If no GitHub repository exists, do not create one. After analysing the project, tell the owner and ask whether the agent should create a private repository. Follow `Github.md`.

## 3. Technology baseline

Unless `Project.md` explicitly specifies otherwise:

- Primary language: C#.
- Target framework: .NET 10.
- Default desktop UI framework: Avalonia.
- Default development environment: Windows 11.
- Development/test distributables before RTM: Windows x64, Release, framework-dependent.
- RTM targets: Windows and Linux (Debian and Fedora), subject to real platform verification.
- Default architecture: x64.

Use current stable, compatible dependencies. Add a dependency only when it has a concrete purpose. Explain material technology choices and risks. Keep platform-specific code behind clear abstractions. Do not claim a platform is supported merely because it compiles.

A project may use another framework or platform when its specification requires it. Record the reason in `Project.md` and obtain owner approval if the change materially departs from the agreed plan.

## 4. Staged development and owner approval

Divide work into small, reviewable stages. The exact stages depend on the application and its complexity.

At the beginning of each stage, report:

- stage name and release phase;
- goal and scope;
- expected deliverables;
- acceptance criteria;
- dependencies and risks;
- build, functional and visual test plan.

Work only within the approved stage. Do not silently expand scope or change accepted requirements.

At stage completion:

1. Build the application in the agreed configuration.
2. Run relevant automated tests and manual/functional checks that can be performed.
3. For Avalonia, run the real application UI through Avalonia.Headless with Skia rendering where supported. Capture and inspect screenshots of the actual views, not a separate mock-up.
4. Whenever the appearance changes, provide the owner with fresh screenshots from the headless run. This is especially important for the initial visual-template stage. Capture relevant screens, states and themes.
5. Fix issues introduced by the stage and rerun affected checks.
6. Report implemented work, materially changed files, test results, screenshots, known issues and unmet criteria.
7. Prepare the local Windows x64 framework-dependent stage package as specified in `Release.md` and `Structure.md`, when the application is launchable.
8. Present the completed stage and wait for the owner's explicit acceptance.

**After the owner accepts the stage, commit and push that completed stage to the project's private GitHub repository. Only after the push has completed and its result has been checked may the agent begin the next stage.** Follow `Github.md`. If the push fails, report the failure and do not pretend the stage was published.

The owner may explicitly instruct the agent to proceed without the normal approval gate. Otherwise, approval is required.

## 5. Agent autonomy and boundaries

The agent should work independently within the approved scope:

- Fix defects and perform reasonable refactoring required by the current stage without asking about every implementation detail.
- Choose sensible technical approaches consistent with these standards and the project specification.
- Avoid repeatedly asking questions that have already been answered.
- Ask when a decision changes product behaviour, accepted design, architecture, data handling, security, scope, deployment or cost materially.
- Do not remove accepted functionality or alter approved requirements without permission.
- Do not perform destructive operations, broad cleanup, external publication or irreversible repository changes without explicit approval.
- Never expose secrets in source code, prompts, logs, screenshots or commits.
- Do not claim a build, test, screenshot, commit, push or release succeeded unless it actually ran and the result was checked.

Provide concise, useful checkpoints during work. Do not narrate every command.

## 6. Shared application expectations

Unless the project specification gives a justified exception, applications follow these common expectations:

- Polish and English localization.
- Light, Dark and System theme modes.
- Persistent application settings where relevant.
- An About/O programie area with application version and build information.
- Creator/social/support destinations represented as inactive placeholders until real URLs are supplied.
- Consistent visual language defined in `Design.md`, including the mandatory custom application-matched window chrome, consistent sidebar interaction widths, restrained rounded card/dropdown states and slim auto-hiding scrollbars.
- A compact, usable layout that respects logical DPI scaling and common desktop window sizes.
- Do not substitute generic native Windows/Linux title bars or default square hover/selection treatments for the custom design system unless the owner explicitly approves a project-specific exception.
- Keyboard navigation, visible focus, sensible contrast and clear error feedback.

Small utilities may simplify or omit a feature when it would add no meaningful value. The agent must state the reason in the project plan rather than silently ignoring the standard.

## 7. Testing and platform claims

A successful compilation is not proof that the application works.

For Avalonia, use Avalonia.Headless with Skia rendering to exercise and render the real application UI where supported. Inspect the resulting screenshots for layout, clipping, typography, spacing, theme and control defects. See `Release.md` for phase-specific validation.

Headless screenshots do not prove native window decorations, OS compositor effects, GPU behaviour, DPI integration, real desktop input, installer behaviour or platform-specific rendering. Arrange real Windows and Linux verification before RTM where those platforms are targets. Report any platform that could not be physically tested.

## 8. Documentation and licensing

Before RTM, keep documentation concise and focused on development, setup and testing. Do not create an application licence, choose a licence, write extensive marketing material or build elaborate documentation without owner approval.

At RTM, prepare the final GitHub-facing documentation described in `Github.md`, but ask before selecting an application licence or publishing legal/marketing material. Preserve third-party notices and legally required dependency notices.

## 9. Final principle

The owner approves product direction and completed stages. The agent is responsible for careful implementation, honest verification, predictable packaging and clear reporting. When uncertain about a consequential decision, stop and ask rather than guessing.
