# ImagePimper – überarbeiteter Prompt

> Überarbeitete, strukturierte Fassung von `Prompt.txt`. Inhaltlich unverändert, aber
> geordnet, Unklarheiten aufgelöst (⇒ markiert die getroffene Entscheidung) und um
> prüfbare Abnahmekriterien ergänzt.

## 1. Arbeitsauftrag

1. Prompt analysieren und verbessern (dieses Dokument).
2. Einen Umsetzungsplan erstellen (`docs/Umsetzungsplan.md`).
3. Den Plan schrittweise umsetzen und **nach jedem Schritt das Zwischenergebnis prüfen**
   (Build, Tests, Sichtprüfung).

## 2. Rahmendaten

| Punkt | Vorgabe |
|---|---|
| Name | **ImagePimper** |
| Art | Windows-Desktop-Anwendung mit grafischer Oberfläche (⇒ WinForms) |
| Sprache / Framework | C#, **.NET Framework 4.8** |
| Projektpfad | `C:\Daten\AiProjects\20261214 ImagePimper` |
| UI-Sprachen | Deutsch und Englisch, umschaltbar über Menü **und** Optionen-Dialog, ohne Neustart |
| Icon | Eigenes, ansprechendes Anwendungs-Icon |
| Dokumentation | Benutzerhandbuch **Deutsch und Englisch**, jeweils als **Markdown und Word (.docx)** |
| Versionsverwaltung | Später Upload nach GitHub in ein leeres Repository ⇒ Projekt wird git-tauglich vorbereitet (`.gitignore`, `README.md`), aber nicht gepusht |

## 3. Funktionale Anforderungen

Die Oberfläche ist in **drei Arbeitsbereiche** gegliedert. Die Anordnung der Controls ist frei,
muss aber **erweiterbar** sein: Neue Konvertierungsmethoden sollen sich später ohne Umbau
der Oberfläche ergänzen lassen (⇒ Plug-in-artige Operationen mit eigenem Einstellungs-Panel).

### 3.1 Bereich 1 – Bildauswahl

- Bilder aus **beliebigen Ordnern** und mit **unterschiedlichen Dateitypen** zu einer Liste zusammenstellen
  (Dateien hinzufügen, Ordner hinzufügen, Drag & Drop).
- Anzeige in einem Grid mit den Spalten **Name, Endung, Quellpfad**.
- Einträge können wieder **entfernt** werden (einzeln, Auswahl, alle).
- **Pflichtformate:** BMP, JPG, TIF, SVG, PNG, HEIC. Weitere unterstützte Formate sind erwünscht
  (⇒ zusätzlich GIF, WEBP, ICO, TGA, AVIF, PSD, JP2 u. a., soweit die Bildbibliothek sie lesen kann).
- **Doppelklick** auf einen Eintrag öffnet einen **Detaildialog** mit allen ermittelbaren Informationen:
  technische Daten (Breite, Höhe, Farbtiefe, Farbraum, horizontale/vertikale Auflösung in DPI, Kompression …),
  Dateidaten (Größe, Erstell-/Änderungsdatum) und Metadaten (EXIF: Aufnahmezeitpunkt, Kamera, Objektiv, GPS … ; IPTC/XMP).
- **Kontextmenü (rechte Maustaste) → „Bild anzeigen“**:
  - Standard: **interne Anzeige** (eigenes Fenster mit Zoom).
  - Optional: **externes Programm** (Pfad + Argumente im Optionen-Dialog); ist eines konfiguriert, wird es verwendet.

### 3.2 Bereich 2 – Konvertierungsmethoden

Methoden sind **einzeln oder kombiniert** wählbar; kombiniert laufen sie **nacheinander** in einer
vom Anwender festlegbaren Reihenfolge ab.

**a) Dateityp konvertieren**
- Zielformate: dieselben wie in 3.1, soweit schreibbar.
- Nicht mögliche Kombinationen (z. B. Format nur lesbar) werden **dokumentiert** und bei der Ausführung
  im Protokoll **gemeldet**.
