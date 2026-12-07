// Hızlı Görsel: küçük, hızlı görsel düzenleyici (Windows, tek exe).
// Kalem, silgi, metin, kırpma, geri al/ileri al. Aç: sürükle-bırak, Ctrl+V, Ctrl+O. Kaydet: Ctrl+S.
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Windows.Forms;

class Canvas : Panel
{
    public Canvas() { DoubleBuffered = true; ResizeRedraw = true; }
}

class HizliGorsel : Form
{
    enum Tool { Pen, Eraser, Text, Crop }

    static readonly Color BG = Ui.BG, PANEL = Ui.PANEL, ACC = Ui.ACC, TXT = Ui.TXT;

    Bitmap img;
    string fileName = "gorsel";
    readonly List<Bitmap> undo = new List<Bitmap>(), redo = new List<Bitmap>();
    Tool tool = Tool.Pen;
    Color color = Color.FromArgb(255, 59, 92);
    int size = 6;
    bool drawing;
    PointF last;
    RectangleF? crop;
    PointF? cropStart;
    PointF textAt;

    readonly Canvas canvas = new Canvas();
    readonly ToolStrip bar = Ui.Bar();
    readonly Dictionary<Tool, ToolStripButton> toolBtns = new Dictionary<Tool, ToolStripButton>();
    ToolStripButton undoBtn, redoBtn, saveBtn, colorBtn;
    readonly ToolStripLabel zoomLbl = new ToolStripLabel("%100") { ForeColor = Ui.DIM, AutoSize = false, Width = Ui.Px(52) };
    readonly ToolStripLabel sizeLbl = new ToolStripLabel("6") { ForeColor = Ui.DIM };
    readonly TrackBar sizeBar = new TrackBar { Minimum = 1, Maximum = 80, Value = 6, TickStyle = TickStyle.None, Width = Ui.Px(120), AutoSize = false, Height = Ui.Px(28) };
    readonly TextBox textBox = new TextBox { Visible = false, BorderStyle = BorderStyle.FixedSingle };
    readonly Label status = new Label { Dock = DockStyle.Bottom, Height = Ui.Px(26), ForeColor = Ui.DIM, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(Ui.Px(12), 0, 0, 0) };
    readonly Timer statusTimer = new Timer { Interval = 2500 };

