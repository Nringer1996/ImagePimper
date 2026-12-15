# ImagePimper – User Manual

![ImagePimper](images/icon256.png)

Version 1.0 · December 2026

## 1. Overview

ImagePimper processes images one at a time or in batches. The following methods are available and can be combined freely:

- **Resize**: maximum width, height (pixels or percent) and maximum file size
- **Remove background**: keeps the central object and replaces the surrounding with a color or transparency
- **Grayscale**: selectable method and bit depth (1 to 16 bit)
- **Convert file type**: for example HEIC → JPG, BMP → PNG, PNG → WebP
- **Rename**: new file names from a pattern with date, time and counter

The work is done in three steps, arranged as tabs:

1. **Select images**
2. **Define methods**
3. **Run & protocol**

## 2. Requirements and start

- Windows 10 or 11, 64-bit
- .NET Framework 4.8 (preinstalled on Windows 10/11)
- Run `ImagePimper.exe`. No installation is needed; the program folder can be copied.
- You can also drop files or folders onto `ImagePimper.exe` or pass them as command line arguments. They are added to the image list right away.

## 3. Step 1 – Select images

![Step 1 – Select images](images/en_1_images.png)

**Adding images**

- **Add images...** (Ctrl+O) opens a file dialog with multi-select.
- **Add folder...** (Ctrl+Shift+O) adds all supported images of a folder. With **incl. subfolders**, subfolders are searched too.
- **Drag & drop**: drag files and folders from Explorer into the window.
- Images may come from any number of folders and have different file types. Duplicates are ignored; unsupported file types are reported.

**The list** shows **Name**, **Extension**, **Source path** and **Size**. Click a column header to sort. A preview of the selected image appears on the right.

**Removing**: remove selected entries with **Remove** or the Del key, or clear the whole list with **Remove all**. The files themselves are not touched.

### 3.1 Image information

**Double-click** an entry (or press Enter) to open the **Image information** dialog.

![Image information](images/en_4_info.png)

The information is grouped:

| Group | Content (examples) |
|---|---|
| File | Name, folder, size, created/modified/accessed dates, attributes |
| Image | Format, width, height, megapixels, bit depth, channels, color space, alpha channel, horizontal/vertical resolution (DPI), print size, compression, estimated quality, orientation, number of colors, pages/frames |
| EXIF | Camera make and model, lens, capture time, exposure, aperture, ISO, focal length, software ... |
| GPS | Raw values and position in decimal degrees |
| IPTC / XMP | Title, keywords, creator, ratings ... |
| Color profile (ICC) | Description, manufacturer, copyright |

Use **Filter** to search the list. **Copy all** puts every value on the clipboard as text.

### 3.2 Viewing an image

The context menu (right mouse button) offers:

- **View image**: opens the image in the configured external program. If none is set, the internal viewer is used (see chapter 7).
- **Open in internal viewer**: always uses the internal viewer.
- **Image information...**
- **Show in Explorer**
- **Remove**

The **internal viewer** fits the image to the window. The mouse wheel zooms, and dragging with the mouse moves the image. A double-click switches between *Fit* and *100 %*. Keys: `+`/`-` zoom, `0` fits, `1` shows 100 %, `Esc` closes the window. Transparent areas are shown as a checkerboard. Pressing Space in the image list also opens the selected image.

## 4. Step 2 – Define methods

The **Methods** list is on the left.

- **Checking** a method activates it. Any number of methods can be active at the same time.
- **Selecting** a method shows its settings on the right.
- **▲ / ▼** change the order. Methods run from top to bottom.
- Methods marked **⤓** (*Convert file type*, *Rename*) apply when the file is saved and always come last.

All settings are saved automatically.

### 4.1 Resize

| Setting | Meaning |
|---|---|
| Max. width | Target width in **px** or **%** of the original width |
| Max. height | Target height in **px** or **%** of the original height |
| Max. file size | Upper limit of the written file in KB |
| Interpolation | Lanczos (recommended), Mitchell, Bicubic, Bilinear, Nearest neighbor |
| Allow enlarging | If the target value is larger than the image, it is scaled up (interpolated) |

