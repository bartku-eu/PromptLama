# Project.md — Application Specification

> Complete this document for each new application. It is the project-specific product specification and the primary source of truth for what the agent is building. Be concrete: describe behaviour and expected outcomes, not only feature names.
>
> Universal working rules are in `AGENTS.md`; release rules in `Release.md`; file layout in `Structure.md`; GitHub rules in `Github.md`; visual standards in `Design.md`.

## 1. Application identity

- **Application name:** PromptLama
- **Working name / codename:** PromptLama
- **Short description:** Minimalistyczny desktopowy czat z lokalnymi modelami AI przez Ollama (Avalonia, .NET 10).
- **One-sentence purpose:** Umożliwia rozmowę z lokalnymi modelami Ollama w lekkim, prywatnym kliencie desktopowym.
- **Problem being solved:** Brak prostego, prywatnego, lokalnego klienta Ollama z historią rozmów, załącznikami i motywami.
- **Target users:** Użytkownicy Ollama na Windows/Linux, ceniący prywatność i prostotę.
- **Owner's intended use:** Osobisty klient Ollama z historią, załącznikami (obrazy/PDF/tekst) i motywami Retro/Modern.
- **Starting version:** 1.0.0 (obecnie RC; patrz §10 i §15)
- **Branding/logo supplied:** Tak — logo PromptLama, ikony Modern/Retro w `Icons/`.
- **Reference applications/products:** Promptly (fork źródłowy).

## 2. Scope and goals

### 2.1 Main goals

Describe what the application must achieve.

### 2.2 Must-have features

1.
2.
3.

### 2.3 Should-have features

1.
2.

### 2.4 Later / out of scope

List features explicitly excluded from the current project or deferred to a later version.

### 2.5 Success definition

What should a user be able to accomplish when the application is considered complete?

## 3. Users and workflows

Describe the expected user types, permissions and typical usage.

### Workflow 1

- **Name:**
- **Starting point:**
- **User actions:**
- **Application response:**
- **Success result:**
- **Error/empty/exception cases:**

### Workflow 2

- **Name:**
- **Starting point:**
- **User actions:**
- **Application response:**
- **Success result:**
- **Error/empty/exception cases:**

### Additional workflows

Add as many as required. Include real-world sequences, not only isolated button actions.

## 4. Functional specification and application logic

Describe each module or feature separately.

### Module / feature: `<Name>`

- **Purpose:**
- **Inputs:**
- **Outputs:**
- **Rules and business logic:**
- **User interactions:**
- **State changes:**
- **Persistence requirements:**
- **Validation:**
- **Failure handling:**
- **Dependencies on other modules:**
- **Acceptance criteria:**

Repeat this section for each important module.

### 4.1 Global application behaviour

- Startup behaviour:
- First-run behaviour:
- Main window behaviour:
- Minimize/close/tray behaviour:
- Shutdown behaviour:
- Background tasks:
- Offline behaviour:
- Notifications:
- Recovery after failure:

## 5. UI and visual specification

The shared baseline is defined in `Design.md`. Record only product-specific layout, behaviour and justified deviations here.

### 5.1 Overall UI direction

- **Visual identity/accent colour:** Limonkowy `#7CB342` na kości słoniowej/graficie (Retro) lub stonowane warianty (Modern).
- **Density:** compact / standard
- **Initial window size:** 1440×920 DIP.
- **Minimum window size:** 900×600 DIP (okno klamrowane do obszaru roboczego ekranu, także przy skalowaniu 150%).
- **Special DPI/scaling requirements:**
- **Reference screenshots/mock-ups:** `docs/screenshots/retro-*`, `modern-*`.

### 5.2 Navigation model

Describe the navigation structure and why it suits the application.

- Main navigation: Sidebar (historia rozmów) + pasek tytułu okna z tytułem rozmowy i wyborem modelu.
- Tabs:
- Sidebar (if used, full icon + label mode is mandatory):
- Settings access: Ikona koła zębatego w prawym górnym rogu sidebara (tooltip „Ustawienia”).
- Secondary navigation:

