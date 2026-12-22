// IT-Themensammler – Bausteine der Oberfläche im Windows-11-Stil (Kopf, Karten, Knöpfe, Eingabefelder, Footer, Info-Fenster)
// Copyright (C) 2026 Günther Schoder · https://www.westmc002.de
// Lizenz: GNU General Public License v3.0 oder später (siehe LICENSE)
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

// Gemeinsame Bausteine (Vorlage Wake on LAN): Optionen wie DropDown, FixedWidth, AlignLeft und IconOnly
// werden in diesem Programm nicht gesetzt – keine Warnung CS0649 dafür
#pragma warning disable 0649

namespace ITThemensammler
{
    /// <summary>Gemeinsame Farben und Hilfen für das moderne Fensterdesign (Vorlage: Monitor Dimmer).</summary>
    internal static class Ui
    {
        public const string AppName = AppInfo.Name;

        public static Color Back { get { return Theme.Map(Color.FromArgb(243, 243, 243)); } }
        public static Color Card { get { return Theme.Map(Color.White); } }
        public static Color CardHover { get { return Theme.Map(Color.FromArgb(249, 249, 249)); } }
        public static Color Border { get { return Theme.Map(Color.FromArgb(229, 229, 229)); } }
        public static Color Text { get { return Theme.Map(Color.FromArgb(27, 27, 27)); } }
        public static Color Muted { get { return Theme.Map(Color.FromArgb(97, 97, 97)); } }
        public static Color Green { get { return Theme.Map(Color.FromArgb(15, 123, 15)); } }
        public static Color Red { get { return Theme.Map(Color.FromArgb(196, 43, 28)); } }
        public static Color Yellow { get { return Theme.Map(Color.FromArgb(157, 93, 0)); } }
        // Akzentfarbe: Windows-Akzentfarbe (Einstellungen > Personalisierung > Farben) oder festes Blau
        public static Color Primary { get { var p = Accent.Palette; return p != null ? (Theme.Dark ? p[1] : p[4]) : Color.FromArgb(37, 99, 235); } }
        public static Color PrimaryHover { get { var p = Accent.Palette; return p != null ? (Theme.Dark ? p[2] : p[5]) : Color.FromArgb(29, 78, 216); } }
        public static Color PrimaryDown { get { var p = Accent.Palette; return p != null ? (Theme.Dark ? p[3] : p[6]) : Color.FromArgb(30, 64, 175); } }
        /// <summary>Schrift auf dem Akzent-Knopf: weiß, bei hellen Akzentfarben dunkel.</summary>
        public static Color PrimaryText { get { return Accent.Luminance(Primary) > 0.5 ? Color.FromArgb(20, 20, 20) : Color.White; } }
        /// <summary>Akzentfarbe für Schrift und Symbole (Versionsnummer, Link).</summary>
        public static Color AccentText
        {
            get
            {
                var p = Accent.Palette;
                if (p == null) return Theme.Map(Color.FromArgb(29, 78, 216));
                return Theme.Dark ? p[1] : p[5];
            }
        }
        public static Color Hover { get { return Theme.Map(Color.FromArgb(246, 246, 246)); } }
        public static Color Down { get { return Theme.Map(Color.FromArgb(236, 236, 236)); } }
        public static Color NavSelected { get { return Theme.Map(Color.FromArgb(234, 234, 234)); } }
        public static Color Disabled { get { return Theme.Map(Color.FromArgb(157, 157, 157)); } }
        public static Color InfoBack
        {
            get
            {
                var p = Accent.Palette;
                return p != null ? Accent.Mix(p[3], Back, Theme.Dark ? 0.20 : 0.10) : Theme.Dark ? Color.FromArgb(34, 46, 68) : Color.FromArgb(231, 240, 252);
            }
        }
        public static Color InfoBorder
        {
            get
            {
                var p = Accent.Palette;
                return p != null ? Accent.Mix(p[3], Back, Theme.Dark ? 0.42 : 0.30) : Theme.Dark ? Color.FromArgb(58, 78, 118) : Color.FromArgb(190, 210, 240);
            }
        }

        public static string Version
        {
            get { return AppInfo.Version; }
        }

        /// <summary>Angezeigte Version: nur Haupt.Neben (z. B. 1.47); das Datum bleibt intern (Dateiversion, Tooltip im Info-Fenster).</summary>
        public static string DisplayVersion
        {
            get { return ShortVersion(AppInfo.Version); }
        }

        /// <summary>"1.47.2026.1206" → "1.47"; kurze Nummern bleiben unverändert.</summary>
        public static string ShortVersion(string version)
        {
            var parts = (version ?? "").Split('.');
            return parts.Length > 2 ? parts[0] + "." + parts[1] : version ?? "";
        }

