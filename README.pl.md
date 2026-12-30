<p align="center">
  <img src="assets/images/PromptLama_Logo.png" alt="PromptLama" width="150" />
</p>

<h1 align="center">PromptLama</h1>

<p align="center">
  Minimalistyczny desktopowy czat z modelami AI przez Ollama — lokalnie lub w Ollama Cloud. Rozmowy, załączniki, RAG, narzędzia folderowe i wiele profili w jednym kliencie.
</p>

<p align="center">
  Status: <strong>RC</strong> · Build <strong>261230025</strong> · Windows 10/11 x64 · framework-dependent + self-contained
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
- **Motywy i języki:** RetroLama i ModernLama w wersjach jasnej/ciemnej oraz tryb systemowy; interfejs polski i angielski z tłumaczeniami w plikach JSON ułatwiającymi dodawanie kolejnych języków.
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

## Releases (Wydania)

### RC Build 261230025 — Windows x64

**Pobierz bezpośrednio:**

- [⬇ Pobierz ZIP framework-dependent](https://github.com/bartku-eu/PromptLama/releases/download/rc-261230025/PromptLama-RC-261230025-windows-x64-framework-dependent.zip) (`PromptLama-RC-261230025-windows-x64-framework-dependent.zip`)
- [⬇ Pobierz ZIP self-contained](https://github.com/bartku-eu/PromptLama/releases/download/rc-261230025/PromptLama-RC-261230025-windows-x64-self-contained.zip) (`PromptLama-RC-261230025-windows-x64-self-contained.zip`)

| Paczka | Opis | Pobierz |
| --- | --- | --- |
| [`PromptLama-RC-261230025-windows-x64-framework-dependent.zip`](https://github.com/bartku-eu/PromptLama/releases/download/rc-261230025/PromptLama-RC-261230025-windows-x64-framework-dependent.zip) | Framework-dependent — wymaga .NET 10 Runtime x64 (`Microsoft.NETCore.App`). | [⬇ Pobierz ZIP](https://github.com/bartku-eu/PromptLama/releases/download/rc-261230025/PromptLama-RC-261230025-windows-x64-framework-dependent.zip) |
| [`PromptLama-RC-261230025-windows-x64-self-contained.zip`](https://github.com/bartku-eu/PromptLama/releases/download/rc-261230025/PromptLama-RC-261230025-windows-x64-self-contained.zip) | Self-contained — zawiera runtime .NET 10, nie wymaga instalacji .NET. | [⬇ Pobierz ZIP](https://github.com/bartku-eu/PromptLama/releases/download/rc-261230025/PromptLama-RC-261230025-windows-x64-self-contained.zip) |

Opis wydania i sumy SHA-256: [GitHub Release rc-261230025](https://github.com/bartku-eu/PromptLama/releases/tag/rc-261230025).

Każdy ZIP zawiera `PromptLama.exe` dla Windows 10/11 x64 (build Release; wypakuj i uruchom). Zbudowane i przetestowane na Linuxie (39/39 testów, zrzuty Avalonia.Headless); realne uruchomienie na Windows oczekuje na potwierdzenie właściciela. Linux nie jest częścią tej paczki RC. Repozytorium i wydania są publiczne.

## Ograniczenia

- RC Build 261230025 został zbudowany i przetestowany headless na Linuxie; realna weryfikacja Windows 11 / Surface Go 2 jest jeszcze do zamknięcia. Linux nie jest częścią tej paczki RC. Wybrane funkcje (Thinking, Web Search, Tools, Vision) zależą od możliwości modelu. Przesyłanie klucza API, promptów i załączników do Ollama Cloud wymaga zaufania do `ollama.com`.

## Dokumentacja

[Project.md](Project.md) · [Release.md](Release.md) · [Structure.md](Structure.md) · [Github.md](Github.md) · [Design.md](Design.md) · [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) · [licenses/](licenses/)

## Licencja

MIT — zobacz [LICENSE](LICENSE). Kod aplikacji jest udostępniany na licencji MIT; biblioteki zewnętrzne i czcionki zachowują własne licencje wymienione w [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

© 2026 Bartosz Kuźduba · [bartku.eu](https://bartku.eu) · [github.bartku.eu](https://github.bartku.eu)
