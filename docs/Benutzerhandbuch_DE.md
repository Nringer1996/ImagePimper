# ImagePimper – Benutzerhandbuch

![ImagePimper](images/icon256.png)

Version 1.0 · Dezember 2026

## 1. Überblick

ImagePimper bearbeitet Bilder einzeln oder im Stapel. Folgende Methoden stehen zur Verfügung und lassen sich beliebig kombinieren:

- **Größe ändern**: maximale Breite, Höhe (Pixel oder Prozent) und maximale Dateigröße
- **Objekt freistellen**: das zentrale Objekt bleibt erhalten, die Umgebung wird durch eine Farbe oder Transparenz ersetzt
- **Graustufen**: wählbares Verfahren und wählbare Bit-Tiefe (1 bis 16 Bit)
- **Dateityp konvertieren**: zum Beispiel HEIC → JPG, BMP → PNG, PNG → WebP
- **Umbenennen**: neue Dateinamen nach einem Muster mit Datum, Uhrzeit und Zähler

Die Arbeit verläuft in drei Schritten, die als Registerkarten angeordnet sind:

1. **Bilder auswählen**
2. **Methoden festlegen**
3. **Ausführen & Protokoll**

## 2. Systemvoraussetzungen und Start

- Windows 10 oder 11, 64 Bit
- .NET Framework 4.8 (bei Windows 10/11 vorinstalliert)
- Zum Starten `ImagePimper.exe` ausführen. Eine Installation ist nicht nötig; der Programmordner kann kopiert werden.
- Dateien oder Ordner können auch direkt auf `ImagePimper.exe` gezogen oder als Befehlszeilenargumente übergeben werden. Sie landen dann sofort in der Bilderliste.

## 3. Schritt 1 – Bilder auswählen

![Schritt 1 – Bilder auswählen](images/de_1_bilder.png)

**Bilder hinzufügen**

- **Bilder hinzufügen...** (Strg+O) öffnet einen Dateidialog mit Mehrfachauswahl.
- **Ordner hinzufügen...** (Strg+Umschalt+O) übernimmt alle unterstützten Bilder eines Ordners. Mit **inkl. Unterordner** werden auch Unterordner durchsucht.
- **Drag & Drop**: Dateien und Ordner aus dem Explorer in das Fenster ziehen.
- Bilder dürfen aus beliebig vielen Ordnern stammen und unterschiedliche Dateitypen haben. Doppelte Einträge werden ignoriert, nicht unterstützte Dateitypen gemeldet.

**Die Liste** zeigt **Name**, **Endung**, **Quellpfad** und **Größe**. Ein Klick auf eine Spaltenüberschrift sortiert die Liste. Rechts erscheint eine Vorschau des markierten Bildes.

**Entfernen**: markierte Einträge mit **Entfernen** oder der Entf-Taste löschen, die ganze Liste mit **Alle entfernen**. Die Dateien selbst bleiben dabei unberührt.

### 3.1 Bildinformationen

Ein **Doppelklick** auf einen Eintrag (oder die Eingabetaste) öffnet den Dialog **Bildinformationen**.

![Bildinformationen](images/de_4_bildinfo.png)

Angezeigt werden, gruppiert:

| Gruppe | Inhalt (Beispiele) |
|---|---|
| Datei | Name, Ordner, Größe, Erstell-, Änderungs- und Zugriffsdatum, Attribute |
| Bild | Format, Breite, Höhe, Megapixel, Bit-Tiefe, Kanäle, Farbraum, Alphakanal, horizontale/vertikale Auflösung (DPI), Druckgröße, Kompression, geschätzte Qualität, Ausrichtung, Anzahl Farben, Seiten/Frames |
| EXIF | Kamerahersteller und -modell, Objektiv, Aufnahmezeitpunkt, Belichtung, Blende, ISO, Brennweite, Software ... |
| GPS | Rohwerte sowie Position in Dezimalgrad |
| IPTC / XMP | Titel, Stichwörter, Urheber, Bewertungen ... |
| Farbprofil (ICC) | Beschreibung, Hersteller, Copyright |