        /// <summary>Programm-Icon in der gewünschten Größe (in die EXE eingebettet, sonst Icon der EXE).</summary>
        public static Image AppIcon(int size)
        {
            try
            {
                using (var rs = typeof(Ui).Assembly.GetManifestResourceStream("ITThemensammler.ico"))
                    if (rs != null)
                        using (var ico = new Icon(rs, size, size)) return ico.ToBitmap();
                using (var ico = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
                    return new Bitmap(ico.ToBitmap(), size, size);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>Programm-Icon für die Titelleiste.</summary>
        public static Icon WindowIcon()
        {
            try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { return null; }
        }

        public static GraphicsPath Rounded(RectangleF r, float radius)
        {
            var p = new GraphicsPath();
            float d = Math.Max(0.5f, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Open(string path)
        {
            try
            {
                // Ordner mit dem Explorer über seinen festen Pfad öffnen (nie über den Suchpfad)
                if (Directory.Exists(path))
                    Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"),
                        "\"" + path.TrimEnd('\\') + "\"") { UseShellExecute = false });
                else
                    Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch { }
        }

        /// <summary>Fenster mittig auf den Bildschirm mit dem Mauszeiger setzen.</summary>
        public static void CenterOnScreen(Form f)
        {
            var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            f.Location = new Point(wa.X + Math.Max(0, (wa.Width - f.Width) / 2), wa.Y + Math.Max(0, (wa.Height - f.Height) / 2));
        }
    }

    /// <summary>Art einer Info- bzw. Statuszeile (Symbol und Farbe).</summary>
    internal enum InfoKind { Info, Success, Warning, Error }

    /// <summary>
    /// Info- und Statuszeile nach „Globale Richtlinien › Design › Info- und Statuszeilen“ (Referenz RDP Pilot 1.79, InfoBar):
    /// eine Zeile mit runden Ecken (4 × Skalierung), Fläche 8 % und Rand 28 % der Statusfarbe, links das Symbol,
    /// Text einzeilig in Segoe UI Variable Text 10,5 pt, zu lang mit „…“ und ganzem Text im Tooltip.
    /// Erfolgsmeldungen verschwinden nach 5 Sekunden; danach erscheint wieder die Meldung davor (oder nichts).
    /// Warnungen, Fehler und Hinweise bleiben stehen. Ohne Text zeichnet die Zeile nichts.
    /// </summary>
    internal sealed class InfoBar : Control
    {
        private readonly float k;
        private readonly ToolTip _tip = new ToolTip();
        private readonly Timer _fade = new Timer { Interval = 5000 };
        private InfoKind _kind = InfoKind.Info;
        private string _plainText = "";
        private InfoKind _plainKind = InfoKind.Info;
        private string _tipText;
        private static Font _font;

        /// <summary>Wird ohne Text ausgeblendet (z. B. die Fläche um die Zeile), damit leer kein Platz belegt ist.</summary>
        public Control HideWhenEmpty;

        public InfoBar(float scale)
        {
            k = scale;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.Back;
            _fade.Tick += (s, e) =>
            {
                _fade.Stop();
                if (_kind == InfoKind.Success) Zeigen(_plainText, _plainKind);
            };
        }

        public InfoKind Kind { get { return _kind; } }

        /// <summary>Meldung zeigen. Erfolg verschwindet nach 5 s, alles andere bleibt (und ist danach wieder zu sehen).</summary>
        public void SetMessage(string text, InfoKind kind)
        {
            _fade.Stop();
            text = text ?? "";
            if (kind != InfoKind.Success)
            {
                _plainText = text;
                _plainKind = kind;
            }
            Zeigen(text, kind);
            if (kind == InfoKind.Success && text.Length > 0) _fade.Start();
        }

        /// <summary>Zeile leeren (auch die gemerkte Meldung davor).</summary>
        public void Clear()
        {
            SetMessage("", InfoKind.Info);
        }

        private void Zeigen(string text, InfoKind kind)
        {
            _kind = kind;
            base.Text = text ?? "";
            if (HideWhenEmpty != null) HideWhenEmpty.Visible = base.Text.Length > 0;
            Invalidate();
        }

        private static Font UiFont
        {
            get
            {
                if (_font != null) return _font;
                foreach (string name in new[] { "Segoe UI Variable Text", "Segoe UI" })
                {
                    var f = new Font(name, 10.5f);
                    if (string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase)) { _font = f; return f; }
                    f.Dispose();
                }
                _font = new Font("Segoe UI", 10.5f);
                return _font;
            }
        }

        private Color KindColor()
        {
            switch (_kind)
            {
                case InfoKind.Success: return Ui.Green;
                case InfoKind.Warning: return Ui.Yellow;
                case InfoKind.Error: return Ui.Red;
                default: return Ui.AccentText;
            }
        }

        private char KindGlyph()
        {
            switch (_kind)
            {
                case InfoKind.Success: return '\uE930';
                case InfoKind.Warning: return '\uE7BA';
                case InfoKind.Error: return '\uEA39';
                default: return '\uE946';
            }
        }

        private int S(float v) { return (int)Math.Round(v * k); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Color back = Parent != null ? Parent.BackColor : Ui.Back;
            g.Clear(back);
            string text = (base.Text ?? "").Replace("\r\n", " ").Replace('\n', ' ');
            if (text.Length == 0) { TipSetzen(null); return; }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color color = KindColor();
            using (var path = Ui.Rounded(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), S(4)))
            using (var brush = new SolidBrush(Accent.Mix(color, back, 0.08)))
            using (var pen = new Pen(Accent.Mix(color, back, 0.28)))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }
            int x = S(12);
            string icons = MenuHelper.IconFont();
            if (icons.Length > 0)
            {
                using (var f = new Font(icons, 11f))
                    TextRenderer.DrawText(g, KindGlyph().ToString(), f, new Rectangle(x, 0, S(20), Height), color,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
                x += S(30);
            }
            var flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.Left;
            var area = new Rectangle(x, 0, Math.Max(10, Width - x - S(12)), Height);
            bool clipped = TextRenderer.MeasureText(g, text, UiFont, new Size(int.MaxValue, area.Height), flags).Width > area.Width;
            TextRenderer.DrawText(g, text, UiFont, area, Ui.Text, flags | TextFormatFlags.EndEllipsis);
            TipSetzen(clipped ? text : null);
        }

        private void TipSetzen(string text)
        {
            if (text == _tipText) return;
            _tipText = text;
            // nicht während des Zeichnens umsetzen
            BeginInvoke(new Action(() => { if (!IsDisposed) _tip.SetToolTip(this, _tipText); }));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _fade.Dispose();
                _tip.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// Fenster mit normalem Windows-Rahmen und fester Größe (globale Vorgabe "Fensterrahmen"):
    /// Sizable-Rahmen, damit das Icon überall gleich sitzt, Größenänderung am Rand abgeschaltet.
    /// </summary>
    /// <summary>Fenster, das sich als Ansicht im Hauptfenster an die verfügbare Breite anpasst.</summary>
    internal interface IViewLayout
    {
        void Arrange(int width);
    }

    internal class FixedForm : Form
    {
        private const int WM_NCHITTEST = 0x0084, HTCLIENT = 1, HTLEFT = 10, HTBOTTOMRIGHT = 17;

        public FixedForm()
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            SizeGripStyle = SizeGripStyle.Hide;
            MaximizeBox = false;
            MinimizeBox = false;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (!TopLevel) return; // als Ansicht im Hauptfenster eingebettet: Größe bestimmt das Hauptfenster
            MinimumSize = Size;
            MaximumSize = Size;
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == WM_NCHITTEST)
            {
                int hit = m.Result.ToInt32();
                if (hit >= HTLEFT && hit <= HTBOTTOMRIGHT) m.Result = (IntPtr)HTCLIENT;
            }
        }
    }

    /// <summary>Kopfbereich: Programm-Icon, Titel, Versions-Plakette, Unterzeile; rechts optional ein Knopf.</summary>
    internal sealed class HeaderPanel : Panel
    {
        private readonly float k;
        private readonly Image _icon;
        public string Title;
        public string Subtitle;
        private RectangleF _pill;
        private bool _pillHover;

        public HeaderPanel(string title, string subtitle, float scale)
        {
            Title = title;
            Subtitle = subtitle;
            k = scale;
            _icon = Ui.AppIcon(64);
            Dock = DockStyle.Top;
            Height = (int)(108 * k);
            BackColor = Ui.Back;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        /// <summary>Knopf rechts oben (z. B. "Gerät hinzufügen"). right: Abstand zum rechten Rand in Pixeln (0 = 28 × Skalierung).</summary>
        public void SetRight(Control c, int right = 0)
        {
            c.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            Controls.Add(c);
            Layout += (s, e) => c.Location = new Point(Width - c.Width - (right > 0 ? right : (int)(28 * k)), (int)(32 * k));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Ui.Back);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            // Einheitlicher Kopf (globale Vorgabe): Icon links, daneben Name und Untertitel als Block mittig zum Icon,
            // Versions-Plakette rechts neben dem Namen, senkrecht mittig zum Namen, Text mittig in der Plakette
            int x = (int)(28 * k), iconTop = (int)(28 * k), icon = (int)(52 * k);
            if (_icon != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(_icon, x, iconTop, icon, icon);
            }
            int tx = x + icon + (int)(18 * k);
            var flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            using (var fTitle = new Font("Segoe UI Semibold", 17f))
            using (var fSub = new Font("Segoe UI", 10f))
            using (var fPill = new Font("Segoe UI", 10.5f * k, GraphicsUnit.Pixel))
            {
                var ts = TextRenderer.MeasureText(g, Title, fTitle, Size.Empty, flags);
                var ss = string.IsNullOrEmpty(Subtitle) ? Size.Empty : TextRenderer.MeasureText(g, Subtitle, fSub, Size.Empty, flags);
                int gap = ss.Height > 0 ? (int)(4 * k) : 0;
                int top = iconTop + (icon - ts.Height - gap - ss.Height) / 2;
                TextRenderer.DrawText(g, Title, fTitle, new Point(tx, top), Ui.Text, flags);
                if (ss.Height > 0) TextRenderer.DrawText(g, Subtitle, fSub, new Point(tx + (int)(1 * k), top + ts.Height + gap), Ui.Muted, flags);

                // Versions-Plakette nach globaler Vorgabe: 12 neben dem Namen (sichtbarer Abstand zum letzten Buchstaben), Höhe 21,
                // Schrift 10,5 px, Innenabstand je 8, senkrecht mittig zum Namen; Klick öffnet das Info-Fenster
                string v = L.F("Version {0}", Ui.DisplayVersion);
                var vs = TextRenderer.MeasureText(g, v, fPill, Size.Empty, flags);
                int ph = (int)Math.Round(21 * k), pw = vs.Width + (int)Math.Round(16 * k);
                var r = new Rectangle(tx + ts.Width + (int)Math.Round(12 * k), top + (ts.Height - ph) / 2, pw, ph);
                _pill = r;
                Color fill = Accent.Mix(Ui.Primary, Ui.Back, 0.14), border = Accent.Mix(Ui.Primary, Ui.Back, 0.38);
                using (var p = Ui.Rounded(new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1), (r.Height - 1) / 2f))
                {
                    using (var b = new SolidBrush(_pillHover ? border : fill)) g.FillPath(b, p);
                    using (var pen = new Pen(border)) g.DrawPath(pen, p);
                }
                TextRenderer.DrawText(g, v, fPill, r, Ui.AccentText, flags | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool h = _pill.Contains(e.Location);
            if (h != _pillHover) { _pillHover = h; Cursor = h ? Cursors.Hand : Cursors.Default; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_pillHover) { _pillHover = false; Cursor = Cursors.Default; Invalidate(); }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && _pill.Contains(e.Location)) AboutDialog.ShowFor(FindForm());
            base.OnMouseClick(e);
        }
    }

    /// <summary>Weiße Karte mit abgerundeten Ecken, feinem Rahmen und optionaler Überschrift.</summary>
    internal sealed class CardPanel : Panel
    {
        private readonly float k;
        public string Title;
        /// <summary>Schriftgröße und Abstand oben der Überschrift (Standard 10,5 pt bei 14; wie Sync Pilot 11,5 pt bei 16).</summary>
        public float TitleSize = 10.5f;
        public int TitleTop = 14;

        public CardPanel(float scale)
        {
            k = scale;
            BackColor = Ui.Card;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Padding = new Padding((int)(20 * k), (int)(16 * k), (int)(20 * k), (int)(16 * k));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Ui.Back);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var p = Ui.Rounded(r, 8 * k))
            {
                using (var b = new SolidBrush(Ui.Card)) g.FillPath(b, p);
                using (var pen = new Pen(Ui.Border)) g.DrawPath(pen, p);
            }
            if (!string.IsNullOrEmpty(Title))
                using (var f = new Font("Segoe UI Semibold", TitleSize))
                    TextRenderer.DrawText(g, Title, f, new Point((int)(20 * k), (int)(TitleTop * k)), Ui.Text, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>Knopfart nach „Einstellungsseiten › Knopfgröße und Aussehen“.</summary>
    internal enum KnopfArt
    {
        /// <summary>Knopfpaare unter Karten und in Dialogen, Knopfleisten: 36 hoch, mindestens 120 breit, 16 Rand, 10,5 pt.</summary>
        Fuss,
        /// <summary>Knöpfe in einer Kartenzeile, Hinweisleiste und Info-Fenster: 32 hoch, mindestens 96 breit, 12 Rand, 10 pt.</summary>
        Zeile,
        /// <summary>Symbolknopf ohne Text: quadratisch (in Listenzeilen 32 × 32), Name im Tooltip.</summary>
        Symbol
    }

    /// <summary>
    /// Knopf nach „Einstellungsseiten › Knopfgröße und Aussehen“ (Referenz Monitor Dimmer 2.108, RDP Pilot 1.81):
    /// Primärknopf in der Windows-Akzentfarbe mit weißem Text, sonst weiß (dunkel: Kartenfarbe) mit dünnem Rand, Ecken 4.
    /// Text Segoe UI Variable Text halbfett, Symbol 16 × 16 (Segoe Fluent Icons 12 pt in ein Feld von 16 × 16 gezeichnet,
    /// senkrecht auf der Knopfmitte), 8 Abstand zum Text, Symbol und Text zusammen mittig. Löschen mit rotem Symbol.
    /// DropDown: als Auswahlfeld (Text links, Pfeil rechts).
    /// </summary>
    internal sealed class ModernButton : Button
    {
        private readonly float k;
        private bool _hover, _down;
        private KnopfArt _art = KnopfArt.Fuss;
        public bool Primary;
        public char Glyph;
        /// <summary>Höhe in Einheiten nur für Auswahlfelder (DropDown); Knöpfe richten sich nach der Art.</summary>
        public int HeightUnits = 40;
        private bool _dropDown;
        private int _fixedWidth;

        /// <summary>Als Auswahlfeld zeichnen: Text links, Pfeil nach unten rechts (wie eine Auswahlliste in Windows 11).</summary>
        public bool DropDown { get { return _dropDown; } set { _dropDown = value; if (k > 0) UpdateSize(); } }

        private static Font _fuss, _zeile;

        public ModernButton(string text, char glyph, bool primary, float scale)
        {
            k = scale;
            Text = text;
            Glyph = glyph;
            Primary = primary;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Font = FussFont;
            Cursor = Cursors.Hand;
            Margin = new Padding(0, 0, (int)(10 * k), 0);
            AutoSize = false;
            UpdateSize();
        }

        private static Font Pick(float size)
        {
            foreach (string name in new[] { "Segoe UI Variable Text Semibold", "Segoe UI Semibold" })
            {
                var f = new Font(name, size);
                if (string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase)) return f;
                f.Dispose();
            }
            return new Font("Segoe UI", size, FontStyle.Bold);
        }

        private static Font FussFont { get { return _fuss ?? (_fuss = Pick(10.5f)); } }
        private static Font ZeileFont { get { return _zeile ?? (_zeile = Pick(10f)); } }

        /// <summary>Art des Knopfs (Größe, Rand, Schrift).</summary>
        public KnopfArt Art
        {
            get { return _art; }
            set
            {
                _art = value;
                Font = value == KnopfArt.Zeile ? ZeileFont : FussFont;
                UpdateSize();
                Invalidate();
            }
        }

        /// <summary>Feste Breite in Pixeln (0 = nach dem Text). Für Auswahlfelder und Knöpfe mit wechselndem Text.</summary>
        public int FixedWidth { get { return _fixedWidth; } set { _fixedWidth = value; if (k > 0) UpdateSize(); } }
        /// <summary>Symbol und Text links statt mittig (bei FixedWidth: Symbole mehrerer Knöpfe stehen untereinander).</summary>
        public bool AlignLeft { get; set; }

        /// <summary>Knopfpaare gleich breit: bei längerem Text alle so breit wie der breiteste.</summary>
        public static void SameWidth(params ModernButton[] buttons)
        {
            int w = 0;
            foreach (var b in buttons) w = Math.Max(w, b.Width);
            foreach (var b in buttons) b.Width = w;
        }

        private int S(float v) { return (int)Math.Round(v * k); }

        /// <summary>Textbreite mit Graphics messen: Ohne Graphics wird NoPadding nicht beachtet und die Breite ist zu groß.</summary>
        internal static int TextWidth(string text, Font font, TextFormatFlags flags)
        {
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) return TextRenderer.MeasureText(g, text, font, Size.Empty, flags).Width;
        }

        private bool HatSymbol { get { return Glyph != '\0' && MenuHelper.IconFont().Length > 0; } }

        public void UpdateSize()
        {
            if (DropDown)
            {
                Size = new Size(FixedWidth > 0 ? FixedWidth : TextRenderer.MeasureText(Text, Font).Width + S(48), S(HeightUnits));
                return;
            }
            int h = S(_art == KnopfArt.Fuss ? 36 : 32);
            if (_art == KnopfArt.Symbol || string.IsNullOrEmpty(Text))
            {
                Size = new Size(FixedWidth > 0 ? FixedWidth : h, h);
                return;
            }
            int tw = TextWidth(Text, Font, TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            int w = tw + 2 * S(_art == KnopfArt.Fuss ? 16 : 12) + (HatSymbol ? S(16) + S(8) : 0);
            Size = new Size(FixedWidth > 0 ? FixedWidth : Math.Max(w, S(_art == KnopfArt.Fuss ? 120 : 96)), h);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            if (k > 0) UpdateSize();
        }

        protected override bool ShowFocusCues { get { return false; } }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        /// <summary>Symbol in ein Feld von 16 × 16 × Skalierung zeichnen (Schrift 12 pt = 16 px bei 100 %), Feld mittig in box.</summary>
        private void SymbolZeichnen(Graphics g, Color color, RectangleF box)
        {
            string name = MenuHelper.IconFont();
            if (name.Length == 0) return;
            using (var family = new FontFamily(name))
            using (var path = new GraphicsPath())
            using (var brush = new SolidBrush(color))
            {
                float size = 16f * k, em = family.GetEmHeight(FontStyle.Regular), ascent = family.GetCellAscent(FontStyle.Regular);
                float x = box.X + (box.Width - size) / 2f, top = box.Y + (box.Height - size) / 2f;
                // Oberkante des Symbolfelds = Grundlinie − Schriftgröße; Grundlinie = Zeilenanfang + Oberlänge
                float y = top - (ascent - em) / em * size;
                path.AddString(Glyph.ToString(), family, (int)FontStyle.Regular, size, new PointF(x, y), StringFormat.GenericTypographic);
                var mode = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillPath(brush, path);
                g.SmoothingMode = mode;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Color back = Parent != null ? Parent.BackColor : Ui.Back;
            g.Clear(back);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color fill, text, border;
            if (Primary && Enabled)
            {
                fill = _down ? Ui.PrimaryDown : _hover ? Ui.PrimaryHover : Ui.Primary;
                text = Ui.PrimaryText;
                border = fill;
            }
            else
            {
                fill = !Enabled ? Ui.Card : _down ? Ui.Down : _hover ? Ui.Hover : Ui.Card;
                text = Enabled ? Ui.Text : Ui.Disabled;
                border = Ui.Border;
            }
            using (var p = Ui.Rounded(r, 4 * k))
            {
                using (var b = new SolidBrush(fill)) g.FillPath(b, p);
                using (var pen = new Pen(border)) g.DrawPath(pen, p);
            }

            if (DropDown)
            {
                int pad = (int)(12 * k), gs2 = (int)(12 * k);
                TextRenderer.DrawText(g, Text, Font, new Rectangle(pad, 0, Width - 2 * pad - gs2 - (int)(8 * k), Height), text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                var chevron = MenuHelper.Glyph(MenuHelper.ChevronDown, Enabled ? Ui.Muted : Ui.Disabled, gs2);
                if (chevron != null)
                {
                    g.DrawImage(chevron, Width - pad - gs2, (Height - gs2) / 2, gs2, gs2);
                    chevron.Dispose();
                }
                return;
            }
            // Löschen: Symbol rot (nicht auf blauem Grund)
            Color symbol = Glyph == MenuHelper.Delete && !(Primary && Enabled) && Enabled ? Ui.Red : text;
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            if (string.IsNullOrEmpty(Text) || _art == KnopfArt.Symbol)
            {
                if (HatSymbol) SymbolZeichnen(g, symbol, new RectangleF(0, 0, Width, Height));
                return;
            }
            int tw = TextRenderer.MeasureText(g, Text, Font, Size.Empty, flags).Width;
            int icon = HatSymbol ? S(16) : 0, gap = HatSymbol ? S(8) : 0;
            int x = AlignLeft ? S(_art == KnopfArt.Fuss ? 16 : 12) : (Width - tw - icon - gap) / 2;
            if (HatSymbol)
            {
                SymbolZeichnen(g, symbol, new RectangleF(x, 0, icon, Height));
                x += icon + gap;
            }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(x, 0, tw + S(4), Height), text, flags);
        }
    }

    /// <summary>
    /// Eintrag der Navigation links (wie bei Sync Pilot): Symbol und Text, ausgewählt mit grauem Hintergrund
    /// und Akzent-Strich links. Eingeklappt (schmal) nur das Symbol. IconOnly: kleiner Symbolknopf (z. B. Anpinnen).
    /// </summary>
    internal sealed class NavButton : Button
    {
        private readonly float k;
        private bool _hover, _down, _selected;
        public char Glyph;
        public bool IconOnly;

        public NavButton(string text, char glyph, float scale)
        {
            k = scale;
            Text = text;
            Glyph = glyph;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Font = new Font("Segoe UI", 9.5f);
            Cursor = Cursors.Hand;
            Height = (int)(40 * k);
            if (text.Length > 0) AccessibleName = text;
        }

        public bool Selected
        {
            get { return _selected; }
            set { if (_selected != value) { _selected = value; Invalidate(); } }
        }

        protected override bool ShowFocusCues { get { return false; } }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Color back = Parent != null ? Parent.BackColor : Ui.Back;
            g.Clear(back);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color fill = _selected && !IconOnly ? Ui.NavSelected : _down ? Ui.Down : _hover ? Ui.Hover : back;
            Color text = Enabled ? Ui.Text : Ui.Disabled;
            if (fill != back)
                using (var p = Ui.Rounded(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 5 * k))
                using (var b = new SolidBrush(fill)) g.FillPath(b, p);

            // Symbolgrößen wie bei Sync Pilot: Einträge und ☰ 14 pt, Stecknadel 12 pt (eingeklappt wie ausgeklappt)
            int gs = (int)Math.Round((IconOnly ? 12f : 14f) * 96f / 72f * k);
            if (IconOnly)
            {
                DrawGlyph(g, (Width - gs) / 2, gs, text);
                return;
            }
            if (_selected)
                using (var p = Ui.Rounded(new RectangleF(0, Height / 2f - 8 * k, 3 * k, 16 * k), 1.5f * k))
                using (var b = new SolidBrush(Ui.Primary)) g.FillPath(b, p);
            int x = (int)(14 * k);
            if (Glyph != '\0')
            {
                DrawGlyph(g, x + ((int)(20 * k) - gs) / 2, gs, text);
                x += (int)(32 * k);
            }
            // eingeklappt: nur das Symbol
            if (Text.Length > 0 && Width - x - (int)(8 * k) > (int)(20 * k))
                using (var f = _selected ? new Font("Segoe UI Semibold", 9.5f) : null)
                    TextRenderer.DrawText(g, Text, f ?? Font, new Rectangle(x, 0, Width - x - (int)(8 * k), Height), text,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        private void DrawGlyph(Graphics g, int x, int gs, Color color)
        {
            var img = MenuHelper.Glyph(Glyph, color, gs);
            if (img == null) return;
            g.DrawImage(img, x, (Height - gs) / 2, gs, gs);
            img.Dispose();
        }
    }

    /// <summary>
    /// Eingabefeld im Windows-11-Stil: abgerundetes Feld mit feinem Rahmen, Akzent-Linie unten bei Fokus.
    /// Innen ein randloses TextBox-Steuerelement.
    /// </summary>
    internal sealed class ModernTextBox : Panel
    {
        private readonly float k;
        public readonly TextBox Box;
        private bool _hover;

        public ModernTextBox(float scale, bool multiline = false, int lines = 1)
        {
            k = scale;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.Card;
            Box = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Ui.Card,
                ForeColor = Ui.Text,
                Font = new Font("Segoe UI", 9.5f),
                Multiline = multiline,
                AcceptsReturn = multiline,
                WordWrap = false,
                ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None
            };
            int lineH = TextRenderer.MeasureText("Ag", Box.Font).Height;
            Height = multiline ? lineH * lines + (int)(14 * k) : (int)(32 * k);
            Controls.Add(Box);
            Box.GotFocus += (s, e) => Invalidate();
            Box.LostFocus += (s, e) => Invalidate();
            Box.MouseEnter += (s, e) => SetHover(true);
            Box.MouseLeave += (s, e) => SetHover(ClientRectangle.Contains(PointToClient(Cursor.Position)));
            Cursor = Cursors.IBeam;
        }

        public override string Text
        {
            // Box ist während des Basis-Konstruktors noch null
            get { return Box != null ? Box.Text : base.Text; }
            set { if (Box != null) Box.Text = value ?? ""; else base.Text = value; }
        }

        public bool Password
        {
            get { return Box.UseSystemPasswordChar; }
            set { Box.UseSystemPasswordChar = value; }
        }

        private void SetHover(bool h)
        {
            if (h != _hover) { _hover = h; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e) { SetHover(true); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { SetHover(ClientRectangle.Contains(PointToClient(Cursor.Position))); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { Box.Focus(); base.OnMouseDown(e); }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Box.BackColor = Enabled ? Ui.Card : Ui.Back;
            Box.ForeColor = Enabled ? Ui.Text : Ui.Disabled;
            Invalidate();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int padX = (int)(10 * k);
            if (Box.Multiline)
            {
                int padY = (int)(6 * k);
                Box.SetBounds(padX, padY, Math.Max(10, Width - padX - (int)(4 * k)), Math.Max(10, Height - 2 * padY));
            }
            else
            {
                int h = Box.PreferredHeight;
                Box.SetBounds(padX, (Height - h) / 2 + (int)(1 * k), Math.Max(10, Width - 2 * padX), h);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Ui.Card);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color fill = Enabled ? (_hover && !Box.Focused ? Ui.CardHover : Ui.Card) : Ui.Back;
            using (var p = Ui.Rounded(r, 4 * k))
            {
                using (var b = new SolidBrush(fill)) g.FillPath(b, p);
                using (var pen = new Pen(Ui.Border)) g.DrawPath(pen, p);
            }
            if (Box.BackColor != fill) Box.BackColor = fill;
            if (Box.Focused && Enabled)
            {
                // Akzent-Linie unten, innerhalb der Rundung
                var clip = g.Clip;
                using (var p = Ui.Rounded(r, 4 * k))
                {
                    g.SetClip(p);
                    float lh = 2 * k;
                    using (var b = new SolidBrush(Ui.Primary)) g.FillRectangle(b, 0, Height - lh - 0.5f, Width, lh + 1);
                }
                g.Clip = clip;
            }
        }
    }

    /// <summary>Schalter im Windows-11-Stil (Text links, Schalter rechts, Akzentfarbe) – gleich wie in Sync Pilot.</summary>
    internal sealed class ModernCheck : Control
    {
        private readonly float k;
        private bool _checked, _hover;
        public event EventHandler CheckedChanged;

        public ModernCheck(string text, float scale)
        {
            k = scale;
            Text = text;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            Font = new Font("Segoe UI", 9.5f);
            Cursor = Cursors.Hand;
            TabStop = true;
            UpdateSize();
        }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        private void UpdateSize()
        {
            int tw = TextRenderer.MeasureText(Text, Font).Width;
            Size = new Size(tw + (int)(60 * k), (int)(32 * k));
        }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); if (k > 0) UpdateSize(); }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { Focus(); Checked = !Checked; }
            base.OnMouseClick(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space) { Checked = !Checked; e.Handled = true; }
            base.OnKeyDown(e);
        }

        /// <summary>Schalter wie in den Windows-11-Einstellungen (und in Sync Pilot): Text links, Schalter rechts.</summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Ui.Card);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float tw = 40 * k, th = 20 * k;
            var track = new RectangleF(Width - tw - 2 * k, (Height - th) / 2f, tw, th);
            using (var p = Ui.Rounded(track, th / 2f))
            {
                if (_checked)
                {
                    using (var b = new SolidBrush(!Enabled ? Ui.Disabled : _hover ? Ui.PrimaryHover : Ui.Primary)) g.FillPath(b, p);
                }
                else
                {
                    using (var b = new SolidBrush(_hover && Enabled ? Ui.Hover : Ui.Card)) g.FillPath(b, p);
                    using (var pen = new Pen(Enabled ? Ui.Muted : Ui.Disabled, 1f * k)) g.DrawPath(pen, p);
                }
            }
            float d = (_hover && Enabled ? 14 : 12) * k;
            float kx = _checked ? track.Right - 4 * k - d : track.X + 4 * k, ky = track.Y + (th - d) / 2f;
            using (var b = new SolidBrush(_checked ? (Enabled ? Ui.PrimaryText : Ui.Card) : (Enabled ? Ui.Muted : Ui.Disabled)))
                g.FillEllipse(b, kx, ky, d, d);
            if (Focused && ShowKeyboardCues)
                using (var pen = new Pen(Ui.Text, 1f) { DashStyle = DashStyle.Dot })
                    g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            TextRenderer.DrawText(g, Text, Font, new Rectangle((int)(2 * k), 0, (int)(track.X - 12 * k), Height), Enabled ? Ui.Text : Ui.Disabled,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>Auswahlknopf in Pillenform (wie in Sync Pilot), z. B. für die Herkunft des Zertifikats.</summary>
    internal sealed class ModernPill : Control
    {
        private readonly float k;
        private bool _checked, _hover;

        public ModernPill(string text, float scale)
        {
            k = scale;
            Text = text;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Font = new Font("Segoe UI", 9.5f);
            Cursor = Cursors.Hand;
            TabStop = true;
            Size = new Size(TextRenderer.MeasureText(text, Font).Width + (int)(28 * k), (int)(32 * k));
        }

        public bool Checked
        {
            get { return _checked; }
            set { if (_checked == value) return; _checked = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Ui.Card);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color fg;
            using (var p = Ui.Rounded(r, r.Height / 2f))
            {
                if (_checked)
                {
                    using (var b = new SolidBrush(!Enabled ? Ui.Disabled : _hover ? Ui.PrimaryHover : Ui.Primary)) g.FillPath(b, p);
                    fg = Enabled ? Ui.PrimaryText : Ui.Card;
                }
                else
                {
                    using (var b = new SolidBrush(_hover && Enabled ? Ui.Hover : Ui.Card)) g.FillPath(b, p);
                    using (var pen = new Pen(Ui.Border, 1f * k)) g.DrawPath(pen, p);
                    fg = Enabled ? Ui.Text : Ui.Disabled;
                }
            }
            if (Focused && ShowKeyboardCues)
                using (var pen = new Pen(Ui.Text, 1f) { DashStyle = DashStyle.Dot })
                    g.DrawRectangle(pen, (int)(3 * k), (int)(3 * k), Width - (int)(7 * k), Height - (int)(7 * k));
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, fg,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>Schalter im Windows-11-Stil mit Beschriftung links davon (z. B. "Alle wecken").</summary>
    internal sealed class ToggleSwitch : Control
    {
        private readonly float k;
        private bool _on, _hover;
        public event EventHandler CheckedChanged;

        public ToggleSwitch(string text, float scale)
        {
            k = scale;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Font = new Font("Segoe UI", 9f);
            Cursor = Cursors.Hand;
            Text = text;
            UpdateSize();
        }

        /// <summary>Ein/aus setzen, ohne CheckedChanged auszulösen.</summary>
        public void SetChecked(bool on)
        {
            if (_on != on) { _on = on; Invalidate(); }
        }

        public bool Checked { get { return _on; } }

        private int SwitchW { get { return (int)(36 * k); } }
        private int SwitchH { get { return (int)(18 * k); } }

        private void UpdateSize()
        {
            int tw = string.IsNullOrEmpty(Text) ? 0 : TextRenderer.MeasureText(Text, Font).Width + (int)(8 * k);
            Size = new Size(tw + SwitchW + 2, (int)(28 * k));
        }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); if (k > 0) UpdateSize(); }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _on = !_on;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Ui.Card);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int sx = Width - SwitchW - 1;
            if (!string.IsNullOrEmpty(Text))
                TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, sx - (int)(8 * k), Height), _on ? Ui.Text : Ui.Muted,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            var r = new RectangleF(sx + 0.5f, (Height - SwitchH) / 2f, SwitchW - 1, SwitchH);
            using (var p = Ui.Rounded(r, r.Height / 2))
            {
                if (_on)
                    using (var b = new SolidBrush(_hover ? Ui.PrimaryHover : Ui.Primary)) g.FillPath(b, p);
                else
                {
                    using (var b = new SolidBrush(_hover ? Ui.Hover : Ui.Card)) g.FillPath(b, p);
                    using (var pen = new Pen(Ui.Muted, 1f * k)) g.DrawPath(pen, p);
                }
            }
            float kd = (_on ? 12 : 10) * k * (_hover ? 1.1f : 1f);
            float kx = _on ? r.Right - 3.5f * k - kd : r.X + 4 * k;
            using (var b = new SolidBrush(_on ? Ui.PrimaryText : Ui.Muted))
                g.FillEllipse(b, kx, r.Y + (r.Height - kd) / 2, kd, kd);
        }
    }
    /// <summary>
    /// Fußzeile unten im Fenster (wie RDP Pilot ab 1.50): links grau "© Jahr · Programmname", rechts klein und grau
    /// "www.westmc002.de" in derselben Schrift; beim Überfahren Akzentfarbe und Handzeiger, ein Klick öffnet die Website.
    /// Kein GS-Logo und kein Name (Abweichung von den Globalen Richtlinien; das GS-Logo steht groß im Info-Fenster).
    /// Waagrecht auf Höhe der Karten darüber (Seitenrand 28, rechts zusätzlich die Breite der Bildlaufleiste).
    /// Senkrecht: 10 Abstand zur Meldungszeile darüber, Textzeile 38 hoch (Text mittig), 11 Rand unten – die Schrift
    /// sitzt in ihrer Zeile ca. 1 tiefer, so ist der Abstand Element darüber → Schrift gleich Schrift → Fensterrand.
    /// </summary>
    internal sealed class SignatureFooter : Panel
    {
        public const string Url = "https://www.westmc002.de";
        private const string Website = "www.westmc002.de";
        private static Image _logo;
        private static bool _logoLoaded;
        private readonly float k;
        private Rectangle _link;
        private bool _hover;

