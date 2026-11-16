# Biblioteki i dane zewnętrzne

Kod PromptLama korzysta z następujących projektów. Ich licencje pozostają niezależne od autorstwa aplikacji BARTKU Dev Studio:

| Składnik | Przeznaczenie | Licencja / źródło |
|---|---|---|
| Avalonia UI 12.1.4 i motyw Fluent | Wieloplatformowy interfejs Windows/Linux | MIT — https://github.com/AvaloniaUI/Avalonia |
| AvaloniaEdit 12.0.0 | Widok kodu, zaznaczanie, przewijanie | MIT — https://github.com/AvaloniaUI/AvaloniaEdit |
| Inter | Czcionka interfejsu w oryginalnym projekcie | SIL Open Font License 1.1 — https://github.com/rsms/inter |
| Pixelify Sans | Dołączona czcionka retro logotypu | SIL Open Font License 1.1 — https://github.com/google/fonts/tree/main/ofl/pixelifysans |
| Space Mono | Dołączona czcionka tekstu interfejsu | SIL Open Font License 1.1 — https://github.com/google/fonts/tree/main/ofl/spacemono |
| SkiaSharp / HarfBuzzSharp | Renderowanie grafiki i tekstu | Licencje projektów oraz bibliotek natywnych — https://github.com/mono/SkiaSharp |
| Tmds.DBus.Protocol | Integracja z pulpitem Linux | MIT — https://github.com/tmds/Tmds.DBus |
| Markdig | Parser Markdown | BSD-2-Clause — https://github.com/xoofx/markdig |
| PdfPig | Odczytywanie tekstu z PDF | Apache-2.0 — https://github.com/UglyToad/PdfPig |
| Docnet.Core | Renderowanie stron PDF | MIT — https://github.com/GowenGit/docnet |
| TesseractOCR | Integracja z silnikiem OCR | Apache-2.0 — https://github.com/Sicos1977/TesseractOCR |
| Leptonica | Natywne przetwarzanie obrazów dla OCR | Licencja BSD — https://github.com/DanBloomberg/leptonica |
| pol.traineddata z tessdata_fast | Polskie dane OCR | Apache-2.0 — https://github.com/tesseract-ocr/tessdata_fast |
| Microsoft.Extensions.Logging.Abstractions i DependencyInjection.Abstractions | Biblioteki pomocnicze integracji OCR | MIT — https://github.com/dotnet/runtime |
| .NET, tylko wydanie self-contained | Dołączone środowisko uruchomieniowe | Licencje i informacje dodatkowe z pakietu Microsoft.NETCore.App.Runtime |

Pakiety NuGet i ich biblioteki natywne mogą zawierać dodatkowe informacje licencyjne. Pliki PDFium, Tesseract i Leptonica dołączane do wyników kompilacji podlegają własnym licencjom.

Kopia licencji danych OCR znajduje się w `PromptLama/tessdata/LICENSE`.

W wydaniach do dystrybucji katalog `licenses` zawiera teksty licencji bibliotek. Plik `LICENSE` obok natywnej biblioteki PDFium pochodzi z jej pakietu i zawiera także informacje dodatkowe. Wariant self-contained zawiera licencje i informacje o składnikach środowiska .NET. Na Windows OCR wymaga Visual C++ Redistributable x64; na Linuxie używa lokalnie zainstalowanego Tesseract.