Über das Feld **Filter** lässt sich die Liste durchsuchen, **Alles kopieren** legt alle Werte als Text in die Zwischenablage.

### 3.2 Bild anzeigen

Das Kontextmenü (rechte Maustaste) bietet:

- **Bild anzeigen**: öffnet das Bild im konfigurierten externen Programm. Ist keines eingestellt, wird die interne Anzeige verwendet (siehe Kapitel 7).
- **Mit interner Anzeige öffnen**: immer die interne Anzeige.
- **Bildinformationen...**
- **Im Explorer anzeigen**
- **Entfernen**

Die **interne Anzeige** passt das Bild ins Fenster ein. Das Mausrad zoomt, mit gedrückter Maustaste lässt sich das Bild verschieben. Ein Doppelklick wechselt zwischen *Einpassen* und *100 %*. Tasten: `+`/`-` zoomen, `0` passt ein, `1` zeigt 100 %, `Esc` schließt das Fenster. Transparente Bereiche erscheinen als Schachbrettmuster. Die Leertaste in der Bilderliste öffnet das markierte Bild ebenfalls.

## 4. Schritt 2 – Methoden festlegen

![Schritt 2 – Methoden festlegen](images/de_2_methoden.png)

Links steht die Liste der **Methoden**.

- **Haken setzen** aktiviert eine Methode. Es können beliebig viele gleichzeitig aktiv sein.
- **Markieren** zeigt rechts die Einstellungen der Methode.
- **▲ / ▼** ändern die Reihenfolge. Die Methoden laufen von oben nach unten ab.
- Mit **⤓** gekennzeichnete Methoden (*Dateityp konvertieren*, *Umbenennen*) wirken beim Speichern und stehen immer am Ende.

Alle Einstellungen werden automatisch gespeichert.

### 4.1 Größe ändern

| Einstellung | Bedeutung |
|---|---|
| Max. Breite | Zielbreite in **px** oder **%** der Originalbreite |
| Max. Höhe | Zielhöhe in **px** oder **%** der Originalhöhe |
| Max. Dateigröße | Obergrenze der erzeugten Datei in KB |
| Interpolation | Lanczos (empfohlen), Mitchell, Bikubisch, Bilinear, Nächster Nachbar |
| Vergrößern erlauben | Ist der Zielwert größer als das Bild, wird hochgerechnet (interpoliert) |

- Breite und Höhe bilden einen **Rahmen**. Das Bild wird **proportional** so skaliert, dass es hineinpasst; das Seitenverhältnis bleibt immer erhalten.
- Beim **Vergrößern** sorgt die Interpolation (Lanczos oder Mitchell) für weiche Kanten statt Treppchen. Im Protokoll erscheint dazu ein Hinweis.
- Die **maximale Dateigröße** wird zuletzt beim Speichern erzwungen. Bei verlustbehafteten Formaten (JPEG, WebP, AVIF, JPEG XL, JPEG 2000) sinkt zuerst die Qualität (bis minimal 30), danach wird das Bild schrittweise verkleinert. Bei verlustfreien Formaten (PNG, BMP, TIFF ...) wird nur verkleinert.

### 4.2 Objekt freistellen

Diese Methode erkennt das zentrale Objekt eines Bildes und ersetzt die Umgebung.

| Einstellung | Bedeutung |
|---|---|
| Hintergrundfarbe | Frei wählbar über den Farbdialog (**Farbe wählen...** oder Klick auf das Farbfeld) |
| Transparent statt Farbe | Der Hintergrund wird durchsichtig. Das funktioniert nur bei Zielformaten mit Alphakanal (PNG, TIFF, WebP, GIF, AVIF, ...); bei anderen wird die Farbe verwendet. |
| Randbereich (%) | Dieser Rand gilt als sicherer Hintergrund. Das Objekt sollte ihn nicht berühren. Standard: 5 % |
| Iterationen | Anzahl der Optimierungsdurchläufe (1–20). Mehr Durchläufe bedeuten genauere Ergebnisse, kosten aber Zeit. |
| Kantenweichheit (px) | Weicher Übergang an der Objektkante. 0 ergibt eine harte Kante. |
| Analysegröße (px) | Die Erkennung arbeitet auf einer verkleinerten Kopie, die Maske wird danach auf Originalgröße gebracht. |
| Objekt liegt mittig | Startannahme: Das Objekt ist eine Ellipse in der Bildmitte, die Ecken sind eher Hintergrund. Empfohlen. |