    HizliGorsel()
    {
        Text = Ui.T("Hızlı Görsel"); ClientSize = Ui.StartSize(1150, 740); BackColor = BG; ForeColor = TXT;
        Font = new Font("Segoe UI", 9.5f); KeyPreview = true; AllowDrop = true; StartPosition = FormStartPosition.CenterScreen;
        Icon = Ui.AppIcon(Ui.G.Pen);

        bar.Items.Add(Ui.Btn(Ui.G.Open, Ui.T("Aç"), "Ctrl+O", (s, e) => OpenDialog()));
        saveBtn = Ui.Btn(Ui.G.Save, Ui.T("Kaydet"), "Ctrl+S", (s, e) => Save()); saveBtn.Enabled = false; bar.Items.Add(saveBtn);
        bar.Items.Add(Ui.Sep());
        AddTool(Tool.Pen, Ui.G.Pen, Ui.T("Kalem"), "P"); AddTool(Tool.Eraser, Ui.G.Eraser, Ui.T("Silgi"), "E"); AddTool(Tool.Text, Ui.G.Text, Ui.T("Metin"), "T"); AddTool(Tool.Crop, Ui.G.Crop, Ui.T("Kırp"), "C");
        bar.Items.Add(Ui.Sep());
        colorBtn = Ui.Btn(Ui.G.Color, Ui.T("Renk"), "", (s, e) => PickColor()); colorBtn.Image = Swatch(); bar.Items.Add(colorBtn);
        sizeBar.BackColor = PANEL;
        sizeBar.ValueChanged += (s, e) => { size = sizeBar.Value; sizeLbl.Text = size.ToString(); };
        bar.Items.Add(new ToolStripLabel(Ui.T("Kalınlık")) { ForeColor = Ui.DIM });
        bar.Items.Add(new ToolStripControlHost(sizeBar));
        bar.Items.Add(sizeLbl);
        bar.Items.Add(Ui.Sep());
        undoBtn = Ui.Btn(Ui.G.Undo, Ui.T("Geri al"), "Ctrl+Z", (s, e) => Undo()); redoBtn = Ui.Btn(Ui.G.Redo, Ui.T("İleri al"), "Ctrl+Y", (s, e) => Redo());
        bar.Items.Add(undoBtn); bar.Items.Add(redoBtn);
        bar.Items.Add(Ui.Sep());
        bar.Items.Add(Ui.Btn('', Ui.T("Uzaklaş"), "Ctrl+-", (s, e) => ZoomCenter(0.8f)));
        bar.Items.Add(zoomLbl);
        bar.Items.Add(Ui.Btn('', Ui.T("Yakınlaş"), "Ctrl++", (s, e) => ZoomCenter(1.25f)));
        bar.Items.Add(Ui.Btn('', Ui.T("Sığdır"), "Ctrl+0", (s, e) => ZoomFit()));
        SetTool(Tool.Pen); RefreshBtns();

        canvas.Dock = DockStyle.Fill; canvas.BackColor = BG;
        canvas.Paint += PaintCanvas;
        canvas.MouseDown += Down; canvas.MouseMove += MoveMouse; canvas.MouseUp += (s, e) => { drawing = false; cropStart = null; if (panFrom.HasValue) { panFrom = null; canvas.Cursor = tool == Tool.Text ? Cursors.IBeam : Cursors.Cross; } PlaceCropButtons(); };
        canvas.MouseWheel += (s, e) =>
        {
            if (img == null) return;
            if ((ModifierKeys & Keys.Control) != 0) ZoomAt(e.Delta > 0 ? 1.25f : 0.8f, e.Location);
            else if ((ModifierKeys & Keys.Shift) != 0) { pan.X += e.Delta / 2f; AfterView(); }
            else { pan.Y += e.Delta / 2f; AfterView(); }
        };
        canvas.MouseEnter += (s, e) => canvas.Focus();
        // Boşluk basılıyken sürükle = görseli kaydır
        KeyDown += (s, e) => { if (e.KeyCode == Keys.Space && !textBox.Focused) { spaceDown = true; e.Handled = e.SuppressKeyPress = true; if (!panFrom.HasValue) canvas.Cursor = Cursors.Hand; } };
        KeyUp += (s, e) => { if (e.KeyCode == Keys.Space) { spaceDown = false; if (!panFrom.HasValue) canvas.Cursor = tool == Tool.Text ? Cursors.IBeam : Cursors.Cross; } };
        canvas.Resize += (s, e) => PlaceCropButtons();
        cropOk = CropButton("  Kırp", Ui.ACC, (s, e) => ApplyCrop());
        cropNo = CropButton("", Ui.ITEM, (s, e) => { crop = null; PlaceCropButtons(); canvas.Invalidate(); });
        canvas.Controls.Add(cropOk); canvas.Controls.Add(cropNo);
        canvas.Controls.Add(textBox);
        textBox.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; CommitText(); }
            else if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; textBox.Text = ""; CommitText(); }
        };
        textBox.TextChanged += (s, e) => textBox.Width = Math.Max(60, TextRenderer.MeasureText(textBox.Text + "W", textBox.Font).Width);
        textBox.LostFocus += (s, e) => CommitText();

        status.BackColor = PANEL;
        statusTimer.Tick += (s, e) => { statusTimer.Stop(); status.Text = ""; };
        Controls.Add(canvas); Controls.Add(status); Controls.Add(bar);

        DragEnter += (s, e) => e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        DragDrop += (s, e) => { var f = (string[])e.Data.GetData(DataFormats.FileDrop); if (f != null && f.Length > 0) OpenFile(f[0]); };
    }

    // ---- araç çubuğu ----
    void AddTool(Tool t, char glyph, string text, string key)
    {
        var b = Ui.Btn(glyph, text, key, (s, e) => SetTool(t));
        toolBtns[t] = b; bar.Items.Add(b);
    }
    void SetTool(Tool t)
    {
        CommitText(); crop = null; cropStart = null; PlaceCropButtons();
        tool = t;
        foreach (var kv in toolBtns) kv.Value.Checked = kv.Key == t;
        canvas.Cursor = t == Tool.Text ? Cursors.IBeam : Cursors.Cross;
        if (t == Tool.Crop) Say(Ui.T("Kalacak alanı sürükle, sonra Kırp düğmesine ya da Enter'a bas"));
        if (t == Tool.Text) Say(Ui.T("Yazmak istediğin yere tıkla, yaz, Enter'a bas"));
        canvas.Invalidate();
    }
    void PickColor()
    {
        using (var d = new ColorDialog { Color = color, FullOpen = true })
            if (d.ShowDialog(this) == DialogResult.OK) { color = d.Color; colorBtn.Image = Swatch(); }
    }
    Bitmap Swatch()
    {
        int s = Ui.Px(20);
        var b = new Bitmap(s, s);
        using (var g = Graphics.FromImage(b))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var br = new SolidBrush(color)) g.FillEllipse(br, 1, 1, s - 3, s - 3);
            using (var p = new Pen(Color.FromArgb(200, 255, 255, 255), Ui.Px(1.5f))) g.DrawEllipse(p, 1, 1, s - 3, s - 3);
        }
        return b;
    }
    void Say(string s) { status.Text = s; statusTimer.Stop(); statusTimer.Start(); }

    // ---- açma / kaydetme ----
    void OpenDialog()
    {
        using (var d = new OpenFileDialog { Filter = Ui.T("Görseller|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp;*.tif;*.tiff|Tüm dosyalar|*.*") })
            if (d.ShowDialog(this) == DialogResult.OK) OpenFile(d.FileName);
    }
    void OpenFile(string path)
    {
        try
        {
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read))
            using (var src = Image.FromStream(fs)) SetImage(new Bitmap(src));
            fileName = Path.GetFileNameWithoutExtension(path);
            Text = Ui.T("Hızlı Görsel: ") + Path.GetFileName(path);
        }
        catch { MessageBox.Show(this, Ui.T("Bu dosya açılamadı. (WebP gibi bazı türleri Windows desteklemeyebilir.)"), Ui.T("Hızlı Görsel")); }
    }
    void SetImage(Bitmap b)
    {
        var n = new Bitmap(b.Width, b.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(n)) g.DrawImage(b, 0, 0, b.Width, b.Height);
        b.Dispose();
        if (img != null) img.Dispose();
        img = n;
        ClearList(undo); ClearList(redo); RefreshBtns();
        saveBtn.Enabled = true; ZoomFit();
    }
    void Save()
    {
        if (img == null) return;
        CommitText();
        using (var d = new SaveFileDialog { Filter = "PNG|*.png|JPG|*.jpg", FileName = fileName + "-duzenlendi" })
        {
            if (d.ShowDialog(this) != DialogResult.OK) return;
            if (d.FileName.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase))
            {
                // JPG şeffaflık desteklemez: beyaz zeminle kaydet
                using (var flat = new Bitmap(img.Width, img.Height))
                {
                    using (var g = Graphics.FromImage(flat)) { g.Clear(Color.White); g.DrawImage(img, 0, 0, img.Width, img.Height); }
                    var enc = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
                    var p = new EncoderParameters(1); p.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 92L);
                    flat.Save(d.FileName, enc, p);
                }
            }
            else img.Save(d.FileName, ImageFormat.Png);
            Say(Ui.T("Kaydedildi: ") + d.FileName);
        }
    }

    // ---- geri al ----
    void Snap() { undo.Add((Bitmap)img.Clone()); if (undo.Count > 40) { undo[0].Dispose(); undo.RemoveAt(0); } ClearList(redo); RefreshBtns(); }
    void Undo() { Swap(undo, redo); }
    void Redo() { Swap(redo, undo); }
    void Swap(List<Bitmap> from, List<Bitmap> to)
    {
        if (from.Count == 0) return;
        CommitText();
        to.Add(img); img = from[from.Count - 1]; from.RemoveAt(from.Count - 1);
        RefreshBtns(); canvas.Invalidate();
    }
    static void ClearList(List<Bitmap> l) { foreach (var b in l) b.Dispose(); l.Clear(); }
    void RefreshBtns() { undoBtn.Enabled = undo.Count > 0; redoBtn.Enabled = redo.Count > 0; }

    // ---- ekran <-> görsel koordinatı ----
    RectangleF View()
    {
        if (img == null) return RectangleF.Empty;
        float pad = 20, w = canvas.ClientSize.Width - pad * 2, h = canvas.ClientSize.Height - pad * 2;
        float s = FitScale() * zoom;
        float vw = img.Width * s, vh = img.Height * s;
        return new RectangleF((canvas.ClientSize.Width - vw) / 2 + pan.X, (canvas.ClientSize.Height - vh) / 2 + pan.Y, vw, vh);
    }
    float FitScale()
    {
        float pad = 20, w = canvas.ClientSize.Width - pad * 2, h = canvas.ClientSize.Height - pad * 2;
        float s = Math.Min(1f * w / img.Width, 1f * h / img.Height);
        return Math.Max(0.01f, Math.Min(s, 1)); // küçük görselleri kendiliğinden büyütme
    }

    // ---- yakınlaştırma ----
    float zoom = 1; PointF pan; Point? panFrom; bool spaceDown;
    void ZoomAt(float factor, Point at)
    {
        if (img == null) return;
        float fit = FitScale();
        // ekranda %5 ile %6400 arası
        float nz = Math.Max(0.05f / fit, Math.Min(64f / fit, zoom * factor));
        var before = ToImg(at);
        zoom = nz;
        var v = View(); float sc = v.Width / img.Width;
        // imlecin altındaki nokta yerinde kalsın
        pan = new PointF(pan.X + at.X - (v.X + before.X * sc), pan.Y + at.Y - (v.Y + before.Y * sc));
        AfterView();
    }
    void ZoomCenter(float factor) { ZoomAt(factor, new Point(canvas.ClientSize.Width / 2, canvas.ClientSize.Height / 2)); }
    void ZoomFit() { zoom = 1; pan = PointF.Empty; AfterView(); }
    void Zoom100() { if (img == null) return; ZoomCenter(1f / (FitScale() * zoom)); }
    void AfterView()
    {
        PlaceCropButtons(); canvas.Invalidate();
        if (img != null) zoomLbl.Text = "%" + Math.Round(FitScale() * zoom * 100);
    }
    float Scale() { var v = View(); return v.Width > 0 ? img.Width / v.Width : 1; }
    PointF ToImg(Point p) { var v = View(); float s = Scale(); return new PointF((p.X - v.X) * s, (p.Y - v.Y) * s); }

    void PaintCanvas(object sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        if (img == null)
        {
            TextRenderer.DrawText(g, Ui.T("Bir görsel sürükle, Ctrl+V ile yapıştır ya da Ctrl+O ile aç"), new Font("Segoe UI", 14), canvas.ClientRectangle, Color.FromArgb(138, 138, 160), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }
        var v = View();
        // şeffaf alanlar için dama deseni
        using (var hb = new HatchBrush(HatchStyle.LargeCheckerBoard, Color.FromArgb(40, 40, 48), Color.FromArgb(28, 28, 34))) g.FillRectangle(hb, v);
        g.InterpolationMode = Scale() > 1 ? InterpolationMode.HighQualityBilinear : InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        var vis = RectangleF.Intersect(v, canvas.ClientRectangle);
        if (vis.Width > 0 && vis.Height > 0)
        {
            float k = img.Width / v.Width;
            var src = new RectangleF((vis.X - v.X) * k, (vis.Y - v.Y) * k, vis.Width * k, vis.Height * k);
            g.DrawImage(img, vis, src, GraphicsUnit.Pixel);
        }
        if (crop.HasValue)
        {
            float s = Scale(); var c = crop.Value;
            var r = new RectangleF(v.X + c.X / s, v.Y + c.Y / s, c.Width / s, c.Height / s);
            using (var dim = new Region(v)) { dim.Exclude(r); using (var b = new SolidBrush(Color.FromArgb(160, 0, 0, 0))) g.FillRegion(b, dim); }
            using (var p = new Pen(Color.White, 2) { DashStyle = DashStyle.Dash }) g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
        }
    }

    // ---- çizim ----
    void Down(object sender, MouseEventArgs e)
    {
        if (img == null) return;
        if (e.Button == MouseButtons.Middle || (e.Button == MouseButtons.Left && spaceDown)) { panFrom = e.Location; canvas.Cursor = Cursors.SizeAll; return; }
        if (e.Button != MouseButtons.Left) return;
        var p = ToImg(e.Location);
        if (tool == Tool.Text) { PlaceText(e.Location, p); return; }
        if (tool == Tool.Crop) { cropStart = p; crop = null; PlaceCropButtons(); return; }
        Snap(); drawing = true; last = p; Stroke(p, p);
    }
    void MoveMouse(object sender, MouseEventArgs e)
    {
        if (img == null) return;
        if (panFrom.HasValue) { pan = new PointF(pan.X + e.X - panFrom.Value.X, pan.Y + e.Y - panFrom.Value.Y); panFrom = e.Location; AfterView(); return; }
        var p = ToImg(e.Location);
        if (tool == Tool.Crop && cropStart.HasValue)
        {
            var a = cropStart.Value;
            float x = Clamp(Math.Min(a.X, p.X), img.Width), y = Clamp(Math.Min(a.Y, p.Y), img.Height);
            float x2 = Clamp(Math.Max(a.X, p.X), img.Width), y2 = Clamp(Math.Max(a.Y, p.Y), img.Height);
            crop = new RectangleF(x, y, x2 - x, y2 - y); canvas.Invalidate(); return;
        }
        if (!drawing) return;
        Stroke(last, p); last = p;
    }
    static float Clamp(float v, float max) { return Math.Max(0, Math.Min(max, v)); }

    void Stroke(PointF a, PointF b)
    {
        float w = size * (tool == Tool.Eraser ? 3 : 1) * Math.Max(1, Scale() * 0.6f);
        using (var g = Graphics.FromImage(img))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (tool == Tool.Eraser)
            {
                // silgi: şeffaf yap (PNG kaydedince arka plan boş kalır)
                g.CompositingMode = CompositingMode.SourceCopy;
                // (eskiden tek tıkta sıfır uzunlukta çizgi GDI+ hatası veriyordu)
                g.SmoothingMode = SmoothingMode.None;
                using (var br = new SolidBrush(Color.Transparent))
                using (var pen = new Pen(Color.Transparent, w) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    if (Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) > 0.01f) g.DrawLine(pen, a, b);
                    g.FillEllipse(br, b.X - w / 2, b.Y - w / 2, w, w);
                }
            }
            else using (var pen = new Pen(color, w) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                if (a == b) using (var br = new SolidBrush(color)) g.FillEllipse(br, a.X - w / 2, a.Y - w / 2, w, w);
                else g.DrawLine(pen, a, b);
            }
        }
        var v = View(); float s = Scale(); float pad = w / s + 4;
        canvas.Invalidate(Rectangle.Round(new RectangleF(v.X + Math.Min(a.X, b.X) / s - pad, v.Y + Math.Min(a.Y, b.Y) / s - pad, Math.Abs(a.X - b.X) / s + pad * 2, Math.Abs(a.Y - b.Y) / s + pad * 2)));
    }

    // kırpma alanının köşesinde çıkan Ui.T("Kırp") ve "İptal" düğmeleri
    Button cropOk, cropNo;
    Button CropButton(string text, Color bg, EventHandler click)
    {
        var b = new Button
        {
            Text = text, Visible = false, FlatStyle = FlatStyle.Flat, BackColor = bg, ForeColor = Color.White, Cursor = Cursors.Hand,
            Font = new Font(text.Length > 2 ? "Segoe UI" : "Segoe MDL2 Assets", 10f, FontStyle.Bold), AutoSize = true, Height = Ui.Px(34), Padding = new Padding(Ui.Px(6), 0, Ui.Px(6), 0)
        };
        if (text.Length > 2) b.Text = Ui.T("Kırp");
        b.FlatAppearance.BorderSize = 0; b.Click += click; b.TabStop = false;
        return b;
    }
    void PlaceCropButtons()
    {
        if (cropOk == null) return;
        bool show = tool == Tool.Crop && crop.HasValue && !cropStart.HasValue && crop.Value.Width >= 2 && crop.Value.Height >= 2;
        cropOk.Visible = cropNo.Visible = show;
        if (!show) return;
        var v = View(); float s = Scale(); var c = crop.Value;
        int right = (int)(v.X + (c.X + c.Width) / s), bottom = (int)(v.Y + (c.Y + c.Height) / s);
        int y = Math.Min(canvas.ClientSize.Height - cropOk.Height - 6, bottom + 8);
        cropNo.Location = new Point(Math.Max(6, right - cropNo.Width), y);
        cropOk.Location = new Point(Math.Max(6, cropNo.Left - cropOk.Width - 6), y);
    }

    void ApplyCrop()
    {
        if (!crop.HasValue || crop.Value.Width < 2 || crop.Value.Height < 2) return;
        var r = Rectangle.Intersect(Rectangle.Round(crop.Value), new Rectangle(0, 0, img.Width, img.Height));
        if (r.Width < 2 || r.Height < 2) return;
        Snap();
        var n = img.Clone(r, PixelFormat.Format32bppArgb);
        img.Dispose(); img = n; // kırpmadan önceki hali geri al listesinde
        crop = null; ZoomFit(); Say(Ui.T("Kırpıldı (") + img.Width + "×" + img.Height + ")");
    }

    // ---- metin ----
    int TextPx() { return Math.Max(14, size * 3); }
    void PlaceText(Point screen, PointF at)
    {
        CommitText();
        textAt = at;
        float shown = TextPx() / Scale();
        textBox.Font = new Font("Segoe UI", Math.Max(8, shown * 0.75f), FontStyle.Bold, GraphicsUnit.Point);
        textBox.ForeColor = color; textBox.BackColor = Color.FromArgb(30, 30, 40);
        textBox.Location = new Point(screen.X, screen.Y - textBox.PreferredHeight / 2);
        textBox.Text = ""; textBox.Width = 60; textBox.Visible = true; textBox.Focus();
    }
    void CommitText()
    {
        if (!textBox.Visible) return;
        string t = textBox.Text.Trim();
        textBox.Visible = false; canvas.Focus();
        if (t.Length == 0 || img == null) return;
        Snap();
        using (var g = Graphics.FromImage(img))
        using (var gp = new GraphicsPath())
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float px = TextPx();
            var fmt = new StringFormat { LineAlignment = StringAlignment.Center };
            gp.AddString(t, new FontFamily("Segoe UI"), (int)FontStyle.Bold, px, textAt, fmt);
            using (var outline = new Pen(Color.FromArgb(200, 0, 0, 0), px / 8) { LineJoin = LineJoin.Round }) g.DrawPath(outline, gp);
            using (var br = new SolidBrush(color)) g.FillPath(br, gp);
        }
        canvas.Invalidate();
    }

    // ---- kısayollar ----
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (textBox.Focused) return base.ProcessCmdKey(ref msg, keyData);
        switch (keyData)
        {
            case Keys.Control | Keys.Z: Undo(); return true;
            case Keys.Control | Keys.Y: case Keys.Control | Keys.Shift | Keys.Z: Redo(); return true;
            case Keys.Control | Keys.S: Save(); return true;
            case Keys.Control | Keys.O: OpenDialog(); return true;
            case Keys.Control | Keys.V:
                if (Clipboard.ContainsImage()) { SetImage(new Bitmap(Clipboard.GetImage())); fileName = "yapistirilan"; Say(Ui.T("Panodaki görsel açıldı")); }
                else if (Clipboard.ContainsFileDropList() && Clipboard.GetFileDropList().Count > 0) OpenFile(Clipboard.GetFileDropList()[0]);
                return true;
            case Keys.P: SetTool(Tool.Pen); return true;
            case Keys.E: SetTool(Tool.Eraser); return true;
            case Keys.T: SetTool(Tool.Text); return true;
            case Keys.C: SetTool(Tool.Crop); return true;
            case Keys.Enter: if (tool == Tool.Crop) ApplyCrop(); return true;
            case Keys.Control | Keys.Oemplus: case Keys.Control | Keys.Add: ZoomCenter(1.25f); return true;
            case Keys.Control | Keys.OemMinus: case Keys.Control | Keys.Subtract: ZoomCenter(0.8f); return true;
            case Keys.Control | Keys.D0: case Keys.Control | Keys.NumPad0: ZoomFit(); return true;
            case Keys.Control | Keys.D1: case Keys.Control | Keys.NumPad1: Zoom100(); return true;
            case Keys.Escape: crop = null; cropStart = null; PlaceCropButtons(); canvas.Invalidate(); return true;
            case Keys.OemOpenBrackets: sizeBar.Value = Math.Max(1, size - 2); return true;
            case Keys.OemCloseBrackets: sizeBar.Value = Math.Min(80, size + 2); return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    [STAThread]
    static void Main(string[] args)
    {
        Ui.InitDpi();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var f = new HizliGorsel();
        if (args.Length > 0 && File.Exists(args[0])) f.Shown += (s, e) => f.OpenFile(args[0]);
        Application.Run(f);
    }
}