### 5.3 Views and screens

#### View: `<Name>`

- **Purpose:**
- **How the user opens it:**
- **Layout and regions:**
- **Visible controls:**
- **Control behaviour:**
- **Loading state:**
- **Empty state:**
- **Error state:**
- **Responsive/compact behaviour:**
- **Acceptance criteria:**

Repeat for every important view.

### 5.4 Dialogs, menus and overlays

Describe each dialog/menu, its trigger, contents, actions, dismissal rules and validation.

### 5.5 UI interactions

Specify keyboard shortcuts, drag-and-drop, context menus, selection, double-click, hover behaviour, confirmation prompts and other interaction details.

### 5.6 Project-specific design exceptions

List deviations from `Design.md` and explain why they are necessary. If none, write `None`.

## 6. Data, storage and integrations

- **Data stored locally:** Historia rozmów (`chats.json`), ustawienia (`settings.json`).
- **Storage technology:** JSON (System.Text.Json), atomowy zapis.
- **Data location:** `%LOCALAPPDATA%\PromptLama` (Windows) / `~/.local/share/PromptLama` (Linux).
- **Configuration/settings location:** Jak wyżej (`settings.json`).
- **User data location:** Jak wyżej (`chats.json`).
- **Import formats:**
- **Export formats:**
- **Network/API integrations:** Ollama API (`/api/tags`, `/api/show`, `/api/chat`, `/api/embed`).
- **External services:** Ollama lokalna/zdalna oraz Ollama Cloud (treść rozmów i załączniki są wysyłane do `ollama.com`, gdy wybrany jest model chmurowy).
- **Authentication:**
- **Secrets/credentials handling:**
- **Offline and reconnect behaviour:**
- **Backup/restore requirements:**
- **Data migration/versioning:**

Describe important data entities and relationships where applicable. Do not put real secrets in this document.

## 7. Settings and localization

- **Required settings:** Serwer Ollama (domyślny/własny), nick, motyw.
- **Default settings:** localhost:11434, motyw RetroLama Light, nick „Ty”.
- **Settings persistence:** `settings.json` (atomowy zapis).
- **Language behaviour:** Interfejs dwujęzyczny PL/EN z przełącznikiem w Ustawieniach → Ogólne; wybór zapisywany w `settings.json` (`language`), fallback PL.
- **Additional languages:** Nowe języki przez pliki JSON w `src/PromptLama/Languages/<kod>.json` (lub w folderze `Languages/` obok exe) — wykrywane automatycznie, bez zmian w kodzie; szczegóły w README.
- **Translation terminology or wording:**
- **Theme behaviour:** Light, Dark and System (RetroLama/ModernLama + warianty systemowe).
- **Project-specific theme requirements:** RetroLama/ModernLama × Light/Dark + System.

List any common setting that should be omitted and explain why.

## 8. About and creator information

- **Application version/build display:** osobne pola `Wersja` i `Build` w panelu „O aplikacji”, wypełniane z `AssemblyInformationalVersion` (`<Phase|SemVer>` + `Build <BuildID>`, np. `RC` i `261230025`); brak sztywnych wartości w XAML.
- **About panel:** jedna karta 10 DIP z separatorem 1 DIP; lewa część — logo, nazwa, opis, `Wersja`, `Build`; prawa — `Twórca`, `BARTKU.EU`, linki Strona/GitHub/Facebook/X, copyright `© {rok} BARTKU.EU`; pod panelem przyciszona linia `System` / `Środowisko` / `Interfejs`. Poniżej 560 DIP panele układają się pionowo z separatorem poziomym. Standard: `Design.md §5.7` (lokalny `Design.md` nie zawiera tej sekcji — stosowany `rollout/Design-5.7-About-panel.md`).
- **Creator website:** https://bartku.eu (aktywny link z ikoną, tooltipem i nazwą dostępności).
- **GitHub alias:** https://github.bartku.eu (aktywny link z ikoną, tooltipem i nazwą dostępności).
- **Facebook:** nieaktywny slot `wkrótce` / `Coming soon` (brak adresu).
- **X:** nieaktywny slot `wkrótce` / `Coming soon` (brak adresu).
- **Instagram:** nieaktywny/nieużywany (brak adresu).
- **Donations/support:** real URL or placeholder
- **Credits/third-party acknowledgements:** Avalonia, AvaloniaEdit, Markdig, PdfPig, Docnet, TesseractOCR, SkiaSharp, HarfBuzzSharp (zob. THIRD_PARTY_NOTICES.md).