**Verfahren:** GrabCut (OpenCV) mit anschließender Bereinigung. Kleine Störflecken werden entfernt, kleine Löcher geschlossen, nur die dominanten Objektteile bleiben.

**Grenzen:** Gute Ergebnisse liefert ein klar abgegrenztes Objekt vor einem ruhigen Hintergrund, etwa ein Produktfoto oder ein Porträt vor einer Wand. Problematisch sind:

- Objekte, die den Bildrand berühren
- Hintergrundbereiche, deren Farbe am Rand nicht vorkommt
- Objekt und Hintergrund in sehr ähnlichen Farben
- Motive ohne erkennbares Hauptobjekt

Vor einem großen Stapel lohnt deshalb ein Blick in die **Vorschau** (Kapitel 4.6).

### 4.3 Graustufen

| Einstellung | Bedeutung |
|---|---|
| Verfahren | Luminanz Rec. 709 (empfohlen, sRGB), Luma Rec. 601 (klassisch), Mittelwert, Helligkeit (HSL), Maximum (HSV), quadratischer Mittelwert (RMS) |
| Bit-Tiefe | 1 Bit (schwarz/weiß), 2, 4, 8 oder 16 Bit |
| Dithering | Floyd-Steinberg-Fehlerstreuung bei weniger als 8 Bit. Damit wirken Verläufe trotz weniger Graustufen natürlich. |

Unter dem Verfahren steht jeweils die verwendete Formel. Kann das Zielformat die gewählte Bit-Tiefe nicht speichern, wird sie auf die nächstmögliche angehoben und das Protokoll meldet es. Beispiele: JPEG speichert immer 8 Bit, BMP höchstens 8 Bit. Die reduzierte Anzahl Graustufen bleibt dabei erhalten. Empfehlung: PNG oder TIFF für 1, 2, 4 und 16 Bit.

### 4.4 Dateityp konvertieren

| Einstellung | Bedeutung |
|---|---|
| Zielformat | Alle schreibbaren Formate (siehe Kapitel 8) |
| Qualität | 1–100, nur für verlustbehaftete Formate |

- Unter dem Format stehen dessen Eigenschaften: verlustbehaftet ja/nein, Transparenz, Bit-Tiefe, Endungen.
- Ist diese Methode **nicht aktiv**, behält jede Datei ihren ursprünglichen Typ und ihre ursprüngliche Endung.
- **Metadaten** (EXIF, IPTC, XMP, Farbprofil) werden übernommen, soweit das Zielformat sie speichern kann. Abschaltbar ist das über **Metadaten des Originals übernehmen** unter *Ausgabe* oder als Vorgabe in den Optionen.
- Bei Formaten ohne Transparenz (JPEG, BMP, PCX) werden durchsichtige Bereiche **weiß** hinterlegt. Das Protokoll gibt dazu einen Hinweis.
- Fotos werden anhand der EXIF-Ausrichtung automatisch gedreht (abschaltbar in den Optionen).

### 4.5 Umbenennen

Diese Methode kann allein verwendet werden (reine Umbenennung) oder mit allen anderen Methoden kombiniert werden.

| Platzhalter | Ergebnis | Beispiel |
|---|---|---|
| `[N]` | alter Dateiname ohne Endung | `IMG_4711` |
| `[YMD]` | Datum JJJJMMTT | `20261214` |
| `[hms]` | Uhrzeit hhmmss | `153045` |
| `[C]` | Zähler | `001` |