- Width and height form a **box**. The image is scaled **proportionally** to fit into it; the aspect ratio is always kept.
- When **enlarging**, interpolation (Lanczos or Mitchell) produces smooth edges instead of jagged pixels. The protocol shows a note.
- The **maximum file size** is enforced last, when saving. For lossy formats (JPEG, WebP, AVIF, JPEG XL, JPEG 2000), quality is lowered first (down to 30), then the image is scaled down step by step. For lossless formats (PNG, BMP, TIFF ...), the image is only scaled down.

### 4.2 Remove background

This method detects the central object of an image and replaces its surroundings.

| Setting | Meaning |
|---|---|
| Background color | Any color from the color dialog (**Choose color...** or click the color swatch) |
| Transparent instead of color | The background becomes see-through. This only works for target formats with an alpha channel (PNG, TIFF, WebP, GIF, AVIF, ...); otherwise the color is used. |
| Border area (%) | This border is treated as certain background. The object should not touch it. Default: 5 % |
| Iterations | Number of optimization passes (1–20). More passes give more accurate results but take longer. |
| Edge softness (px) | Soft transition at the object edge. 0 gives a hard edge. |
| Analysis size (px) | Detection runs on a scaled-down copy; the mask is then scaled back to full size. |
| Object is centered | Initial guess: the object is an ellipse in the center and the corners are probably background. Recommended. |

**Method:** GrabCut (OpenCV) followed by a clean-up. Small specks are removed, small holes are closed, and only the dominant object parts are kept.

**Limits:** Results are good for a clearly separated object in front of a calm background, such as a product photo or a portrait in front of a wall. Difficult cases are:

- Objects that touch the image border
- Background areas in colors that do not appear at the border
- Object and background in very similar colors
- Scenes without a clear main object

Before a large batch, it is worth checking the **Preview** (chapter 4.6).

### 4.3 Grayscale

| Setting | Meaning |
|---|---|
| Method | Luminance Rec. 709 (recommended, sRGB), Luma Rec. 601 (classic), Average, Lightness (HSL), Maximum (HSV), Root mean square (RMS) |
| Bit depth | 1 bit (black/white), 2, 4, 8 or 16 bit |
| Dithering | Floyd-Steinberg error diffusion for less than 8 bit. Gradients still look natural with few gray levels. |

The formula of each method is shown below it. If the target format cannot store the chosen bit depth, the depth is raised to the nearest possible one and the protocol reports it. For example, JPEG always stores 8 bit and BMP at most 8 bit. The reduced number of gray levels is kept. Recommendation: PNG or TIFF for 1, 2, 4 and 16 bit.

### 4.4 Convert file type

| Setting | Meaning |
|---|---|
| Target format | All writable formats (see chapter 8) |
| Quality | 1–100, lossy formats only |

- Below the format, its properties are shown: lossy yes/no, transparency, bit depth, extensions.
- If this method is **not active**, every file keeps its original type and extension.
- **Metadata** (EXIF, IPTC, XMP, color profile) is kept as far as the target format can store it. You can switch this off with **Keep metadata of the original** under *Output*, or as a default in the options.
- For formats without transparency (JPEG, BMP, PCX), transparent areas are filled with **white**. The protocol shows a note.
- Photos are rotated automatically according to their EXIF orientation (can be switched off in the options).

### 4.5 Rename

This method can be used on its own (pure renaming) or combined with all other methods.

| Placeholder | Result | Example |
|---|---|---|
| `[N]` | old file name without extension | `IMG_4711` |
| `[YMD]` | date YYYYMMDD | `20261214` |
| `[hms]` | time hhmmss | `153045` |
| `[C]` | counter | `001` |

The placeholders can be inserted with the buttons; they are not case-sensitive.

