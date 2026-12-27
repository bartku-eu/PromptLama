<p align="center">
  <img src="assets/images/PromptLama_Logo.png" alt="PromptLama" width="150" />
</p>

<h1 align="center">PromptLama</h1>

<p align="center"><em>Minimalistyczny desktopowy czat z lokalnymi modelami AI przez Ollama.</em></p>

PromptLama to lekki klient Ollama na Windows i Linux, zbudowany w Avalonia UI. Interfejs utrzymany jest w retro, pikselowej estetyce (ciepła kość słoniowa, grafit i limonkowy akcent), a cała rozmowa — historia, załączniki i ustawienia — zostaje na Twoim komputerze.

<p align="center">
  <img src="docs/screenshots/retro-light-welcome.png" alt="Ekran startowy PromptLama" width="900" />
</p>

## Funkcje

- **Rozmowy z lokalnymi modelami Ollama** — strumieniowanie odpowiedzi, zatrzymywanie generowania, automatyczne tytuły rozmów.
- **Historia rozmów** na dysku, z wyszukiwaniem wzrokiem po tytule i podglądzie, zmianą nazwy oraz usuwaniem.
- **Tryb prywatny** — rozmowa nie jest zapisywana i znika po zamknięciu aplikacji.
- **Załączniki** — obrazy (modele z Vision), pliki tekstowe, PDF (z odczytem tekstu i OCR) oraz przeciąganie plików na okno.
- **Web Search** i **Thinking** — włączane tylko wtedy, gdy wybrany model faktycznie zgłasza obsługę narzędzi lub rozumowania.
- **Wskaźniki możliwości modelu** — Vision / Thinking / Tools. Czarna ikona oznacza możliwość potwierdzoną przez API Ollama, szara brak potwierdzenia. Ikony są wyłącznie informacją.
- **Cztery motywy interfejsu** — RetroLama Light/Dark oraz ModernLama Light/Dark; dostępne są też warianty automatycznie dopasowujące jasność do motywu systemu.
- **Twój nick w rozmowach** — w Ustawieniach ustawisz nazwę wyświetlaną w dymkach Twoich wiadomości zamiast „Ty”.
- **Konfigurowalny serwer Ollama** — domyślnie `http://localhost:11434`, z możliwością ustawienia własnego schematu, hosta i portu. Ustawienia są zapisywane atomowo i wczytywane przed inicjalizacją połączenia, więc przetrwają restart aplikacji.
- **Wiele profili serwerów i Ollama Cloud** — w Ustawieniach → Profile można włączyć wiele profili jednocześnie; formularz „Dodaj profil”/edycja wybiera typ lokalny lub chmurowy (`https://ollama.com:443`, klucz API Bearer), a pola adresu i klucza pokazują się tylko wtedy, gdy są potrzebne.
- **Wyszukiwanie i ulubione modele** — lista modeli w czacie i Ustawieniach ma pole wyszukiwania na górze oraz etykietę profilu (modele chmurowe dodatkowo z ikoną chmurki); prawy przycisk myszy dodaje model do ulubionych (★ na początku listy).
- **Model domyślny i historia** — Ustawienia pozwalają wybrać domyślny model nowej rozmowy (profil + model); rozmowy w historii pamiętają ostatnio używany model i profil. Ustawienia są podzielone na kategorie: Ogólne, Profile, Modele i generowanie, Rozmowa, Historia i dane, O aplikacji.
- **Nadpisania modeli** — kompaktowy wybór modelu z wyszukiwarką, podsumowanie ustawień i zwijana lista tylko nadpisanych modeli.
- **Renderer Markdown** z blokami kodu, kolorowaniem składni, kopiowaniem i pobieraniem.
- **Tworzenie plików przez AI** — polecenie „utwórz plik” zwija kod w panel pliku z Pobierz/Kopiuj; „pokaż kod” pokazuje zwykły blok kodu.
- **Tryb folderowy i narzędzia** — „Otwórz folder” daje modelowi dostęp do plików (odczyt, zapis, edycja, usuwanie) w trybie pełnym lub ograniczonym (z potwierdzeniami); Tools to trzeci przełącznik obok Web Search i Thinking.
- **Kolejka promptów** — Ctrl+Enter podczas generowania dodaje prompt do kolejki; po zakończeniu odpowiedzi wysyła się automatycznie (w trybie ograniczonym z potwierdzeniem).
- **RAG** — opcjonalny lokalny kontekst z wybranego folderu i załączników (przełącznik RAG nad composerem).
- **Eksport rozmowy** — do Markdown lub PDF (PDFsharp) z menu historii rozmów.
- **Wskaźnik generowania** — mały dymek z trzema animowanymi kropkami; kopiowanie wiadomości przez menu kontekstowe (prawy klik / długie przytrzymanie).
- **Skalowanie okna i dotyk** — okno klamrowane do obszaru roboczego (także 150% na Surface Go 2), większe obszary trafienia.

<p align="center">
  <img src="docs/screenshots/retro-light-chat.png" alt="Rozmowa w PromptLama" width="900" />
