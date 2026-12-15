# ImagePimper

![ImagePimper](docs/images/icon256.png)

**DE:** Windows-Anwendung zum Konvertieren, Skalieren, Freistellen, Graustufen-Umwandeln und Umbenennen von Bildern – einzeln oder im Stapel.
**EN:** Windows application to convert, resize, cut out (remove background), grayscale and rename images – one at a time or in batches.

![Screenshot](docs/images/de_3_protokoll.png)

## Features

- 3-step workflow: **select images → define methods → run & protocol**
- Methods (combinable, order adjustable):
  - **Resize** – max. width/height in px or %, max. file size, interpolation (Lanczos …), upscaling
  - **Remove background** – GrabCut (OpenCV), background color or transparency
  - **Grayscale** – Rec.709/Rec.601/average/…, 1/2/4/8/16 bit, dithering
  - **Convert file type** – keeps EXIF/IPTC/XMP/ICC metadata (optional)
  - **Rename** – pattern with `[N]`, `[YMD]`, `[hms]`, `[C]` (start/step/digits), upper/lower case
- Formats: BMP, JPG, TIF, SVG, PNG, HEIC (read), GIF, WebP, AVIF, JPEG XL, JPEG 2000, ICO, TGA, PSD, PCX, QOI
- Image information dialog (technical data, EXIF, GPS, IPTC, XMP, ICC), internal viewer or external tool
- Overwrite protection with extra warning for originals, color-coded protocol, CSV export
- German and English UI, switchable at runtime

## Documentation

| | Markdown | Word |
|---|---|---|
| Deutsch | [Benutzerhandbuch_DE.md](docs/Benutzerhandbuch_DE.md) | [Benutzerhandbuch_DE.docx](docs/Benutzerhandbuch_DE.docx) |
| English | [UserManual_EN.md](docs/UserManual_EN.md) | [UserManual_EN.docx](docs/UserManual_EN.docx) |

Requirements and plan: [Prompt_verbessert.md](docs/Prompt_verbessert.md), [Umsetzungsplan.md](docs/Umsetzungsplan.md)

## Build

Requirements: Windows, .NET Framework 4.8 Developer Pack (or Visual Studio 2022), .NET SDK 8+.

```powershell
dotnet build ImagePimper.sln -c Release
dotnet test tests/ImagePimper.Tests/ImagePimper.Tests.csproj
```

Output: `src/ImagePimper/bin/x64/Release/net48/ImagePimper.exe` (x64).

## Project structure

```
src/ImagePimper.Core    image logic (formats, info, operations, naming, batch processing, texts DE/EN)
src/ImagePimper         WinForms UI (forms, method editors, settings)
tests/ImagePimper.Tests xUnit tests incl. 15×15 format conversion matrix
docs/                   manuals (MD + DOCX), screenshots
tools/md2docx.js        regenerates the .docx manuals from Markdown (npm install docx)
```

Adding a new method: implement `IImageOperation` (Core), derive an `OperationEditor` (UI), register it in `OperationRegistry` – see chapter 11 of the manual.

## Third-party libraries

- [Magick.NET](https://github.com/dlemstra/Magick.NET) (ImageMagick) – Apache 2.0
- [OpenCvSharp4](https://github.com/shimat/opencvsharp) (OpenCV) – Apache 2.0

## License / Lizenz

MIT – see [LICENSE](LICENSE). / MIT – siehe [LICENSE](LICENSE).