| Setting | Meaning |
|---|---|
| Counter: start, step, digits | e.g. start 10, step 5, 4 digits gives 0010, 0015, 0020 ... |
| Upper/lower case | unchanged, UPPER CASE or lower case. Applies to the name **and** the extension. |
| Date/time from | Start of processing (the same for all files), file modification date, or capture date (EXIF, else modification date) |

The **Example** line shows the result immediately.

- The **extension** follows the file type: the new format's extension when converting, otherwise the existing one.
- If two files end up with the same name, the second automatically gets `_2`, `_3` ... and the protocol shows a note.
- Invalid characters (`\ / : * ? " < > |`) are replaced by `_`.
- If **only** *Rename* is active (no image change, no format change, metadata kept), the file is **copied unchanged**, so no quality is lost.

### 4.6 Output

| Setting | Meaning |
|---|---|
| Target folder | Choose it with **...** or type it in. It is restored on the next program start. **Open** shows the folder in Explorer. |
| Keep metadata of the original | Copy EXIF, IPTC, XMP and the color profile into the new file |
| Overwrite existing files without asking | Existing target files are replaced without a prompt |
| Preview (selected image) | Applies all active methods to the selected image and shows the result without saving anything to the target folder |

**Overwrite protection:** If a target file already exists, ImagePimper asks: *Yes*, *Yes to all*, *No*, *No to all* or *Cancel*. If the target folder is where the originals are and an **original file** would be overwritten, a particularly clear warning is shown. If the target folder does not exist yet, ImagePimper offers to create it.

## 5. Step 3 – Run & protocol

![Step 3 – Run and protocol](images/en_3_protocol.png)

- **Start** (or F5 from anywhere) starts processing. **Cancel** (Shift+F5) stops after the current file.
- A progress bar shows the status ("3 / 10").
- For each file, the protocol shows the **source file** and the **target file** in two lines: the file name on top (bold) and the path below (gray). Next to them are the **result** (dimensions before/after, file size, notes) and the **duration**.

| Color | Meaning |
|---|---|
| Green | Successful |
| Light green/yellowish | Successful with a note (e.g. enlarged, quality reduced, name adjusted) |
| Red | Error, the file was not written (message in the result column) |
| Gray | Skipped (not overwritten) or cancelled |

- A **summary** appears above the list.
- **Double-click** a row to view the target file. The context menu offers *View target file*, *View source file*, *Image information of target file* and *Show in Explorer*.
- **Export protocol...** saves the protocol as CSV (semicolon-separated, UTF-8). **Clear protocol** clears the view.

## 6. Language

The user interface is available in **German** and **English**. Switch it via **Tools → Language / Sprache** or in the options dialog. The change applies immediately to all open windows; no restart is needed.

## 7. Options (Tools → Options...)

| Area | Setting |
|---|---|
| General | Language |
| Image viewer | **External program** (path to the .exe) and **Arguments**. `{0}` is replaced by the file path; the default is `"{0}"`. Empty or **Internal** means the internal viewer. |
| Processing | Keep metadata (default), overwrite without asking, rotate by EXIF orientation, quality for lossy formats, SVG rasterization (DPI, default 96) |

Examples of external programs:

- IrfanView: `C:\Program Files\IrfanView\i_view64.exe`
- Paint: `mspaint.exe`

All settings are stored in `%APPDATA%\ImagePimper\settings.xml`. Among other things, this includes the target folder, the active methods and their order, and the window position.

## 8. Supported file formats

