# CODEX — PromptLama: niezależny fork Promptly

## Cel
Utwórz **PromptLama**, niezależny fork istniejącej aplikacji **Promptly** — desktopowego interfejsu do lokalnych modeli LLM udostępnianych przez **Ollama**. Zachowaj istniejące, działające funkcje czatu, ale całkowicie zastąp dotychczasowy wygląd nowym, minimalistycznym stylem retro/pixel/mono przedstawionym na **obrazie referencyjnym dołączonym do tego prompta**. Nie traktuj makiety jako gotowego kodu ani jako źródła prawdy o działaniu funkcji.

**Ważne:** nie modyfikuj, nie nadpisuj i nie usuwaj oryginalnego projektu, repozytorium, danych użytkownika ani jego konfiguracji. Fork musi mieć własny katalog roboczy, rozwiązanie/projekty (tam, gdzie to zasadne), nazwę produktu, identyfikatory aplikacji, zasoby, repozytorium GitHub, ustawienia i ścieżki danych. Nie wykonuj destrukcyjnych operacji Git bez wyraźnej zgody.

## Materiały wejściowe
- Aktualny kod źródłowy Promptly: zlokalizuj w dostępnym workspace. Jeśli brak dostępu lub istnieje więcej niż jeden kandydat, poproś o dokładną ścieżkę. **Nie zakładaj**, że „Promptly Engine” to ta sama aplikacja — nie forkować Engine bez potwierdzenia.
- Dołączony obraz: **docelowa referencja wizualna PromptLama**. Odtwórz układ, proporcje, typografię i ogólny charakter, z poniższymi doprecyzowaniami.
- W zasobach forka logo PNG znajduje się w folderze **`images/`**, a ikony aplikacji w różnych rozmiarach w folderze **`icons/`**. Znajdź i wykorzystaj rzeczywiste pliki; nie zakładaj konkretnych nazw, dopóki nie sprawdzisz zawartości. Jeśli plików nie ma, zgłoś brak i poproś o ich wskazanie. Zachowaj przezroczystość logo i nie dodawaj mu ciemnego tła ani zielonej ramki.

## 1. Architektura i fork
1. Najpierw przeprowadź audyt rozwiązania: framework, wersja .NET, struktura MVVM, istniejące usługi Ollama, historia czatów, ustawienia, załączniki, Web Search, Thinking, build i publikacja.
2. Wykonaj niezależną kopię w nowym katalogu, zachowując historię Git, jeśli jest to bezpieczne i uzasadnione. Nie przenoś niepotrzebnych binariów, `bin/`, `obj/`, cache ani sekretów.
3. Zmień branding użytkowy z Promptly na **PromptLama**: nazwy okien, tytuły, opisy, ikony, nazwy artefaktów, dane aplikacji, dokumentację i metadane. Zachowaj nazwy wewnętrznych klas/namespace tylko wtedy, gdy masowa zmiana zwiększa ryzyko regresji; docelowo uporządkuj je w bezpieczny sposób.
4. Stosuj istniejący stos **Avalonia/AXAML**, jeśli jest obecny w projekcie źródłowym. Nie migruj frameworka bez uzasadnienia i akceptacji. Preferuj standardowe kontrolki i proste Style/ControlTheme, minimalne zależności, brak ciężkich bibliotek UI, gradientów, Mica i animacji.
5. Wydziel logikę komunikacji, konfiguracji, historii i UI zgodnie z aktualną architekturą. Usuń martwy kod, duplikaty, zbędne zasoby i zależności, ale nie usuwaj działających funkcji. Zachowaj testowalność i czytelność; nie skracaj kodu kosztem jakości.
6. Upewnij się, że PromptLama i Promptly mogą być uruchomione obok siebie bez konfliktów plików, ustawień i identyfikatorów.