Do not invent URLs. Until supplied, creator/social/support destinations must remain inactive placeholders.

## 9. Technology and architecture

- **Required language/framework:** C# / .NET 10
- **UI framework:** Avalonia 12.1.4
- **Target .NET version:** .NET 10
- **Architecture/modules:** MainWindow (UI + logika), OllamaClient, MarkdownMessageRenderer, ThemeManager, AppSettings/SettingsStore, DialogService, PdfAttachmentService, CodeColorizer.
- **Key services/interfaces:** OllamaClient (HTTP), SettingsStore (JSON), ChatSession/ChatMessage.
- **Data access approach:**
- **Background processing:**
- **Logging/diagnostics:** `LogToTrace()`; brak formalnego loggera.
- **Required libraries/SDKs:** .NET 10 SDK, Avalonia 12.1.4, AvaloniaEdit 12.0.0, Markdig 1.4.0, PdfPig 0.1.12, Docnet.Core 2.6.0, TesseractOCR 5.5.2.
- **Prohibited dependencies/approaches:**
- **Performance/resource limits:**
- **Security/privacy constraints:** Dane tylko lokalnie i do wybranego serwera Ollama; brak telemetrii.
- **Known technical risks:** Brak testów automatycznych; OCR zależy od systemowych bibliotek; headless nie weryfikuje OS chrome.

Explain any material departure from the defaults in `AGENTS.md`.

## 10. Platforms and deployment

- **Development environment:** Windows 11 by default (weryfikacja headless na Linux).
- **Development-stage artifact:** zwykłe buildy publikowane do `artifacts/PromptLama-<Phase>-<BuildID>/` (Windows x64, Release, framework-dependent); `Releases/` tylko dla zatwierdzonych paczek kamieni milowych.
- **RC (Build 261230025):** Windows x64 only — publiczny GitHub Release `rc-261230025` z paczkami ZIP: `Releases/PromptLama-RC-261230025/PromptLama-RC-261230025-windows-x64-framework-dependent.zip` i `...-self-contained.zip`; zbudowane na Linux, realna weryfikacja Windows u właściciela w toku; Linux poza zakresem tej paczki RC. Repozytorium publiczne na polecenie właściciela.
- **RTM targets:** Windows and Linux (Debian/Fedora) by default (do potwierdzenia).
- **RTM deployment variants:** framework-dependent and self-contained for Windows x64 and Linux x64, subject to technical support and verification.
- **Other architectures/platforms:**
- **Native/system prerequisites:** Windows: framework-dependent wymaga .NET 10 Runtime x64 (`Microsoft.NETCore.App`), self-contained nie wymaga .NET; na czystym systemie OCR może wymagać Visual C++ Redistributable x64. Linux: Tesseract.
- **Installer or portable expectations:** Portable (framework-dependent) + (docelowo) self-contained ZIP na RTM.
- **Auto-update expectations:** Brak.

## 11. Supplied assets and references

