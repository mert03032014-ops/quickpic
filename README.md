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

The interface is in English, or in Turkish when Windows is set to Turkish.

## Download
Get `HizliGorsel.exe` from the [Releases](../../releases) page and double-click it.

Windows may show an "unknown publisher" warning because the exe is not signed: click **More info → Run anyway**. If you prefer, build it yourself as shown below.

## Build it yourself
Nothing to install. The .NET compiler that ships with Windows is enough:

```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" -nologo -codepage:65001 -target:winexe -out:HizliGorsel.exe -r:System.Windows.Forms.dll -r:System.Drawing.dll HizliGorsel.cs Ui.cs
```

---

## Türkçe

**Windows için küçük, hızlı ve sade görsel düzenleyici.** Kurulum yok, tek exe (~35 KB). Windows Türkçeyse arayüz Türkçe açılır.

- **Kalem** `P`, **Silgi** `E` (şeffaf yapar), **Metin** `T` (tıkla, yaz, Enter), **Kırp** `C` (sürükle, **Kırp** düğmesi ya da Enter).
- **Yakınlaştır:** `Ctrl + tekerlek`, `Ctrl+0` sığdır, `Ctrl+1` gerçek boyut. Boşluk ya da orta tuşla sürükleyip kaydır.
- **Geri al / ileri al:** `Ctrl+Z` / `Ctrl+Y`. Kalınlık için `[` ve `]`.
- **Aç:** Sürükle-bırak, `Ctrl+V` (ekran görüntüsü), `Ctrl+O`. **Kaydet:** `Ctrl+S` ile PNG ya da JPG.

**İndir:** [Releases](../../releases) sayfasından `HizliGorsel.exe`yi indir ve çift tıkla. "Bilinmeyen yayımcı" uyarısında **Ek bilgi → Yine de çalıştır**.

## License / Lisans
MIT
