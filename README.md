<p align="center">
  <img src="assets/images/PromptLama_Logo.png" alt="PromptLama" width="150" />
</p>

<h1 align="center">PromptLama</h1>

<p align="center"><em>Minimalistyczny desktopowy czat z modelami AI przez Ollama — lokalnie lub w Ollama Cloud.</em></p>

<p align="center"><strong>Status:</strong> Beta — przygotowania do RC i RTM</p>

PromptLama to lekki klient Ollama dla Windows i Linux zbudowany w Avalonia UI i .NET 10. Obsługuje rozmowy z wieloma modelami, załączniki, dokumenty i RAG, narzędzia folderowe oraz wiele jednocześnie włączonych profili — lokalnych i chmurowych (Ollama Cloud). Interfejs jest dostępny w czterech motywach (RetroLama i ModernLama, jasny i ciemny), a historia, ustawienia i klucze pozostają na Twoim komputerze.

## Screenshoty

![RetroLama Light — rozmowa z licznikiem kontekstu, stopką statystyk i pigułkami RAG / trybu dostępu](docs/screenshots/retro-light-chat.png)

| Lista modeli — profile, chmurka i ulubione | Profile — wiele włączonych profili |
| --- | --- |
| <img src="docs/screenshots/retro-light-models.png" alt="Lista modeli PromptLama" width="440" /> | <img src="docs/screenshots/retro-light-profiles.png" alt="Profile w Ustawieniach PromptLama" width="440" /> |

| Ekran startowy | ModernLama Dark |
| --- | --- |
| <img src="docs/screenshots/retro-light-welcome.png" alt="Ekran startowy PromptLama" width="440" /> | <img src="docs/screenshots/modern-dark-chat.png" alt="ModernLama Dark" width="440" /> |

### Motywy

| RetroLama Light | RetroLama Dark |
| --- | --- |
| <img src="docs/screenshots/retro-light-chat.png" alt="RetroLama Light" width="440" /> | <img src="docs/screenshots/retro-dark-chat.png" alt="RetroLama Dark" width="440" /> |

| ModernLama Light | ModernLama Dark |
| --- | --- |
| <img src="docs/screenshots/modern-light-chat.png" alt="ModernLama Light" width="440" /> | <img src="docs/screenshots/modern-dark-chat.png" alt="ModernLama Dark" width="440" /> |

Dostępne są też warianty **System (RetroLama)** i **System (ModernLama)**, które dopasowują jasność do ustawień systemu operacyjnego. Motyw wybiera się w **Ustawienia → Ogólne**.

> Zrzuty ekranu zostały wyrenderowane z rzeczywistego interfejsu przez `Avalonia.Headless` z przykładową historią rozmów i lokalnym serwerem Ollama użytym jako atrapa.

## Funkcje

### Rozmowy i modele

- **Czat strumieniowany z Ollama** — odpowiedzi na żywo, zatrzymywanie generowania, automatyczne tytuły rozmów, regenerowanie odpowiedzi oraz edycja i ponowne wysłanie wiadomości.
- **Wiele profili jednocześnie** — lokalna Ollama (`http://localhost:11434`, własny adres lub wiele serwerów) i **Ollama Cloud** (`https://ollama.com:443`, klucz API Bearer). Profile można dodawać, edytować, testować, usuwać i włączać/wyłączać niezależnie; modele ze wszystkich włączonych profili są łączone na jednej liście.
- **Lista modeli z wyszukiwarką** — filtrowanie po nazwie modelu i profilu, etykieta profilu przy każdym modelu, ikona chmurki dla Ollama Cloud oraz ulubione (★) na początku listy (prawy przycisk myszy).
- **Model domyślny nowej rozmowy** — wybierany jako para profil + model; przy braku dostępności działa fallback na ulubiony lub pierwszy dostępny model.
- **Historia pamięta model i profil** — otwarcie rozmowy przywraca ostatnio używany model z właściwego profilu.
- **Parametry generowania** — domyślne `num_ctx`, temperatura, `top_p`, `top_k`, `seed` oraz nadpisania per model (`num_ctx`, temperatura, `top_p`, `top_k`, `seed`, `repeat_penalty`, `num_predict`). Opcje są wysyłane tylko w żądaniach PromptLama i nie zmieniają konfiguracji Ollama.
- **Licznik kontekstu** — pigułka z liczbą użytych tokenów i pierścieniem postępu; automatyczne streszczanie/przycinanie starszej historii przy przekroczeniu budżetu kontekstu.
- **Thinking, Web Search i Tools** — włączane tylko wtedy, gdy wybrany model zgłasza daną możliwość; wskaźniki capabilities pokazują potwierdzone funkcje modelu.

### Dokumenty, pliki i RAG

