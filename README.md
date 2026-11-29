# PDF Editor

A Windows desktop app for filling in PDF forms and signing them.

**Install it:** run `PdfEditor-Setup.exe` from the [latest release](https://github.com/cartan88/pdfeditor/releases/latest). It installs for the current Windows account only (no admin rights), adds Start menu and desktop shortcuts and a **PDF Editor** entry in Explorer's *Open with* menu for PDFs (the default PDF app isn't changed), and **updates itself**: new versions download in the background, and the status bar offers to restart into them (otherwise they install when the app closes). Help › Check for updates… checks on demand; Help › Check for updates automatically turns the startup check off. Copies run from the zip or a build folder never contact GitHub.

The release also has `PdfEditor-Windows-x64.zip`, a portable copy that doesn't update itself. For development, `publish\PdfEditor.exe` needs the .NET 10 Desktop Runtime.
You can drag a PDF onto the exe or the window, or use it with *Open with…*.

## Features
- **Fillable forms (AcroForm):** text fields (including multi-line and comb fields), check boxes, radio buttons, and drop-downs. Fields are highlighted in blue; click one and type. Tab moves through fields in reading order (row by row, or column by column if the PDF asks for that).
- **Forms without fields:** the **Text**, **Date**, **✓**, and **✗** tools place text anywhere on the page.
- **Fonts:** placed text can use any installed font, with bold and italic (Ctrl+B / Ctrl+I). The list shows common fonts first, each in its own typeface, and remembers your choice for new text. Fonts are embedded in the saved PDF. The screen shows text exactly as it will be saved: no kerning, ligatures or script-font swashes, which PDFs don't apply.
- **Signatures:** click **✍ Sign** to draw a signature or import a scanned/photographed one. The app can turn a white paper background transparent. Saved signatures are stored in `%LOCALAPPDATA%\PdfEditor\Signatures` and reused next time. They are encrypted with Windows DPAPI, so only your Windows account on this PC can read them. Signatures saved as plain PNG files by older versions are encrypted automatically the next time you open the signature list.
  - Drag to move. The corner handle resizes. The round top handle rotates the signature to any angle; hold Shift to snap to 15° steps.
  - **⟲ 90° / ⟳ 90°** (Ctrl+Shift+R / Ctrl+R) rotate the signature for vertical signature lines. You can also type an exact angle.
  - Yellow signature fields: click one and the signature is placed and fitted inside the box. Tall, narrow boxes are rotated automatically.
- **White-out:** drag to cover existing content with a white box. This is a visual cover only, **not redaction**: the text underneath stays in the file and can still be selected, searched and copied.
- **⧉ All pages:** copies the selected item (for example, your initials) onto every page.
- **Image:** places a logo, stamp, or photo. You can also drop an image file onto a page. Large images are scaled down to 2400 px on the longest side. Photos stay JPEG and images with transparency stay PNG, so a 12-megapixel phone photo adds about 1.4 MB to the PDF instead of about 18 MB.
- Undo/redo (Ctrl+Z / Ctrl+Y) for form entries and placed items. Typing in one field is undone as a single step. Zoom (Ctrl+mouse wheel, Ctrl+ +/−, Ctrl+0 fits the width), and Del to delete the selected item.
- **Print** (Ctrl+P) prints everything you filled in, exactly as a flattened copy would look. You can choose a page range, the current page, or the number of copies. Oversized pages are shrunk to fit, and landscape pages are rotated to fit the paper.
- **Save** keeps the form fields editable. Text, signatures, images and white-out you placed can also still be moved and edited when you reopen the file in PDF Editor. Other viewers show them as normal page content. If another program changes a page, the items on that page become permanent. **File › Save Flattened Copy** turns everything into permanent page content.
- Opens password-protected PDFs and permission-restricted PDFs. Saved copies keep the password and the author's restrictions. Files whose author forbids changes can be opened read-only for viewing and printing.
- Opens PDFs with "file streams", where content is kept in separate files. If those files are next to the PDF (in the same folder or a subfolder), the app asks before loading them and then embeds their content, so the saved PDF is self-contained. For safety, files anywhere else on the PC are never read. If the content isn't loaded, the data stored in the PDF itself is used.

## Build from source
```
cd src\PdfEditor
dotnet build
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o ..\..\publish
```

## Releasing
1. Bump `<Version>` in `src\PdfEditor\PdfEditor.csproj`, commit and push.
2. Write the release notes in a Markdown file, then run:
   ```
   .\tools\Release.ps1 -NotesFile notes.md
   ```
   The script runs the tests, builds the installer (with [Velopack](https://velopack.io)) and the portable zip, and creates the GitHub release `v<version>` with `PdfEditor-Setup.exe`, `PdfEditor-Windows-x64.zip` and the update files installed copies download from. Add `-NoUpload` to only build into `artifacts\`.

It needs the GitHub CLI (`gh`, logged in) and `vpk` at the same version as the Velopack package: `dotnet tool install -g vpk --version 1.2.161`.

Installed copies live in `%LOCALAPPDATA%\PdfEditorApp`. The package ID must stay `PdfEditorApp`: changing it would stop existing installs from updating, and naming it `PdfEditor` would put the app in the folder that holds the user's signatures and settings, which uninstalling deletes.

Publishing puts `READ ME.txt` (from `src\PdfEditor\Distribution`) and `samples\sample-form.pdf` next to the exe, so the zip contains everything. To change what coworkers read, edit `src\PdfEditor\Distribution\READ ME.txt`.

## Tests
```
dotnet test PdfEditor.slnx
```
The tests are in `tests\PdfEditor.Tests` (xUnit, about 130 tests, a few seconds). They cover page geometry, form reading and saving, field text layout (on-screen and saved text compared in pixels), tab order, undo/redo, images and EXIF orientation, page rendering, printing layout, editable placed items after reopening, password-protected PDFs, and the encrypted signature library.

- WPF code runs on one dedicated STA thread (`Infrastructure\Ui.cs`). The app's startup class is never created and no window is shown, so nothing appears on screen while the tests run.
- Tests only write to temp folders. `samples\sample-form.pdf` is read-only input, and the signature tests never touch your real signature folder.

## Icon
`src\PdfEditor\Assets\app.ico` is drawn in code by `tools\IconGenerator`: a form page with a signature and a pen, at 16–256 px, with a simplified drawing for the smallest sizes. To change it, edit the drawing code and regenerate:
```
dotnet run --project tools\IconGenerator -- src\PdfEditor\Assets
```

## How it works
- Pages are rendered with the PDF engine built into Windows (`Windows.Data.Pdf`).
- Editing and saving use [PDFsharp](https://www.pdfsharp.com/) (MIT license). Each save starts from the original file plus your changes, so saving more than once never duplicates content.
- Text and signatures are written as real page content, with correct placement on rotated pages and pages with crop boxes. Form values get proper appearance streams, so they show up in Acrobat, Edge, Chrome, and other viewers.

## Limitations
- This app does not edit or delete existing text in the PDF. Use White-out and type over it.
- Signatures are images, not cryptographic digital signatures (certificate-based signing).
- Saving a PDF that already has a digital signature invalidates that signature. The app warns before doing this.
- XFA forms (an old Adobe LiveCycle format) are not supported. Standard AcroForms are.