Die Platzhalter lassen sich über die Schaltflächen einfügen; Groß- und Kleinschreibung der Platzhalter spielt keine Rolle.

| Einstellung | Bedeutung |
|---|---|
| Zähler: Startwert, Schrittweite, Stellen | z. B. Start 10, Schritt 5, 4 Stellen ergibt 0010, 0015, 0020 ... |
| Groß-/Kleinschreibung | unverändert, GROSSBUCHSTABEN oder kleinbuchstaben. Gilt für Name **und** Endung. |
| Datum/Zeit aus | Start der Verarbeitung (für alle Dateien gleich), Änderungsdatum der Datei oder Aufnahmedatum (EXIF, sonst Änderungsdatum) |

Die Zeile **Beispiel** zeigt das Ergebnis sofort an.

- Die **Endung** richtet sich nach dem Dateityp: bei Konvertierung die des neuen Formats, sonst die bisherige.
- Ergeben zwei Dateien denselben Namen, erhält die zweite automatisch `_2`, `_3` ... und das Protokoll meldet einen Hinweis.
- Unzulässige Zeichen (`\ / : * ? " < > |`) werden durch `_` ersetzt.
- Ist **nur** *Umbenennen* aktiv (keine Bildänderung, kein Formatwechsel, Metadaten übernehmen), wird die Datei **unverändert kopiert**. Es geht also keine Qualität verloren.

### 4.6 Ausgabe

| Einstellung | Bedeutung |
|---|---|
| Zielverzeichnis | Frei wählbar über **...** oder per Eingabe. Es wird beim nächsten Programmstart wiederhergestellt. **Öffnen** zeigt den Ordner im Explorer. |
| Metadaten des Originals übernehmen | EXIF, IPTC, XMP und Farbprofil in die neue Datei übernehmen |
| Vorhandene Dateien ohne Nachfrage überschreiben | Existierende Zieldateien werden ohne Rückfrage ersetzt |
| Vorschau (ausgewähltes Bild) | Wendet alle aktiven Methoden auf das markierte Bild an und zeigt das Ergebnis, ohne etwas im Zielverzeichnis zu speichern |

**Überschreibschutz:** Existiert eine Zieldatei bereits, fragt ImagePimper nach: *Ja*, *Ja, alle*, *Nein*, *Nein, keine* oder *Abbrechen*. Liegt das Zielverzeichnis dort, wo auch die Originale liegen, und würde eine **Originaldatei** überschrieben, erscheint eine besonders deutliche Warnung. Existiert das Zielverzeichnis noch nicht, bietet ImagePimper an, es anzulegen.

## 5. Schritt 3 – Ausführen & Protokoll

![Schritt 3 – Ausführen und Protokoll](images/de_3_protokoll.png)

- **Start** (oder F5 von überall) startet die Verarbeitung, **Abbrechen** (Umschalt+F5) stoppt sie nach der aktuellen Datei.
- Ein Fortschrittsbalken zeigt den Stand („3 / 10“).
- Das Protokoll zeigt je Datei die **Quelldatei** und die **Zieldatei**, jeweils in zwei Zeilen: oben der Dateiname (fett), darunter der Pfad (grau). Daneben stehen das **Ergebnis** (Abmessungen vorher/nachher, Dateigröße, Hinweise) und die **Dauer**.

| Farbe | Bedeutung |
|---|---|
| Grün | Erfolgreich |
| Hellgrün/gelblich | Erfolgreich mit Hinweis (z. B. vergrößert, Qualität reduziert, Name angepasst) |
| Rot | Fehler, die Datei wurde nicht geschrieben (Meldung im Ergebnis) |
| Grau | Übersprungen (nicht überschrieben) oder abgebrochen |

- Über der Liste steht eine **Zusammenfassung**.
- **Doppelklick** auf eine Zeile zeigt die Zieldatei an. Das Kontextmenü bietet *Zieldatei anzeigen*, *Quelldatei anzeigen*, *Bildinformationen der Zieldatei* und *Im Explorer anzeigen*.
- **Protokoll exportieren...** speichert das Protokoll als CSV (Semikolon-getrennt, UTF-8), **Protokoll leeren** löscht die Anzeige.

