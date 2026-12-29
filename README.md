<p align="center">
  <img src="assets/images/PromptLama_Logo.png" alt="PromptLama" width="150" />
</p>

<h1 align="center">PromptLama</h1>

<p align="center">
  A minimalist desktop AI chat client for Ollama — local or Ollama Cloud. Conversations, attachments, RAG, folder tools and multiple profiles in one client.
</p>

<p align="center">
  Status: <strong>Beta</strong> — preparing for RC and RTM · Build <strong>261229002</strong> · Windows 10/11 x64 + Linux x64
</p>

<p align="center">
  <a href="README.pl.md">Polski</a>
</p>

## Screenshots

![RetroLama Light — chat](docs/screenshots/retro-light-chat.png)

| Model list | Profiles |
| --- | --- |
| <img src="docs/screenshots/retro-light-models.png" alt="PromptLama model list" width="440" /> | <img src="docs/screenshots/retro-light-profiles.png" alt="Profiles in PromptLama Settings" width="440" /> |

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
- **Multiple profiles:** local Ollama (default server, custom URL or multiple servers) and **Ollama Cloud** (Bearer API key); profiles can be added, tested, edited, removed and enabled independently.
- **Models:** searchable list with profile labels, cloud icons, favourites and filtering; default model for new chats; history remembers the model and profile.
- **Generation settings:** `num_ctx`, temperature, `top_p`, `top_k`, `seed` and per-model overrides; context usage meter with automatic summarisation/trimming.
- **Thinking, Web Search and Tools:** enabled only when the selected model advertises the capability.
- **Attachments and RAG:** images (Vision models), text files, PDFs with text extraction and OCR. RAG works in folder mode: it searches the selected folder and documents attached in that conversation using embeddings (`/api/embed`) with lexical fallback; outside folder mode attachments are sent to the conversation in full, without RAG.
- **Folder mode:** read, write, edit and delete files in a selected folder with confirmations in restricted mode; AI file creation and a Markdown renderer with syntax highlighting.
- **Prompt queue:** queue prompts while generating, edit/remove entries and pause the queue.
- **NOIR private mode:** the conversation is not saved to history and disappears when the app closes.
- **Themes:** RetroLama and ModernLama, light/dark and system mode; Polish UI.
- **History and export:** local history, rename/delete, JSON import/export and conversation export to Markdown or PDF.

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

Requires the .NET 10 SDK and Windows 10/11 x64 or Linux x64. Local use needs Ollama with at least one model; cloud use needs an Ollama Cloud account and API key.

```bash
python3 tools/allocate_build_id.py --phase Beta
dotnet build PromptLama.sln -c Release -p:BuildId=<ID> -p:BuildPhase=Beta
dotnet test tests/PromptLama.Tests/PromptLama.Tests.csproj -c Release --no-build -p:BuildId=<ID> -p:BuildPhase=Beta
```

```powershell
pwsh ./tools/build.ps1 -Configuration Release -Phase Beta
# output: artifacts/PromptLama-Beta-<BuildID>/ (never Releases/)
```

App data: `%LOCALAPPDATA%\PromptLama` (Windows) or `~/.local/share/PromptLama` (Linux). In Settings → Profiles choose **Local Ollama** or **Ollama Cloud**, save the profile and select a model in the chat header. Local mode sends data only to the configured Ollama server; with Ollama Cloud enabled, prompts, responses and RAG document fragments are sent to `ollama.com`. The app contains no telemetry or ads.

## Limitations

- Windows 11 / Surface Go 2 verification and the full RC cycle are still open. Selected features (Thinking, Web Search, Tools, Vision) depend on model capabilities. Using Ollama Cloud requires trusting `ollama.com` with the API key.

## Documentation

[Project.md](Project.md) · [Release.md](Release.md) · [Structure.md](Structure.md) · [Github.md](Github.md) · [Design.md](Design.md) · [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) · [licenses/](licenses/)

## License

MIT — see [LICENSE](LICENSE). Application code is MIT-licensed; third-party libraries and fonts keep their own licenses listed in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

© 2026 Bartosz Kuźduba · [github.com/bartku-eu](https://github.com/bartku-eu)
