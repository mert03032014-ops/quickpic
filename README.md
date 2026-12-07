# Hızlı Görsel

**Windows için küçük, hızlı ve sade görsel düzenleyici.** Kurulum yok, tek exe (~35 KB). Açılır açılmaz kullanılır.

## Özellikler
- **Kalem** `P` ve **Silgi** `E`: Silgi şeffaf yapar, PNG kaydedince silinen yer boş kalır.
- **Metin** `T`: Yazmak istediğin yere tıkla, yaz, Enter'a bas. Okunsun diye siyah kenarlıklı.
- **Kırp** `C`: Alanı sürükle, **Kırp** düğmesine ya da Enter'a bas.
- **Yakınlaştır:** `Ctrl + tekerlek` imlecin olduğu yere yakınlaşır. `Ctrl+0` sığdırır, `Ctrl+1` gerçek boyut. Boşluk ya da orta tuşla sürükleyip kaydırırsın.
- **Geri al / ileri al:** `Ctrl+Z` / `Ctrl+Y`.
- **Renk ve kalınlık:** `[` ve `]` tuşlarıyla kalınlığı küçültüp büyütürsün.
- **Aç:** Sürükle-bırak, `Ctrl+V` ile panodan (ekran görüntüsü), `Ctrl+O`, ya da görseli exe'nin üzerine bırak.
- **Kaydet:** `Ctrl+S` ile PNG ya da JPG.
- Yüksek çözünürlüklü ekranlarda keskin görünür, koyu tema.

## İndir
[Releases](../../releases) sayfasından `HizliGorsel.exe`yi indir ve çift tıkla.

Windows "bilinmeyen yayımcı" uyarısı verebilir (program imzalı değil): **Ek bilgi → Yine de çalıştır**. İstersen aşağıdaki gibi kendin derleyebilirsin.

## Kendin derle
Ekstra bir şey kurmana gerek yok; Windows'un içindeki .NET derleyicisi yeterli:

```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" -nologo -codepage:65001 -target:winexe -out:HizliGorsel.exe -r:System.Windows.Forms.dll -r:System.Drawing.dll HizliGorsel.cs Ui.cs
```

## Lisans
MIT
