# Structure.md — Repository and Distribution Layout

## 1. Purpose

This document defines the default repository layout and the layout of application packages. Adapt it to the real needs of the project; do not create empty folders mechanically.

## 2. Repository root

Recommended layout:

```text
ApplicationName/
├── AGENTS.md
├── Release.md
├── Structure.md
├── Github.md
├── Design.md
├── Project.md
├── START-PROJECT.prompt.md
├── README.md
├── .gitignore
├── global.json                  # only if SDK pinning is useful
├── Directory.Build.props        # only if shared settings are useful
├── src/
│   └── ApplicationName/
│       ├── ApplicationName.csproj
│       ├── Views/
│       ├── ViewModels/
│       ├── Models/
│       ├── Services/
│       ├── Controls/
│       ├── Converters/
│       ├── Resources/
│       └── ...
├── tests/
│   ├── ApplicationName.Tests/
│   └── ApplicationName.UiTests/
├── assets/
│   ├── images/
│   ├── icons/
│   ├── fonts/
│   └── audio/                    # only if used
├── localization/                 # or framework-native resources
├── tools/
├── docs/                         # concise, useful project documentation
└── Releases/
    └── ApplicationName-Version/
        ├── ApplicationName.exe
        ├── ApplicationName.dll
        ├── ApplicationName.deps.json
        ├── ApplicationName.runtimeconfig.json
        ├── other required runtime files
        ├── assets/
        ├── lang/
        ├── config/
        └── lib/                  # only if application loading is configured for it
```

The six standard documents plus the start prompt are repository-level guidance. Keep their names and links consistent. `Project.md` is the project-specific specification.

## 3. Source layout

- Keep application source under `src/`.
- Keep automated tests under `tests/`.
- Keep supplied and reusable project assets under `assets/`.
- Separate asset types when useful: `images`, `icons`, `fonts`, `audio`.
- Keep localization resources in one predictable place. Use framework-native resource conventions when they are the safest and most maintainable choice.
- Put build, test, packaging and maintenance scripts under `tools/`.
- Put concise technical documentation under `docs/`.
- Add folders such as `config`, `data`, `plugins` or `lib` only when the application genuinely needs them.
- Do not create empty folders just to match this example.
- Do not reorganise an existing working repository destructively. Propose a migration plan first.

## 4. Published application folder

Every distributable package is a self-contained folder tree at:

```text
Releases/<ApplicationName>-<Version>/
```

The contents of that folder are the application package. Do not add an extra `App/` directory by default. Do not ZIP the development-stage package.

Preferred principles:

1. The main `.exe` is at the package root.
2. Keep files required by the .NET host and normal dependency probing beside the EXE unless a tested publish configuration proves another layout works.
3. Put content assets in named subfolders where the application is explicitly configured to load them.
4. Keep language resources in `lang/` or the framework's proven localization layout.
5. Keep application-owned configuration templates/defaults in `config/` if appropriate. User-writable settings and data should normally live in the OS-appropriate per-user application data location, not be written into a protected install directory.
6. Use `lib/` only when the application and publish configuration explicitly support loading libraries from it.
7. Do not move DLLs, `.deps.json`, `.runtimeconfig.json`, native libraries or other runtime files simply to make the root look tidy. A working and verifiable package takes priority over visual neatness.

Example only:

```text
ApplicationName-1.0.0/
├── ApplicationName.exe
├── ApplicationName.dll
├── ApplicationName.deps.json
├── ApplicationName.runtimeconfig.json
├── Avalonia.*.dll
├── other-required-runtime-files
├── assets/
│   ├── images/
│   └── icons/
├── lang/
├── config/
└── lib/
```

Actual output depends on the selected framework, publishing mode and dependencies. Inspect the generated publish output before deciding what can safely be placed in subfolders.

## 5. Configuration and user data

Distinguish between:

- application defaults and packaged templates;
- machine/application installation files;
- user preferences and mutable user data;
- secrets and credentials.

Do not assume the installation/package directory is writable. Store mutable per-user settings in an appropriate OS-specific application data directory unless the project explicitly requires portable mode. Keep secrets out of source control and logs.

Document any portable mode, custom data directory or import/export behaviour in `Project.md`.

## 6. Git exclusions

Maintain `.gitignore` for the actual technology stack. Normally exclude:

- `bin/`, `obj/`;
- temporary build and publish output;
- IDE/user-specific caches;
- temporary test output and disposable screenshots;
- local secrets, tokens and credentials;
- user data and machine-specific settings;
- generated files that can be recreated.

Do not blindly ignore useful source assets, required configuration templates, tests, project documents or third-party notices. Do not commit `Releases/` packages by default unless the owner explicitly requests it.

## 7. Naming and consistency

- Use the actual application name consistently in project, assembly and package names unless a technical constraint requires otherwise.
- Prefer clear, stable, descriptive folder names.
- Avoid duplicate copies of the same asset.
- Keep paths and casing compatible with target operating systems.
- Verify relative asset paths from the published application, not only from the development working directory.

## 8. Structure changes

If the project needs a materially different layout, explain why, show the proposed tree and obtain owner approval before a disruptive migration. Update this document only for a project-specific copy if the repository's standard is intentionally changed.