        public SignatureFooter(float scale)
        {
            k = scale;
            Dock = DockStyle.Bottom;
            Height = (int)(10 * k) + (int)(38 * k) + (int)(11 * k);
            BackColor = Ui.Back;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        private static Font _font;

        /// <summary>Schrift wie im RDP Pilot: "Segoe UI Variable Small" 9 pt (Windows 11), sonst "Segoe UI" 9 pt.</summary>
        private static Font FooterFont
        {
            get
            {
                if (_font != null) return _font;
                foreach (string name in new[] { "Segoe UI Variable Small", "Segoe UI Variable Text", "Segoe UI" })
                {
                    var f = new Font(name, 9f);
                    if (string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase)) { _font = f; return f; }
                    f.Dispose();
                }
                _font = new Font("Segoe UI", 9f);
                return _font;
            }
        }

        /// <summary>GS-Logo (Info-Fenster): Resources\GS-Logo.png neben der EXE, sonst das von Erstellen.bat eingebettete Logo.</summary>
        public static Image GsLogo
        {
            get
            {
                if (_logoLoaded) return _logo;
                _logoLoaded = true;
                try
                {
                    string p = Path.Combine(Path.Combine(Application.StartupPath, "Resources"), "GS-Logo.png");
                    if (File.Exists(p))
                        using (var fs = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        using (var img = Image.FromStream(fs))
                            _logo = new Bitmap(img);
                    else
                        using (var rs = typeof(Ui).Assembly.GetManifestResourceStream("GS-Logo.png"))
                            if (rs != null) using (var img = Image.FromStream(rs)) _logo = new Bitmap(img);
                }
                catch { _logo = null; }
                return _logo;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            int left = (int)(28 * k);
            int right = Width - (int)(28 * k) - SystemInformation.VerticalScrollBarWidth; // rechte Kante der Karten
            var f = FooterFont;
            int oben = (int)(10 * k), zeile = (int)(38 * k); // 10 Abstand, Textzeile 38, darunter 11 Rand
            var flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            var size = TextRenderer.MeasureText(g, Website, f, Size.Empty, flags);
            // links und rechts gleich weit von der Kante: das "©" bringt links etwa 1 × Skalierung Rand mit,
            // deshalb rechts um 1 × Skalierung einrücken
            _link = new Rectangle(right - (int)Math.Round(k) - size.Width, oben + (zeile - size.Height) / 2, size.Width, size.Height);
            TextRenderer.DrawText(g, Website, f, _link.Location, _hover ? Ui.AccentText : Ui.Muted, flags);
            string text = "© " + DateTime.Now.Year + " · " + Ui.AppName;
            TextRenderer.DrawText(g, text, f, new Rectangle(left, oben, Math.Max(0, _link.X - (int)(18 * k) - left), zeile), Ui.Muted,
                flags | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool h = _link.Contains(e.Location);
            if (h != _hover) { _hover = h; Cursor = h ? Cursors.Hand : Cursors.Default; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hover) { _hover = false; Cursor = Cursors.Default; Invalidate(); }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && _link.Contains(e.Location)) Ui.Open(Url);
            base.OnMouseClick(e);
        }
    }

    /// <summary>"Info über IT-Themensammler": großes GS-Logo, Version, Eckdaten (Vorlage: Monitor Dimmer).</summary>
    internal sealed class AboutDialog : FixedForm
    {
        private static AboutDialog _open;
        private readonly float k;
        /// <summary>Update-Prüfung des Verwaltungsfensters (Stand, "Jetzt prüfen", automatisch prüfen); null = ohne Updates-Zeilen.</summary>
        public static UpdateHooks Updates;

        public static void ShowFor(Form owner)
        {
            if (_open != null) { _open.Activate(); return; }
            using (var d = new AboutDialog(owner))
            {
                _open = d;
                try { if (owner != null && owner.Visible) d.ShowDialog(owner); else d.ShowDialog(); }
                finally { _open = null; }
            }
        }

        internal AboutDialog(Form owner)
        {
            Theme.Refresh();
            Text = L.F("Info über {0}", Ui.AppName);
            Icon = Ui.WindowIcon();
            ShowInTaskbar = owner == null;
            StartPosition = owner != null && owner.Visible ? FormStartPosition.CenterParent : FormStartPosition.Manual;
            BackColor = Ui.Back;
            Font = new Font("Segoe UI", 9.5f);
            using (var g = CreateGraphics()) k = g.DpiX / 96f;
            int W = S(Updates != null || Demo.Active ? 540 : 480); // mit Updates-Zeilen breiter (globale Vorgabe)

            int y = S(24);
            var logo = new PictureBox
            {
                Image = SignatureFooter.GsLogo,
                SizeMode = PictureBoxSizeMode.Zoom,
                Location = new Point(0, y),
                Size = new Size(W, S(130)),
                BackColor = Color.Transparent
            };
            if (logo.Image == null) logo.Image = Ui.AppIcon(128);
            Controls.Add(logo);
            y += S(146);

            Controls.Add(new Label
            {
                Text = Ui.AppName,
                Font = new Font("Segoe UI Semibold", 15f),
                ForeColor = Ui.Text,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, y),
                Size = new Size(W, S(36)),
                UseMnemonic = false
            });
            y += S(38);
            // Angezeigt wird nur Haupt.Neben; die volle Nummer mit Datum steht im Tooltip
            var versionLabel = new Label
            {
                Text = L.F("Version {0}", Ui.DisplayVersion),
                Font = new Font("Segoe UI", 10.5f),
                ForeColor = Ui.AccentText,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, y),
                Size = new Size(W, S(26))
            };
            Controls.Add(versionLabel);
            new ModernToolTip().SetToolTip(versionLabel, L.F("Build {0}", Ui.Version));
            y += S(40);

            // ---------- Karte mit Eckdaten ----------
            // Screenshots: keine Prüfung, Stand fest "Aktuell" (globale Vorgabe)
            var updates = Demo.Active ? new UpdateHooks
            {
                Status = () => new UpdateStatus(UpdateKind.Current, L.T("Aktuell"), L.F("Zuletzt geprüft {0}", L.Date(DateTime.Now))),
                Auto = () => true,
                SetAuto = on => { },
                AutoInstall = () => false,
                SetAutoInstall = on => { },
                CheckNow = () => System.Threading.Tasks.Task.FromResult(new UpdateStatus(UpdateKind.Current, L.T("Aktuell"), L.F("Zuletzt geprüft {0}", L.Date(DateTime.Now)))),
                CanInstall = () => false
            } : Updates;
            var card = new CardPanel(k) { Location = new Point(S(24), y), Size = new Size(W - S(48), S(140)) };
            var table = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2, BackColor = Ui.Card };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(118)));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var tip = new ModernToolTip();
            string built;
            try { built = L.Date(File.GetLastWriteTime(Application.ExecutablePath)); }
            catch { built = "-"; }
            AddRow(table, tip, L.T("Entwickler"), AppInfo.Company);
            AddRow(table, tip, L.T("Erstellt"), built);
            AddRow(table, tip, L.T("Farbschema"), (Theme.Dark ? L.T("dunkel") : L.T("hell")) + (Theme.Override.HasValue ? "" : L.T(" (folgt Windows)")));
            AddRow(table, tip, L.T("Daten"), Speicher.AnzeigeOrdner);
            table.Height = table.RowCount * S(26);
            card.Controls.Add(table);
            if (updates != null)
            {
                // Updates-Zeilen im gleichen Raster wie die Zeilen darüber (globale Vorgabe, Referenz: Dock Pilot)
                int uy = card.Padding.Top + table.Height;
                // die Karte endet nach der Zeile "Updates"; "Automatisch prüfen" und "Automatisch aktualisieren" stehen
                // in den Einstellungen (Karte "Updates" im Verwaltungsfenster)
                card.Height = uy + S(49) + card.Padding.Bottom;
                AddUpdateRows(card, uy, updates);
            }
            Controls.Add(card);
            y += card.Height + S(24);