| File/asset | What it contains | Intended use | Target location | Notes |
|---|---|---|---|---|
| `PromptLama.ico` | ikona aplikacji (Modern) | ikona EXE/okna | `src/PromptLama/PromptLama.ico` | wielorozmiarowa |
| `PromptLama_Retro.ico` | ikona Retro | ikona okna (motyw Retro) | `src/PromptLama/PromptLama_Retro.ico` | wielorozmiarowa |
| `PromptLama.png` | logo Modern | ekran startowy/sidebar | `src/PromptLama/PromptLama.png` | 1024×1024 |
| `PromptLama_Retro.png` | logo Retro | ekran startowy/sidebar | `src/PromptLama/PromptLama_Retro.png` | 1024×1024 |
| `Assets/PixelifySans.ttf`, `SpaceMono-*.ttf` | czcionki | UI | `src/PromptLama/Assets/` | OFL |
| `tessdata/pol.traineddata` | dane OCR | OCR PL | `src/PromptLama/tessdata/` | Tesseract |
| `docs/screenshots/*.png` | zrzuty motywów | dokumentacja | `docs/screenshots/` | Avalonia.Headless |
| `icons/PromptLama_Logo-*.ico` | ikony projektu | ikony .ico | `assets/icons/` | po migracji |
| `images/PromptLama_Logo.png` | logo | README | `assets/images/` | po migracji |

List all supplied screenshots, logos, icons, fonts, documents, sample data and existing code. The agent must inspect them before implementation and must not replace them without a reason.

## 12. Development stages

The agent should propose stages based on this specification and the lifecycle in `Release.md`.

| Stage | Phase | Goal | Deliverables | Acceptance criteria |
|---|---|---|---|---|
| 1 | Pre-Alpha | Visual template and application shell | | |
| 2 | Alpha | Initial working functionality | | |
| 3 | Beta | Feature completion and stabilisation | | |
| 4 | RC | Production testing candidate | | |
| 5 | RTM | Final approved release | | |

Add, split or rename stages where the project needs it. Each stage must be independently reviewable.

## 13. Acceptance criteria

### Application-wide criteria

- [ ]
- [ ]
- [ ]

### Functional criteria

- [ ]
- [ ]

### Visual criteria

- [ ]
- [ ]

### Reliability, performance and security criteria

- [ ]
- [ ]

### Platform and release criteria

- [ ]
- [ ]

## 14. Known issues, assumptions and open decisions

| Item | Type (known issue / assumption / decision) | Impact | Proposed default or resolution | Owner decision |
|---|---|---|---|---|
| Realne uruchomienie Windows dla RC 261230025 | known issue / verification pending | Bramka przed RTM | Właściciel uruchamia `windows-x64-fd` i `windows-x64-sc` na Windows 10/11 x64 | Oczekuje |
| Linux poza pakietem RC 261230025 | decision | Brak paczki Linux w tym RC | Zbudować w osobnym kroku/RC po wyborze zakresu Linux | Wybrano Windows only na RC |
| Brak wersji angielskiej UI | known issue | Tylko język polski | Lokalizacja do uzupełnienia po RC | Świadome odchylenie |

The agent must distinguish facts from assumptions. Ask the owner only about decisions that materially block planning or implementation.

## 15. Project-specific rules and approvals

Record decisions that refine the universal standards.

