<p align="center">
  <img src="assets/images/PromptLama_Logo.png" alt="PromptLama" width="150" />
</p>

<h1 align="center">PromptLama</h1>

<p align="center">
  <strong>PL:</strong> Minimalistyczny desktopowy czat z modelami AI przez Ollama — lokalnie lub w Ollama Cloud. Rozmowy, załączniki, RAG, narzędzia folderowe i wiele profili w jednym kliencie.<br />
  <strong>EN:</strong> A minimalist desktop AI chat client for Ollama — local or Ollama Cloud. Conversations, attachments, RAG, folder tools and multiple profiles in one client.
</p>

<p align="center">
  Status: <strong>Beta</strong> — przygotowania do RC i RTM · Build <strong>261227014</strong> · Windows 10/11 x64 + Linux x64
</p>

## Zrzuty ekranu / Screenshots

![RetroLama Light — rozmowa / chat](docs/screenshots/retro-light-chat.png)

| Lista modeli / Model list | Profile / Profiles |
| --- | --- |
| <img src="docs/screenshots/retro-light-models.png" alt="Lista modeli PromptLama" width="440" /> | <img src="docs/screenshots/retro-light-profiles.png" alt="Profile w Ustawieniach PromptLama" width="440" /> |

| Ekran startowy / Welcome screen | ModernLama Dark |
| --- | --- |
| <img src="docs/screenshots/retro-light-welcome.png" alt="Ekran startowy PromptLama" width="440" /> | <img src="docs/screenshots/modern-dark-chat.png" alt="ModernLama Dark" width="440" /> |

| RetroLama Light | RetroLama Dark |
| --- | --- |
| <img src="docs/screenshots/retro-light-chat.png" alt="RetroLama Light" width="440" /> | <img src="docs/screenshots/retro-dark-chat.png" alt="RetroLama Dark" width="440" /> |

| ModernLama Light | ModernLama Dark |
| --- | --- |
| <img src="docs/screenshots/modern-light-chat.png" alt="ModernLama Light" width="440" /> | <img src="docs/screenshots/modern-dark-chat.png" alt="ModernLama Dark" width="440" /> |

> Zrzuty zostały wyrenderowane z rzeczywistego interfejsu przez `Avalonia.Headless` z przykładową historią rozmów i lokalnym serwerem Ollama użytym jako atrapa. / Screenshots were rendered from the real UI with `Avalonia.Headless` using sample history and a local mock Ollama server.

## Funkcje / Features

### Polski

- **Czat z Ollama:** strumieniowane odpowiedzi, zatrzymywanie generowania, automatyczne tytuły rozmów, regenerowanie oraz edycja i ponowne wysłanie wiadomości.
- **Wiele profili:** lokalna Ollama (domyślny serwer, własny adres lub wiele serwerów) i **Ollama Cloud** (klucz API Bearer); profile można dodawać, testować, edytować, usuwać i włączać niezależnie.
- **Modele:** lista z wyszukiwarką, etykietą profilu, ikoną chmury, ulubionymi i filtrowaniem; domyślny model nowej rozmowy; historia pamięta model i profil.
- **Parametry generowania:** `num_ctx`, temperatura, `top_p`, `top_k`, `seed` oraz nadpisania per model; licznik kontekstu i automatyczne streszczanie/przycinanie historii.
- **Thinking, Web Search i Tools:** włączane tylko wtedy, gdy wybrany model zgłasza daną możliwość.
- **Załączniki i RAG:** obrazy (modele z Vision), pliki tekstowe, PDF z odczytem tekstu i OCR, lokalny RAG z embeddingami (`/api/embed`) i fallbackiem leksykalnym.
- **Tryb folderowy:** odczyt, zapis, edycja i usuwanie plików w wybranym folderze, z potwierdzeniami w trybie ograniczonym; tworzenie plików przez AI i renderer Markdown z kolorowaniem składni.
- **Kolejka promptów:** dodawanie promptów podczas generowania, edycja, usuwanie i wstrzymywanie kolejki.
- **Tryb prywatny NOIR:** rozmowa nie trafia do historii i znika po zamknięciu aplikacji.
- **Motywy:** RetroLama i ModernLama w wersjach jasnej/ciemnej oraz tryb systemowy; interfejs w języku polskim.
- **Historia i eksport:** lokalna historia, zmiana nazwy, usuwanie, eksport/import JSON oraz eksport rozmowy do Markdown lub PDF.

### English

- **Ollama chat:** streamed responses, stop generation, automatic conversation titles, regeneration, and message editing/resending.
- **Multiple profiles:** local Ollama (default server, custom URL or multiple servers) and **Ollama Cloud** (Bearer API key); profiles can be added, tested, edited, removed and enabled independently.
- **Models:** searchable list with profile labels, cloud icons, favourites and filtering; default model for new chats; history remembers the model and profile.
- **Generation settings:** `num_ctx`, temperature, `top_p`, `top_k`, `seed` and per-model overrides; context usage meter with automatic summarisation/trimming.
- **Thinking, Web Search and Tools:** enabled only when the selected model advertises the capability.
- **Attachments and RAG:** images (Vision models), text files, PDFs with text extraction and OCR, local RAG with embeddings (`/api/embed`) and lexical fallback.
- **Folder mode:** read, write, edit and delete files in a selected folder with confirmations in restricted mode; AI file creation and a Markdown renderer with syntax highlighting.
- **Prompt queue:** queue prompts while generating, edit/remove entries and pause the queue.
- **NOIR private mode:** the conversation is not saved to history and disappears when the app closes.
- **Themes:** RetroLama and ModernLama, light/dark and system mode; Polish UI.
- **History and export:** local history, rename/delete, JSON import/export and conversation export to Markdown or PDF.