## 6. Sprache

Die Oberfläche gibt es auf **Deutsch** und **Englisch**. Umschalten lässt sie sich über **Extras → Sprache / Language** oder im Optionen-Dialog. Die Umstellung wirkt sofort in allen offenen Fenstern, ein Neustart ist nicht nötig.

## 7. Optionen (Extras → Optionen...)

| Bereich | Einstellung |
|---|---|
| Allgemein | Sprache |
| Bildanzeige | **Externes Programm** (Pfad zur .exe) und **Argumente**. `{0}` wird durch den Dateipfad ersetzt, Standard ist `"{0}"`. Leer oder **Intern** bedeutet interne Anzeige. |
| Verarbeitung | Metadaten übernehmen (Vorgabe), ohne Nachfrage überschreiben, Bilder anhand der EXIF-Ausrichtung drehen, Qualität für verlustbehaftete Formate, SVG-Rasterauflösung (DPI, Standard 96) |

Beispiele für externe Programme:

- IrfanView: `C:\Program Files\IrfanView\i_view64.exe`
- Paint: `mspaint.exe`

Alle Einstellungen liegen in `%APPDATA%\ImagePimper\settings.xml`. Gespeichert werden unter anderem das Zielverzeichnis, die aktiven Methoden und ihre Reihenfolge sowie die Fensterposition.

## 8. Unterstützte Dateiformate

| Format | Endungen | Lesen | Schreiben | Hinweise |
|---|---|:-:|:-:|---|
| BMP | .bmp, .dib | ✔ | ✔ | max. 8 Bit/Kanal |
| JPEG | .jpg, .jpeg, .jpe, .jfif | ✔ | ✔ | keine Transparenz, immer 8 Bit |
| TIFF | .tif, .tiff | ✔ | ✔ | LZW-Kompression, 1–16 Bit, mehrseitig: nur Seite 1 |
| SVG | .svg | ✔ | ✔* | *wird gerastert, siehe unten |
| PNG | .png | ✔ | ✔ | 1–16 Bit, Transparenz |
| **HEIC/HEIF** | .heic, .heif | ✔ | **✖** | **nur lesbar**, siehe unten |
| GIF | .gif | ✔ | ✔ | max. 256 Farben; Animationen: nur erstes Bild |
| WebP | .webp | ✔ | ✔ | verlustbehaftet, Transparenz |
| AVIF | .avif | ✔ | ✔ | verlustbehaftet, Transparenz |
| JPEG XL | .jxl | ✔ | ✔ | |
| JPEG 2000 | .jp2, .j2k | ✔ | ✔ | |
| ICO | .ico | ✔ | ✔ | max. 256 × 256 px, wird automatisch verkleinert |
| TGA | .tga | ✔ | ✔ | |
| PSD | .psd | ✔ | ✔ | zusammengefügtes Bild, keine Ebenen |
| PCX | .pcx | ✔ | ✔ | keine Transparenz |
| QOI | .qoi | ✔ | ✔ | |

Alle Kombinationen aus Quell- und Zielformat wurden automatisiert getestet (15 Quellformate × 15 Zielformate). HEIC als Quelle ist darin nicht enthalten, weil sich ohne HEIC-Encoder keine Testdatei erzeugen lässt; das Lesen erfolgt über die in der Bibliothek enthaltene libheif.

**Nicht mögliche bzw. eingeschränkte Konstellationen**

