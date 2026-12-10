// IT-Themensammler – Verwaltungsfenster: Dienst, Webserver, Admin-Konten und Daten
// Copyright (C) 2026 Günther Schoder · https://www.westmc002.de
// Lizenz: GNU General Public License v3.0 oder später (siehe LICENSE)
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ITThemensammler
{
    /// <summary>
    /// Verwaltungsfenster auf dem Server: Dienst einrichten und steuern, Port, Admin-Konten anlegen und Daten übernehmen.
    /// Alles Übrige (Themen, Stammdaten, Kundenlogo) erledigt der Admin in der Weboberfläche.
    /// </summary>
    internal sealed class MainForm : Form
    {
        private const int WM_NCHITTEST = 0x0084, HTCLIENT = 1, HTLEFT = 10, HTRIGHT = 11, HTTOP = 12, HTTOPLEFT = 13, HTTOPRIGHT = 14,
            HTBOTTOM = 15, HTBOTTOMLEFT = 16, HTBOTTOMRIGHT = 17;

        private readonly float k;
        private readonly ToolTip _tip = new ModernToolTip();
        private readonly Panel _body;
        private readonly Label _message;
        private readonly Timer _timer = new Timer { Interval = 2000 };

        // Dienst
        private readonly CardPanel _cardService;
        private readonly PictureBox _serviceGlyph;
        private readonly Label _serviceState;
        private readonly LinkLabel _serviceLink;
        private readonly Label _serviceDetail;
        private readonly ModernButton _btnInstall, _btnStart, _btnStop, _btnUpdate, _btnRemove, _btnTest, _btnBrowser;
        private DienstZustand _zustand = DienstZustand.Unbekannt;
        /// <summary>
        /// Gewünschte Sichtbarkeit der Knöpfe und des Links. Control.Visible liefert false, solange das Fenster noch nicht
        /// angezeigt ist – zum Anordnen deshalb diese Liste verwenden.
        /// </summary>
        private readonly HashSet<Control> _sichtbar = new HashSet<Control>();
        private WebServer _test;

        // Webserver (Einstellungsseite: erst mit "Speichern" übernehmen)
        private readonly CardPanel _cardServer;
        private readonly Label _fwHint;
        private int _fwPort = -1;
        // Sprache des Fensters und der Weboberfläche (Automatisch / Deutsch / English), ebenfalls erst mit "Speichern"
        private readonly ModernButton _spracheKnopf;
        private Sprache _sprache = Sprache.Auto;
        /// <summary>Sprache gespeichert: Fenster schließen und in der neuen Sprache wieder öffnen (Program.Main).</summary>
        public static bool Neuaufbau;
        private readonly ModernTextBox _port;
        // HTTPS: Art des Zertifikats, Port, gewähltes Zertifikat, Export für die Gruppenrichtlinie
        private readonly ModernButton _httpsKnopf, _zertKnopf, _zertExport;
        private readonly ModernTextBox _httpsPort;
        private readonly RowRef _zertZeile;
        private string _httpsModus = "", _httpsZertifikat = "";
        // Zugriff von außen über den Entra-Anwendungsproxy (Microsoft 365)
        private readonly CardPanel _cardProxy;
        private readonly ModernCheck _proxyAn;
        private readonly ModernTextBox _proxyPort, _proxyIps, _kopfUpn, _kopfName;
        private readonly Label[] _proxyLabels;
        private readonly Label _proxyHint;
        private readonly ModernButton _save, _cancel;
        private readonly Label _error;

        // Admin-Konten
        private readonly CardPanel _cardAccounts;
        private readonly ModernButton _btnAddAccount;
        private readonly List<Control> _accountRows = new List<Control>();

        // Sichern und Wiederherstellen
        private readonly CardPanel _cardData;
        private readonly Label _dataInfo;

        // Einheitliche Anordnung der Einstellungen (globale Vorgabe, Referenz: Wake on LAN 1.91): Karten Allgemein,
        // Fachkarten, Fenster, Updates, Sichern und Wiederherstellen; jede Einstellung als Zeile mit Titel, grauer
        // Erklärung und Bedienelement rechts
        private readonly CardPanel _cardGeneral, _cardWindow, _cardUpdates;
        private readonly ModernCheck _updAuto, _updInstall;
        private sealed class RowRef
        {
            public CardPanel Card;
            public Label Title, Desc;
            public Control Right;
        }
        private readonly List<RowRef> _rows = new List<RowRef>();

        // Fenstergröße und -position (globale Vorgabe): nur die Höhe ist veränderbar; gemerkt werden Höhe und Bildschirm
        private const string FensterSchluessel = @"Software\IT-Themensammler\Fenster";
        private const int LayoutVersion = 1;
        private readonly Timer _sizeTimer = new Timer { Interval = 1000 };
        private bool _sizeReady;
        private int _barGrow;   // um so viel ist das Fenster für die Hinweisleiste gewachsen
        private int _rahmen;    // Höhe von Titelleiste und Rand (Fensterhöhe minus Innenhöhe)

        // Update-Prüfung (globale Vorgabe "Updates", Vorlage: Wake on LAN)
        private readonly Timer _updateTimer = new Timer { Interval = 15000 };
        private readonly Timer _autoUpdateTimer = new Timer { Interval = 5 * 60000 }; // "Automatisch aktualisieren": neuer Versuch
        private bool _firstCheck = true;
        private string _autoError, _autoErrorMore; // Fehler beim automatischen Update (Info-Fenster, bei "Version x verfügbar")
        private readonly Panel _updateHost;   // Hinweisleiste oben, nur bei neuer Version sichtbar
        private readonly UpdateBar _updateBar;
        private UpdateInfo _update;           // neuere Version (null = keine)
        private bool _updateRunning, _installing;
        private string _updateError;          // Fehler der letzten Prüfung von Hand (Info-Fenster), kurz
        private string _updateErrorMore;      // technischer Originaltext dazu ("Details"), kann fehlen
        /// <summary>Neustart durch das Update-Skript (--nach-update): Ergebnis melden.</summary>
        public static bool AfterUpdate;

        public MainForm()
        {
            Theme.Refresh();
            Text = Ui.AppName;
            Icon = Ui.WindowIcon();
            BackColor = Ui.Back;
            Font = new Font("Segoe UI", 9.5f);
            KeyPreview = true;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            StartPosition = FormStartPosition.Manual;
            using (var g = CreateGraphics()) k = g.DpiX / 96f;

            var header = new HeaderPanel(Ui.AppName, Texte.Get(TextId.AppDescription), k);
            var footer = new SignatureFooter(k);

            // Meldungszeile über dem Footer: nur sichtbar, wenn sie etwas meldet (sonst ist der Abstand Karte → Fußzeile zu groß)
            _message = new Label
            {
                Visible = false,
                Dock = DockStyle.Bottom,
                Height = S(28),
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Ui.Muted,
                BackColor = Ui.Back,
                Padding = new Padding(S(28), 0, S(28), 0),
                UseMnemonic = false
            };

            _body = new Panel { Dock = DockStyle.Fill, BackColor = Ui.Back, AutoScroll = true };

            // ---------- Karte Dienst ----------
            _cardService = new CardPanel(k) { Title = Texte.Get(TextId.CardService) };
            _serviceGlyph = new PictureBox { Size = new Size(S(20), S(20)), Location = new Point(S(20), S(50)), BackColor = Ui.Card };
            _serviceState = new Label { AutoSize = true, Location = new Point(S(48), S(50)), Font = new Font("Segoe UI Semibold", 10f), ForeColor = Ui.Text, BackColor = Ui.Card, UseMnemonic = false };
            _serviceLink = new LinkLabel { AutoSize = true, BackColor = Ui.Card, LinkColor = Ui.AccentText, ActiveLinkColor = Ui.AccentText, VisitedLinkColor = Ui.AccentText, LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 10f) };
            _serviceLink.LinkClicked += (s, e) => Ui.Open(_serviceLink.Text);
            _serviceDetail = new Label { Location = new Point(S(48), S(76)), ForeColor = Ui.Muted, BackColor = Ui.Card, AutoEllipsis = true, UseMnemonic = false };
            _btnInstall = new ModernButton(Texte.Get(TextId.InstallService), MenuHelper.Download, true, k);
            _btnStart = new ModernButton(Texte.Get(TextId.Start), MenuHelper.Power, true, k);
            _btnStop = new ModernButton(Texte.Get(TextId.Stop), MenuHelper.Power, false, k);
            _btnUpdate = new ModernButton(Texte.Get(TextId.UpdateService), MenuHelper.Sync, true, k);
            _btnRemove = new ModernButton(Texte.Get(TextId.Remove), MenuHelper.Delete, false, k);
            _btnTest = new ModernButton(Texte.Get(TextId.TestStart), MenuHelper.Power, false, k);
            _btnBrowser = new ModernButton(Texte.Get(TextId.OpenInBrowser), MenuHelper.Link, false, k);
            _btnInstall.Click += (s, e) => Ausfuehren(Texte.Get(TextId.ServiceInstalling), () =>
            {
                TestBeenden();
                DienstSteuerung.Einrichten(Speicher.EinstellungenLesen().port);
            }, Texte.Get(TextId.ServiceInstalled));
            _btnStart.Click += (s, e) => Ausfuehren(Texte.Get(TextId.ServiceStarting), DienstSteuerung.Starten, Texte.Get(TextId.ServiceStarted));
            _btnStop.Click += (s, e) => Ausfuehren(Texte.Get(TextId.ServiceStopping), DienstSteuerung.Beenden, Texte.Get(TextId.ServiceStopped));
            _btnUpdate.Click += (s, e) => Ausfuehren(Texte.Get(TextId.ServiceUpdating), DienstSteuerung.Aktualisieren, Texte.Get(TextId.ServiceUpdated, Ui.DisplayVersion));
            _btnRemove.Click += (s, e) =>
            {
                if (MessageBox.Show(this, Texte.Get(TextId.ConfirmRemoveService),
                    Ui.AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                Ausfuehren(Texte.Get(TextId.ServiceRemoving), DienstSteuerung.Entfernen, Texte.Get(TextId.ServiceRemoved));
            };
            _btnTest.Click += (s, e) => TestUmschalten();
            _btnBrowser.Click += (s, e) => Ui.Open(Adresse());
            _tip.SetToolTip(_btnTest, Texte.Get(TextId.TestTip));
            _tip.SetToolTip(_btnUpdate, Texte.Get(TextId.UpdateServiceTip));
            foreach (Control c in new Control[] { _serviceGlyph, _serviceState, _serviceLink, _serviceDetail, _btnInstall, _btnStart, _btnStop, _btnUpdate, _btnRemove, _btnTest, _btnBrowser })
                _cardService.Controls.Add(c);

            // ---------- Karte Webserver ----------
            _cardServer = new CardPanel(k) { Title = Texte.Get(TextId.CardWebServer) };
            _port = new ModernTextBox(k) { Width = S(110) };
            _port.Box.MaxLength = 5;
            _port.Box.TextChanged += (s, e) => { _error.Text = ""; GeaendertAnzeigen(); };
            AddRow(_cardServer, Texte.Get(TextId.PortTitle), Texte.Get(TextId.PortHint), _port);
            _httpsKnopf = new ModernButton(HttpsModusText(""), '\0', false, k) { DropDown = true, FixedWidth = S(260) };
            _httpsKnopf.UpdateSize();
            _httpsKnopf.Click += (s, e) => HttpsMenue();
            AddRow(_cardServer, Texte.Get(TextId.HttpsTitle), Texte.Get(TextId.HttpsHint), _httpsKnopf);
            _httpsPort = new ModernTextBox(k) { Width = S(110) };
            _httpsPort.Box.MaxLength = 5;
            _httpsPort.Box.TextChanged += (s, e) => { _error.Text = ""; GeaendertAnzeigen(); };
            AddRow(_cardServer, Texte.Get(TextId.HttpsPortTitle), Texte.Get(TextId.HttpsPortHint), _httpsPort);
            _zertKnopf = new ModernButton(Texte.Get(TextId.HttpsCertChoose), '\0', false, k) { DropDown = true, FixedWidth = S(260) };
            _zertKnopf.UpdateSize();
            _zertKnopf.Click += (s, e) => ZertifikatMenue();
            _zertZeile = AddRow(_cardServer, Texte.Get(TextId.HttpsCertTitle), Texte.Get(TextId.HttpsCertOffHint), _zertKnopf);
            _zertExport = new ModernButton(Texte.Get(TextId.HttpsExportButton), MenuHelper.Save, false, k);
            _zertExport.Click += (s, e) => ZertifikatExportieren();
            AddRow(_cardServer, Texte.Get(TextId.HttpsExportTitle), Texte.Get(TextId.HttpsExportHint), _zertExport);
            // Hinweis zur Firewall (Netz „Öffentlich“, weitere Firewall), nur wenn es einen gibt
            _fwHint = new Label { ForeColor = Ui.Yellow, BackColor = Ui.Card, UseMnemonic = false, Visible = false };
            _cardServer.Controls.Add(_fwHint);

            // ---------- Karte Allgemein (Sprache) ----------
            _cardGeneral = new CardPanel(k) { Title = Texte.Get(TextId.CardGeneral) };
            _spracheKnopf = new ModernButton(SpracheText(Sprache.Auto), '\0', false, k) { DropDown = true, FixedWidth = S(260) };
            _spracheKnopf.UpdateSize();
            _spracheKnopf.Click += (s, e) => SpracheMenue();
            AddRow(_cardGeneral, Texte.Get(TextId.Language), Texte.Get(TextId.LanguageHint), _spracheKnopf);

            // ---------- Karte Zugriff von außen (Microsoft 365) ----------
            _cardProxy = new CardPanel(k) { Title = Texte.Get(TextId.CardProxy) };
            _proxyAn = new ModernCheck("", k) { Width = S(46), BackColor = Ui.Card, ForeColor = Ui.Text };
            _proxyAn.CheckedChanged += (s, e) => { ProxyFelderSchalten(); _error.Text = ""; GeaendertAnzeigen(); };
            _proxyPort = new ModernTextBox(k) { Width = S(110) };
            _proxyPort.Box.MaxLength = 5;
            _proxyIps = new ModernTextBox(k);
            _proxyIps.Box.MaxLength = 200;
            _kopfUpn = new ModernTextBox(k) { Width = S(260) };
            _kopfUpn.Box.MaxLength = 60;
            _kopfName = new ModernTextBox(k) { Width = S(260) };
            _kopfName.Box.MaxLength = 60;
            foreach (var t in new[] { _proxyPort, _proxyIps, _kopfUpn, _kopfName })
                t.Box.TextChanged += (s, e) => { _error.Text = ""; GeaendertAnzeigen(); };
            _proxyLabels = new[] { Texte.Get(TextId.Port), Texte.Get(TextId.ProxyConnector), Texte.Get(TextId.ProxyHeaderUpn), Texte.Get(TextId.ProxyHeaderName) }
                .Select(t => new Label { Text = t, AutoSize = true, ForeColor = Ui.Text, BackColor = Ui.Card, UseMnemonic = false }).ToArray();
            _proxyHint = AddRow(_cardProxy, Texte.Get(TextId.ProxyOn), Texte.Get(TextId.ProxyHint), _proxyAn).Desc;
            foreach (Control c in _proxyLabels) _cardProxy.Controls.Add(c);
            foreach (Control c in new Control[] { _proxyPort, _proxyIps, _kopfUpn, _kopfName }) _cardProxy.Controls.Add(c);
            _tip.SetToolTip(_proxyIps, Texte.Get(TextId.ProxyIpsTip));

            _save = new ModernButton(Texte.Get(TextId.Save), '\0', true, k);
            _cancel = new ModernButton(Texte.Get(TextId.Cancel), '\0', false, k);
            _save.Click += (s, e) => Speichern();
            _cancel.Click += (s, e) => EinstellungenLaden();
            _error = new Label { ForeColor = Ui.Red, BackColor = Ui.Back, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, UseMnemonic = false };

            // ---------- Karte Admin-Konten ----------
            _cardAccounts = new CardPanel(k) { Title = Texte.Get(TextId.CardAdminAccounts) };
            _btnAddAccount = new ModernButton(Texte.Get(TextId.AddAccount), MenuHelper.Add, false, k) { HeightUnits = 32 };
            _btnAddAccount.UpdateSize();
            _btnAddAccount.Click += (s, e) => KontoBearbeiten(null);
            _cardAccounts.Controls.Add(_btnAddAccount);

            // ---------- Karte Fenster ----------
            _cardWindow = new CardPanel(k) { Title = Texte.Get(TextId.CardWindow) };
            var resetSize = new ModernButton(Texte.Get(TextId.RestoreButton), MenuHelper.ResetSize, false, k);
            resetSize.Click += (s, e) => Standardgroesse();
            AddRow(_cardWindow, Texte.Get(TextId.DefaultSizeTitle), Texte.Get(TextId.DefaultSizeHint), resetSize);

            // ---------- Karte Updates (erst mit "Speichern"; nicht mehr im Info-Fenster) ----------
            _cardUpdates = new CardPanel(k) { Title = Texte.Get(TextId.Updates) };
            _updAuto = new ModernCheck("", k) { Width = S(46), BackColor = Ui.Card };
            _updInstall = new ModernCheck("", k) { Width = S(46), BackColor = Ui.Card };
            AddRow(_cardUpdates, Texte.Get(TextId.CheckAutomatically), Texte.Get(TextId.CheckAutoHint), _updAuto);
            AddRow(_cardUpdates, Texte.Get(TextId.UpdateAutomatically), Texte.Get(TextId.AutoUpdateTip, AppInfo.Name), _updInstall);
            _updAuto.CheckedChanged += (s, e) => { _updInstall.Enabled = _updAuto.Checked; _updInstall.Invalidate(); _error.Text = ""; GeaendertAnzeigen(); };
            _updInstall.CheckedChanged += (s, e) => { _error.Text = ""; GeaendertAnzeigen(); };

            // ---------- Karte Sichern und Wiederherstellen ----------
            _cardData = new CardPanel(k) { Title = Texte.Get(TextId.CardBackup) };
            _dataInfo = new Label { Location = new Point(S(20), S(48)), ForeColor = Ui.Text, BackColor = Ui.Card, AutoEllipsis = true, UseMnemonic = false };
            _cardData.Controls.Add(_dataInfo);
            var openFolder = new ModernButton(Texte.Get(TextId.OpenButton), MenuHelper.Folder, false, k);
            openFolder.Click += (s, e) => Ui.Open(Speicher.Ordner);
            AddRow(_cardData, Texte.Get(TextId.OpenDataFolder), Texte.Get(TextId.DataFolderHint), openFolder);
            var import = new ModernButton(Texte.Get(TextId.ImportButton), MenuHelper.Open, false, k);
            import.Click += (s, e) => Importieren();
            AddRow(_cardData, Texte.Get(TextId.ImportData).TrimEnd(' ', '…'), Texte.Get(TextId.ImportDataTip) + ".", import);

            _body.Controls.Add(_cardGeneral);
            _body.Controls.Add(_cardService);
            _body.Controls.Add(_cardServer);
            _body.Controls.Add(_cardProxy);
            _body.Controls.Add(_save);
            _body.Controls.Add(_cancel);
            _body.Controls.Add(_error);
            _body.Controls.Add(_cardAccounts);
            _body.Controls.Add(_cardWindow);
            _body.Controls.Add(_cardUpdates);
            _body.Controls.Add(_cardData);

            // Hinweisleiste "Neue Version verfügbar" unter dem Kopf, bündig mit den Karten
            _updateBar = new UpdateBar(k) { Dock = DockStyle.Fill };
            _updateBar.Install.Click += async (s, e) => await InstallUpdate();
            _updateBar.Page.Click += (s, e) => OpenReleasePage();
            _updateBar.Later.Click += (s, e) => ShowUpdateBar(false);
            _updateHost = new Panel
            {
                Dock = DockStyle.Top,
                Height = S(64),
                BackColor = Ui.Back,
                Padding = new Padding(S(28), S(10), S(28) + SystemInformation.VerticalScrollBarWidth, S(2)),
                Visible = false
            };
            _updateHost.Controls.Add(_updateBar);

            Controls.Add(_body);
            Controls.Add(_message);
            Controls.Add(footer);
            Controls.Add(_updateHost);
            Controls.Add(header);

            ClientSize = new Size(S(780), Math.Min(S(900), Screen.FromPoint(Cursor.Position).WorkingArea.Height - S(80)));
            AcceptButton = _save;
            CancelButton = _cancel;

            EinstellungenLaden();
            KontenAnzeigen();
            DatenAnzeigen();
            ZustandAnzeigen();
            Anordnen();

            _timer.Tick += (s, e) => { ZustandAnzeigen(); };
            // Fenstergröße und Bildschirm etwa 1 s nach dem Ziehen merken
            _sizeTimer.Tick += (s, e) => { _sizeTimer.Stop(); FensterSpeichern(); };
            ResizeEnd += (s, e) => FensterGeaendert();
            LocationChanged += (s, e) => FensterGeaendert();
            SizeChanged += (s, e) => FensterGeaendert();
            _timer.Start();
            if (!Demo.Active)
            {
                AboutDialog.Updates = MakeUpdateHooks(); // Info-Fenster: Stand, "Jetzt prüfen", automatisch prüfen
                StartUpdateTimer();
            }
            Theme.Apply(this);
        }

        private int S(float v) { return (int)Math.Round(v * k); }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // Breite fest, Höhe frei veränderbar (Inhalt rollt)
            // (Höhe 0 bei MaximumSize heißt bei Fenstern nicht "unbegrenzt", sondern klappt das Fenster zusammen)
            MaximumSize = new Size(Width, Math.Max(SystemInformation.VirtualScreen.Height, Height) * 2);
            MinimumSize = new Size(Width, Math.Min(S(520), Height));
            _rahmen = Height - ClientSize.Height;
            // Höhe und Bildschirm vom letzten Mal (der Screenshot-Modus nimmt immer die Standardgröße)
            if (Demo.Active) Ui.CenterOnScreen(this);
            else FensterLaden();
            _sizeReady = true;
            FirewallHinweisAktualisieren(_gespeicherterPort); // im Konstruktor gab es noch kein Fenster-Handle
            if (Speicher.EinstellungenLesen().konten.Count == 0)
                Meldung(Texte.Get(TextId.NoAdminYet), false);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != WM_NCHITTEST) return;
            // feste Breite: links/rechts keine Größenänderung, an den Ecken nur die Höhe
            switch (m.Result.ToInt32())
            {
                case HTLEFT:
                case HTRIGHT: m.Result = (IntPtr)HTCLIENT; break;
                case HTTOPLEFT:
                case HTTOPRIGHT: m.Result = (IntPtr)HTTOP; break;
                case HTBOTTOMLEFT:
                case HTBOTTOMRIGHT: m.Result = (IntPtr)HTBOTTOM; break;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_installing && _test != null && _test.Laeuft &&
                MessageBox.Show(this, Texte.Get(TextId.ConfirmCloseTest), Ui.AppName,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                e.Cancel = true;
                return;
            }
            _timer.Stop();
            _updateTimer.Stop();
            _autoUpdateTimer.Stop();
            _sizeTimer.Stop();
            FensterSpeichern(); // auch vor dem Neustart für ein Update und beim Neuaufbau in einer anderen Sprache
            TestBeenden();
            base.OnFormClosing(e);
        }

        // ------------------------------------------------------------------ Anordnung

        /// <summary>Karten untereinander anordnen (Breite fest; Höhe der Konten-Karte hängt von der Zahl der Konten ab).</summary>
        private void Anordnen()
        {
            int x = S(28), y = S(4);
            int w = ClientSize.Width - 2 * S(28) - SystemInformation.VerticalScrollBarWidth;
            var scroll = _body.AutoScrollPosition;

            // Allgemein (Sprache)
            _cardGeneral.SetBounds(x + scroll.X, y + scroll.Y, w, 0);
            _cardGeneral.Height = LayoutRows(_cardGeneral, w, S(46)) + S(10);
            y += _cardGeneral.Height + S(16);

            // Dienst
            _cardService.SetBounds(x + scroll.X, y + scroll.Y, w, 0);
            _serviceDetail.Width = w - S(48) - S(20);
            int bx = S(20), by = S(108);
            foreach (var b in new[] { _btnInstall, _btnStart, _btnStop, _btnUpdate, _btnTest, _btnBrowser, _btnRemove })
            {
                if (!_sichtbar.Contains(b)) continue;
                b.Location = new Point(bx, by);
                bx = b.Right + S(10);
            }
            // "Entfernen" rechts außen
            if (_sichtbar.Contains(_btnRemove)) _btnRemove.Location = new Point(w - S(20) - _btnRemove.Width, by);
            _cardService.Height = by + _btnInstall.Height + S(20);
            y += _cardService.Height + S(16);

            // Webserver: Zeile "Port", darunter ggf. der Firewall-Hinweis
            _cardServer.SetBounds(x + scroll.X, y + scroll.Y, w, 0);
            int serverBottom = LayoutRows(_cardServer, w, S(46));
            if (_fwHint.Visible)
            {
                _fwHint.SetBounds(S(20), serverBottom + S(2), w - S(40),
                    TextRenderer.MeasureText(_fwHint.Text, _fwHint.Font, new Size(w - S(40), 0), TextFormatFlags.WordBreak).Height + S(4));
                serverBottom = _fwHint.Bottom + S(6);
            }
            _cardServer.Height = serverBottom + S(10);
            y += _cardServer.Height + S(16);

            // Zugriff von außen (Microsoft 365): Schalter als Zeile, darunter die Felder (Beschriftung links, Feld rechts)
            _cardProxy.SetBounds(x + scroll.X, y + scroll.Y, w, 0);
            int py = LayoutRows(_cardProxy, w, S(46)) + S(6);
            var felder = new[] { _proxyPort, _proxyIps, _kopfUpn, _kopfName };
            for (int i = 0; i < felder.Length; i++)
            {
                _proxyLabels[i].Location = new Point(S(20), py + S(7));
                felder[i].Location = new Point(S(200), py);
                if (felder[i] == _proxyIps) felder[i].Width = Math.Max(S(200), w - S(220));
                py += felder[i].Height + S(10);
            }
            _cardProxy.Height = py + S(10);
            y += _cardProxy.Height + S(16);

            // Admin-Konten
            _cardAccounts.SetBounds(x + scroll.X, y + scroll.Y, w, 0);
            _btnAddAccount.Location = new Point(w - S(20) - _btnAddAccount.Width, S(12));
            int ry = S(52);
            foreach (var row in _accountRows)
            {
                row.SetBounds(S(12), ry, w - S(24), S(44));
                ry += S(44);
            }
            _cardAccounts.Height = ry + S(14);
            y += _cardAccounts.Height + S(16);

            // Fenster
            _cardWindow.SetBounds(x + scroll.X, y + scroll.Y, w, 0);
            _cardWindow.Height = LayoutRows(_cardWindow, w, S(46)) + S(10);
            y += _cardWindow.Height + S(16);

            // Updates
            _cardUpdates.SetBounds(x + scroll.X, y + scroll.Y, w, 0);
            _cardUpdates.Height = LayoutRows(_cardUpdates, w, S(46)) + S(10);
            y += _cardUpdates.Height + S(16);

            // Sichern und Wiederherstellen: Stand der Daten, darunter die Aktionen als Zeilen
            _cardData.SetBounds(x + scroll.X, y + scroll.Y, w, 0);
            _dataInfo.SetBounds(S(20), S(46), w - S(40), S(52));
            _cardData.Height = LayoutRows(_cardData, w, _dataInfo.Bottom + S(4)) + S(10);
            y += _cardData.Height + S(12);

            // "Abbrechen" links, "Speichern" (Primärknopf) ganz rechts, davor die Fehlerzeile (unten unter den Karten)
            _save.Location = new Point(x + w - _save.Width + scroll.X, y + scroll.Y);
            _cancel.Location = new Point(_save.Left - S(10) - _cancel.Width, y + scroll.Y);
            _error.SetBounds(x + scroll.X, y + scroll.Y, _cancel.Left - S(12) - x - scroll.X, _save.Height);
            // Speichern endet unten bündig mit dem Bildlaufbereich: Abstand zur Fußzeile wie beim RDP Pilot
            y += _save.Height;

            // Platz unten zum Rollen
            _body.AutoScrollMinSize = new Size(0, y);
        }

        /// <summary>Einstellungszeile: Titel, darunter grau die Erklärung, rechts Schalter, Auswahl, Feld oder Knopf.</summary>
        private RowRef AddRow(CardPanel card, string title, string desc, Control right)
        {
            right.AccessibleName = title;
            var t = new Label { Text = title, ForeColor = Ui.Text, BackColor = Ui.Card, AutoSize = true, UseMnemonic = false };
            var d = new Label { Text = desc, ForeColor = Ui.Muted, BackColor = Ui.Card, AutoSize = false, UseMnemonic = false, Font = new Font("Segoe UI", 8.75f) };
            var sw = right as ModernCheck;
            if (sw != null)
            {
                // ein Klick auf den Titel schaltet um
                t.Cursor = Cursors.Hand;
                t.Click += (s, e) => { if (sw.Enabled) sw.Checked = !sw.Checked; };
            }
            right.EnabledChanged += (s, e) => { t.ForeColor = right.Enabled ? Ui.Text : Ui.Disabled; };
            card.Controls.Add(t);
            card.Controls.Add(d);
            card.Controls.Add(right);
            var r = new RowRef { Card = card, Title = t, Desc = d, Right = right };
            _rows.Add(r);
            return r;
        }

        private int TextHeight(Label l, int width)
        {
            if (string.IsNullOrEmpty(l.Text)) return 0;
            return TextRenderer.MeasureText(l.Text, l.Font, new Size(Math.Max(10, width), 0),
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix).Height + S(2);
        }

        /// <summary>Zeilen einer Karte ab y anordnen (Breite W); liefert die Unterkante der letzten Zeile.</summary>
        private int LayoutRows(CardPanel card, int W, int y)
        {
            foreach (var r in _rows)
            {
                if (r.Card != card) continue;
                int dw = Math.Max(S(10), W - S(20) - r.Right.Width - S(32));
                int dh = Math.Max(S(20), TextHeight(r.Desc, dw));
                int h = Math.Max(S(64), S(31) + dh + S(10));
                r.Right.SetBounds(W - S(20) - r.Right.Width, y + (h - r.Right.Height) / 2, r.Right.Width, r.Right.Height);
                r.Title.Location = new Point(S(20), y + S(10));
                r.Title.MaximumSize = new Size(dw, 0);
                r.Desc.SetBounds(S(20), y + S(31), dw, dh);
                y += h;
            }
            return y;
        }

        // ------------------------------------------------------------------ Fenster

        /// <summary>Fensterhöhe und Bildschirm aus der Registrierung (nur dieser Benutzer und dieser PC) übernehmen und mittig zeigen.</summary>
        private void FensterLaden()
        {
            Screen screen = null;
            int hoehe = 0;
            try
            {
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(FensterSchluessel))
                {
                    if (key != null)
                    {
                        object layout = key.GetValue("Layout"), h = key.GetValue("Hoehe");
                        if (layout is int && (int)layout == LayoutVersion && h is int) hoehe = (int)h;
                        string name = key.GetValue("Bildschirm") as string;
                        if (!string.IsNullOrEmpty(name)) screen = Screen.AllScreens.FirstOrDefault(s => s.DeviceName == name);
                    }
                }
            }
            catch { }
            if (screen == null) screen = Screen.FromPoint(Cursor.Position);
            var wa = screen.WorkingArea;
            int ziel = hoehe > 0 ? S(hoehe) + _rahmen : Height;
            Height = Math.Max(MinimumSize.Height, Math.Min(wa.Height, ziel));
            Location = new Point(wa.X + Math.Max(0, (wa.Width - Width) / 2), wa.Y + Math.Max(0, (wa.Height - Height) / 2));
        }

        private void FensterGeaendert()
        {
            if (!_sizeReady || Demo.Active) return;
            _sizeTimer.Stop();
            _sizeTimer.Start();
        }

        /// <summary>Höhe ohne Hinweisleiste und skalierungsunabhängig merken, dazu den Bildschirm (Gerätename).</summary>
        private void FensterSpeichern()
        {
            if (!_sizeReady || Demo.Active || !IsHandleCreated) return;
            try
            {
                var b = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
                int innen = b.Height - _rahmen - _barGrow;
                if (innen <= 0) return;
                using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(FensterSchluessel))
                {
                    key.SetValue("Layout", LayoutVersion, Microsoft.Win32.RegistryValueKind.DWord);
                    key.SetValue("Hoehe", (int)Math.Round(innen / k), Microsoft.Win32.RegistryValueKind.DWord);
                    key.SetValue("Bildschirm", Screen.FromRectangle(b).DeviceName, Microsoft.Win32.RegistryValueKind.String);
                }
            }
            catch { }
        }

        /// <summary>"Standardgröße wiederherstellen": Höhe wie beim ersten Start, mittig auf dem aktuellen Bildschirm.</summary>
        private void Standardgroesse()
        {
            if (WindowState != FormWindowState.Normal) WindowState = FormWindowState.Normal;
            var wa = Screen.FromControl(this).WorkingArea;
            int innen = Math.Min(S(900), wa.Height - S(80)) + _barGrow;
            Height = Math.Max(MinimumSize.Height, Math.Min(wa.Height, innen + _rahmen));
            Location = new Point(wa.X + Math.Max(0, (wa.Width - Width) / 2), wa.Y + Math.Max(0, (wa.Height - Height) / 2));
            FensterSpeichern();
        }

        // ------------------------------------------------------------------ Dienst

        private string Adresse()
        {
            var e = Speicher.EinstellungenLesen();
            bool test = _test != null && _test.Laeuft;
            bool https = test ? _test.HttpsPort > 0 : !Demo.Active && Https.An(e);
            int port = test ? (https ? _test.HttpsPort : _test.Port) : (https ? e.httpsPort : e.port);
            string host;
            try { host = Demo.Active ? "server" : Dns.GetHostName(); } // Screenshots: kein echter Rechnername
            catch { host = "localhost"; }
            return (https ? "https://" : "http://") + host.ToLowerInvariant() +
                ((https ? port == 443 : port == 80) ? "" : ":" + port.ToString(CultureInfo.InvariantCulture)) + "/";
        }

        private void ZustandAnzeigen()
        {
            var z = DienstSteuerung.Zustand();
            bool test = _test != null && _test.Laeuft;
            bool neuer = z != DienstZustand.NichtEingerichtet && DienstSteuerung.NeuereVersion();
            string zustandText;
            char glyph;
            Color farbe;
            switch (z)
            {
                case DienstZustand.Laeuft: zustandText = Texte.Get(TextId.ServiceRunning); glyph = MenuHelper.Completed; farbe = Ui.Green; break;
                case DienstZustand.Gestoppt: zustandText = Texte.Get(TextId.ServiceStoppedState); glyph = MenuHelper.Warning; farbe = Ui.Red; break;
                case DienstZustand.Startet: zustandText = Texte.Get(TextId.ServiceStartingState); glyph = MenuHelper.Sync; farbe = Ui.Muted; break;
                case DienstZustand.Stoppt: zustandText = Texte.Get(TextId.ServiceStoppingState); glyph = MenuHelper.Sync; farbe = Ui.Muted; break;
                case DienstZustand.NichtEingerichtet:
                    zustandText = test ? Texte.Get(TextId.TestRunning) : Texte.Get(TextId.ServiceNotInstalled);
                    glyph = test ? MenuHelper.Completed : MenuHelper.Info;
                    farbe = test ? Ui.Yellow : Ui.Muted;
                    break;
                default: zustandText = Texte.Get(TextId.StateUnknown); glyph = MenuHelper.Warning; farbe = Ui.Muted; break;
            }
            bool erreichbar = z == DienstZustand.Laeuft || test;

            if (_serviceState.Text != zustandText || _zustand != z || _sichtbar.Contains(_serviceLink) != erreichbar || _sichtbar.Contains(_btnUpdate) != neuer)
            {
                _zustand = z;
                _serviceState.Text = zustandText;
                var old = _serviceGlyph.Image;
                _serviceGlyph.Image = MenuHelper.Glyph(glyph, farbe, S(18));
                if (old != null) old.Dispose();
                _serviceLink.Text = Adresse();
                Zeigen(_serviceLink, erreichbar);
                _serviceLink.Location = new Point(_serviceState.Right + S(12), _serviceState.Top);

                string detail;
                if (z == DienstZustand.NichtEingerichtet)
                    detail = test
                        ? Texte.Get(TextId.TestDetail)
                        : Texte.Get(TextId.InstallDetail);
                else if (neuer)
                    detail = Texte.Get(TextId.OlderServiceDetail, Ui.ShortVersion(DienstSteuerung.InstallierteVersion()), Ui.DisplayVersion);
                else
                    detail = Texte.Get(TextId.ServiceDetail, Ui.ShortVersion(DienstSteuerung.InstallierteVersion()), DienstSteuerung.ProgrammOrdner);
                _serviceDetail.Text = detail;
                _tip.SetToolTip(_serviceDetail, detail);
                _serviceDetail.Height = S(22);

                bool eingerichtet = z != DienstZustand.NichtEingerichtet && z != DienstZustand.Unbekannt;
                Zeigen(_btnInstall, z == DienstZustand.NichtEingerichtet);
                Zeigen(_btnTest, z == DienstZustand.NichtEingerichtet);
                _btnTest.Text = test ? Texte.Get(TextId.TestStop) : Texte.Get(TextId.TestStart);
                Zeigen(_btnStart, z == DienstZustand.Gestoppt);
                Zeigen(_btnStop, z == DienstZustand.Laeuft);
                Zeigen(_btnUpdate, neuer);
                Zeigen(_btnRemove, eingerichtet);
                Zeigen(_btnBrowser, erreichbar);
                Anordnen();
            }
        }

        private void Zeigen(Control c, bool an)
        {
            c.Visible = an;
            if (an) _sichtbar.Add(c); else _sichtbar.Remove(c);
        }

        /// <summary>Aktion mit Wartecursor ausführen; Fehler erscheinen als Meldung.</summary>
        private void Ausfuehren(string waehrend, Action aktion, string danach)
        {
            Meldung(waehrend, false);
            Cursor = Cursors.WaitCursor;
            Application.DoEvents();
            try
            {
                aktion();
                Meldung(danach, false);
            }
            catch (Exception ex)
            {
                Speicher.Fehler(waehrend, ex);
                Meldung(ex.Message.Split('\n')[0].Trim(), true);
                MessageBox.Show(this, ex.Message, Ui.AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                Cursor = Cursors.Default;
                _zustand = DienstZustand.Unbekannt;
                _serviceState.Text = "";
                ZustandAnzeigen();
            }
        }

        private void TestUmschalten()
        {
            if (_test != null && _test.Laeuft)
            {
                TestBeenden();
                Meldung(Texte.Get(TextId.TestStopped), false);
            }
            else
            {
                try
                {
                    _test = new WebServer();
                    _test.Starten();
                    if (_test.HttpsFehler != null) Meldung(Texte.Get(TextId.HttpsNotRunning, _test.HttpsFehler), true);
                    else Meldung(Texte.Get(TextId.TestStarted, Adresse()), false);
                }
                catch (Exception ex)
                {
                    _test = null;
                    Meldung(ex.Message, true);
                }
            }
            _serviceState.Text = "";
            ZustandAnzeigen();
        }

        private void TestBeenden()
        {
            if (_test == null) return;
            _test.Stoppen();
            _test = null;
        }

        // ------------------------------------------------------------------ Webserver (Speichern / Abbrechen)

        private int _gespeicherterPort;

        private Einstellungen _gespeichert;

        private void EinstellungenLaden()
        {
            _gespeichert = Speicher.EinstellungenLesen();
            _gespeicherterPort = _gespeichert.port;
            _port.Text = _gespeicherterPort.ToString(CultureInfo.InvariantCulture);
            _proxyAn.Checked = _gespeichert.proxyAn == true;
            _proxyPort.Text = _gespeichert.proxyPort.ToString(CultureInfo.InvariantCulture);
            _proxyIps.Text = string.Join(", ", _gespeichert.proxyIps.ToArray());
            _kopfUpn.Text = _gespeichert.proxyKopfUpn;
            _kopfName.Text = _gespeichert.proxyKopfName;
            _httpsModus = _gespeichert.httpsModus;
            _httpsZertifikat = _gespeichert.httpsZertifikat;
            _httpsKnopf.Text = HttpsModusText(_httpsModus);
            _httpsPort.Text = _gespeichert.httpsPort.ToString(CultureInfo.InvariantCulture);
            HttpsFelderSchalten();
            _sprache = Texte.Parse(_gespeichert.sprache);
            _spracheKnopf.Text = SpracheText(_sprache);
            _updAuto.Checked = _gespeichert.updateAuto != false;
            _updInstall.Checked = _gespeichert.updateAutoInstall == true;
            _updInstall.Enabled = _updAuto.Checked;
            ProxyFelderSchalten();
            _error.Text = "";
            GeaendertAnzeigen();
            FirewallHinweisAktualisieren(_gespeicherterPort);
        }

        /// <summary>Firewall-Hinweis im Hintergrund ermitteln (COM-Abfrage) und unter dem Port anzeigen.</summary>
        private void FirewallHinweisAktualisieren(int port)
        {
            if (Demo.Active || !IsHandleCreated || port == _fwPort) return;
            _fwPort = port;
            Task.Run(() =>
            {
                string text = DienstSteuerung.FirewallHinweis(port);
                try
                {
                    if (IsDisposed || !IsHandleCreated) return;
                    BeginInvoke((Action)(() =>
                    {
                        if (IsDisposed || port != _fwPort) return;
                        _fwHint.Text = text;
                        _fwHint.Visible = text.Length > 0;
                        Anordnen();
                    }));
                }
                catch { }
            });
        }

        /// <summary>Felder des Anwendungsproxys nur mit eingeschaltetem Schalter bearbeitbar (sofort sichtbar, übernommen erst beim Speichern).</summary>
        private void ProxyFelderSchalten()
        {
            foreach (Control c in new Control[] { _proxyPort, _proxyIps, _kopfUpn, _kopfName }) c.Enabled = _proxyAn.Checked;
            foreach (var l in _proxyLabels) l.ForeColor = _proxyAn.Checked ? Ui.Text : Ui.Muted;
        }

        private static List<string> IpListe(string text)
        {
            return text.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x.Length > 0).Distinct().ToList();
        }

        private bool ProxyGeaendert()
        {
            if (_gespeichert == null) return false;
            return _proxyAn.Checked != (_gespeichert.proxyAn == true)
                || _proxyPort.Text.Trim() != _gespeichert.proxyPort.ToString(CultureInfo.InvariantCulture)
                || string.Join(",", IpListe(_proxyIps.Text).ToArray()) != string.Join(",", _gespeichert.proxyIps.ToArray())
                || _kopfUpn.Text.Trim() != _gespeichert.proxyKopfUpn
                || _kopfName.Text.Trim() != _gespeichert.proxyKopfName;
        }

        private void GeaendertAnzeigen()
        {
            bool geaendert = _port.Text.Trim() != _gespeicherterPort.ToString(CultureInfo.InvariantCulture) || ProxyGeaendert() || HttpsGeaendert() ||
                SpracheGeaendert() || UpdatesGeaendert();
            _save.Enabled = geaendert;
            _cancel.Enabled = geaendert;
        }

        /// <summary>Schalter der Karte "Updates" geändert? ("Automatisch aktualisieren" zählt nur mit "Automatisch prüfen")</summary>
        private bool UpdatesGeaendert()
        {
            if (_gespeichert == null) return false;
            bool auto = _gespeichert.updateAuto != false, install = _gespeichert.updateAutoInstall == true;
            return _updAuto.Checked != auto || (_updAuto.Checked && _updInstall.Checked) != (auto && install);
        }

        private bool SpracheGeaendert()
        {
            return _gespeichert != null && _sprache != Texte.Parse(_gespeichert.sprache);
        }

        /// <summary>Text im Auswahlfeld: "Automatisch (Deutsch)" mit der erkannten Sprache bzw. der Name der Sprache.</summary>
        private static string SpracheText(Sprache s)
        {
            return s == Sprache.Auto ? Texte.Get(TextId.LanguageAuto, Texte.Name(Texte.Aufloesen(Sprache.Auto))) : Texte.Name(s);
        }

        private void SpracheMenue()
        {
            var mb = new ModernMenuBuilder(this);
            var menu = mb.CreateMenu();
            foreach (var option in new[] { Sprache.Auto, Sprache.DE, Sprache.EN })
            {
                var wahl = option;
                var item = mb.Item(SpracheText(wahl), '\0', () =>
                {
                    _sprache = wahl;
                    _spracheKnopf.Text = SpracheText(wahl);
                    _error.Text = "";
                    GeaendertAnzeigen();
                });
                item.Radio = true;
                item.Checked = wahl == _sprache;
                menu.Items.Add(item);
            }
            MenueZeigen(menu, _spracheKnopf);
        }

        /// <summary>Auswahlmenü unter dem Knopf zeigen; reicht der Platz unten nicht, nach oben öffnen (Bildschirm des Knopfs).</summary>
        private void MenueZeigen(ContextMenuStrip menu, Control knopf)
        {
            menu.Closed += (o, a) => BeginInvoke(new Action(menu.Dispose));
            menu.PerformLayout();
            var groesse = menu.GetPreferredSize(Size.Empty);
            var wa = Screen.FromControl(knopf).WorkingArea;
            var unten = knopf.PointToScreen(new Point(0, knopf.Height + S(2)));
            if (unten.Y + groesse.Height > wa.Bottom) menu.Show(knopf, new Point(0, -S(2)), ToolStripDropDownDirection.AboveRight);
            else menu.Show(knopf, new Point(0, knopf.Height + S(2)), ToolStripDropDownDirection.BelowRight);
        }

        // ------------------------------------------------------------------ HTTPS

        private static string HttpsModusText(string modus)
        {
            return Texte.Get(modus == Https.ModusEigen ? TextId.HttpsOwn : modus == Https.ModusSpeicher ? TextId.HttpsStore : TextId.HttpsOff);
        }

        private void HttpsMenue()
        {
            var mb = new ModernMenuBuilder(this);
            var menu = mb.CreateMenu();
            foreach (string option in new[] { "", Https.ModusEigen, Https.ModusSpeicher })
            {
                string wahl = option;
                var item = mb.Item(HttpsModusText(wahl), '\0', () =>
                {
                    _httpsModus = wahl;
                    _httpsKnopf.Text = HttpsModusText(wahl);
                    _error.Text = "";
                    HttpsFelderSchalten();
                    GeaendertAnzeigen();
                });
                item.Radio = true;
                item.Checked = wahl == _httpsModus;
                menu.Items.Add(item);
            }
            MenueZeigen(menu, _httpsKnopf);
        }

        private void ZertifikatMenue()
        {
            var mb = new ModernMenuBuilder(this);
            var menu = mb.CreateMenu();
            var liste = Https.Auswahl();
            if (liste.Count == 0)
            {
                var leer = mb.Item(Texte.Get(TextId.HttpsCertNone), '\0', () => { });
                leer.Enabled = false;
                menu.Items.Add(leer);
            }
            foreach (var c in liste)
            {
                string fingerabdruck = c.Thumbprint;
                var item = mb.Item(Https.Beschreibung(c), '\0', () =>
                {
                    _httpsZertifikat = fingerabdruck;
                    _error.Text = "";
                    HttpsFelderSchalten();
                    GeaendertAnzeigen();
                });
                item.Radio = true;
                item.Checked = string.Equals(fingerabdruck, _httpsZertifikat, StringComparison.OrdinalIgnoreCase);
                menu.Items.Add(item);
            }
            MenueZeigen(menu, _zertKnopf);
        }

        /// <summary>Zertifikat zur gewählten Art: eigenes (falls schon erzeugt) bzw. das gewählte aus dem Computerspeicher.</summary>
        private System.Security.Cryptography.X509Certificates.X509Certificate2 HttpsZertifikat()
        {
            try
            {
                if (_httpsModus == Https.ModusEigen) return Https.Eigenes();
                if (_httpsModus == Https.ModusSpeicher) return Https.AusSpeicher(_httpsZertifikat);
            }
            catch { }
            return null;
        }

        /// <summary>Felder je nach Art freigeben; Knopf und Erklärung zeigen das Zertifikat (sofort, übernommen erst beim Speichern).</summary>
        private void HttpsFelderSchalten()
        {
            bool an = _httpsModus.Length > 0;
            var c = Demo.Active ? null : HttpsZertifikat();
            _httpsPort.Enabled = an;
            _zertKnopf.Enabled = _httpsModus == Https.ModusSpeicher;
            _zertExport.Enabled = an && !Demo.Active && (_httpsModus == Https.ModusEigen || c != null);
            string knopf, text;
            if (!an)
            {
                knopf = Texte.Get(TextId.HttpsCertChoose);
                text = Texte.Get(TextId.HttpsCertOffHint);
            }
            else if (c != null)
            {
                knopf = Https.Name(c);
                text = Https.Beschreibung(c);
            }
            else if (_httpsModus == Https.ModusEigen)
            {
                var namen = Https.Namen();
                knopf = namen.Count > 0 ? namen[0] : Texte.Get(TextId.HttpsOwn);
                text = Texte.Get(TextId.HttpsCertOwnNew, string.Join(", ", namen.ToArray()));
            }
            else
            {
                knopf = Texte.Get(TextId.HttpsCertChoose);
                text = Texte.Get(_httpsZertifikat.Length > 0 ? TextId.HttpsCertMissing : Https.Auswahl().Count == 0 ? TextId.HttpsCertNone : TextId.HttpsCertStoreHint);
            }
            _zertKnopf.Text = knopf;
            _zertZeile.Desc.Text = text;
            if (IsHandleCreated) Anordnen();
        }

        private bool HttpsGeaendert()
        {
            if (_gespeichert == null) return false;
            if (_httpsModus != _gespeichert.httpsModus) return true;
            if (_httpsModus.Length == 0) return false;
            if (_httpsPort.Text.Trim() != _gespeichert.httpsPort.ToString(CultureInfo.InvariantCulture)) return true;
            return _httpsModus == Https.ModusSpeicher && !string.Equals(_httpsZertifikat, _gespeichert.httpsZertifikat, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Zertifikat als .cer (ohne privaten Schlüssel) speichern, z. B. für die Gruppenrichtlinie; das eigene wird bei Bedarf erzeugt.</summary>
        private void ZertifikatExportieren()
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                var c = _httpsModus == Https.ModusEigen ? Https.EigenesSicherstellen() : HttpsZertifikat();
                Cursor = Cursors.Default;
                if (c == null) { Meldung(Texte.Get(TextId.HttpsNoCertSelected), true); return; }
                HttpsFelderSchalten();
                using (var dlg = new SaveFileDialog
                {
                    Title = Texte.Get(TextId.HttpsExportTitle),
                    Filter = Texte.Get(TextId.HttpsExportFilter),
                    FileName = Rx.Replace(Https.Name(c), "[^A-Za-z0-9._-]", "_") + ".cer",
                    OverwritePrompt = true
                })
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    File.WriteAllBytes(dlg.FileName, c.Export(System.Security.Cryptography.X509Certificates.X509ContentType.Cert));
                    Speicher.Protokoll("HTTPS: Zertifikat exportiert (" + Https.Name(c) + ")");
                    Meldung(Texte.Get(TextId.HttpsExported, dlg.FileName), false);
                }
            }
            catch (Exception ex)
            {
                Speicher.Fehler("Zertifikat exportieren", ex);
                Meldung(ex.Message.Split('\n')[0].Trim(), true);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void Speichern()
        {
            int port;
            if (!int.TryParse(_port.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out port) || port < 1 || port > 65535)
            {
                _error.Text = Texte.Get(TextId.PortInvalid);
                return;
            }
            bool proxyAn = _proxyAn.Checked;
            int proxyPort;
            var ips = IpListe(_proxyIps.Text);
            string kopfUpn = _kopfUpn.Text.Trim(), kopfName = _kopfName.Text.Trim();
            if (!int.TryParse(_proxyPort.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out proxyPort) || proxyPort < 1 || proxyPort > 65535)
            {
                if (proxyAn) { _error.Text = Texte.Get(TextId.ProxyPortInvalid); return; }
                proxyPort = _gespeichert.proxyPort;
            }
            if (proxyAn)
            {
                if (proxyPort == port) { _error.Text = Texte.Get(TextId.ProxyPortSame, port); return; }
                if (ips.Count == 0) { _error.Text = Texte.Get(TextId.ProxyNoIp); return; }
                foreach (string ip in ips)
                {
                    System.Net.IPAddress a;
                    if (!System.Net.IPAddress.TryParse(ip, out a)) { _error.Text = Texte.Get(TextId.InvalidIp, ip); return; }
                }
                foreach (string kz in new[] { kopfUpn, kopfName })
                    if (!Rx.IsMatch(kz, "^[A-Za-z][A-Za-z0-9-]{1,59}$"))
                    {
                        _error.Text = Texte.Get(TextId.InvalidHeader, kz);
                        return;
                    }
            }
            string httpsModus = _httpsModus, httpsZertifikat = _httpsZertifikat ?? "";
            bool httpsAn = httpsModus.Length > 0;
            int httpsPort;
            if (!int.TryParse(_httpsPort.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out httpsPort) || httpsPort < 1 || httpsPort > 65535)
            {
                if (httpsAn) { _error.Text = Texte.Get(TextId.HttpsPortInvalid); return; }
                httpsPort = _gespeichert.httpsPort;
            }
            if (httpsAn)
            {
                if (httpsPort == port) { _error.Text = Texte.Get(TextId.HttpsPortSame, port); return; }
                if (proxyAn && httpsPort == proxyPort) { _error.Text = Texte.Get(TextId.HttpsPortSame, proxyPort); return; }
                if (httpsModus == Https.ModusSpeicher && httpsZertifikat.Length == 0) { _error.Text = Texte.Get(TextId.HttpsNoCertSelected); return; }
            }
            bool proxyGeaendert = ProxyGeaendert();
            bool httpsGeaendert = HttpsGeaendert();
            bool spracheGeaendert = SpracheGeaendert();
            bool serverGeaendert = port != _gespeicherterPort || proxyGeaendert || httpsGeaendert;
            bool updatesGeaendert = UpdatesGeaendert();
            bool updAuto = _updAuto.Checked, updInstall = _updAuto.Checked && _updInstall.Checked;
            bool installNeu = updInstall && !(_gespeichert.updateAuto != false && _gespeichert.updateAutoInstall == true);
            if (!serverGeaendert && !spracheGeaendert && !updatesGeaendert) return;
            var sprache = _sprache;
            var z = DienstSteuerung.Zustand();
            if (port != _gespeicherterPort && PortBelegt(port))
            {
                _error.Text = Texte.Get(TextId.PortInUse, port);
                return;
            }
            bool proxyPortNeu = proxyAn && (_gespeichert.proxyAn != true || proxyPort != _gespeichert.proxyPort);
            if (proxyPortNeu && PortBelegt(proxyPort))
            {
                _error.Text = Texte.Get(TextId.PortInUse, proxyPort);
                return;
            }
            bool httpsPortNeu = httpsAn && (!Https.An(_gespeichert) || httpsPort != _gespeichert.httpsPort);
            if (httpsPortNeu && PortBelegt(httpsPort))
            {
                _error.Text = Texte.Get(TextId.PortInUse, httpsPort);
                return;
            }
            bool httpsAltAn = Https.An(_gespeichert);
            int httpsAltPort = _gespeichert.httpsPort;
            try
            {
                Cursor = Cursors.WaitCursor;
                // eigenes Zertifikat gleich hier erzeugen: Fehler erscheinen sofort im Fenster
                if (httpsGeaendert && httpsModus == Https.ModusEigen && !Demo.Active) Https.EigenesSicherstellen();
                Speicher.EinstellungenAendern(e =>
                {
                    e.port = port;
                    e.httpsModus = httpsModus;
                    e.httpsPort = httpsPort;
                    e.httpsZertifikat = httpsZertifikat;
                    e.proxyAn = proxyAn;
                    e.proxyPort = proxyPort;
                    e.proxyIps = ips;
                    if (kopfUpn.Length > 0) e.proxyKopfUpn = kopfUpn;
                    if (kopfName.Length > 0) e.proxyKopfName = kopfName;
                    e.sprache = Texte.Kennung(sprache);
                    e.updateAuto = updAuto;
                    e.updateAutoInstall = updInstall;
                });
                // HTTPS aus oder anderer Port: alte Bindung des Zertifikats lösen
                if (httpsAltAn && (!httpsAn || httpsPort != httpsAltPort) && !Demo.Active) Https.Loesen(httpsAltPort);
                if (serverGeaendert) _fwPort = -1; // Firewall-Hinweis neu ermitteln (Ports der Regel)
                if (serverGeaendert && z != DienstZustand.NichtEingerichtet && z != DienstZustand.Unbekannt)
                {
                    DienstSteuerung.FirewallSetzen(port);
                    if (z == DienstZustand.Laeuft) DienstSteuerung.Neustarten();
                }
                if (serverGeaendert && _test != null && _test.Laeuft) _test.Starten();
                if (updatesGeaendert)
                {
                    Speicher.Protokoll("Updates: automatisch prüfen " + (updAuto ? "an" : "aus") + ", automatisch aktualisieren " + (updInstall ? "an" : "aus"));
                    if (installNeu) BeginInvoke(new Action(TryAutoUpdate)); // schon bekannte neue Version: gleich versuchen
                }
                if (spracheGeaendert) Speicher.Protokoll("Sprache geändert auf " + (sprache == Sprache.Auto ? "Automatisch" : Texte.Name(sprache)));
                if (port != _gespeicherterPort) Speicher.Protokoll("Port geändert auf " + port);
                if (httpsGeaendert)
                    Speicher.Protokoll("HTTPS " + (!httpsAn ? "aus" : "an (" + (httpsModus == Https.ModusEigen ? "eigenes Zertifikat" : "Zertifikat " + httpsZertifikat) +
                        "), Port " + httpsPort));
                if (proxyGeaendert)
                    Speicher.Protokoll("Zugriff von außen (Anwendungsproxy) " + (proxyAn ? "an: Port " + proxyPort + ", Connector " + string.Join(", ", ips.ToArray()) : "aus"));
                EinstellungenLaden();
                // neue Sprache: Fenster gleich neu aufbauen (nicht, solange der Webserver testweise im Fenster läuft)
                bool fensterSprache = spracheGeaendert && Texte.Aufloesen(sprache) != Texte.Aktuell;
                bool testLaeuft = _test != null && _test.Laeuft;
                Meldung(!spracheGeaendert && !serverGeaendert ? Texte.Get(TextId.SettingsSaved)
                    : !spracheGeaendert ? Texte.Get(TextId.SavedAddress, Adresse())
                    : fensterSprache && testLaeuft ? Texte.Get(TextId.LanguageNextOpen) : Texte.Get(TextId.LanguageChanged), false);
                if (fensterSprache && !testLaeuft)
                {
                    Neuaufbau = true;
                    BeginInvoke(new Action(Close));
                }
            }
            catch (Exception ex)
            {
                Speicher.Fehler("Port speichern", ex);
                _error.Text = ex.Message.Split('\n')[0].Trim();
            }
            finally
            {
                Cursor = Cursors.Default;
                _serviceState.Text = "";
                ZustandAnzeigen();
            }
        }

        /// <summary>Lauscht schon ein anderes Programm auf dem Port?</summary>
        private static bool PortBelegt(int port)
        {
            try
            {
                foreach (var ep in System.Net.NetworkInformation.IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners())
                    if (ep.Port == port) return true;
            }
            catch { }
            return false;
        }

        // ------------------------------------------------------------------ Admin-Konten

        private void KontenAnzeigen()
        {
            foreach (var c in _accountRows)
            {
                _cardAccounts.Controls.Remove(c);
                c.Dispose();
            }
            _accountRows.Clear();
            var konten = Speicher.EinstellungenLesen().konten.OrderBy(x => x.name, StringComparer.CurrentCultureIgnoreCase).ToList();
            if (konten.Count == 0)
            {
                var leer = new Label
                {
                    Text = Texte.Get(TextId.NoAccountYet),
                    ForeColor = Ui.Muted,
                    BackColor = Ui.Card,
                    Padding = new Padding(S(8), S(4), S(8), 0),
                    UseMnemonic = false
                };
                _accountRows.Add(leer);
                _cardAccounts.Controls.Add(leer);
            }
            for (int i = 0; i < konten.Count; i++)
            {
                var konto = konten[i];
                var name = konto.name;
                bool ersteZeile = i == 0;
                var row = new Panel { BackColor = Ui.Card };
                var glyph = new PictureBox { Image = MenuHelper.Glyph(MenuHelper.Lock, Ui.Muted, S(16)), Size = new Size(S(16), S(16)), Location = new Point(S(8), S(14)), BackColor = Ui.Card };
                var text = new Label { Text = name, AutoSize = true, Location = new Point(S(36), S(12)), Font = new Font("Segoe UI Semibold", 9.5f), ForeColor = Ui.Text, BackColor = Ui.Card, UseMnemonic = false };
                string seit = Datum(konto.erstellt);
                var info = new Label { Text = seit.Length > 0 ? Texte.Get(TextId.CreatedOn, seit) : "", AutoSize = true, ForeColor = Ui.Muted, BackColor = Ui.Card, UseMnemonic = false };
                var pw = new ModernButton(Texte.Get(TextId.ChangePassword), MenuHelper.Edit, false, k) { HeightUnits = 32 };
                pw.UpdateSize();
                var del = new ModernButton("", MenuHelper.Delete, false, k) { HeightUnits = 32 };
                del.UpdateSize();
                _tip.SetToolTip(del, Texte.Get(TextId.DeleteAccount));
                pw.Click += (s, e) => KontoBearbeiten(name);
                del.Click += (s, e) =>
                {
                    if (MessageBox.Show(this, Texte.Get(TextId.ConfirmDeleteAccount, name), Ui.AppName,
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                    Speicher.KontoLoeschen(name);
                    Speicher.Protokoll("Konto gelöscht: " + name);
                    KontenAnzeigen();
                    Anordnen();
                    Meldung(Texte.Get(TextId.AccountDeleted, name), false);
                };
                row.Controls.Add(glyph);
                row.Controls.Add(text);
                row.Controls.Add(info);
                row.Controls.Add(pw);
                row.Controls.Add(del);
                row.Layout += (s, e) =>
                {
                    del.Location = new Point(row.Width - del.Width - S(8), (row.Height - del.Height) / 2);
                    pw.Location = new Point(del.Left - S(8) - pw.Width, (row.Height - pw.Height) / 2);
                    info.Location = new Point(text.Right + S(12), text.Top + (text.Height - info.Height) / 2);
                };
                // Liste in der Karte: Zeilen 44, feine Trennlinie oben an jeder Zeile mit 12 Einzug,
                // nicht über der ersten und nicht unter der letzten Zeile
                row.Paint += (s, e) =>
                {
                    if (ersteZeile) return;
                    using (var p = new Pen(Ui.Border)) e.Graphics.DrawLine(p, S(12), 0, row.Width - S(12), 0);
                };
                _accountRows.Add(row);
                _cardAccounts.Controls.Add(row);
            }
        }

        private static string Datum(string iso)
        {
            DateTime d;
            if (!string.IsNullOrEmpty(iso) && DateTime.TryParseExact(iso, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
                return Texte.Datum(d);
            return "";
        }

        /// <summary>Konto anlegen (name = null) bzw. Kennwort eines Kontos ändern.</summary>
        private void KontoBearbeiten(string name)
        {
            using (var d = new KontoDialog(name, k))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                Speicher.Protokoll((name == null ? "Konto angelegt: " : "Kennwort geändert: ") + d.KontoName);
                KontenAnzeigen();
                Anordnen();
                Meldung(Texte.Get(name == null ? TextId.AccountCreated : TextId.PasswordChanged, d.KontoName), false);
            }
        }

        // ------------------------------------------------------------------ Daten

        private void DatenAnzeigen()
        {
            string text;
            try
            {
                var zahlen = Speicher.Lesen(d => new[]
                {
                    d.anfragen.Count(a => string.IsNullOrEmpty(a.erledigtAm)),
                    d.anfragen.Count(a => !string.IsNullOrEmpty(a.erledigtAm)),
                    d.stammdaten.standorte.Count,
                    d.stammdaten.termine.Count
                });
                text = Texte.Get(TextId.DataSummary, zahlen[0], zahlen[1], zahlen[2], zahlen[3]) + "\r\n" + Speicher.AnzeigeOrdner;
            }
            catch (Exception ex)
            {
                text = Texte.Get(TextId.DataUnreadable, ex.Message);
            }
            _dataInfo.Text = text;
            _tip.SetToolTip(_dataInfo, Speicher.AnzeigeOrdner);
        }

        private void Importieren()
        {
            using (var dlg = new OpenFileDialog
            {
                Title = Texte.Get(TextId.ImportTitle),
                Filter = Texte.Get(TextId.ImportFilter),
                CheckFileExists = true
            })
            {
                // Startordner: der zuletzt benutzte (merkt sich Windows), sonst "Dokumente"
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                string ext = Path.GetExtension(dlg.FileName).ToLowerInvariant();
                bool excel = ext == ".xlsx" || ext == ".xlsm";
                string frage = excel
                    ? Texte.Get(TextId.ConfirmImportExcel, Path.GetFileName(dlg.FileName))
                    : Texte.Get(TextId.ConfirmImportJson, Path.GetFileName(dlg.FileName));
                if (MessageBox.Show(this, frage, Ui.AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                    excel ? MessageBoxDefaultButton.Button1 : MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                try
                {
                    Cursor = Cursors.WaitCursor;
                    if (excel)
                    {
                        var erg = ExcelImport.Importieren(dlg.FileName);
                        DatenAnzeigen();
                        string text = Texte.Get(TextId.ImportedExcel, erg.Neu) + (erg.Vorhanden > 0 ? Texte.Get(TextId.ImportedExisting, erg.Vorhanden) : "") +
                            Texte.Get(TextId.ImportedNew, erg.Standorte, erg.Benutzer, erg.Termine);
                        Meldung(text, false);
                        if (erg.DatumGeschaetzt > 0)
                            MessageBox.Show(this, text + "\r\n\r\n" + Texte.Get(TextId.ImportDateHint, erg.DatumGeschaetzt, erg.Erledigt),
                                Ui.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        int n = Speicher.Importieren(dlg.FileName);
                        DatenAnzeigen();
                        Meldung(Texte.Get(TextId.ImportedTopics, n), false);
                    }
                }
                catch (Exception ex)
                {
                    Speicher.Fehler("Daten übernehmen", ex);
                    Meldung(Texte.Get(TextId.ImportFailed, ex.Message), true);
                }
                finally
                {
                    Cursor = Cursors.Default;
                }
            }
        }

        // ------------------------------------------------------------------ Meldungen

        // ------------------------------------------------------------------ Update-Prüfung (Vorlage: Wake on LAN)

        private void StartUpdateTimer()
        {
            // Arbeitsordner abgeschlossener bzw. unveränderter Updates aufräumen (nur unter der gemeinsamen Sperre)
            Task.Run(() => UpdateCheck.Cleanup());
            if (AfterUpdate)
            {
                // Neustart durch das Update-Skript: Ergebnis melden
                string result = UpdateCheck.LastResult();
                string v;
                switch (UpdateCheck.ResultKind(result, out v))
                {
                    case UpdateResult.Ok:
                        Meldung(Texte.Get(TextId.UpdateInstalledMsg, Ui.ShortVersion(v)), false);
                        _message.ForeColor = Ui.Green;
                        Speicher.Protokoll("Update auf Version " + v + " installiert");
                        break;
                    case UpdateResult.Restored:
                        Meldung(Texte.Get(TextId.PreviousRestored), false);
                        Speicher.Protokoll("Nicht abgeschlossenes Update: vorherige Version wiederhergestellt");
                        break;
                    // Dateien fertig, aber der Dienst lief danach nicht an: nie als Erfolg melden (Meldung ohne Technik)
                    case UpdateResult.ServiceInstalled:
                        Meldung(Texte.Get(TextId.UpdateInstalledServiceDown, Ui.ShortVersion(v)), true);
                        Speicher.Fehler("Update installiert, Dienst läuft nicht: " + result, null);
                        break;
                    case UpdateResult.ServiceRestored:
                        Meldung(Texte.Get(TextId.RestoredServiceDown), true);
                        Speicher.Fehler("Wiederherstellung abgeschlossen, Dienst läuft nicht: " + result, null);
                        break;
                    case UpdateResult.ServiceOld:
                        Meldung(Texte.Get(TextId.NotInstalledServiceDown), true);
                        Speicher.Fehler("Update nicht installiert, Dienst läuft nicht: " + result, null);
                        break;
                    case UpdateResult.Failed:
                        // Meldung ohne Technik und Pfade; Einzelheiten nur ins Fehlerprotokoll
                        Meldung(Texte.Get(TextId.UpdateNotInstalled), true);
                        Speicher.Fehler("Update nicht installiert: " + result, null);
                        break;
                }
            }
            _updateTimer.Tick += async (s, e) =>
            {
                _updateTimer.Interval = 6 * 3600000; // danach alle 6 Stunden nachsehen, ob die Prüfung fällig ist
                // beim Start immer prüfen (ohne 20-Stunden-Sperre); hat der Dienst schon eine neue Version gefunden, ebenso
                bool force = _firstCheck || UpdateCheck.IsNewer(Speicher.EinstellungenLesen().updateVersion);
                _firstCheck = false;
                await CheckForUpdates(false, force);
                TryAutoUpdate();
            };
            _updateTimer.Start();
            _autoUpdateTimer.Tick += (s, e) => TryAutoUpdate();
        }

        /// <summary>
        /// "Automatisch aktualisieren": bekannte neue Version ohne Rückfrage installieren. Läuft der Dienst, übernimmt er das
        /// (er wartet, bis das Verwaltungsfenster zu ist). Ist ein Dialog offen, alle 5 Minuten ein neuer Versuch.
        /// </summary>
        private void TryAutoUpdate()
        {
            _autoUpdateTimer.Stop();
            if (Demo.Active || _installing || _update == null || !UpdatePruefung.Auto || !UpdatePruefung.AutoInstall) return;
            if (string.IsNullOrEmpty(_update.ZipUrl) || UpdateCheck.InstallBlocker() != null) return;
            if (DienstSteuerung.Zustand() == DienstZustand.Laeuft) return;
            // beschäftigt (Info-Fenster, Konto-Dialog o. Ä. offen): später erneut
            if (Application.OpenForms.Count > 1 || !Visible) { _autoUpdateTimer.Start(); return; }
            var t = InstallUpdate(true);
        }

        private UpdateHooks MakeUpdateHooks()
        {
            return new UpdateHooks
            {
                Status = UpdateState,
                Auto = () => UpdatePruefung.Auto,
                SetAuto = on =>
                {
                    try { UpdatePruefung.Auto = on; } catch { }
                },
                AutoInstall = () => UpdatePruefung.AutoInstall,
                SetAutoInstall = on =>
                {
                    try { UpdatePruefung.AutoInstall = on; } catch { }
                    if (on) BeginInvoke(new Action(TryAutoUpdate)); // schon bekannte neue Version: gleich (bzw. nach dem Info-Fenster)
                },
                CheckNow = () => CheckForUpdates(true, true),
                CanInstall = () => _update != null && !string.IsNullOrEmpty(_update.ZipUrl) && UpdateCheck.InstallBlocker() == null,
                Install = () => BeginInvoke(new Action(() => { var t = InstallUpdate(); })), // erst nach dem Schließen des Info-Fensters
                OpenPage = OpenReleasePage
            };
        }

        /// <summary>Stand für das Info-Fenster: Symbol, Überschrift und zweite Zeile.</summary>
        private UpdateStatus UpdateState()
        {
            var letzte = UpdatePruefung.Letzte;
            string last = letzte == DateTime.MinValue ? "" : Texte.Get(TextId.LastChecked, Texte.Datum(letzte.ToLocalTime()));
            if (_update != null && _update.Problem != null && _autoError == null) // ohne gültige Signatur: nur die Release-Seite
                return new UpdateStatus(UpdateKind.Available, Texte.Get(TextId.VersionAvailable, Ui.ShortVersion(_update.Version)), _update.Problem) { More = _update.ProblemDetail };
            if (_update != null)
                return new UpdateStatus(UpdateKind.Available, Texte.Get(TextId.VersionAvailable, Ui.ShortVersion(_update.Version)), _autoError ?? last) { More = _autoErrorMore };
            // noch nichts Fertiges veröffentlicht: neutral melden, das ist kein Fehler
            if (_updateError == UpdateCheck.NoRelease) return new UpdateStatus(UpdateKind.Unknown, Texte.Get(TextId.PrereleasesOnly), Texte.Get(TextId.NoStableRelease));
            if (_updateError != null) return new UpdateStatus(UpdateKind.Failed, Texte.Get(TextId.CheckFailed), _updateError) { More = _updateErrorMore };
            // automatische Prüfung aus: das sagt die zweite Zeile, das Datum der letzten Prüfung steht im Tooltip
            bool aus = !UpdatePruefung.Auto;
            if (letzte == DateTime.MinValue) return new UpdateStatus(UpdateKind.Unknown, Texte.Get(TextId.NotChecked), aus ? Texte.Get(TextId.AutoCheckOff) : "");
            return new UpdateStatus(UpdateKind.Current, Texte.Get(TextId.UpToDate), aus ? Texte.Get(TextId.AutoCheckOff) : last) { Tip = aus ? last : null };
        }

        /// <summary>
        /// Neueste Version auf GitHub abfragen. Automatisch höchstens alle 20 Stunden und still (Fehler ohne Meldung);
        /// von Hand (bzw. wenn der Dienst schon eine neue Version gemeldet hat) sofort.
        /// </summary>
        private async Task<UpdateStatus> CheckForUpdates(bool manual, bool force)
        {
            if (Demo.Active || _updateRunning) return UpdateState();
            if (!force && !UpdatePruefung.Faellig()) return UpdateState();
            if (!manual && !UpdatePruefung.Auto) return UpdateState();
            _updateRunning = true;
            try
            {
                var release = await Task.Run(() => UpdatePruefung.Pruefen());
                _updateError = null;
                _updateErrorMore = null;
                if (UpdateCheck.IsNewer(release.Version))
                {
                    _update = release;
                    ShowUpdateBar(true);
                }
                else
                {
                    _update = null;
                    ShowUpdateBar(false);
                }
            }
            catch (Exception ex)
            {
                if (manual) // erscheint im Info-Fenster
                {
                    string error = ex.Message, more = ex.Data["Detail"] as string;
                    // unbekannter Fehler mit langem Text: nur "Details" mit dem Text unter "Prüfung nicht möglich"
                    if (more == null && error != null && error != UpdateCheck.NoRelease && error.Length > 36) { more = error; error = ""; }
                    _updateError = error ?? "";
                    _updateErrorMore = more;
                }
            }
            finally { _updateRunning = false; }
            return UpdateState();
        }

        private void ShowUpdateBar(bool show)
        {
            show = show && _update != null;
            if (show)
            {
                _updateBar.Hinweis(Texte.Get(TextId.UpdateAvailableInstalled, Ui.ShortVersion(_update.Version), Ui.DisplayVersion),
                    Texte.Get(TextId.NewVersion, Ui.ShortVersion(_update.Version)), Texte.Get(TextId.InstalledVersion, Ui.DisplayVersion));
                string blocker = UpdateCheck.InstallBlocker();
                // nicht abgeschlossenes Update: der Knopf bietet die Wiederherstellung an
                bool offen = blocker == UpdateCheck.PendingText;
                _updateBar.Install.Enabled = offen || (blocker == null && !string.IsNullOrEmpty(_update.ZipUrl));
                _tip.SetToolTip(_updateBar.Install, offen ? Texte.Get(TextId.PendingClickRestores, blocker) : blocker ?? (_update.Problem != null ? _update.Problem + " " + _update.ProblemDetail :
                    string.IsNullOrEmpty(_update.ZipUrl) ? Texte.Get(TextId.NoZip) :
                    Texte.Get(TextId.UpdateButtonTip)));
                _tip.SetToolTip(_updateBar, string.IsNullOrEmpty(_update.Notes) ? Texte.Get(TextId.ChangesOnReleasePage) : Texte.Get(TextId.ChangesTip, _update.Notes));
            }
            if (show == _updateHost.Visible) return;
            _updateHost.Visible = show;
            // Fenster um die Leiste vergrößern, soweit der Bildschirm reicht, und beim Ausblenden wieder um genau diesen
            // Betrag verkleinern (globale Vorgabe; gemerkt wird die Höhe ohne Leiste)
            if (show && WindowState == FormWindowState.Normal)
            {
                var wa = Screen.FromControl(this).WorkingArea;
                int grow = Math.Min(_updateHost.Height, wa.Bottom - Bottom);
                if (grow > 0) { _barGrow = grow; Height += grow; }
            }
            else if (!show && _barGrow > 0)
            {
                int grow = _barGrow;
                _barGrow = 0;
                if (WindowState == FormWindowState.Normal) Height = Math.Max(MinimumSize.Height, Height - grow);
            }
        }

        private void OpenReleasePage()
        {
            Ui.Open(_update != null && !string.IsNullOrEmpty(_update.Url) ? _update.Url : UpdateCheck.ReleasesPage);
        }

        private Task InstallUpdate()
        {
            return InstallUpdate(false);
        }

        /// <summary>silent: automatisches Update – ohne Rückfrage, Fehler nur im Info-Fenster (Hinweisleiste bleibt).</summary>
        private async Task InstallUpdate(bool silent)
        {
            if (_update == null || _installing) return;
            // nicht abgeschlossenes früheres Update: erst die vorherige Version wiederherstellen (nur von Hand, mit Rückfrage)
            if (UpdateCheck.InstallBlocker() == UpdateCheck.PendingText)
            {
                if (!silent && UpdateCheck.OfferRepair(this)) Close();
                return;
            }
            var info = _update;
            bool dienst = DienstSteuerung.Zustand() != DienstZustand.NichtEingerichtet;
            string text = Texte.Get(dienst ? TextId.ConfirmUpdateService : TextId.ConfirmUpdateWindow, Ui.AppName, Ui.ShortVersion(info.Version));
            if (!silent && MessageBox.Show(this, text, Ui.AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            _installing = true;
            _autoError = null;
            _autoErrorMore = null;
            foreach (var b in new[] { _updateBar.Install, _updateBar.Page, _updateBar.Later }) b.Enabled = false;
            string barText = _updateBar.Text;
            try
            {
                _updateBar.Text = Texte.Get(TextId.DownloadingVersion, Ui.ShortVersion(info.Version));
                await UpdateCheck.Install(info, percent => BeginInvoke(new Action(() => _updateBar.Text = Texte.Get(TextId.DownloadingPercent, Ui.ShortVersion(info.Version), percent))));
                Speicher.Protokoll("Update auf Version " + info.Version + " wird installiert");
                Close(); // das Skript wartet darauf, ersetzt die Dateien und startet neu
            }
            catch (Exception ex)
            {
                if (silent)
                {
                    // ohne Meldung: Kurzmeldung mit "Details" im Info-Fenster
                    string more = ex.Data["Detail"] as string;
                    _autoError = more != null || ex.Message.Length <= 36 ? ex.Message : "";
                    _autoErrorMore = more ?? (ex.Message.Length > 36 ? ex.Message : null);
                    Speicher.Protokoll("Automatisches Update nicht möglich: " + ex.Message);
                }
                else MessageBox.Show(this, ex.Message, Ui.AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _updateBar.Text = barText;
                _updateBar.Page.Enabled = true;
                _updateBar.Later.Enabled = true;
                string nachher = UpdateCheck.InstallBlocker();
                _updateBar.Install.Enabled = nachher == null || nachher == UpdateCheck.PendingText;
                _installing = false;
            }
        }

        private void Meldung(string text, bool fehler)
        {
            _message.Text = text;
            _message.ForeColor = fehler ? Ui.Red : Ui.Muted;
            _message.Visible = !string.IsNullOrEmpty(text);
        }
    }

    /// <summary>Konto anlegen bzw. Kennwort ändern (Speichern/Abbrechen, Fehler in der Zeile links neben den Knöpfen).</summary>
    internal sealed class KontoDialog : FixedForm
    {
        private readonly float k;
        private readonly string _name;
        private readonly ModernTextBox _boxName, _pw1, _pw2;
        private readonly Label _error;

        public string KontoName { get; private set; }

        public KontoDialog(string name, float scale)
        {
            k = scale;
            _name = name;
            Text = name == null ? Texte.Get(TextId.AddAdminAccount) : Texte.Get(TextId.ChangePassword);
            Icon = Ui.WindowIcon();
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Ui.Back;
            Font = new Font("Segoe UI", 9.5f);
            int W = S(460);

            var card = new CardPanel(k) { Location = new Point(S(20), S(20)), Size = new Size(W - S(40), S(200)) };
            int y = S(18), lx = S(20), fx = S(160), fw = W - S(40) - fx - S(20);
            _boxName = Feld(card, Texte.Get(TextId.Name), lx, fx, fw, ref y, false);
            _pw1 = Feld(card, Texte.Get(TextId.Password), lx, fx, fw, ref y, true);
            _pw2 = Feld(card, Texte.Get(TextId.Repeat), lx, fx, fw, ref y, true);
            var hint = new Label
            {
                Text = Texte.Get(TextId.PasswordHint),
                Location = new Point(lx, y + S(2)),
                Size = new Size(W - S(40) - 2 * lx, S(22)),
                ForeColor = Ui.Muted,
                BackColor = Ui.Card,
                UseMnemonic = false
            };
            card.Controls.Add(hint);
            card.Height = hint.Bottom + S(16);
            Controls.Add(card);
            if (name != null)
            {
                _boxName.Text = name;
                _boxName.Enabled = false;
            }

            int by = card.Bottom + S(16);
            var save = new ModernButton(Texte.Get(TextId.Save), '\0', true, k);
            var cancel = new ModernButton(Texte.Get(TextId.Cancel), '\0', false, k) { DialogResult = DialogResult.Cancel };
            cancel.Location = new Point(W - S(20) - cancel.Width, by);
            save.Location = new Point(cancel.Left - S(10) - save.Width, by);
            _error = new Label { ForeColor = Ui.Red, BackColor = Ui.Back, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, UseMnemonic = false };
            _error.SetBounds(S(20), by, save.Left - S(32), save.Height);
            save.Click += (s, e) => Speichern();
            Controls.Add(_error);
            Controls.Add(save);
            Controls.Add(cancel);
            AcceptButton = save;
            CancelButton = cancel;
            foreach (var b in new[] { _boxName, _pw1, _pw2 }) b.Box.TextChanged += (s, e) => _error.Text = "";

            ClientSize = new Size(W, save.Bottom + S(20));
            Shown += (s, e) => { if (_name == null) _boxName.Box.Focus(); else _pw1.Box.Focus(); };
            Theme.Apply(this);
        }

        private int S(float v) { return (int)Math.Round(v * k); }

        private ModernTextBox Feld(Control card, string label, int lx, int fx, int fw, ref int y, bool kennwort)
        {
            var box = new ModernTextBox(k) { Location = new Point(fx, y), Width = fw };
            box.Password = kennwort;
            box.Box.MaxLength = kennwort ? 200 : 50;
            card.Controls.Add(new Label { Text = label, AutoSize = true, Location = new Point(lx, y + S(7)), ForeColor = Ui.Text, BackColor = Ui.Card });
            card.Controls.Add(box);
            y += box.Height + S(12);
            return box;
        }

        private void Speichern()
        {
            string name = _boxName.Text.Trim();
            string fehler = Speicher.KontoFehler(name, _pw1.Text);
            if (fehler == null && _pw1.Text != _pw2.Text) fehler = Texte.Get(TextId.PasswordsDiffer);
            if (fehler == null && _name == null && Speicher.EinstellungenLesen().konten.Any(x => string.Equals(x.name, name, StringComparison.OrdinalIgnoreCase)))
                fehler = Texte.Get(TextId.AccountExists);
            if (fehler != null)
            {
                _error.Text = fehler;
                return;
            }
            try
            {
                Speicher.KennwortSetzen(name, _pw1.Text);
                KontoName = name;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                _error.Text = ex.Message;
            }
        }
    }
}