## Technologia / Tech stack

| Obszar / Area | Technologia / Technology |
| --- | --- |
| Język / Language | C# / .NET 10 |
| Interfejs / UI | Avalonia UI 12.1.4, Fluent Theme, własne kontrolki / custom controls |
| Edytor / Editor | AvaloniaEdit 12.0.0, Markdig 1.4.0 |
| PDF i OCR | PdfPig 0.1.12, Docnet.Core 2.6.0, PDFsharp 6.2.0, TesseractOCR 5.5.2 |
| Dane / Data | JSON (`System.Text.Json`), atomowy zapis / atomic writes |
| Testy / Tests | xUnit 2.9.2, Microsoft.NET.Test.Sdk 17.11.1, Avalonia.Headless |
| Build | `tools/allocate_build_id.py`, `build-state.json` (`YYMMDDNNN`) |

**PL:** Komunikacja z Ollama przez natywne HTTP API (`/api/tags`, `/api/show`, `/api/chat`, `/api/embed`). Ustawienia i historia w lokalnych plikach JSON; klucze API trafiają wyłącznie do lokalnego `settings.json` i nie są logowane.

**EN:** Ollama communication uses the native HTTP API (`/api/tags`, `/api/show`, `/api/chat`, `/api/embed`). Settings and history are stored in local JSON files; API keys go only to local `settings.json` and are never logged.

## Uruchomienie / Getting started

**PL:** Wymagany .NET 10 SDK oraz Windows 10/11 x64 lub Linux x64. Do pracy lokalnej potrzebna jest działająca Ollama z co najmniej jednym modelem; do pracy w chmurze konto Ollama Cloud i klucz API.

**EN:** Requires the .NET 10 SDK and Windows 10/11 x64 or Linux x64. Local use needs Ollama with at least one model; cloud use needs an Ollama Cloud account and API key.

```bash
python3 tools/allocate_build_id.py --phase Beta
dotnet build PromptLama.sln -c Release -p:BuildId=<ID> -p:BuildPhase=Beta
dotnet test tests/PromptLama.Tests/PromptLama.Tests.csproj -c Release --no-build -p:BuildId=<ID> -p:BuildPhase=Beta
```

```powershell
pwsh ./tools/build.ps1 -Configuration Release -Phase Beta
# opcjonalnie pakiet win-x64 w Releases/ / optional win-x64 package:
pwsh ./tools/build.ps1 -Configuration Release -Phase Beta -Publish
```

**PL:** Dane aplikacji: `%LOCALAPPDATA%\PromptLama` (Windows) lub `~/.local/share/PromptLama` (Linux). W Ustawieniach → Profile wybierz typ **Lokalna Ollama** albo **Ollama Cloud**, zapisz profil i wybierz model w polu u góry czatu. Tryb lokalny nie wysyła danych poza wskazany serwer Ollama; po włączeniu Ollama Cloud prompty, odpowiedzi i fragmenty dokumentów z RAG są przesyłane do `ollama.com`. Aplikacja nie zawiera telemetrii ani reklam.

**EN:** App data: `%LOCALAPPDATA%\PromptLama` (Windows) or `~/.local/share/PromptLama` (Linux). In Settings → Profiles choose **Local Ollama** or **Ollama Cloud**, save the profile and select a model in the chat header. Local mode sends data only to the configured Ollama server; with Ollama Cloud enabled, prompts, responses and RAG document fragments are sent to `ollama.com`. The app contains no telemetry or ads.

## Ograniczenia / Limitations

- **PL:** Weryfikacja Windows 11 / Surface Go 2 i pełny cykl RC pozostają do zamknięcia. Wybrane funkcje (Thinking, Web Search, Tools, Vision) zależą od możliwości modelu. Przesyłanie klucza API do Ollama Cloud wymaga zaufania do `ollama.com`.
- **EN:** Windows 11 / Surface Go 2 verification and the full RC cycle are still open. Selected features (Thinking, Web Search, Tools, Vision) depend on model capabilities. Using Ollama Cloud requires trusting `ollama.com` with the API key.

## Dokumentacja / Documentation

[Project.md](Project.md) · [Release.md](Release.md) · [Structure.md](Structure.md) · [Github.md](Github.md) · [Design.md](Design.md) · [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) · [licenses/](licenses/)

## Licencja / License

MIT — zobacz [LICENSE](LICENSE). Kod aplikacji jest udostępniany na licencji MIT; biblioteki zewnętrzne i czcionki zachowują własne licencje wymienione w [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). / MIT — see [LICENSE](LICENSE). Application code is MIT-licensed; third-party libraries and fonts keep their own licenses listed in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

© 2026 Bartosz Kuźduba · [github.com/bartku-eu](https://github.com/bartku-eu)