## 2. Design — ścisłe wymagania
- Styl: **minimalistyczne retro**, pixel-artowa lama w czarnych okularach, biel/ciepła jasna szarość, czarne/grafitowe kontury, oszczędne limonkowo-zielone akcenty; bez czarnego tła pod logo.
- Lewy panel: logo i nazwa PromptLama, subtelny podtytuł, wyróżniona lecz lekka stylistycznie akcja **„Nowa rozmowa”**, jeden spójny przełącznik **„Tryb prywatny”**, historia rozmów z menu pozycji, **„Ustawienia”** na dole.
- Górny obszar: tytuł bieżącej rozmowy, wybór modelu Ollama oraz **małe, monochromatyczne ikony faktycznie wykrytych możliwości modelu** (np. Vision, Thinking, Tools; ewentualnie inne wyłącznie przy wiarygodnej detekcji). **Bez zielonych kropek pod ikonami**. Stan aktywny/nieaktywny: czarny vs szary, tooltipy objaśniające; ikony są informacją, nie fikcyjnymi przełącznikami. Nie utożsamiaj dużego kontekstu z gwarantowaną funkcją modelu; pokazuj tylko potwierdzone dane.
- Status Ollama: niewielka ikona **wtyczki/połączenia** bez dużego przycisku „Połączony”; subtelna zieleń dla połączenia, neutralny/szary lub ostrzegawczy stan dla rozłączenia. Tooltip zawiera host, port i status; umożliwiaj ręczne ponowienie połączenia w intuicyjny sposób.
- Ekran **nowej rozmowy**: wyśrodkowane logo/mascot i nazwa PromptLama, krótki opis; **„Zacznij nową rozmowę” jest tekstem, NIE przyciskiem**. Edytor wiadomości zlokalizowany mniej więcej w środkowo-dolnej części głównego obszaru, szerokość około **67% dostępnego panelu**, responsywna przy zmianie wielkości okna. Bezpośrednio pod nim „Załącz plik”, **Web Search** i **Thinking**.
- Po wysłaniu pierwszej wiadomości: układ płynnie przechodzi do widoku rozmowy; edytor jest **przypięty do dołu**, ma niemal pełną szerokość obszaru rozmowy z rozsądnymi marginesami. Wiadomości przewijają się niezależnie.
- **Tryb prywatny, Web Search i Thinking muszą korzystać z tego samego stylu ToggleSwitch** (identyczny kształt, rozmiar, obramowanie, kolory stanów, focus i disabled). Zachowaj logikę dostępności: jeśli opcja nie jest obsługiwana, pokaż stan disabled i wyjaśnienie.
- Przyciski, odstępy i typografia spójne, dobre kontrasty, poprawne skalowanie DPI, obsługa klawiatury i fokusu. Nie kopiuj starego układu Promptly pod nowymi kolorami.
- Nie stosuj ozdobnych zielonych kropek ani dużych paneli statusowych. Użyj ikon z zasobów lub prostych wektorowych PathIcon, nie emoji jako finalnych ikon UI.

## 3. Ollama — poprawność funkcjonalna
1. Sprawdź i napraw rzeczywistą integrację z **Ollama HTTP API**: wykrywanie dostępności, pobieranie listy modeli, wybór modelu, wysyłanie promptów, streaming odpowiedzi, anulowanie generowania, obsługa błędów i timeoutów. Zachowaj kompatybilność z używanymi przez źródłowy projekt endpointami i wersją API.
2. Domyślny adres: **`http://localhost:11434`**, ale użytkownik może podać inny **host, port oraz — jeśli projekt to wspiera — schemat HTTP/HTTPS** (np. serwer LAN). Nie zakładaj, że Ollama zawsze działa lokalnie na tym samym komputerze.
3. W ustawieniach zapewnij przełącznik **„Użyj domyślnego serwera Ollama”**. Po wyłączeniu pokaż edytowalne host/port (lub URL), przyciski **„Testuj połączenie”** i **„Zapisz”**, czytelne błędy walidacji.
4. **Napraw krytyczny obecny błąd:** po odznaczeniu domyślnego serwera i wpisaniu własnego hosta/portu konfiguracja **musi przetrwać zamknięcie i ponowne uruchomienie aplikacji**. Zapisuj zarówno flagę trybu domyślnego, jak i własny adres. Po starcie odczytuj zapisane wartości **przed** inicjalizacją połączenia; nie nadpisuj ich domyślnymi przy tworzeniu ViewModelu, odświeżaniu listy modeli lub zamykaniu okna ustawień.
5. Użyj bezpiecznego, przewidywalnego formatu konfiguracji w katalogu danych **PromptLama** właściwym dla systemu; zapis atomowy lub równoważnie odporny na przerwanie. Nie umieszczaj sekretów w repozytorium ani logach. Zadbaj o migrację tylko wtedy, gdy użytkownik ją zatwierdzi — nie przejmuj automatycznie konfiguracji Promptly.
6. Sprawdź możliwości modelu na podstawie rzeczywistych metadanych/API (np. `/api/show`, jeśli dostępne); jeśli czegoś nie da się wiarygodnie ustalić, pokaż stan nieznany zamiast deklarować obsługę. Użycie Tools, Thinking, Vision powinno zależeć od wsparcia modelu i implementacji aplikacji. Nie deklaruj funkcji, których klient nie potrafi wykorzystać.
7. Zachowaj działanie historii rozmów, trybu prywatnego, załączników, Web Search i Thinking **w zakresie faktycznie istniejącym w Promptly**. Zidentyfikuj ograniczenia; nie udawaj, że Ollama samo zapewnia wyszukiwanie w internecie. Nie wysyłaj załączników w nieobsługiwanym formacie.
8. Przetestuj: niedostępny serwer, błędny port, zmiana serwera, ponowne połączenie, brak modeli, długi streaming, anulowanie, restart aplikacji i trwałość konfiguracji.