- Approved deviations:
  - Górny pasek (title bar) 36 DIP na żądanie użytkownika; przyciski okna 28 DIP wyśrodkowane pionowo, z równym marginesem górnym i prawym 4 DIP.
  - Brak osobnej belki czatu: tytuł rozmowy jest po lewej w 36-DIP pasku tytułu (17 DIP Bold, 8 DIP od sidebara); po prawej kompaktowy wybór modelu (ikona+nazwa 12,5 DIP w wersji `Titlebar`, bez logo lamy), przycisk odświeżania 24×24 DIP (ikona 13 DIP) i przyciski okna.
  - Capabilities nie zajmują wiersza w UI — są pokazywane w tooltipie po najechaniu na wybór modelu jako lista: ikona + nazwa + opis; obsługiwane kolorowe, nieobsługiwane przygaszone.
  - Karty: `CornerRadius` 10 DIP w obu motywach (bez nadpisania 12 dla Modern) i standardowy `Padding` 16 DIP.
  - Ikony chmurki i gwiazdki w polu wyboru modelu: wektorowe, wyrównane do tego samego środka pionowego; chmurka 14×11 DIP, gwiazdka 11×11 DIP.
  - Sidebar: pełna wysokość wizualnie, szerokość 284 DIP, margines wewnętrzny lewy/prawy 9/7 DIP; logo 18 DIP (styl favicon) i nazwa 19 DIP w 36-DIP pasku, bez podpisu „Lokalny czat z Ollama”. Przycisk „Nowa rozmowa”: margines górny 10 DIP, `CornerRadius` 12 DIP (Modern 9 DIP). Ustawienia jako ikona (bez podpisu) w prawym górnym rogu sidebara; brak dolnego separatora i stopki.
  - Ustawienia: odstęp menu kategorii–treść 20 DIP (marginesy 10+10), „Wróć do rozmowy” bez ramki (styl `nav`, wysokość 36 DIP), jednolita wysokość kontrolek formularzy **36 DIP** (TextBox, ComboBox, ModelPicker w wariancie `Compact`, przyciski formularzy z paddingiem poziomym i wyśrodkowaniem pionowym), płaska lista profili wewnątrz jednej karty z separatorami 1 DIP zamiast kart w karcie.
  - Panel „O aplikacji”: dwuczęściowa karta 10 DIP z separatorem 1 DIP, osobne pola `Wersja`/`Build`, aktywny link Strona/GitHub z ikoną/tooltipem/nazwą dostępności, nieaktywne Facebook/X „wkrótce”/„Coming soon”, copyright z bieżącym rokiem, teksty PL/EN wg kultury UI; wąski układ poniżej 560 DIP układa panele pionowo.
  - Okno min. 1080×700 i początkowe 1440×920 (układ compact).
  - Typografia 14–15 DIP zamiast 13.
  - Kontrolki 42–48 DIP.
  - Interfejs dwujęzyczny PL/EN (przełącznik w Ustawieniach → Ogólne, zapis w `settings.json`); nowe języki przez pliki `Languages/*.json` wykrywane automatycznie.
- Explicitly prohibited behaviour:
- Owner-approved technical choices:
- Approval required before:
- Other project-specific instructions:
  - RC Build 261230025: paczka Windows x64 (framework-dependent + self-contained) opublikowana jako publiczne GitHub Release `rc-261230025` (ZIPy w `Releases/PromptLama-RC-261230025/`); repozytorium publiczne na wyraźne życzenie właściciela.
  - `System.Security.Cryptography.Pkcs` przypięty jawnie do 8.0.2 z powodu ostrzeżeń podatnościowych (GHSA-846f-f764-76mx, GHSA-2fmv-rv2c-59x7).
  - Motywy: RetroLama/ModernLama × Light/Dark + System.
  - Ikona okna zależna od motywu; ikona EXE stała (Modern).
  - Dane tylko lokalnie + wybrany serwer Ollama.
  - Historia rozmów i ustawienia w katalogu danych użytkownika.
  - Domyślna lokalizacja wszystkich buildów i paczek, także RC, to `artifacts/PromptLama-<Phase>-<BuildID>/`; dla RC `tools/build.ps1` tworzy warianty `windows-x64-fd` i `windows-x64-sc` w tym folderze. `Releases/` jest tworzone wyłącznie na wyraźne życzenie właściciela dla paczki gotowej do publikacji.
  - `build-state.json` przechowuje pola `date`, `sequence`, `buildId`, `versionCode`, `phase`, `versionName`, `lastResult`; migracja starych pól zachowuje numerację.

A conflict with a universal standard must be raised and approved explicitly; do not silently override it.