            // ---------- Knöpfe ----------
            var manual = new ModernButton(L.T("Anleitung"), MenuHelper.Document, false, k);
            manual.Click += (s, e) =>
            {
                // Anleitung in der eingestellten Sprache (Liesmich.txt bzw. Readme.txt), sonst die andere
                string p = L.ManualPath(Application.StartupPath);
                if (File.Exists(p)) Ui.Open(p);
                else MessageBox.Show(this, L.F("{0} wurde im Programmordner nicht gefunden.", Path.GetFileName(p)), Ui.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            var close = new ModernButton(L.T("Schließen"), '\0', true, k) { DialogResult = DialogResult.Cancel };
            ModernButton.SameWidth(manual, close);
            int gap = S(10);
            int total = manual.Width + close.Width + gap;
            int bx = (W - total) / 2;
            manual.Location = new Point(bx, y);
            close.Location = new Point(manual.Right + gap, y);
            Controls.Add(manual);
            Controls.Add(close);
            CancelButton = close;
            AcceptButton = close;
            y += close.Height + S(22);

            Controls.Add(new Label
            {
                Text = "© " + DateTime.Now.Year + " · " + Ui.AppName,
                ForeColor = Ui.Muted,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, y),
                Size = new Size(W, S(24)),
                UseMnemonic = false
            });
            y += S(24) + S(20);

            ClientSize = new Size(W, y);
            if (StartPosition == FormStartPosition.Manual) Load += (s, e) => Ui.CenterOnScreen(this);
            Shown += (s, e) => close.Focus();
            Theme.Apply(this);
        }