- Bild-Metadaten des Originals werden **übernommen**, außer der Anwender deaktiviert dies
  (⇒ Checkbox in der UI, Vorgabewert im Optionen-Dialog).

**b) Größe ändern**
- Maximale **Dateigröße** (KB).
- Maximale **Breite** – in Pixel oder Prozent.
- Maximale **Höhe** – in Pixel oder Prozent.
- Seitenverhältnis bleibt erhalten. Bei **Vergrößerung** wird hochwertig **interpoliert**
  (⇒ wählbarer Filter, Standard Lanczos), damit das Bild nicht pixelig wird.

**c) Objekt freistellen**
- Bei Bildern mit einem **zentralen Objekt** bleibt nur das Objekt erhalten; die Umgebung wird
  durch eine frei wählbare **Farbe (Farbdialog)** ersetzt (⇒ optional transparent).
- Qualität „bestmöglich“; bei unspezifischen Motiven werden keine Wunder erwartet
  (⇒ GrabCut-Segmentierung mit OpenCV).

**d) Graustufen**
- **Verfahren** wählbar (z. B. Rec.601, Rec.709, Mittelwert, Helligkeit …).
- **Bit-Tiefe** wählbar (1, 2, 4, 8, 16 Bit) inkl. Dithering-Option.

**e) Umbenennen** (auch als **einzige** Methode wählbar, mit allen anderen kombinierbar)
- Platzhalter:
  - `[N]` – alter Dateiname ohne Endung
  - `[YMD]` – Datum (JJJJMMTT)
  - `[hms]` – Uhrzeit (hhmmss)  *(im Original-Prompt als `{hms]` vertippt)*
  - `[C]` – Zähler mit einstellbarem **Startwert, Schrittweite, Stellenanzahl**
- Option **Groß-/Kleinschreibung** (unverändert / GROSS / klein) für Name **und** Endung.
- Die Endung ergibt sich aus dem (neuen oder unveränderten) Dateityp.

**Gemeinsame Ausgabe-Einstellungen**
- Frei wählbares **Zielverzeichnis**, das beim nächsten Programmstart **wiederhergestellt** wird.
- Existiert eine Zieldatei bereits (insbesondere wenn das Zielverzeichnis Originale enthält), wird
  **vor dem Überschreiben gefragt**. Optional: **ohne Nachfrage überschreiben**.

### 3.3 Bereich 3 – Ausführung und Protokoll

- Start (und Abbruch) des Vorgangs mit Fortschrittsanzeige.
- Ergebnis-Grid mit **Quelldatei, Zieldatei, Ergebnis**.
- Kompakte Darstellung: je Datei **Dateiname (fett) oben, Pfad (grau) darunter** in einer Zelle.
- Erfolgreiche Konvertierung **grün**, fehlgeschlagene **rot** hinterlegt.

### 3.4 Optionen

- ⇒ Ein Optionen-Dialog wird benötigt: Sprache, externer Betrachter, Überschreiben ohne Nachfrage,
  Metadaten übernehmen (Vorgabe), Qualität für verlustbehaftete Formate, SVG-Rasterauflösung.
- Alle Einstellungen werden benutzerspezifisch gespeichert.

## 4. Abnahmekriterien

- [ ] Lösung baut ohne Fehler (Release, x64).
- [ ] Automatisierte Tests für Umbenennung, Formatkonvertierung, Größenänderung, Graustufen, Freistellen laufen grün.
- [ ] Alle Pflichtformate lesbar; schreibbare Formate getestet; Einschränkungen dokumentiert.
- [ ] Sprachumschaltung DE/EN wirkt sofort auf alle sichtbaren Texte.
- [ ] Zielverzeichnis und Einstellungen bleiben nach Neustart erhalten.
- [ ] Handbuch DE + EN als `.md` und `.docx` liegen in `docs/`.
