# QuickPic

**A tiny, fast and simple image editor for Windows.** No installer, a single ~35 KB exe. Opens instantly.

## Features
- **Pen** `P` and **Eraser** `E`. The eraser makes pixels transparent, so erased areas stay empty when saved as PNG.
- **Text** `T`: click where you want it, type, press Enter. Drawn with a dark outline so it is readable on any background.
- **Crop** `C`: drag an area, then click **Crop** or press Enter.
- **Zoom:** `Ctrl + wheel` zooms toward the cursor, `Ctrl+0` fits to window, `Ctrl+1` shows actual size. Hold Space or the middle mouse button and drag to pan.
- **Undo / redo:** `Ctrl+Z` / `Ctrl+Y`.
- **Color and brush size.** `[` and `]` change the size.
- **Open:** drag and drop, `Ctrl+V` from the clipboard (screenshots), `Ctrl+O`, or drop an image onto the exe.
- **Save:** `Ctrl+S` as PNG or JPG.
- Sharp on high-DPI screens, dark theme.

The interface is in Turkish for now.

## Download
Get `HizliGorsel.exe` from the [Releases](../../releases) page and double-click it.

Windows may show an "unknown publisher" warning because the exe is not signed: click **More info → Run anyway**. If you prefer, build it yourself as shown below.

## Build it yourself
Nothing to install. The .NET compiler that ships with Windows is enough:

```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" -nologo -codepage:65001 -target:winexe -out:HizliGorsel.exe -r:System.Windows.Forms.dll -r:System.Drawing.dll HizliGorsel.cs Ui.cs
```

## License
MIT