        private int S(float v) { return (int)Math.Round(v * k); }

        /// <summary>
        /// Zeile "Updates" (globale Vorgabe, Referenz: Dock Pilot): Symbol, Überschrift und zweite Zeile im Raster der
        /// Zeilen darüber, rechts ein Knopf neben beiden Zeilen ("Jetzt prüfen", "Aktualisieren" bzw. "Release-Seite").
        /// Bei Fehlern eine Kurzmeldung mit "Details", das den technischen Originaltext in der Karte aufklappt.
        /// Die Schalter "Automatisch prüfen" und "Automatisch aktualisieren" stehen in den Einstellungen. uy = Beginn der Zeile in der Karte.
        /// </summary>
        private void AddUpdateRows(CardPanel card, int uy, UpdateHooks updates)
        {
            int x0 = card.Padding.Left + S(118) + 3;          // Spalte der Werte (wie in der Tabelle darüber)
            int right = card.Width - card.Padding.Right - 3;  // rechter Rand der Werte

            card.Controls.Add(new Label
            {
                Text = L.T("Updates"),
                ForeColor = Ui.Muted,
                BackColor = Ui.Card,
                TextAlign = ContentAlignment.MiddleLeft,
                Bounds = new Rectangle(card.Padding.Left + 3, uy + S(2), S(110), S(22))
            });
            var glyph = new StatusGlyph(k) { BackColor = Ui.Card, Bounds = new Rectangle(x0, uy + S(2), S(20), S(22)) };
            card.Controls.Add(glyph);
            var title = new Label { ForeColor = Ui.Text, BackColor = Ui.Card, AutoEllipsis = true, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
            card.Controls.Add(title);
            var detail = new Label { ForeColor = Ui.Muted, BackColor = Ui.Card, AutoEllipsis = true, UseMnemonic = false, TextAlign = ContentAlignment.TopLeft, Font = new Font("Segoe UI", 8.75f) };
            card.Controls.Add(detail);

            // technischer Originaltext eines Fehlers: klappt in der Karte auf (kein eigenes Fenster), markier- und kopierbar
            var moreFrame = new Panel
            {
                BackColor = Ui.Back,
                Padding = new Padding(S(8), S(6), S(8), S(6)),
                Bounds = new Rectangle(x0, uy + S(46), right - x0, S(50)),
                Visible = false
            };
            var moreBox = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                WordWrap = true,
                BorderStyle = BorderStyle.None,
                BackColor = Ui.Back,
                ForeColor = Ui.Muted,
                Font = detail.Font,
                TabStop = false,
                Dock = DockStyle.Fill
            };
            moreFrame.Controls.Add(moreBox);
            card.Controls.Add(moreFrame);
            Action<bool> expand = null; // weiter unten gesetzt

            var more = new Label
            {
                Text = L.T("Details"),
                ForeColor = Ui.AccentText,
                BackColor = Ui.Card,
                UseMnemonic = false,
                TextAlign = ContentAlignment.TopLeft,
                Font = detail.Font,
                Cursor = Cursors.Hand,
                Visible = false
            };
            more.Click += (s, e) => { if (expand != null) expand(!moreFrame.Visible); };
            card.Controls.Add(more);

            // Knöpfe wie in einer Kartenzeile (32 hoch, mindestens 96, „Knopfgröße und Aussehen“ 6.)
            var check = new ModernButton(L.T("Jetzt prüfen"), MenuHelper.Refresh, false, k) { Art = KnopfArt.Zeile };
            var install = new ModernButton(L.T("Aktualisieren"), MenuHelper.Download, true, k) { Art = KnopfArt.Zeile };
            var page = new ModernButton(L.T("Release-Seite"), MenuHelper.Globe, false, k) { Art = KnopfArt.Zeile };
            var tip = new ModernToolTip();
            tip.SetToolTip(install, L.T("Verwaltungsfenster beenden, Programm und Dienst auf die neue Version aktualisieren und neu starten"));
            foreach (var b in new[] { check, install, page })
            {
                // rechtsbündig mit dem Schalter darunter, Oberkante auf Höhe der Großbuchstaben, neben beiden Textzeilen
                b.Location = new Point(right - S(2) - b.Width, uy + S(8));
                card.Controls.Add(b);
                b.BringToFront();
            }

            Action<UpdateStatus> show = st =>
            {
                switch (st.Kind)
                {
                    case UpdateKind.Current: glyph.Set(MenuHelper.Completed, Ui.Green); break;
                    case UpdateKind.Available: glyph.Set(MenuHelper.Download, Ui.AccentText); break;
                    case UpdateKind.Failed: glyph.Set(MenuHelper.Warning, Ui.Red); break;
                    case UpdateKind.Checking: glyph.Set(MenuHelper.Sync, Ui.Muted); break;
                    default: glyph.Set(MenuHelper.Info, Ui.Muted); break;
                }
                title.Text = st.Title;
                title.ForeColor = st.Kind == UpdateKind.Available ? Ui.AccentText : st.Kind == UpdateKind.Checking ? Ui.Muted : Ui.Text;
                detail.Text = st.Detail;
                tip.SetToolTip(detail, string.IsNullOrEmpty(st.Tip) ? st.Detail : st.Tip);
                tip.SetToolTip(title, st.Title);
                bool available = st.Kind == UpdateKind.Available;
                bool canInstall = available && updates.CanInstall != null && updates.CanInstall();
                install.Visible = canInstall;
                page.Visible = available && !canInstall;
                check.Visible = !available;
                check.Enabled = st.Kind != UpdateKind.Checking;
                var shown = install.Visible ? install : page.Visible ? page : check;

                int tx = x0 + S(23); // dicht hinter dem Symbol
                title.Bounds = new Rectangle(tx, uy + S(2), Math.Max(S(40), shown.Left - S(12) - tx), S(22));
                bool hasMore = !string.IsNullOrEmpty(st.More);
                bool hasDetail = st.Detail.Length > 0;
                int moreW = hasMore ? TextRenderer.MeasureText(more.Text, more.Font).Width + S(2) : 0;
                int need = hasDetail ? TextRenderer.MeasureText(st.Detail, detail.Font).Width + S(2) : 0;
                int extra = hasMore ? (hasDetail ? S(4) : 0) + moreW : 0;
                // zweite Zeile immer dicht unter der ersten, endet vor dem Knopf (zu lang: "…", ganz im Tooltip)
                int dy = uy + S(23);
                int room = shown.Left - S(6) - tx - extra;
                detail.Visible = hasDetail;
                detail.Bounds = new Rectangle(tx, dy, hasDetail ? Math.Max(S(40), Math.Min(need, room)) : 0, S(20));
                moreBox.Text = st.More ?? "";
                if (!hasMore && expand != null) expand(false); // kein Detailtext mehr: Feld zuklappen
                more.Visible = hasMore;
                // "Details" etwa ein Leerzeichen hinter dem Text (+ S(3), sonst überlappt es den Text); ohne Text bündig unter der Überschrift
                int textEnd = hasDetail
                    ? tx + Math.Min(ModernButton.TextWidth(st.Detail, detail.Font, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix), detail.Width) + S(3)
                    : tx;
                more.Bounds = new Rectangle(textEnd, dy, Math.Max(1, moreW), S(20));
                more.BringToFront();
            };

            check.Click += async (s, e) =>
            {
                show(new UpdateStatus(UpdateKind.Checking, L.T("Prüfe auf GitHub …"), ""));
                UpdateStatus st;
                try { st = await updates.CheckNow(); }
                catch (Exception ex) { st = new UpdateStatus(UpdateKind.Failed, L.T("Prüfung nicht möglich"), "") { More = ex.Message }; }
                if (!IsDisposed) show(st);
            };
            install.Click += (s, e) =>
            {
                Close();
                if (updates.Install != null) updates.Install();
            };
            page.Click += (s, e) => { if (updates.OpenPage != null) updates.OpenPage(); };

            // "Details" auf-/zuklappen: die Karte, alles darunter und das Fenster rücken um die Feldhöhe
            bool expanded = false;
            int grown = 0;
            expand = open =>
            {
                if (open == expanded) return;
                expanded = open;
                if (open)
                {
                    int textW = moreFrame.Width - moreFrame.Padding.Horizontal;
                    Size ts = TextRenderer.MeasureText(moreBox.Text, moreBox.Font, new Size(textW, 10000),
                        TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix);
                    int line = TextRenderer.MeasureText("Ag", moreBox.Font).Height;
                    moreFrame.Height = Math.Max(line, Math.Min(ts.Height, 6 * line)) + moreFrame.Padding.Vertical + S(2);
                    grown = moreFrame.Height + S(8);
                }
                int d = open ? grown : -grown;
                moreFrame.Visible = open;
                more.Text = open ? L.T("Weniger") : L.T("Details");
                more.Width = TextRenderer.MeasureText(more.Text, more.Font).Width + S(2);
                card.Height += d;
                foreach (Control c in Controls)
                    if (c != card && c.Top > card.Top) c.Top += d;
                // feste Fenstergröße (Minimum = Maximum) erst lösen, dann neu setzen
                MinimumSize = Size.Empty;
                MaximumSize = Size.Empty;
                ClientSize = new Size(ClientSize.Width, ClientSize.Height + d);
                MinimumSize = Size;
                MaximumSize = Size;
            };

            show(updates.Status());
        }

