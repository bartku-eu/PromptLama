<p align="center">
  <img src="assets/images/PromptLama_Logo.png" alt="PromptLama" width="150" />
</p>

<h1 align="center">PromptLama</h1>

<p align="center">
  Minimalistyczny desktopowy czat z modelami AI przez Ollama — lokalnie lub w Ollama Cloud. Rozmowy, załączniki, RAG, narzędzia folderowe i wiele profili w jednym kliencie.
</p>

<p align="center">
  Status: <strong>RC</strong> · Build <strong>261230018</strong> · Windows 10/11 x64 · framework-dependent + self-contained
</p>

<p align="center">
  <a href="README.md">English</a>
</p>

## Zrzuty ekranu

![RetroLama Light — rozmowa](docs/screenshots/retro-light-chat.png)

| Lista modeli | Profile |
| --- | --- |
| <img src="docs/screenshots/retro-light-models.png" alt="Lista modeli PromptLama" width="440" /> | <img src="docs/screenshots/retro-light-profiles.png" alt="Profile w Ustawieniach PromptLama" width="440" /> |

| Tooltip możliwości modelu | O aplikacji |
| --- | --- |
| <img src="docs/screenshots/retro-light-capabilities.png" alt="Tooltip możliwości modelu" width="440" /> | <img src="docs/screenshots/retro-light-about.png" alt="O aplikacji PromptLama" width="440" /> |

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
- **Kompaktowy interfejs bez belki czatu:** tytuł rozmowy i wybór modelu są w 36-DIP pasku tytułu okna; możliwości modelu pokazuje tooltip po najechaniu, a przycisk odświeżania szybko przeładowuje listę modeli.
- **Wiele profili:** lokalna Ollama (domyślny serwer, własny adres lub wiele serwerów) i **Ollama Cloud** (klucz API Bearer); profile można dodawać, testować, edytować, usuwać i włączać niezależnie.
- **Modele:** lista z wyszukiwarką, etykietą profilu, ikoną chmury, ulubionymi i filtrowaniem; domyślny model nowej rozmowy; historia pamięta model i profil.
- **Parametry generowania:** `num_ctx`, temperatura, `top_p`, `top_k`, `seed` oraz nadpisania per model; licznik kontekstu i automatyczne streszczanie/przycinanie historii.
- **Thinking, Web Search i Tools:** włączane tylko wtedy, gdy wybrany model zgłasza daną możliwość.
- **Załączniki i RAG:** obrazy (modele z Vision), pliki tekstowe, PDF z odczytem tekstu i OCR. RAG działa w trybie folderu: przeszukuje wybrany folder oraz dokumenty dołączone w tej rozmowie z użyciem embeddingów (`/api/embed`) i fallbacku leksykalnego; poza trybem folderu załączniki trafiają do rozmowy w całości, bez RAG.
- **Tryb folderowy:** odczyt, zapis, edycja i usuwanie plików w wybranym folderze, z potwierdzeniami w trybie ograniczonym; tworzenie plików przez AI i renderer Markdown z kolorowaniem składni.
- **Kolejka promptów:** dodawanie promptów podczas generowania, edycja, usuwanie i wstrzymywanie kolejki.
- **Tryb prywatny NOIR:** rozmowa nie trafia do historii i znika po zamknięciu aplikacji.
- **Motywy:** RetroLama i ModernLama w wersjach jasnej/ciemnej oraz tryb systemowy; interfejs w języku polskim.
- **Dane lokalne i prywatność:** rozmowy i ustawienia są przechowywane lokalnie. Tryb lokalny wysyła dane tylko do wskazanego serwera Ollama; przy Ollama Cloud prompty, odpowiedzi i załączniki trafiają do `ollama.com`. Brak telemetrii i reklam.
- **Historia i eksport:** lokalna historia, zmiana nazwy, usuwanie, eksport/import JSON oraz eksport rozmowy do Markdown lub PDF.
- **Ustawienia:** kompaktowy sidebar, płaska lista profili, jednolite kontrolki formularzy 36 DIP oraz panel „O aplikacji” z linkami do `bartku.eu` i `github.bartku.eu`.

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

Do zbudowania wymagany jest .NET 10 SDK. Do uruchomienia paczki RC wymagany jest Windows 10/11 x64: wariant framework-dependent potrzebuje .NET 10 Runtime x64 (`Microsoft.NETCore.App`), a wariant self-contained zawiera runtime w sobie. Do pracy lokalnej potrzebna jest działająca Ollama z co najmniej jednym modelem; do pracy w chmurze konto Ollama Cloud i klucz API.

## Paczka RC (Build 261230018)

- **Cel:** Windows x64, release candidate.
- **Warianty:** `windows-x64-fd` (framework-dependent) i `windows-x64-sc` (self-contained), przygotowane lokalnie w `artifacts/PromptLama-RC-261230018/` (ignorowane przez Git; `Releases/` jest zarezerwowane na paczkę gotową do publikacji na wyraźne życzenie, a publicznego GitHub Release nie opublikowano).
- **Weryfikacja:** zbudowane i przetestowane na Linuxie (27/27 testów, zrzuty Avalonia.Headless); realne uruchomienie na Windows oczekuje na potwierdzenie właściciela. Linux nie jest częścią tej paczki RC.

```bash
python3 tools/allocate_build_id.py --phase RC
dotnet build PromptLama.sln -c Release -p:BuildId=<ID> -p:BuildPhase=RC
dotnet test tests/PromptLama.Tests/PromptLama.Tests.csproj -c Release --no-build -p:BuildId=<ID> -p:BuildPhase=RC
```

```powershell
pwsh ./tools/build.ps1 -Configuration Release -Phase RC
# wynik: artifacts/PromptLama-RC-<BuildID>/ (windows-x64-fd + windows-x64-sc)
```

Dane aplikacji: `%LOCALAPPDATA%\PromptLama` (Windows) lub `~/.local/share/PromptLama` (Linux). W Ustawieniach → Profile wybierz typ **Lokalna Ollama** albo **Ollama Cloud**, zapisz profil i wybierz model w pasku tytułu okna. Najedź na wybór modelu, aby zobaczyć tooltip z możliwościami. Tryb lokalny nie wysyła danych poza wskazany serwer Ollama; po włączeniu Ollama Cloud prompty, odpowiedzi, załączniki i fragmenty dokumentów z RAG są przesyłane do `ollama.com`. Aplikacja nie zawiera telemetrii ani reklam.

## Ograniczenia

- RC Build 261230018 został zbudowany i przetestowany headless na Linuxie; realna weryfikacja Windows 11 / Surface Go 2 jest jeszcze do zamknięcia. Linux nie jest częścią tej paczki RC. Wybrane funkcje (Thinking, Web Search, Tools, Vision) zależą od możliwości modelu. Przesyłanie klucza API, promptów i załączników do Ollama Cloud wymaga zaufania do `ollama.com`.

## Dokumentacja

[Project.md](Project.md) · [Release.md](Release.md) · [Structure.md](Structure.md) · [Github.md](Github.md) · [Design.md](Design.md) · [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) · [licenses/](licenses/)

## Licencja

MIT — zobacz [LICENSE](LICENSE). Kod aplikacji jest udostępniany na licencji MIT; biblioteki zewnętrzne i czcionki zachowują własne licencje wymienione w [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

© 2026 Bartosz Kuźduba · [bartku.eu](https://bartku.eu) · [github.bartku.eu](https://github.bartku.eu)
