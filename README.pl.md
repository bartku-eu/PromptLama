<p align="center">
  <img src="assets/images/PromptLama_Logo.png" alt="PromptLama" width="150" />
</p>

<h1 align="center">PromptLama</h1>

<p align="center">
  Minimalistyczny desktopowy czat z modelami AI przez Ollama — lokalnie lub w Ollama Cloud. Rozmowy, załączniki, RAG, narzędzia folderowe i wiele profili w jednym kliencie.
</p>

<p align="center">
  Status: <strong>Beta</strong> — przygotowania do RC i RTM · Build <strong>261229002</strong> · Windows 10/11 x64 + Linux x64
</p>

<p align="center">
  <a href="README.md">English</a>
</p>

## Zrzuty ekranu

![RetroLama Light — rozmowa](docs/screenshots/retro-light-chat.png)

| Lista modeli | Profile |
| --- | --- |
| <img src="docs/screenshots/retro-light-models.png" alt="Lista modeli PromptLama" width="440" /> | <img src="docs/screenshots/retro-light-profiles.png" alt="Profile w Ustawieniach PromptLama" width="440" /> |

| Ekran startowy | ModernLama Dark |
| --- | --- |
| <img src="docs/screenshots/retro-light-welcome.png" alt="Ekran startowy PromptLama" width="440" /> | <img src="docs/screenshots/modern-dark-chat.png" alt="ModernLama Dark" width="440" /> |

| RetroLama Light | RetroLama Dark |
| --- | --- |
| <img src="docs/screenshots/retro-light-chat.png" alt="RetroLama Light" width="440" /> | <img src="docs/screenshots/retro-dark-chat.png" alt="RetroLama Dark" width="440" /> |

| ModernLama Light | ModernLama Dark |
| --- | --- |
| <img src="docs/screenshots/modern-light-chat.png" alt="ModernLama Light" width="440" /> | <img src="docs/screenshots/modern-dark-chat.png" alt="ModernLama Dark" width="440" /> |

> Zrzuty zostały wyrenderowane z rzeczywistego interfejsu przez `Avalonia.Headless` z przykładową historią rozmów i lokalnym serwerem Ollama użytym jako atrapa.

## Funkcje

- **Czat z Ollama:** strumieniowane odpowiedzi, zatrzymywanie generowania, automatyczne tytuły rozmów, regenerowanie oraz edycja i ponowne wysłanie wiadomości.
- **Wiele profili:** lokalna Ollama (domyślny serwer, własny adres lub wiele serwerów) i **Ollama Cloud** (klucz API Bearer); profile można dodawać, testować, edytować, usuwać i włączać niezależnie.
- **Modele:** lista z wyszukiwarką, etykietą profilu, ikoną chmury, ulubionymi i filtrowaniem; domyślny model nowej rozmowy; historia pamięta model i profil.
- **Parametry generowania:** `num_ctx`, temperatura, `top_p`, `top_k`, `seed` oraz nadpisania per model; licznik kontekstu i automatyczne streszczanie/przycinanie historii.
- **Thinking, Web Search i Tools:** włączane tylko wtedy, gdy wybrany model zgłasza daną możliwość.
- **Załączniki i RAG:** obrazy (modele z Vision), pliki tekstowe, PDF z odczytem tekstu i OCR. RAG działa w trybie folderu: przeszukuje wybrany folder oraz dokumenty dołączone w tej rozmowie z użyciem embeddingów (`/api/embed`) i fallbacku leksykalnego; poza trybem folderu załączniki trafiają do rozmowy w całości, bez RAG.
- **Tryb folderowy:** odczyt, zapis, edycja i usuwanie plików w wybranym folderze, z potwierdzeniami w trybie ograniczonym; tworzenie plików przez AI i renderer Markdown z kolorowaniem składni.
- **Kolejka promptów:** dodawanie promptów podczas generowania, edycja, usuwanie i wstrzymywanie kolejki.
- **Tryb prywatny NOIR:** rozmowa nie trafia do historii i znika po zamknięciu aplikacji.
- **Motywy:** RetroLama i ModernLama w wersjach jasnej/ciemnej oraz tryb systemowy; interfejs w języku polskim.
- **Historia i eksport:** lokalna historia, zmiana nazwy, usuwanie, eksport/import JSON oraz eksport rozmowy do Markdown lub PDF.

## Technologia

| Obszar | Technologia |
| --- | --- |
| Język | C# / .NET 10 |
| Interfejs | Avalonia UI 12.1.4, Fluent Theme, własne kontrolki |
| Edytor | AvaloniaEdit 12.0.0, Markdig 1.4.0 |
| PDF i OCR | PdfPig 0.1.12, Docnet.Core 2.6.0, PDFsharp 6.2.0, TesseractOCR 5.5.2 |
| Dane | JSON (`System.Text.Json`), atomowy zapis |
| Testy | xUnit 2.9.2, Microsoft.NET.Test.Sdk 17.11.1, Avalonia.Headless |
| Build | `tools/allocate_build_id.py`, `build-state.json` (`YYMMDDNNN`) |

Komunikacja z Ollama przez natywne HTTP API (`/api/tags`, `/api/show`, `/api/chat`, `/api/embed`). Ustawienia i historia w lokalnych plikach JSON; klucze API trafiają wyłącznie do lokalnego `settings.json` i nie są logowane.

## Uruchomienie

Wymagany .NET 10 SDK oraz Windows 10/11 x64 lub Linux x64. Do pracy lokalnej potrzebna jest działająca Ollama z co najmniej jednym modelem; do pracy w chmurze konto Ollama Cloud i klucz API.

```bash
python3 tools/allocate_build_id.py --phase Beta
dotnet build PromptLama.sln -c Release -p:BuildId=<ID> -p:BuildPhase=Beta
dotnet test tests/PromptLama.Tests/PromptLama.Tests.csproj -c Release --no-build -p:BuildId=<ID> -p:BuildPhase=Beta
```

```powershell
pwsh ./tools/build.ps1 -Configuration Release -Phase Beta
# wynik: artifacts/PromptLama-Beta-<BuildID>/ (nigdy Releases/)
```

Dane aplikacji: `%LOCALAPPDATA%\PromptLama` (Windows) lub `~/.local/share/PromptLama` (Linux). W Ustawieniach → Profile wybierz typ **Lokalna Ollama** albo **Ollama Cloud**, zapisz profil i wybierz model w polu u góry czatu. Tryb lokalny nie wysyła danych poza wskazany serwer Ollama; po włączeniu Ollama Cloud prompty, odpowiedzi i fragmenty dokumentów z RAG są przesyłane do `ollama.com`. Aplikacja nie zawiera telemetrii ani reklam.

## Ograniczenia

- Weryfikacja Windows 11 / Surface Go 2 i pełny cykl RC pozostają do zamknięcia. Wybrane funkcje (Thinking, Web Search, Tools, Vision) zależą od możliwości modelu. Przesyłanie klucza API do Ollama Cloud wymaga zaufania do `ollama.com`.

## Dokumentacja

[Project.md](Project.md) · [Release.md](Release.md) · [Structure.md](Structure.md) · [Github.md](Github.md) · [Design.md](Design.md) · [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) · [licenses/](licenses/)

## Licencja

MIT — zobacz [LICENSE](LICENSE). Kod aplikacji jest udostępniany na licencji MIT; biblioteki zewnętrzne i czcionki zachowują własne licencje wymienione w [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

© 2026 Bartosz Kuźduba · [github.com/bartku-eu](https://github.com/bartku-eu)