- **→ HEIC:** HEIC kann gelesen, aber **nicht geschrieben** werden. Der dafür nötige HEVC-Encoder ist aus Patent- und Lizenzgründen nicht in der Bildbibliothek enthalten. HEIC steht deshalb nicht als Zielformat zur Auswahl; das Protokoll meldet es als Fehler, falls es doch angefordert wird. Gleichwertige moderne Alternativen sind **AVIF** und **JPEG XL** (vergleichbare Kompression, Transparenz).
- **→ SVG:** SVG ist ein Vektorformat. Ein Foto lässt sich nicht sinnvoll vektorisieren; ImagePimper bettet das Bild deshalb als PNG in eine gültige SVG-Datei ein. Metadaten werden dabei nicht übernommen.
- **SVG →:** SVG-Dateien werden mit der eingestellten Rasterauflösung (Standard 96 DPI) in Pixel umgerechnet. Für große Ausgaben die SVG-Auflösung in den Optionen erhöhen oder *Größe ändern* mit *Vergrößern erlauben* nutzen.
- **Transparenz → JPEG/BMP/PCX:** Durchsichtige Bereiche werden weiß hinterlegt. Beim Freistellen wird stattdessen die gewählte Hintergrundfarbe verwendet.
- **→ ICO:** Bilder über 256 × 256 Pixel werden automatisch proportional verkleinert.
- **Mehrseitige / animierte Dateien** (TIFF, GIF, WebP): Verarbeitet wird nur die erste Seite bzw. das erste Bild.
- **Bit-Tiefen:** Formate, die eine gewählte Graustufen-Tiefe nicht speichern können, sind in Kapitel 4.3 beschrieben.
- **Metadaten:** EXIF/XMP/ICC werden von JPEG, PNG, TIFF, WebP, AVIF, JPEG XL und HEIC unterstützt. BMP, GIF, ICO, TGA, PCX, QOI und SVG speichern keine oder kaum Metadaten.

## 9. Tastenkürzel

| Taste | Funktion |
|---|---|
| Strg+O | Bilder hinzufügen |
| Strg+Umschalt+O | Ordner hinzufügen |
| Entf | markierte Bilder aus der Liste entfernen |
| Eingabe / Doppelklick | Bildinformationen |
| Leertaste | Bild anzeigen |
| F5 | Verarbeitung starten |
| Umschalt+F5 | Verarbeitung abbrechen |
| F1 | Benutzerhandbuch öffnen |

## 10. Fehlerbehebung

| Problem | Lösung |
|---|---|
| „Dateityp kann nicht gelesen werden“ | Die Datei hat eine nicht unterstützte Endung oder ist beschädigt. |
| „Zielformat kann nicht geschrieben werden“ | Ein anderes Zielformat wählen (z. B. AVIF statt HEIC). |
| Freistellen entfernt Teile des Objekts | Randbereich verkleinern, Iterationen und Analysegröße erhöhen. Das Objekt darf den Rand nicht berühren. |
| Freistellen lässt Hintergrund stehen | Randbereich vergrößern, *Objekt liegt mittig* aktivieren |
| Max. Dateigröße wird nicht erreicht | Ein verlustbehaftetes Format (JPEG, WebP, AVIF) wählen. Sehr kleine Grenzen sind bei verlustfreien Formaten nicht erreichbar. |
| Externer Betrachter startet nicht | Pfad und Argumente in den Optionen prüfen. ImagePimper fällt automatisch auf die interne Anzeige zurück. |

## 11. Für Entwickler: neue Methoden ergänzen

Die Oberfläche ist so aufgebaut, dass neue Konvertierungsmethoden ohne Umbau ergänzt werden können:

1. Im Projekt **ImagePimper.Core** eine Klasse anlegen, die `IImageOperation` implementiert (`Apply(MagickImage, ProcessingContext)`).
2. Im Projekt **ImagePimper** ein Einstellungs-Panel von `OperationEditor` ableiten.
3. In `OperationRegistry.All` einen `OperationDescriptor` eintragen (Id, Titel, Beschreibung, Editor, Operation).
4. Texte in `Strings.cs` (Deutsch und Englisch) ergänzen und die Einstellungen in `AppSettings` aufnehmen.

Die Methodenliste, die Reihenfolge, die Statusleiste und die Vorschau übernehmen die neue Methode automatisch.

**Verwendete Bibliotheken:** Magick.NET (ImageMagick, Apache-2.0-Lizenz) und OpenCvSharp4 (OpenCV, Apache-2.0-Lizenz).