| Format | Extensions | Read | Write | Notes |
|---|---|:-:|:-:|---|
| BMP | .bmp, .dib | ✔ | ✔ | max. 8 bit/channel |
| JPEG | .jpg, .jpeg, .jpe, .jfif | ✔ | ✔ | no transparency, always 8 bit |
| TIFF | .tif, .tiff | ✔ | ✔ | LZW compression, 1–16 bit, multi-page: page 1 only |
| SVG | .svg | ✔ | ✔* | *rasterized, see below |
| PNG | .png | ✔ | ✔ | 1–16 bit, transparency |
| **HEIC/HEIF** | .heic, .heif | ✔ | **✖** | **read-only**, see below |
| GIF | .gif | ✔ | ✔ | max. 256 colors; animations: first frame only |
| WebP | .webp | ✔ | ✔ | lossy, transparency |
| AVIF | .avif | ✔ | ✔ | lossy, transparency |
| JPEG XL | .jxl | ✔ | ✔ | |
| JPEG 2000 | .jp2, .j2k | ✔ | ✔ | |
| ICO | .ico | ✔ | ✔ | max. 256 × 256 px, scaled down automatically |
| TGA | .tga | ✔ | ✔ | |
| PSD | .psd | ✔ | ✔ | merged image, no layers |
| PCX | .pcx | ✔ | ✔ | no transparency |
| QOI | .qoi | ✔ | ✔ | |

All combinations of source and target format were tested automatically (15 source formats × 15 target formats). HEIC as a source is not part of this test, because no test file can be created without a HEIC encoder; reading uses the libheif library included in the image library.

**Impossible or restricted combinations**

- **→ HEIC:** HEIC can be read but **not written**. The required HEVC encoder is not included in the image library for patent and licensing reasons. HEIC is therefore not offered as a target format; if it is requested anyway, the protocol reports an error. Equivalent modern alternatives are **AVIF** and **JPEG XL** (comparable compression, transparency).
- **→ SVG:** SVG is a vector format. A photo cannot be vectorized meaningfully, so ImagePimper embeds the image as PNG in a valid SVG file. Metadata is not kept.
- **SVG →:** SVG files are rasterized at the configured resolution (default 96 DPI). For large output, raise the SVG resolution in the options or use *Resize* with *Allow enlarging*.
- **Transparency → JPEG/BMP/PCX:** Transparent areas are filled with white. When removing the background, the chosen background color is used instead.
- **→ ICO:** Images larger than 256 × 256 pixels are scaled down proportionally.
- **Multi-page / animated files** (TIFF, GIF, WebP): only the first page or frame is processed.
- **Bit depths:** formats that cannot store a chosen grayscale depth are described in chapter 4.3.
- **Metadata:** EXIF/XMP/ICC are supported by JPEG, PNG, TIFF, WebP, AVIF, JPEG XL and HEIC. BMP, GIF, ICO, TGA, PCX, QOI and SVG store little or no metadata.

## 9. Keyboard shortcuts

| Key | Function |
|---|---|
| Ctrl+O | Add images |
| Ctrl+Shift+O | Add folder |
| Del | Remove selected images from the list |
| Enter / double-click | Image information |
| Space | View image |
| F5 | Start processing |
| Shift+F5 | Cancel processing |
| F1 | Open the user manual |

## 10. Troubleshooting

| Problem | Solution |
|---|---|
| "File type cannot be read" | The file has an unsupported extension or is damaged. |
| "Target format cannot be written" | Choose a different target format (e.g. AVIF instead of HEIC). |
| Background removal cuts away parts of the object | Reduce the border area, raise iterations and analysis size. The object must not touch the border. |
| Background removal leaves background behind | Increase the border area, enable *Object is centered* |
| Max. file size is not reached | Choose a lossy format (JPEG, WebP, AVIF). Very small limits cannot be reached with lossless formats. |
| External viewer does not start | Check path and arguments in the options. ImagePimper falls back to the internal viewer automatically. |

## 11. For developers: adding new methods

The user interface is built so that new conversion methods can be added without restructuring it:

1. In the **ImagePimper.Core** project, create a class that implements `IImageOperation` (`Apply(MagickImage, ProcessingContext)`).
2. In the **ImagePimper** project, derive a settings panel from `OperationEditor`.
3. Add an `OperationDescriptor` to `OperationRegistry.All` (id, title, description, editor, operation).
4. Add the texts to `Strings.cs` (German and English) and add the settings to `AppSettings`.

The method list, the order, the status bar and the preview pick up the new method automatically.

**Libraries used:** Magick.NET (ImageMagick, Apache 2.0 license) and OpenCvSharp4 (OpenCV, Apache 2.0 license).