</p>

## Motywy

Aplikacja ma cztery motywy i dwa warianty automatyczne, które podążają za jasnością systemu.

| RetroLama Light | RetroLama Dark |
| --- | --- |
| <img src="docs/screenshots/retro-light-chat.png" alt="RetroLama Light" width="440" /> | <img src="docs/screenshots/retro-dark-chat.png" alt="RetroLama Dark" width="440" /> |

| ModernLama Light | ModernLama Dark |
| --- | --- |
| <img src="docs/screenshots/modern-light-chat.png" alt="ModernLama Light" width="440" /> | <img src="docs/screenshots/modern-dark-chat.png" alt="ModernLama Dark" width="440" /> |

Motywy **System (RetroLama)** i **System (ModernLama)** same przełączają jasność, gdy zmieni się motyw systemu operacyjnego. Motyw wybiera się w **Ustawienia → Wygląd**, a wybór jest zapamiętywany.

Ikona pliku EXE jest stała (Modern), natomiast ikona okna, logo na ekranie startowym i ikona w panelu bocznym dopasowują się do rodziny motywu: RetroLama używa wariantu Retro, ModernLama — Modern.

> Zrzuty ekranu w repozytorium zostały wyrenderowane przez `Avalonia.Headless`, z przykładową historią rozmów i lokalnym serwerem Ollama użytym jako atrapa.

## Wymagania

- [.NET 10 SDK](https://dotnet.microsoft.com/download) do zbudowania ze źródeł (lub wydanie self-contained).
- Działający [Ollama](https://ollama.com/) z co najmniej jednym pobranym modelem, np.:

  ```bash
  ollama pull qwen2.5:0.5b
  ```

- Windows 10/11 lub Linux x64. Na Windows funkcje OCR wymagają Visual C++ Redistributable x64; na Linuksie używany jest lokalnie zainstalowany Tesseract.

## Uruchomienie

```bash
git clone https://github.com/baciany/PromptLama.git
cd PromptLama
dotnet run --project PromptLama
```

lub z wiersza poleceń:

```bash
dotnet build PromptLama.sln -c Release
./PromptLama/bin/Release/net10.0/PromptLama
```

## Konfiguracja Ollama

Domyślnie aplikacja łączy się z `http://localhost:11434`. Aby użyć innego serwera:

1. Otwórz **Ustawienia**.
2. Wyłącz **Użyj domyślnego serwera Ollama**.
3. Wpisz schemat, host i port, np. `http://192.168.1.50:11435`.
4. Kliknij **Testuj połączenie**, a następnie **Zapisz**.

Ustawienia trafiają do `%LOCALAPPDATA%\PromptLama\settings.json` (Windows) lub `~/.local/share/PromptLama/settings.json` (Linux). Zapis jest atomowy — przerwanie procesu nie zostawia uszkodzonego pliku.

<p align="center">
  <img src="docs/screenshots/retro-light-settings.png" alt="Ustawienia połączenia z Ollama i nick użytkownika" width="900" />
</p>

## Prywatność

PromptLama nie wysyła danych nigdzie poza wybrany przez Ciebie serwer Ollama. Historia rozmów (`chats.json`) i ustawienia (`settings.json`) są zapisywane wyłącznie lokalnie, w katalogu danych aplikacji. Aplikacja nie importuje ani nie modyfikuje konfiguracji innych klientów.

## Struktura projektu

```
PromptLama.sln
src/PromptLama/        # projekt Avalonia UI
  App.axaml            # motyw retro, style kontrolek
  MainWindow.axaml     # układ okna, panel boczny, edytor wiadomości
  AppSettings.cs       # model ustawień i atomowy zapis
  OllamaClient.cs      # komunikacja z API Ollama
  MarkdownMessageRenderer.cs
assets/images/        # logo i grafiki źródłowe
icon.png               # ikona aplikacji/projektu 256×256 (panel OpenCode)
assets/icons/         # zestaw ikon .ico
licenses/              # teksty licencji bibliotek zewnętrznych
docs/screenshots/      # zrzuty ekranu motywów (Avalonia.Headless)
```

## Licencje i pochodzenie

Projekt powstał jako niezależny fork aplikacji Promptly i korzysta z tych samych bibliotek open source (Avalonia UI, AvaloniaEdit, Markdig, PdfPig, TesseractOCR i inne). Pełna lista znajduje się w [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md), a teksty licencji w katalogu [`licenses`](licenses).

Oryginalny projekt nie zawierał pliku `LICENSE`, dlatego PromptLama również go nie dołącza — prawa do kodu pozostają u autorów oryginału. Jeśli planujesz redystrybucję, skontaktuj się z autorem w celu ustalenia warunków.

Czcionki **Pixelify Sans** (logotyp) i **Space Mono** (tekst interfejsu) są objęte licencją SIL Open Font License 1.1 — pliki w `licenses/PixelifySans-OFL.txt` i `licenses/SpaceMono-OFL.txt`.

---

© BARTKU Dev Studio · [www.bartku.pl](https://www.bartku.pl)