- **Załączniki** — obrazy (modele z Vision), pliki tekstowe, PDF z odczytem tekstu i OCR oraz przeciąganie plików na okno.
- **RAG** — lokalny kontekst z wybranego folderu i załączników: fragmentacja dokumentów, wyszukiwanie semantyczne przez embeddingi (`/api/embed`) z cache oraz fallback leksykalny, gdy model embeddingów nie jest dostępny.
- **Tryb folderowy i narzędzia** — przeglądanie, odczyt, zapis, edycja i usuwanie plików w wybranym folderze; tryb pełny lub ograniczony z potwierdzeniami (usuwanie zawsze wymaga zgody). Pigułka folderu otwiera katalog w Eksploratorze plików.
- **Tworzenie plików przez AI** — polecenie „utwórz plik” zwija kod w panel pliku z akcjami Pobierz/Kopiuj; „pokaż kod” pozostawia zwykły blok kodu.
- **Renderer Markdown** — nagłówki, listy, tabele, bloki kodu z kolorowaniem składni, kopiowaniem i pobieraniem.

### Praca i interfejs

- **Kolejka promptów** — Ctrl+Enter podczas generowania dodaje prompt (z załącznikami) do kolejki; po zakończeniu odpowiedzi następny prompt jest wysyłany automatycznie, z potwierdzeniem w trybie ograniczonym. Kolejkę można zwinąć do pigułki, edytować i usuwać pozycje oraz wstrzymać przyciskiem Stop.
- **Tryb prywatny NOIR** — rozmowa nie trafia do historii i znika po zamknięciu aplikacji.
- **Cztery motywy + tryb systemowy** — RetroLama Light/Dark, ModernLama Light/Dark; ikona okna i grafiki dopasowują się do rodziny motywu.
- **Ustawienia w kategoriach** — Ogólne, Profile, Modele i generowanie, Rozmowa, Historia i dane, O aplikacji.
- **Stopka wiadomości** — opcjonalny czas wysłania, tokeny i prędkość odpowiedzi oraz szczegółowy tooltip statystyk (prompt, odpowiedź, czasy, powód zakończenia).
- **Historia i eksport** — rozmowy zapisywane lokalnie, zmiana nazwy, usuwanie, eksport/import historii JSON oraz eksport rozmowy do Markdown lub PDF.
- **Dopracowany desktop** — własny pasek tytułu, kompaktowe pigułki i przełączniki, okno klamrowane do obszaru roboczego (także przy skalowaniu 150%) i większe obszary dotyku.

## Technologia

### Stack i architektura

| Obszar | Technologia |
| --- | --- |
| Język i platforma | C# / .NET 10 |
| Interfejs | Avalonia UI 12.1.4, Fluent Theme, własne style i kontrolki (`ModelPickerControl`, pigułki, przełączniki) |
| Edytor kodu | AvaloniaEdit 12.0.0 |
| Markdown | Markdig 1.4.0 |
| PDF i OCR | PdfPig 0.1.12, Docnet.Core 2.6.0, PDFsharp 6.2.0, TesseractOCR 5.5.2 |
| Dane | JSON (`System.Text.Json`), atomowy zapis plików |
| Testy | xUnit 2.9.2, Microsoft.NET.Test.Sdk 17.11.1; zrzuty przez Avalonia.Headless |
| Identyfikacja buildów | `tools/allocate_build_id.py`, `build-state.json` (format `YYMMDDNNN`) |

- Aplikacja desktopowa oparta o Avalonia z własnym systemem motywów i zasobów kolorów (`ThemeManager`).
- Komunikacja z Ollama przez natywne API HTTP: `/api/tags`, `/api/show`, `/api/chat`, `/api/embed` — strumień NDJSON, narzędzia, statystyki i embeddingi.
- Warstwa usług: `OllamaClient` (API + autoryzacja), `RagService`, `FolderToolService`, `PdfAttachmentService`, `PdfExportService`, `ModelSettingsDialog`, `DialogService`.
- Ustawienia i historia zapisywane lokalnie w JSON; klucze API trafiają wyłącznie do lokalnego `settings.json` i nie są logowane.

### Wymagania

