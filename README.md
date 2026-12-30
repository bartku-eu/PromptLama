<p align="center">
  <img src="assets/images/PromptLama_Logo.png" alt="PromptLama" width="150" />
</p>

<h1 align="center">PromptLama</h1>

<p align="center">
  A minimalist desktop AI chat client for Ollama — local or Ollama Cloud. Conversations, attachments, RAG, folder tools and multiple profiles in one client.
</p>

<p align="center">
  Status: <strong>RC</strong> · Build <strong>261230025</strong> · Windows 10/11 x64 · framework-dependent + self-contained
</p>

<p align="center">
  <a href="README.pl.md">Polski</a>
</p>

## Screenshots

![RetroLama Light — chat](docs/screenshots/retro-light-chat.png)

| Model list | Profiles |
| --- | --- |
| <img src="docs/screenshots/retro-light-models.png" alt="PromptLama model list" width="440" /> | <img src="docs/screenshots/retro-light-profiles.png" alt="Profiles in PromptLama Settings" width="440" /> |

| Model capabilities tooltip | About |
| --- | --- |
| <img src="docs/screenshots/retro-light-capabilities.png" alt="Model capabilities tooltip" width="440" /> | <img src="docs/screenshots/retro-light-about.png" alt="About PromptLama" width="440" /> |

| Welcome screen | ModernLama Dark |
| --- | --- |
| <img src="docs/screenshots/retro-light-welcome.png" alt="PromptLama welcome screen" width="440" /> | <img src="docs/screenshots/modern-dark-chat.png" alt="ModernLama Dark" width="440" /> |

| RetroLama Light | RetroLama Dark |
| --- | --- |
| <img src="docs/screenshots/retro-light-chat.png" alt="RetroLama Light" width="440" /> | <img src="docs/screenshots/retro-dark-chat.png" alt="RetroLama Dark" width="440" /> |

| ModernLama Light | ModernLama Dark |
| --- | --- |
| <img src="docs/screenshots/modern-light-chat.png" alt="ModernLama Light" width="440" /> | <img src="docs/screenshots/modern-dark-chat.png" alt="ModernLama Dark" width="440" /> |

> Screenshots were rendered from the real UI with `Avalonia.Headless` using sample history and a local mock Ollama server.

## Features

- **Ollama chat:** streamed responses, stop generation, automatic conversation titles, regeneration, and message editing/resending.
- **Compact headerless UI:** conversation title and model selector sit in the 36-DIP window title bar; model capabilities appear in a tooltip on hover, with a quick model-list refresh button.
- **Multiple profiles:** local Ollama (default server, custom URL or multiple servers) and **Ollama Cloud** (Bearer API key); profiles can be added, tested, edited, removed and enabled independently.
- **Models:** searchable list with profile labels, cloud icons, favourites and filtering; default model for new chats; history remembers the model and profile.
- **Generation settings:** `num_ctx`, temperature, `top_p`, `top_k`, `seed` and per-model overrides; context usage meter with automatic summarisation/trimming.
- **Thinking, Web Search and Tools:** enabled only when the selected model advertises the capability.
- **Attachments and RAG:** images (Vision models), text files, PDFs with text extraction and OCR. RAG works in folder mode: it searches the selected folder and documents attached in that conversation using embeddings (`/api/embed`) with lexical fallback; outside folder mode attachments are sent to the conversation in full, without RAG.
- **Folder mode:** read, write, edit and delete files in a selected folder with confirmations in restricted mode; AI file creation and a Markdown renderer with syntax highlighting.
- **Prompt queue:** queue prompts while generating, edit/remove entries and pause the queue.
- **NOIR private mode:** the conversation is not saved to history and disappears when the app closes.
- **Themes & languages:** RetroLama and ModernLama, light/dark and system mode; Polish and English interface with JSON-based translation files for adding more languages.
- **Local data and privacy:** conversations and settings stay in local app data. Local mode sends data only to the configured Ollama server; with Ollama Cloud, prompts, responses and attachments are sent to `ollama.com`. No telemetry or ads.
- **History and export:** local history, rename/delete, JSON import/export and conversation export to Markdown or PDF.
- **Settings:** compact sidebar, flat profile list, uniform 36-DIP form controls, and an About panel with links to `bartku.eu` and `github.bartku.eu`.