## 4. GitHub i dokumentacja
1. Utwórz **nowe, odrębne repozytorium GitHub** o proponowanej nazwie `PromptLama`, używając aktualnie autoryzowanego konta. Przed utworzeniem sprawdź, czy repo już istnieje; jeśli tak, nie nadpisuj go i zgłoś konflikt. Jeśli brak autoryzacji/narzędzi, przygotuj repo lokalnie i podaj dokładnie, co trzeba autoryzować. **Nie publikuj repo jako publicznego bez mojego potwierdzenia**; domyślnie prywatne.
2. Dodaj krótki opis repozytorium, np.: **„PromptLama — minimalistyczny desktopowy czat z lokalnymi modelami AI przez Ollama.”**
3. README ma być krótkie i konkretne: logo, 1–2 zdania o produkcie, funkcje, wymagania, uruchomienie/instalacja, konfiguracja Ollama, screenshoty, licencja (zgodna z uprawnieniami do kodu źródłowego). Nie dopisuj niepotwierdzonych funkcji.
4. Uporządkuj `.gitignore`, zasoby `images/`, `icons/`, build/release i wersjonowanie. Zweryfikuj licencję oryginału i zależności; nie usuwaj obowiązkowych informacji o autorstwie/licencji.
5. Po **RTM** (nie wcześniej, chyba że jest to potrzebne do testów) wygeneruj rzeczywiste screenshoty działającej aplikacji: ekran startowy, aktywna rozmowa, ustawienia połączenia. Jeśli środowisko nie umożliwia zrzutów z uruchomionej aplikacji, **nie podstawiaj makiet jako screenshotów** — poinformuj mnie i wskaż, co muszę wykonać lokalnie.
6. Dodaj logo i screenshoty do README oraz, jeśli dostępne, do opisu wydania GitHub Release. Wykorzystaj dostarczone zasoby i odpowiednio je zoptymalizuj; nie dodawaj ogromnych plików bez potrzeby.
7. Dla RTM przygotuj artefakty instalacyjne/publikacyjne odpowiednie dla aktualnego projektu i środowiska, sprawdź uruchomienie na czysto. Nie oznaczaj RTM bez przejścia kryteriów akceptacji.

## 5. Tryb pracy Codexa
- Pracuj **etapami**: (A) audyt i plan, (B) izolacja forka i branding, (C) UI, (D) integracja Ollama i ustawienia, (E) testy/refaktoryzacja, (F) GitHub/README, (G) RTM.
- Po każdym etapie uruchom odpowiednie testy/build, wypisz zmienione obszary, wynik i ryzyka. **Poczekaj na moją akceptację przed kolejnym etapem.** Po zatwierdzeniu etapu wykonaj commit i push do nowego repo, jeśli dostęp i zgoda na repo zostały potwierdzone.
- Nie generuj ZIP-ów po etapach. Jeśli to możliwe, podaj ścieżkę/link do lokalnego testowego EXE, ale **nie obiecuj linku do pliku, do którego nie masz dostępu**. Pełny pakiet wydawniczy dopiero dla RTM.
- Działaj autonomicznie przy bezpiecznych operacjach, bez niepotrzebnego przejmowania mojego pulpitu. Przy operacjach destrukcyjnych, upublicznieniu repo, wyborze licencji lub nieodwracalnych zmianach pytaj o zgodę.
- Jeśli czegoś nie możesz zweryfikować, zaznacz to wyraźnie. Nie deklaruj ukończenia testów ani screenshotów bez faktycznego wykonania.

## 6. Kryteria akceptacji
- [ ] Promptly i PromptLama działają niezależnie; oryginał pozostał bez zmian.
- [ ] Interfejs PromptLama jest zgodny z dołączoną makietą i wymaganiami (w tym 67% szerokości pola na starcie, pełniejsza szerokość na czacie).
- [ ] Wszystkie trzy przełączniki mają identyczny styl.
- [ ] Brak zielonych kropek pod ikonami funkcji modelu; status serwera to dyskretna ikona.
- [ ] Nazwa Promptly nie występuje w interfejsie, metadanych wydania ani nowych ścieżkach danych PromptLama.
- [ ] Lista modeli, streaming, obsługa błędów i ponowne połączenie z Ollama działają.
- [ ] Zmieniony host/port i wyłączona opcja domyślnego serwera są poprawnie przywracane po restarcie.
- [ ] Historia, prywatność, załączniki i pozostałe istniejące funkcje nie mają regresji.
- [ ] Build i testy przechodzą; kod jest uporządkowany, bez sekretów i zbędnych artefaktów.
- [ ] Istnieje osobne repo GitHub z krótkim opisem i sensownym README.
- [ ] RTM ma zweryfikowane artefakty, a README zawiera autentyczne screenshoty, o ile technicznie możliwe.

## Pierwsza odpowiedź
**Nie zaczynaj od przebudowy na ślepo.** Najpierw wskaż odnaleziony katalog źródłowy, technologię, obecne funkcje, plan izolacji forka, sposób przechowywania ustawień i ryzyka. Potwierdź, że widzisz dołączony obraz oraz zasoby `images/` i `icons/`. Następnie przedstaw etap A do zatwierdzenia.