- **.NET 10 SDK** do zbudowania ze źródeł.
- **Windows 10/11 x64** lub **Linux x64**. Okna OCR na Windows wymagają Visual C++ Redistributable x64; na Linuksie używany jest lokalnie zainstalowany Tesseract.
- Do pracy lokalnej: działająca [Ollama](https://ollama.com/) z co najmniej jednym modelem, np.:

  ```bash
  ollama pull qwen2.5:0.5b
  ```

- Do pracy w chmurze: konto Ollama Cloud i klucz API z `ollama.com/settings/keys`. Połączenie z chmurą nie wymaga lokalnej Ollamy.

### Budowanie, testy i uruchomienie

Każdy build otrzymuje unikalny Build ID (np. `261227013`). Skrypt `tools/build.ps1` robi to automatycznie, albo można wykonać krok ręcznie:

```bash
python3 tools/allocate_build_id.py --phase Beta
# skopiuj wypisany Build ID, np. 261227014

dotnet build PromptLama.sln -c Release -p:BuildId=<ID> -p:BuildPhase=Beta
dotnet test tests/PromptLama.Tests/PromptLama.Tests.csproj -c Release --no-build -p:BuildId=<ID> -p:BuildPhase=Beta
```

Zbudowany plik uruchamiasz z `src/PromptLama/bin/Release/net10.0/` (`PromptLama.exe` na Windows lub `PromptLama` na Linux). Skrypt PowerShell:

```powershell
pwsh ./tools/build.ps1 -Configuration Release -Phase Beta
# opcjonalnie pakiet win-x64 w Releases/:
pwsh ./tools/build.ps1 -Configuration Release -Phase Beta -Publish
```

### Konfiguracja Ollama i profile

1. Otwórz **Ustawienia → Profile** i kliknij **+ Dodaj profil**.
2. Wybierz typ:
   - **Lokalna Ollama** — użyj domyślnego serwera (`http://localhost:11434`) lub podaj własny adres API, np. `http://192.168.1.10:11434`.
   - **Ollama Cloud** — stały adres `https://ollama.com:443` i opcjonalny klucz API (możesz dodać go później).
3. Zapisz profil. Nowy profil jest od razu włączony; możesz włączyć wiele profili jednocześnie.
4. Modele wybierasz w polu u góry czatu — lista pokazuje nazwę modelu, profil i chmurkę przy modelach chmurowych.

Dane aplikacji znajdują się w `%LOCALAPPDATA%\PromptLama` (Windows) lub `~/.local/share/PromptLama` (Linux): `settings.json`, `chats.json`, `rag-embeddings.json`. Zapis jest atomowy.

### Prywatność

- Tryb lokalny nie wysyła danych poza wskazany serwer Ollama; aplikacja nie zawiera telemetrii ani reklam.
- Po włączeniu profilu **Ollama Cloud** prompty, odpowiedzi, tytuły rozmów oraz — przy włączonym RAG — fragmenty dokumentów i embeddingi są przesyłane do `ollama.com`. Informacja o tym jest widoczna w Ustawieniach.
- Klucze API są przechowywane lokalnie w `settings.json` (plik nie jest wysyłany ani logowany).
- PromptLama nie importuje ani nie modyfikuje konfiguracji innych klientów Ollama.

### Struktura projektu

```text
PromptLama.sln
src/PromptLama/
  App.axaml, App.axaml.cs          # style, motywy, zasoby
  MainWindow.axaml(.cs)            # okno, czat, Ustawienia, kolejka, RAG, profile
  ModelPickerControl.cs            # wyszukiwarka modeli, profile, ulubione
  AppSettings.cs                   # ustawienia, profile, atomowy zapis
  OllamaClient.cs                  # API Ollama + autoryzacja Bearer
  RagService.cs                    # embeddingi + wyszukiwanie leksykalne
  FolderToolService.cs             # narzędzia plikowe
  PdfAttachmentService.cs          # odczyt PDF i OCR
  PdfExportService.cs              # eksport rozmowy do PDF
  MarkdownMessageRenderer.cs       # renderer Markdown
  ModelSettingsDialog.cs           # nadpisania parametrów modelu
  WindowBounds.cs                  # klamrowanie okna do ekranu
tests/PromptLama.Tests/            # testy xUnit (19 testów)
tools/allocate_build_id.py         # alokacja Build ID
tools/build.ps1                    # skrypt budowania/publikacji
docs/screenshots/                  # zrzuty z Avalonia.Headless
assets/images/PromptLama_Logo.png  # logo
licenses/                          # licencje bibliotek zewnętrznych
```

### Licencje i pochodzenie

Projekt powstał jako niezależny fork aplikacji Promptly i korzysta z bibliotek open source (Avalonia UI, AvaloniaEdit, Markdig, PdfPig, Docnet.Core, PDFsharp, TesseractOCR i inne). Pełna lista znajduje się w [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md), a teksty licencji w katalogu [`licenses`](licenses).

Oryginalny projekt nie zawierał pliku `LICENSE`, dlatego PromptLama również go nie dołącza — prawa do kodu pozostają u autorów oryginału. Jeśli planujesz redystrybucję, skontaktuj się z autorem w celu ustalenia warunków.

Czcionki **Pixelify Sans** (logotyp) i **Space Mono** (tekst interfejsu) są objęte licencją SIL Open Font License 1.1 — pliki w `licenses/PixelifySans-OFL.txt` i `licenses/SpaceMono-OFL.txt`.

---

© BARTKU Dev Studio · [www.bartku.pl](https://www.bartku.pl)