        private void AddRow(TableLayoutPanel t, ToolTip tip, string name, string value)
        {
            int row = t.RowCount;
            t.RowCount = row + 1;
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, S(26)));
            t.Controls.Add(new Label { Text = name, ForeColor = Ui.Muted, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, BackColor = Ui.Card }, 0, row);
            var v = new Label { Text = value, ForeColor = Ui.Text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, BackColor = Ui.Card, UseMnemonic = false };
            tip.SetToolTip(v, value);
            t.Controls.Add(v, 1, row);
        }
    }

    /// <summary>
    /// Windows-Akzentfarbe. Palette wie in Windows 11 (7 Abstufungen):
    /// 0 Hell3, 1 Hell2, 2 Hell1, 3 Basis, 4 Dunkel1, 5 Dunkel2, 6 Dunkel3.
    /// Helles Design: Knöpfe in Dunkel1, dunkles Design: Knöpfe in Hell2 (wie Windows 11).
    /// null = nicht lesbar -> festes Blau.
    /// </summary>
    internal static class Accent
    {
        private static Color[] _palette;
        private static bool _loaded;

        public static void Refresh()
        {
            _loaded = false;
        }

        public static Color[] Palette
        {
            get
            {
                if (!_loaded)
                {
                    _loaded = true;
                    _palette = Read();
                }
                return _palette;
            }
        }

        private static Color[] Read()
        {
            try
            {
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent"))
                {
                    var b = key == null ? null : key.GetValue("AccentPalette") as byte[];
                    if (b != null && b.Length >= 28)
                    {
                        var p = new Color[7];
                        for (int i = 0; i < 7; i++) p[i] = Color.FromArgb(b[i * 4], b[i * 4 + 1], b[i * 4 + 2]);
                        return p;
                    }
                }
            }
            catch { }
            try
            {
                // Ältere Windows-Versionen: nur die Grundfarbe (DWORD als ABGR)
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM"))
                {
                    object v = key == null ? null : key.GetValue("AccentColor");
                    if (v is int)
                    {
                        int c = (int)v;
                        var baseColor = Color.FromArgb(c & 0xFF, (c >> 8) & 0xFF, (c >> 16) & 0xFF);
                        return new[]
                        {
                            Mix(Color.White, baseColor, 0.75), Mix(Color.White, baseColor, 0.50), Mix(Color.White, baseColor, 0.25),
                            baseColor,
                            Mix(Color.Black, baseColor, 0.20), Mix(Color.Black, baseColor, 0.40), Mix(Color.Black, baseColor, 0.60)
                        };
                    }
                }
            }
            catch { }
            return null;
        }

        /// <summary>Mischt a in b: t = 0 ergibt b, t = 1 ergibt a.</summary>
        public static Color Mix(Color a, Color b, double t)
        {
            return Color.FromArgb(
                (int)Math.Round(b.R + (a.R - b.R) * t),
                (int)Math.Round(b.G + (a.G - b.G) * t),
                (int)Math.Round(b.B + (a.B - b.B) * t));
        }

        /// <summary>Relative Helligkeit 0..1 (sRGB).</summary>
        public static double Luminance(Color c)
        {
            Func<double, double> lin = v => { v /= 255.0; return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); };
            return 0.2126 * lin(c.R) + 0.7152 * lin(c.G) + 0.0722 * lin(c.B);
        }
    }
}