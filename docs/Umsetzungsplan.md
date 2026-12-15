# ImagePimper – Umsetzungsplan

## Architektur

```
ImagePimper.sln
├─ src/ImagePimper.Core      (Klassenbibliothek, net48)   – Bildlogik ohne UI
│   ├─ Formats/               Formatregister (lesen/schreiben, Endungen)
│   ├─ Info/                  Bildinformationen + Metadaten (EXIF/IPTC/XMP)
│   ├─ Operations/            IImageOperation + Format, Größe, Freistellen, Graustufen
│   ├─ Naming/                Umbenennungsmuster [N] [YMD] [hms] [C]
│   └─ Processing/            BatchProcessor (Pipeline, Konfliktbehandlung, Protokoll)
├─ src/ImagePimper           (WinForms-Exe, net48, x64)
│   ├─ Localization/          String-Tabellen DE/EN, Umschaltung zur Laufzeit
│   ├─ Settings/              Benutzereinstellungen (XML in %APPDATA%)
│   ├─ Operations/            Einstellungs-Panels je Operation (OperationRegistry)
│   └─ Forms/                 Hauptfenster, Optionen, Bildinfo, Bildanzeige
└─ tests/ImagePimper.Tests   (xUnit, net48)
```

**Bibliotheken**
- **Magick.NET** (ImageMagick) – Lesen/Schreiben aller Formate inkl. HEIC und SVG, Metadaten, Resize, Graustufen.
- **OpenCvSharp4** – GrabCut-Segmentierung für das Freistellen.

**Erweiterbarkeit:** Eine neue Methode = eine Klasse `IImageOperation` (Core) + ein Panel
`OperationEditor` (UI) + ein Eintrag in `OperationRegistry`. Die Oberfläche baut die Liste
der Methoden dynamisch aus der Registry auf.

## Schritte und Prüfungen

| # | Schritt | Prüfung |
|---|---|---|
| 1 | Umgebung prüfen (SDK, Targeting Pack, Tools) | Versionen vorhanden |
| 2 | Prompt verbessern, Plan erstellen | Dokumente in `docs/` |
| 3 | Solution + Core (Formate, Bildinfo) | Build OK, Formattabelle zur Laufzeit ermittelt |
| 4 | Operationen + BatchProcessor + Umbenennung | Unit-Tests grün |
| 5 | UI (3 Bereiche, Dialoge, DE/EN, Optionen) | Build OK, Start + Screenshot |
| 6 | Icon | Multi-Size-ICO, im Fenster sichtbar |
| 7 | End-to-End-Test mit echten Testbildern | Protokoll grün/rot korrekt |
| 8 | Handbuch DE/EN als MD + DOCX | Dateien vorhanden, DOCX geprüft |
| 9 | GitHub-Vorbereitung | `.gitignore`, `README.md`, `git init` |