## Tech stack

| Area | Technology |
| --- | --- |
| Language | C# / .NET 10 |
| UI | Avalonia UI 12.1.4, Fluent Theme, custom controls |
| Editor | AvaloniaEdit 12.0.0, Markdig 1.4.0 |
| PDF and OCR | PdfPig 0.1.12, Docnet.Core 2.6.0, PDFsharp 6.2.0, TesseractOCR 5.5.2 |
| Data | JSON (`System.Text.Json`), atomic writes |
| Tests | xUnit 2.9.2, Microsoft.NET.Test.Sdk 17.11.1, Avalonia.Headless |
| Build | `tools/allocate_build_id.py`, `build-state.json` (`YYMMDDNNN`) |

Ollama communication uses the native HTTP API (`/api/tags`, `/api/show`, `/api/chat`, `/api/embed`). Settings and history are stored in local JSON files; API keys go only to local `settings.json` and are never logged.

## Getting started

Building requires the .NET 10 SDK. Running the RC package requires Windows 10/11 x64: the framework-dependent variant needs the .NET 10 Runtime x64 (`Microsoft.NETCore.App`), while the self-contained variant bundles it. Local use needs Ollama with at least one model; cloud use needs an Ollama Cloud account and API key.

## Releases

### RC Build 261230025 — Windows x64

**Direct downloads:**

- [⬇ Download framework-dependent ZIP](https://github.com/bartku-eu/PromptLama/releases/download/rc-261230025/PromptLama-RC-261230025-windows-x64-framework-dependent.zip) (`PromptLama-RC-261230025-windows-x64-framework-dependent.zip`)
- [⬇ Download self-contained ZIP](https://github.com/bartku-eu/PromptLama/releases/download/rc-261230025/PromptLama-RC-261230025-windows-x64-self-contained.zip) (`PromptLama-RC-261230025-windows-x64-self-contained.zip`)

| Package | Description | Download |
| --- | --- | --- |
| [`PromptLama-RC-261230025-windows-x64-framework-dependent.zip`](https://github.com/bartku-eu/PromptLama/releases/download/rc-261230025/PromptLama-RC-261230025-windows-x64-framework-dependent.zip) | Framework-dependent — requires .NET 10 Runtime x64 (`Microsoft.NETCore.App`). | [⬇ Download ZIP](https://github.com/bartku-eu/PromptLama/releases/download/rc-261230025/PromptLama-RC-261230025-windows-x64-framework-dependent.zip) |
| [`PromptLama-RC-261230025-windows-x64-self-contained.zip`](https://github.com/bartku-eu/PromptLama/releases/download/rc-261230025/PromptLama-RC-261230025-windows-x64-self-contained.zip) | Self-contained — includes the .NET 10 runtime, no .NET installation required. | [⬇ Download ZIP](https://github.com/bartku-eu/PromptLama/releases/download/rc-261230025/PromptLama-RC-261230025-windows-x64-self-contained.zip) |

Release notes and SHA-256 checksums: [GitHub Release rc-261230025](https://github.com/bartku-eu/PromptLama/releases/tag/rc-261230025).

Each ZIP contains `PromptLama.exe` for Windows 10/11 x64 (Release build; extract and run). Built and tested on Linux (39/39 tests, Avalonia.Headless screenshots); real Windows execution is pending owner verification. Linux is not part of this RC package. The repository and releases are public.

## Limitations

- RC Build 261230025 has been built and headless-tested on Linux; real Windows 11 / Surface Go 2 verification is pending. Linux is not part of this RC package. Selected features (Thinking, Web Search, Tools, Vision) depend on model capabilities. Using Ollama Cloud requires trusting `ollama.com` with the API key, prompts and attachments.

## Documentation

[Project.md](Project.md) · [Release.md](Release.md) · [Structure.md](Structure.md) · [Github.md](Github.md) · [Design.md](Design.md) · [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) · [licenses/](licenses/)

## License

MIT — see [LICENSE](LICENSE). Application code is MIT-licensed; third-party libraries and fonts keep their own licenses listed in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

© 2026 Bartosz Kuźduba · [bartku.eu](https://bartku.eu) · [github.bartku.eu](https://github.bartku.eu)
