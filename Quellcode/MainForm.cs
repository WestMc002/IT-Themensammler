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

        private readonly float k;
        private readonly ToolTip _tip = new ModernToolTip();
        private readonly Panel _body;
        private readonly Panel _messageHost;
        private readonly InfoBar _message;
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
        private string _sprache = L.AutoSetting; // Code der Sprache oder "Auto"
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
        private readonly ModernCheck _httpErlaubt;
        private readonly ModernTextBox _proxyPort, _proxyIps, _kopfUpn, _kopfName;
        private readonly Label[] _proxyLabels;
        private readonly Label _proxyHint;
        private readonly ModernButton _save, _cancel;
        private readonly InfoBar _error;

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
        private int _standardBreite; // Fensterbreite beim ersten Start (Mindestbreite, „Standardgröße“)
        private int _rahmen;    // Höhe von Titelleiste und Rand (Fensterhöhe minus Innenhöhe)

        // Update-Prüfung (globale Vorgabe "Updates", Vorlage: Wake on LAN)
        private readonly Timer _updateTimer = new Timer { Interval = 15000 };
        private readonly Timer _autoUpdateTimer = new Timer { Interval = 5 * 60000 }; // "Automatisch aktualisieren": neuer Versuch
        private bool _firstCheck = true;
        private string _autoError, _autoErrorMore; // Fehler beim automatischen Update (Info-Fenster, bei "Version x verfügbar")
        private readonly Panel _updateHost;   // Hinweisleiste oben, nur bei neuer Version sichtbar
        private readonly UpdateBar _updateBar;
        private UpdateInfo _update;           // neuere Version (null = keine)
        private bool _installing;
        private Task _updateCheck;  // laufende Update-Prüfung oder null
        private bool _updateManual; // Fehler der laufenden Prüfung zeigen (von Hand gestartet oder darauf gewartet)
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
            // „Veränderbare Fenster“: Breite und Höhe ziehbar, Maximieren erlaubt; die Karten wachsen mit (ab ca. 900
            // Inhaltsbreite zwei Spalten)
            MaximizeBox = true;
            StartPosition = FormStartPosition.Manual;
            using (var g = CreateGraphics()) k = g.DpiX / 96f;

            var header = new HeaderPanel(Ui.AppName, L.T("Themen der Mitarbeiter für den nächsten Vor-Ort-Termin sammeln"), k);
            var footer = new SignatureFooter(k);

            // Statuszeile über dem Footer (Dienst, Test, Zertifikat, Import, Update; „Info- und Statuszeilen“): über die
            // Inhaltsbreite, nur sichtbar, wenn sie etwas meldet (sonst ist der Abstand Karte → Fußzeile zu groß)
            _messageHost = new Panel
            {
                Visible = false,
                Dock = DockStyle.Bottom,
                Height = S(44),
                BackColor = Ui.Back,
                Padding = new Padding(S(28), S(6), S(28) + SystemInformation.VerticalScrollBarWidth, S(4))
            };
            _message = new InfoBar(k) { Dock = DockStyle.Fill };
            _message.HideWhenEmpty = _messageHost;
            _messageHost.Controls.Add(_message);

            _body = new Panel { Dock = DockStyle.Fill, BackColor = Ui.Back, AutoScroll = true };

            // ---------- Karte Dienst ----------
            _cardService = new CardPanel(k) { Title = L.T("Dienst") };
            _serviceGlyph = new PictureBox { Size = new Size(S(20), S(20)), Location = new Point(S(20), S(50)), BackColor = Ui.Card };
            _serviceState = new Label { AutoSize = true, Location = new Point(S(48), S(50)), Font = new Font("Segoe UI Semibold", 10f), ForeColor = Ui.Text, BackColor = Ui.Card, UseMnemonic = false };
            _serviceLink = new LinkLabel { AutoSize = true, BackColor = Ui.Card, LinkColor = Ui.AccentText, ActiveLinkColor = Ui.AccentText, VisitedLinkColor = Ui.AccentText, LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 10f) };
            _serviceLink.LinkClicked += (s, e) => Ui.Open(_serviceLink.Text);
            _serviceDetail = new Label { Location = new Point(S(48), S(76)), ForeColor = Ui.Muted, BackColor = Ui.Card, AutoEllipsis = true, UseMnemonic = false };
            _btnInstall = new ModernButton(L.T("Dienst einrichten"), MenuHelper.Download, true, k);
            _btnStart = new ModernButton(L.T("Starten"), MenuHelper.Play, true, k);
            _btnStop = new ModernButton(L.T("Beenden"), MenuHelper.Power, false, k);
            _btnUpdate = new ModernButton(L.T("Dienst aktualisieren"), MenuHelper.Download, true, k);
            _btnRemove = new ModernButton(L.T("Entfernen"), MenuHelper.Delete, false, k);
            _btnTest = new ModernButton(L.T("Testweise starten"), MenuHelper.Play, false, k);
            _btnBrowser = new ModernButton(L.T("Im Browser öffnen"), MenuHelper.Globe, false, k);
            _btnInstall.Click += (s, e) => Ausfuehren(L.T("Dienst wird eingerichtet …"), () =>
            {
                TestBeenden();
                DienstSteuerung.Einrichten(Speicher.EinstellungenLesen().port);
            }, L.T("Dienst eingerichtet und gestartet."));
            _btnStart.Click += (s, e) => Ausfuehren(L.T("Dienst wird gestartet …"), DienstSteuerung.Starten, L.T("Dienst gestartet."));
            _btnStop.Click += (s, e) => Ausfuehren(L.T("Dienst wird beendet …"), DienstSteuerung.Beenden, L.T("Dienst beendet."));
            _btnUpdate.Click += (s, e) => Ausfuehren(L.T("Dienst wird aktualisiert …"), DienstSteuerung.Aktualisieren, L.F("Dienst auf Version {0} aktualisiert.", Ui.DisplayVersion));
            _btnRemove.Click += (s, e) =>
            {
                if (MessageBox.Show(this, L.T("Der Dienst und die Firewall-Regel werden entfernt. Die Themen, Einstellungen und Admin-Konten im Datenordner bleiben erhalten.\r\n\r\nDienst entfernen?"),
                    Ui.AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                Ausfuehren(L.T("Dienst wird entfernt …"), DienstSteuerung.Entfernen, L.T("Dienst entfernt. Die Daten bleiben erhalten."));
            };
            _btnTest.Click += (s, e) => TestUmschalten();
            _btnBrowser.Click += (s, e) => Ui.Open(Adresse());
            _tip.SetToolTip(_btnTest, L.T("Webserver nur solange dieses Fenster offen ist (ohne Dienst), z. B. zum Ausprobieren"));
            _tip.SetToolTip(_btnUpdate, L.T("Diese Programmversion als Dienst übernehmen"));
            foreach (Control c in new Control[] { _serviceGlyph, _serviceState, _serviceLink, _serviceDetail, _btnInstall, _btnStart, _btnStop, _btnUpdate, _btnRemove, _btnTest, _btnBrowser })
                _cardService.Controls.Add(c);

            // ---------- Karte Webserver ----------
            _cardServer = new CardPanel(k) { Title = L.T("Webserver") };
            _port = new ModernTextBox(k) { Width = S(110) };
            _port.Box.MaxLength = 5;
            _port.Box.TextChanged += (s, e) => { _error.Clear(); GeaendertAnzeigen(); };
            AddRow(_cardServer, L.T("Port der Weboberfläche"), L.T("Unter dieser Adresse erreichen die Mitarbeiter die Weboberfläche; mit HTTPS leitet dieser Port auf HTTPS um. Die Firewall-Regel für Domäne und privates Netz wird beim Speichern angepasst."), _port);
            _httpsKnopf = new ModernButton(HttpsModusText(""), '\0', false, k) { DropDown = true, FixedWidth = S(260) };
            _httpsKnopf.UpdateSize();
            _httpsKnopf.Click += (s, e) => HttpsMenue();
            AddRow(_cardServer, L.T("HTTPS"), L.T("Verschlüsselte Verbindung zur Weboberfläche. Ein eigenes Zertifikat erzeugt der Themensammler selbst (per Gruppenrichtlinie als vertrauenswürdig verteilen); alternativ ein Zertifikat aus dem Computerspeicher, z. B. von der Zertifizierungsstelle der Domäne."), _httpsKnopf);
            // „Weboberflächen: HTTP im Heimnetz“: ohne HTTPS nur nach ausdrücklichem Einschalten (nur ohne HTTPS bedienbar)
            _httpErlaubt = new ModernCheck("", k) { Width = S(46), BackColor = Ui.Card, ForeColor = Ui.Text };
            _httpErlaubt.CheckedChanged += (s, e) => { _error.Clear(); GeaendertAnzeigen(); };
            AddRow(_cardServer, L.T("Unverschlüsselt im Heimnetz erlauben (HTTP)"), L.T("Nur ohne HTTPS. Im selben Netz lassen sich Kennwörter und Anmeldungen mitlesen. Anmeldungen gelten darum nur bis zum Schließen des Browsers, höchstens 12 Stunden. Ohne HTTPS und ohne diesen Schalter ist die Weboberfläche aus."), _httpErlaubt);
            _httpsPort = new ModernTextBox(k) { Width = S(110) };
            _httpsPort.Box.MaxLength = 5;
            _httpsPort.Box.TextChanged += (s, e) => { _error.Clear(); GeaendertAnzeigen(); };
            AddRow(_cardServer, L.T("HTTPS-Port"), L.T("Standard 8443. Die Firewall-Regel gibt beide Ports frei."), _httpsPort);
            _zertKnopf = new ModernButton(L.T("Zertifikat wählen"), '\0', false, k) { DropDown = true, FixedWidth = S(260) };
            _zertKnopf.UpdateSize();
            _zertKnopf.Click += (s, e) => ZertifikatMenue();
            _zertZeile = AddRow(_cardServer, L.T("Zertifikat"), L.T("Nur mit HTTPS."), _zertKnopf);
            _zertExport = new ModernButton(L.T("Exportieren"), MenuHelper.Export, false, k) { Art = KnopfArt.Zeile };
            _zertExport.Click += (s, e) => ZertifikatExportieren();
            AddRow(_cardServer, L.T("Zertifikat exportieren"), L.T("Als .cer-Datei ohne privaten Schlüssel, z. B. für die Gruppenrichtlinie „Vertrauenswürdige Stammzertifizierungsstellen“."), _zertExport);
            // Hinweis zur Firewall (Netz „Öffentlich“, weitere Firewall), nur wenn es einen gibt
            _fwHint = new Label { ForeColor = Ui.Yellow, BackColor = Ui.Card, UseMnemonic = false, Visible = false };
            _cardServer.Controls.Add(_fwHint);

            // ---------- Karte Allgemein (Sprache) ----------
            _cardGeneral = new CardPanel(k) { Title = L.T("Allgemein") };
            _spracheKnopf = new ModernButton(SpracheText(L.AutoSetting), '\0', false, k) { DropDown = true, FixedWidth = S(260) };
            _spracheKnopf.UpdateSize();
            _spracheKnopf.Click += (s, e) => SpracheMenue();
            AddRow(_cardGeneral, L.T("Sprache"), L.T("Gilt für dieses Fenster und die Weboberfläche. „Automatisch“ folgt im Fenster der Windows-Anzeigesprache und in der Weboberfläche der Sprache des Browsers."), _spracheKnopf);

            // ---------- Karte Zugriff von außen (Microsoft 365) ----------
            _cardProxy = new CardPanel(k) { Title = L.T("Zugriff von außen (Microsoft 365)") };
            _proxyAn = new ModernCheck("", k) { Width = S(46), BackColor = Ui.Card, ForeColor = Ui.Text };
            _proxyAn.CheckedChanged += (s, e) => { ProxyFelderSchalten(); _error.Clear(); GeaendertAnzeigen(); };
            _proxyPort = new ModernTextBox(k) { Width = S(110) };
            _proxyPort.Box.MaxLength = 5;
            _proxyIps = new ModernTextBox(k);
            _proxyIps.Box.MaxLength = 200;
            _kopfUpn = new ModernTextBox(k) { Width = S(260) };
            _kopfUpn.Box.MaxLength = 60;
            _kopfName = new ModernTextBox(k) { Width = S(260) };
            _kopfName.Box.MaxLength = 60;
            foreach (var t in new[] { _proxyPort, _proxyIps, _kopfUpn, _kopfName })
                t.Box.TextChanged += (s, e) => { _error.Clear(); GeaendertAnzeigen(); };
            _proxyLabels = new[] { L.T("Port"), L.T("Connector (IP-Adressen)"), L.T("Kopfzeile UPN"), L.T("Kopfzeile Name") }
                .Select(t => new Label { Text = t, AutoSize = true, ForeColor = Ui.Text, BackColor = Ui.Card, UseMnemonic = false }).ToArray();
            _proxyHint = AddRow(_cardProxy, L.T("Über den Entra-Anwendungsproxy erreichbar (Anmeldung mit Microsoft 365)"), L.T("Eigener Port nur für den Connector des Anwendungsproxys: Anfragen von anderen Adressen werden abgewiesen, die Firewall-Regel lässt nur die Connector-IPs zu (mehrere mit Komma trennen). Im Anwendungsproxy „Headerbasiert“ als einmaliges Anmelden wählen und die beiden Kopfzeilen mit user.userprincipalname und user.displayname belegen. Einzelheiten in der Liesmich."), _proxyAn).Desc;
            foreach (Control c in _proxyLabels) _cardProxy.Controls.Add(c);
            foreach (Control c in new Control[] { _proxyPort, _proxyIps, _kopfUpn, _kopfName }) _cardProxy.Controls.Add(c);
            _tip.SetToolTip(_proxyIps, L.T("Interne IP-Adresse(n) des Servers bzw. der Server mit dem Microsoft Entra Private Network Connector"));

            _save = new ModernButton(L.T("Speichern"), MenuHelper.Save, true, k);
            _cancel = new ModernButton(L.T("Abbrechen"), '\0', false, k);
            ModernButton.SameWidth(_cancel, _save);
            _save.Click += (s, e) => Speichern();
            _cancel.Click += (s, e) => EinstellungenLaden();
            // Zeile links neben „Abbrechen“/„Speichern“: Prüffehler und Ergebnis des Speicherns („Info- und Statuszeilen“)
            _error = new InfoBar(k);

            // ---------- Karte Admin-Konten ----------
            _cardAccounts = new CardPanel(k) { Title = L.T("Admin-Konten") };
            _btnAddAccount = new ModernButton(L.T("Konto hinzufügen"), MenuHelper.Add, false, k) { Art = KnopfArt.Zeile };
            _btnAddAccount.UpdateSize();
            _btnAddAccount.Click += (s, e) => KontoBearbeiten(null);
            _cardAccounts.Controls.Add(_btnAddAccount);

            // ---------- Karte Fenster ----------
            _cardWindow = new CardPanel(k) { Title = L.T("Fenster") };
            var resetSize = new ModernButton(L.T("Wiederherstellen"), MenuHelper.Undo, false, k) { Art = KnopfArt.Zeile };
            resetSize.Click += (s, e) => Standardgroesse();
            AddRow(_cardWindow, L.T("Standardgröße wiederherstellen"), L.T("Setzt die Größe dieses Fensters zurück und zeigt es mittig auf dem Bildschirm."), resetSize);

            // ---------- Karte Updates (erst mit "Speichern"; nicht mehr im Info-Fenster) ----------
            _cardUpdates = new CardPanel(k) { Title = L.T("Updates") };
            _updAuto = new ModernCheck("", k) { Width = S(46), BackColor = Ui.Card };
            _updInstall = new ModernCheck("", k) { Width = S(46), BackColor = Ui.Card };
            AddRow(_cardUpdates, L.T("Automatisch prüfen"), L.T("Kurz nach dem Start und danach regelmäßig still auf GitHub nach einer neuen Version sehen."), _updAuto);
            AddRow(_cardUpdates, L.T("Automatisch aktualisieren"), L.F("Eine neue Version ohne Rückfrage installieren, sobald {0} nicht beschäftigt ist. Der Dienst wird dabei kurz beendet und startet danach von selbst neu.", AppInfo.Name), _updInstall);
            _updAuto.CheckedChanged += (s, e) => { _updInstall.Enabled = _updAuto.Checked; _updInstall.Invalidate(); _error.Clear(); GeaendertAnzeigen(); };
            _updInstall.CheckedChanged += (s, e) => { _error.Clear(); GeaendertAnzeigen(); };

            // ---------- Karte Sichern und Wiederherstellen ----------
            _cardData = new CardPanel(k) { Title = L.T("Sichern und Wiederherstellen") };
            _dataInfo = new Label { Location = new Point(S(20), S(48)), ForeColor = Ui.Text, BackColor = Ui.Card, AutoEllipsis = true, UseMnemonic = false };
            _cardData.Controls.Add(_dataInfo);
            var openFolder = new ModernButton(L.T("Öffnen"), MenuHelper.Folder, false, k) { Art = KnopfArt.Zeile };
            openFolder.Click += (s, e) => Ui.Open(Speicher.Ordner, true);
            AddRow(_cardData, L.T("Datenordner öffnen"), L.T("Ordner mit Daten, Einstellungen, Protokoll und den täglichen Sicherungen."), openFolder);
            var import = new ModernButton(L.T("Übernehmen …"), MenuHelper.Download, false, k) { Art = KnopfArt.Zeile };
            import.Click += (s, e) => Importieren();
            AddRow(_cardData, L.T("Daten übernehmen …").TrimEnd(' ', '…'), L.T("Themen und Stammdaten aus der bisherigen Excel-Liste (.xlsm) oder aus einer daten.json übernehmen") + ".", import);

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
            Controls.Add(_messageHost);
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
            // Breite und Höhe veränderbar (Inhalt rollt); Mindestgröße: Standardbreite, Höhe ca. 520
            MinimumSize = new Size(Width, Math.Min(S(520), Height));
            _standardBreite = Width;
            _rahmen = Height - ClientSize.Height;
            // Höhe und Bildschirm vom letzten Mal (der Screenshot-Modus nimmt immer die Standardgröße)
            if (Demo.Active) Ui.CenterOnScreen(this);
            else FensterLaden();
            _sizeReady = true;
            FirewallHinweisAktualisieren(_gespeicherterPort); // im Konstruktor gab es noch kein Fenster-Handle
            if (Speicher.EinstellungenLesen().konten.Count == 0)
                Meldung(L.T("Noch kein Admin-Konto angelegt – bitte zuerst unter „Admin-Konten“ ein Konto hinzufügen."), InfoKind.Warning);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            // Karten an die neue Breite anpassen (eine oder zwei Spalten)
            if (IsHandleCreated && WindowState != FormWindowState.Minimized) Anordnen();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_installing && _test != null && _test.Laeuft &&
                MessageBox.Show(this, L.T("Der Webserver läuft testweise und wird mit dem Fenster beendet.\r\n\r\nTrotzdem schließen?"), Ui.AppName,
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

        /// <summary>
        /// Karten anordnen („Einstellungsseiten › Einheitliche Anordnung“): schmal eine Spalte, ab ca. 900 × Skalierung
        /// Inhaltsbreite zwei Spalten (jede Karte der Reihe nach in die kürzere Spalte), keine Höchstbreite – die Karten
        /// wachsen mit der Fensterbreite. Darunter über die ganze Breite die Infozeile und „Abbrechen“/„Speichern“.
        /// </summary>
        private void Anordnen()
        {
            if (_body == null || _cardData == null) return; // noch im Aufbau
            int x = S(28), y0 = S(4), gap = S(16);
            int w = Math.Max(S(300), ClientSize.Width - 2 * S(28) - SystemInformation.VerticalScrollBarWidth);
            var scroll = _body.AutoScrollPosition;
            bool zwei = w >= S(900);
            int cw = zwei ? (w - gap) / 2 : w;
            int[] spalteY = { y0, y0 };

            // feste Reihenfolge der Karten: Allgemein, Dienst (Start und Hintergrund), Webserver, Zugriff von außen,
            // Admin-Konten, Fenster, Updates, Sichern und Wiederherstellen
            var karten = new Func<int, int>[]
            {
                KarteAllgemein, KarteDienst, KarteServer, KarteProxy, KarteKonten, KarteFenster, KarteUpdates, KarteDaten
            };
            var panels = new Control[] { _cardGeneral, _cardService, _cardServer, _cardProxy, _cardAccounts, _cardWindow, _cardUpdates, _cardData };
            for (int i = 0; i < karten.Length; i++)
            {
                int spalte = zwei && spalteY[1] < spalteY[0] ? 1 : 0;
                int cx = x + spalte * (cw + gap);
                panels[i].SetBounds(cx + scroll.X, spalteY[spalte] + scroll.Y, cw, 0);
                panels[i].Height = karten[i](cw);
                spalteY[spalte] += panels[i].Height + gap;
            }
            int y = Math.Max(spalteY[0], spalteY[1]) - gap + S(12);

            // "Abbrechen" links, "Speichern" (Primärknopf) ganz rechts, davor die Infozeile (unten unter den Karten)
            _save.Location = new Point(x + w - _save.Width + scroll.X, y + scroll.Y);
            _cancel.Location = new Point(_save.Left - S(10) - _cancel.Width, y + scroll.Y);
            _error.SetBounds(x + scroll.X, y + scroll.Y, Math.Max(S(40), _cancel.Left - S(12) - x - scroll.X), _save.Height);
            // Speichern endet unten bündig mit dem Bildlaufbereich: Abstand zur Fußzeile wie beim RDP Pilot
            y += _save.Height;

            // Platz unten zum Rollen
            _body.AutoScrollMinSize = new Size(0, y);
        }

        private int KarteAllgemein(int w)
        {
            return LayoutRows(_cardGeneral, w, S(46)) + S(10);
        }

        private int KarteDienst(int w)
        {
            _serviceDetail.Width = w - S(48) - S(20);
            // Knöpfe nebeneinander, bei schmaler Karte in die nächste Zeile; "Entfernen" rechts außen
            int bx = S(20), by = S(108), zeile = _btnInstall.Height + S(10);
            int rechts = _sichtbar.Contains(_btnRemove) ? _btnRemove.Width + S(10) : 0;
            foreach (var b in new[] { _btnInstall, _btnStart, _btnStop, _btnUpdate, _btnTest, _btnBrowser })
            {
                if (!_sichtbar.Contains(b)) continue;
                if (bx > S(20) && bx + b.Width > w - S(20) - rechts) { bx = S(20); by += zeile; rechts = 0; }
                b.Location = new Point(bx, by);
                bx = b.Right + S(10);
            }
            if (_sichtbar.Contains(_btnRemove))
            {
                if (bx > S(20) && bx + _btnRemove.Width > w - S(20)) by += zeile;
                _btnRemove.Location = new Point(w - S(20) - _btnRemove.Width, by);
            }
            return by + _btnInstall.Height + S(20);
        }

        private int KarteServer(int w)
        {
            // Zeilen, darunter ggf. der Firewall-Hinweis
            int serverBottom = LayoutRows(_cardServer, w, S(46));
            if (_fwHint.Visible)
            {
                _fwHint.SetBounds(S(20), serverBottom + S(2), w - S(40),
                    TextRenderer.MeasureText(_fwHint.Text, _fwHint.Font, new Size(w - S(40), 0), TextFormatFlags.WordBreak).Height + S(4));
                serverBottom = _fwHint.Bottom + S(6);
            }
            return serverBottom + S(10);
        }

        private int KarteProxy(int w)
        {
            // Schalter als Zeile, darunter die Felder (Beschriftung links, Feld rechts)
            int py = LayoutRows(_cardProxy, w, S(46)) + S(6);
            var felder = new[] { _proxyPort, _proxyIps, _kopfUpn, _kopfName };
            for (int i = 0; i < felder.Length; i++)
            {
                _proxyLabels[i].Location = new Point(S(20), py + S(7));
                felder[i].Location = new Point(S(200), py);
                if (felder[i] == _proxyIps) felder[i].Width = Math.Max(S(200), w - S(220));
                else felder[i].Width = Math.Min(felder[i] == _proxyPort ? S(110) : S(260), Math.Max(S(110), w - S(220)));
                py += felder[i].Height + S(10);
            }
            return py + S(10);
        }

        private int KarteKonten(int w)
        {
            _btnAddAccount.Location = new Point(w - S(20) - _btnAddAccount.Width, S(12));
            int ry = S(52);
            foreach (var row in _accountRows)
            {
                row.SetBounds(S(12), ry, w - S(24), S(44));
                ry += S(44);
            }
            return ry + S(14);
        }

        private int KarteFenster(int w)
        {
            return LayoutRows(_cardWindow, w, S(46)) + S(10);
        }

        private int KarteUpdates(int w)
        {
            return LayoutRows(_cardUpdates, w, S(46)) + S(10);
        }

        private int KarteDaten(int w)
        {
            // Stand der Daten, darunter die Aktionen als Zeilen
            _dataInfo.SetBounds(S(20), S(46), w - S(40), S(52));
            return LayoutRows(_cardData, w, _dataInfo.Bottom + S(4)) + S(10);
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

        /// <summary>
        /// Fenstergröße, „maximiert“ und Bildschirm aus der Registrierung (nur dieser Benutzer und dieser PC) übernehmen
        /// und mittig zeigen. Größe skalierungsunabhängig, auf Arbeitsbereich und Mindestgröße begrenzt; die Breite gibt
        /// es erst ab 1.51 (fehlt sie, bleibt die Standardbreite).
        /// </summary>
        private void FensterLaden()
        {
            Screen screen = null;
            int hoehe = 0, breite = 0;
            bool maximiert = false;
            try
            {
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(FensterSchluessel))
                {
                    if (key != null)
                    {
                        object layout = key.GetValue("Layout"), h = key.GetValue("Hoehe"), b = key.GetValue("Breite"), m = key.GetValue("Maximiert");
                        if (layout is int && (int)layout == LayoutVersion)
                        {
                            if (h is int) hoehe = (int)h;
                            if (b is int) breite = (int)b;
                            maximiert = m is int && (int)m == 1;
                        }
                        string name = key.GetValue("Bildschirm") as string;
                        if (!string.IsNullOrEmpty(name)) screen = Screen.AllScreens.FirstOrDefault(s => s.DeviceName == name);
                    }
                }
            }
            catch { }
            if (screen == null) screen = Screen.FromPoint(Cursor.Position);
            var wa = screen.WorkingArea;
            int zielH = hoehe > 0 ? S(hoehe) + _rahmen : Height;
            int zielB = breite > 0 ? S(breite) + (Width - ClientSize.Width) : Width;
            Height = Math.Max(MinimumSize.Height, Math.Min(wa.Height, zielH));
            Width = Math.Max(MinimumSize.Width, Math.Min(wa.Width, zielB));
            Location = new Point(wa.X + Math.Max(0, (wa.Width - Width) / 2), wa.Y + Math.Max(0, (wa.Height - Height) / 2));
            if (maximiert) WindowState = FormWindowState.Maximized;
        }

        private void FensterGeaendert()
        {
            if (!_sizeReady || Demo.Active) return;
            _sizeTimer.Stop();
            _sizeTimer.Start();
        }

        /// <summary>Größe ohne Hinweisleiste und skalierungsunabhängig merken, dazu „maximiert“ und den Bildschirm (Gerätename).</summary>
        private void FensterSpeichern()
        {
            if (!_sizeReady || Demo.Active || !IsHandleCreated || WindowState == FormWindowState.Minimized) return;
            try
            {
                var b = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
                int innen = b.Height - _rahmen - _barGrow;
                int innenB = b.Width - (Width - ClientSize.Width);
                if (innen <= 0 || innenB <= 0) return;
                using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(FensterSchluessel))
                {
                    key.SetValue("Layout", LayoutVersion, Microsoft.Win32.RegistryValueKind.DWord);
                    key.SetValue("Hoehe", (int)Math.Round(innen / k), Microsoft.Win32.RegistryValueKind.DWord);
                    key.SetValue("Breite", (int)Math.Round(innenB / k), Microsoft.Win32.RegistryValueKind.DWord);
                    key.SetValue("Maximiert", WindowState == FormWindowState.Maximized ? 1 : 0, Microsoft.Win32.RegistryValueKind.DWord);
                    key.SetValue("Bildschirm", Screen.FromRectangle(b).DeviceName, Microsoft.Win32.RegistryValueKind.String);
                }
            }
            catch { }
        }

        /// <summary>"Standardgröße wiederherstellen": Größe wie beim ersten Start, mittig auf dem aktuellen Bildschirm.</summary>
        private void Standardgroesse()
        {
            if (WindowState != FormWindowState.Normal) WindowState = FormWindowState.Normal;
            var wa = Screen.FromControl(this).WorkingArea;
            int innen = Math.Min(S(900), wa.Height - S(80)) + _barGrow;
            Width = Math.Min(wa.Width, _standardBreite);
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
                case DienstZustand.Laeuft: zustandText = L.T("Dienst läuft"); glyph = MenuHelper.Completed; farbe = Ui.Green; break;
                case DienstZustand.Gestoppt: zustandText = L.T("Dienst ist beendet"); glyph = MenuHelper.Warning; farbe = Ui.Red; break;
                case DienstZustand.Startet: zustandText = L.T("Dienst startet …"); glyph = MenuHelper.Sync; farbe = Ui.Muted; break;
                case DienstZustand.Stoppt: zustandText = L.T("Dienst wird beendet …"); glyph = MenuHelper.Sync; farbe = Ui.Muted; break;
                case DienstZustand.NichtEingerichtet:
                    zustandText = test ? L.T("Läuft testweise (ohne Dienst)") : L.T("Dienst ist nicht eingerichtet");
                    glyph = test ? MenuHelper.Completed : MenuHelper.Info;
                    farbe = test ? Ui.Yellow : Ui.Muted;
                    break;
                default: zustandText = L.T("Zustand unbekannt"); glyph = MenuHelper.Warning; farbe = Ui.Muted; break;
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
                        ? L.T("Der Webserver läuft nur, solange dieses Fenster offen ist.")
                        : L.T("Zum dauerhaften Betrieb den Dienst einrichten: Er startet mit Windows, auch ohne angemeldeten Benutzer.");
                else if (neuer)
                    detail = L.F("Eingerichtet ist Version {0} – dieses Fenster hat Version {1}.", Ui.ShortVersion(DienstSteuerung.InstallierteVersion()), Ui.DisplayVersion);
                else
                    detail = L.F("Startet automatisch mit Windows · Version {0} · {1}", Ui.ShortVersion(DienstSteuerung.InstallierteVersion()), DienstSteuerung.ProgrammOrdner);
                _serviceDetail.Text = detail;
                _tip.SetToolTip(_serviceDetail, detail);
                _serviceDetail.Height = S(22);

                bool eingerichtet = z != DienstZustand.NichtEingerichtet && z != DienstZustand.Unbekannt;
                Zeigen(_btnInstall, z == DienstZustand.NichtEingerichtet);
                Zeigen(_btnTest, z == DienstZustand.NichtEingerichtet);
                _btnTest.Text = test ? L.T("Test beenden") : L.T("Testweise starten");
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
            Meldung(waehrend, InfoKind.Info);
            Cursor = Cursors.WaitCursor;
            Application.DoEvents();
            try
            {
                aktion();
                Meldung(danach, InfoKind.Success);
            }
            catch (Exception ex)
            {
                Speicher.Fehler(waehrend, ex);
                Meldung(ex.Message.Split('\n')[0].Trim(), InfoKind.Error);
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
                Meldung(L.T("Testbetrieb beendet."), InfoKind.Success);
            }
            else
            {
                try
                {
                    _test = new WebServer();
                    _test.Starten();
                    if (_test.HttpsFehler != null) Meldung(L.F("HTTPS geht nicht, die Weboberfläche ist gesperrt: {0}", _test.HttpsFehler), InfoKind.Error);
                    else Meldung(L.F("Webserver läuft testweise: {0}", Adresse()), InfoKind.Success);
                }
                catch (Exception ex)
                {
                    _test = null;
                    Meldung(ex.Message, InfoKind.Error);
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
            _httpErlaubt.Checked = _gespeichert.httpErlaubt == true;
            HttpsFelderSchalten();
            _sprache = L.ParseSetting(_gespeichert.sprache);
            _spracheKnopf.Text = SpracheText(_sprache);
            _updAuto.Checked = _gespeichert.updateAuto != false;
            _updInstall.Checked = _gespeichert.updateAutoInstall == true;
            _updInstall.Enabled = _updAuto.Checked;
            ProxyFelderSchalten();
            _error.Clear();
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
            return _gespeichert != null && _sprache != L.ParseSetting(_gespeichert.sprache);
        }

        /// <summary>Text im Auswahlfeld: "Automatisch (Deutsch)" mit der erkannten Sprache bzw. der Name der Sprache.</summary>
        private static string SpracheText(string einstellung)
        {
            var l = L.Find(einstellung);
            return l == null ? L.F("Automatisch ({0})", L.AutoLanguage.Name) : l.Name;
        }

        private void SpracheMenue()
        {
            var mb = new ModernMenuBuilder(this);
            var menu = mb.CreateMenu();
            // „Automatisch (…)“ ganz oben, danach die vorhandenen Sprachen in der festen Reihenfolge mit eigenem Namen
            var optionen = new List<string> { L.AutoSetting };
            foreach (var l in L.Languages) optionen.Add(l.Code);
            foreach (var option in optionen)
            {
                var wahl = option;
                var item = mb.Item(SpracheText(wahl), '\0', () =>
                {
                    _sprache = wahl;
                    _spracheKnopf.Text = SpracheText(wahl);
                    _error.Clear();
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
            return (modus == Https.ModusEigen ? L.T("Eigenes Zertifikat") : modus == Https.ModusSpeicher ? L.T("Zertifikat aus dem Computerspeicher") : L.T("Aus (nur HTTP)"));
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
                    _error.Clear();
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
                var leer = mb.Item(L.T("Kein passendes Zertifikat im Computerspeicher (gültig, mit privatem Schlüssel, für Serverauthentifizierung)."), '\0', () => { });
                leer.Enabled = false;
                menu.Items.Add(leer);
            }
            foreach (var c in liste)
            {
                string fingerabdruck = c.Thumbprint;
                var item = mb.Item(Https.Beschreibung(c), '\0', () =>
                {
                    _httpsZertifikat = fingerabdruck;
                    _error.Clear();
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
            _httpErlaubt.Enabled = !an; // mit HTTPS ohne Bedeutung (HTTP leitet um)
            _zertKnopf.Enabled = _httpsModus == Https.ModusSpeicher;
            _zertExport.Enabled = an && !Demo.Active && (_httpsModus == Https.ModusEigen || c != null);
            string knopf, text;
            if (!an)
            {
                knopf = L.T("Zertifikat wählen");
                text = L.T("Nur mit HTTPS.");
            }
            else if (c != null)
            {
                knopf = Https.Name(c);
                text = Https.Beschreibung(c);
            }
            else if (_httpsModus == Https.ModusEigen)
            {
                var namen = Https.Namen();
                knopf = namen.Count > 0 ? namen[0] : L.T("Eigenes Zertifikat");
                text = L.F("Wird beim Speichern erzeugt: 10 Jahre gültig, für {0}.", string.Join(", ", namen.ToArray()));
            }
            else
            {
                knopf = L.T("Zertifikat wählen");
                text = (_httpsZertifikat.Length > 0 ? L.T("Das gewählte Zertifikat ist nicht mehr im Computerspeicher oder nicht mehr gültig.") : Https.Auswahl().Count == 0 ? L.T("Kein passendes Zertifikat im Computerspeicher (gültig, mit privatem Schlüssel, für Serverauthentifizierung).") : L.T("Zertifikat aus „Eigene Zertifikate“ des Computers wählen. Verlängert die Zertifizierungsstelle es, übernimmt der Dienst das neue automatisch."));
            }
            _zertKnopf.Text = knopf;
            _zertZeile.Desc.Text = text;
            if (IsHandleCreated) Anordnen();
        }

        private bool HttpsGeaendert()
        {
            if (_gespeichert == null) return false;
            if (_httpsModus != _gespeichert.httpsModus) return true;
            if (_httpsModus.Length == 0) return _httpErlaubt.Checked != (_gespeichert.httpErlaubt == true);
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
                if (c == null) { Meldung(L.T("Bitte ein Zertifikat für HTTPS wählen."), InfoKind.Error); return; }
                HttpsFelderSchalten();
                using (var dlg = new SaveFileDialog
                {
                    Title = L.T("Zertifikat exportieren"),
                    Filter = L.T("Zertifikat (*.cer)|*.cer"),
                    FileName = Rx.Replace(Https.Name(c), "[^A-Za-z0-9._-]", "_") + ".cer",
                    OverwritePrompt = true
                })
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    Speicher.DateiErsetzen(dlg.FileName, c.Export(System.Security.Cryptography.X509Certificates.X509ContentType.Cert), 1024 * 1024);
                    Speicher.Protokoll("HTTPS: Zertifikat exportiert (" + Https.Name(c) + ")");
                    Meldung(L.F("Zertifikat gespeichert: {0}", dlg.FileName), InfoKind.Success);
                }
            }
            catch (Exception ex)
            {
                Speicher.Fehler("Zertifikat exportieren", ex);
                Meldung(ex.Message.Split('\n')[0].Trim(), InfoKind.Error);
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
                _error.SetMessage(L.T("Bitte einen Port zwischen 1 und 65535 eingeben."), InfoKind.Error);
                return;
            }
            bool proxyAn = _proxyAn.Checked;
            int proxyPort;
            var ips = IpListe(_proxyIps.Text);
            string kopfUpn = _kopfUpn.Text.Trim(), kopfName = _kopfName.Text.Trim();
            if (!int.TryParse(_proxyPort.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out proxyPort) || proxyPort < 1 || proxyPort > 65535)
            {
                if (proxyAn) { _error.SetMessage(L.T("Bitte für den Anwendungsproxy einen Port zwischen 1 und 65535 eingeben."), InfoKind.Error); return; }
                proxyPort = _gespeichert.proxyPort;
            }
            if (proxyAn)
            {
                if (proxyPort == port) { _error.SetMessage(L.F("Der Anwendungsproxy braucht einen eigenen Port (nicht {0}).", port), InfoKind.Error); return; }
                if (ips.Count == 0) { _error.SetMessage(L.T("Bitte die IP-Adresse des Connectors eintragen."), InfoKind.Error); return; }
                foreach (string ip in ips)
                {
                    System.Net.IPAddress a;
                    if (!System.Net.IPAddress.TryParse(ip, out a)) { _error.SetMessage(L.F("„{0}“ ist keine gültige IP-Adresse.", ip), InfoKind.Error); return; }
                }
                foreach (string kz in new[] { kopfUpn, kopfName })
                    if (!Rx.IsMatch(kz, "^[A-Za-z][A-Za-z0-9-]{1,59}$"))
                    {
                        _error.SetMessage(L.F("Ungültiger Name einer Kopfzeile: „{0}“ (nur Buchstaben, Ziffern und Bindestrich).", kz), InfoKind.Error);
                        return;
                    }
            }
            string httpsModus = _httpsModus, httpsZertifikat = _httpsZertifikat ?? "";
            bool httpsAn = httpsModus.Length > 0;
            int httpsPort;
            if (!int.TryParse(_httpsPort.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out httpsPort) || httpsPort < 1 || httpsPort > 65535)
            {
                if (httpsAn) { _error.SetMessage(L.T("Bitte für HTTPS einen Port zwischen 1 und 65535 eingeben."), InfoKind.Error); return; }
                httpsPort = _gespeichert.httpsPort;
            }
            bool httpErlaubt = _httpErlaubt.Checked;
            if (!httpsAn && !httpErlaubt)
            {
                _error.SetMessage(L.T("Bitte HTTPS einrichten oder „Unverschlüsselt im Heimnetz erlauben“ einschalten."), InfoKind.Error);
                return;
            }
            if (httpsAn)
            {
                if (httpsPort == port) { _error.SetMessage(L.F("HTTPS braucht einen eigenen Port (nicht {0}).", port), InfoKind.Error); return; }
                if (proxyAn && httpsPort == proxyPort) { _error.SetMessage(L.F("HTTPS braucht einen eigenen Port (nicht {0}).", proxyPort), InfoKind.Error); return; }
                if (httpsModus == Https.ModusSpeicher && httpsZertifikat.Length == 0) { _error.SetMessage(L.T("Bitte ein Zertifikat für HTTPS wählen."), InfoKind.Error); return; }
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
                _error.SetMessage(L.F("Port {0} ist belegt.", port), InfoKind.Error);
                return;
            }
            bool proxyPortNeu = proxyAn && (_gespeichert.proxyAn != true || proxyPort != _gespeichert.proxyPort);
            if (proxyPortNeu && PortBelegt(proxyPort))
            {
                _error.SetMessage(L.F("Port {0} ist belegt.", proxyPort), InfoKind.Error);
                return;
            }
            bool httpsPortNeu = httpsAn && (!Https.An(_gespeichert) || httpsPort != _gespeichert.httpsPort);
            if (httpsPortNeu && PortBelegt(httpsPort))
            {
                _error.SetMessage(L.F("Port {0} ist belegt.", httpsPort), InfoKind.Error);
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
                    e.httpErlaubt = httpErlaubt;
                    e.proxyAn = proxyAn;
                    e.proxyPort = proxyPort;
                    e.proxyIps = ips;
                    if (kopfUpn.Length > 0) e.proxyKopfUpn = kopfUpn;
                    if (kopfName.Length > 0) e.proxyKopfName = kopfName;
                    e.sprache = sprache;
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
                if (spracheGeaendert) Speicher.Protokoll("Sprache geändert auf " + (L.Find(sprache) == null ? "Automatisch" : L.Find(sprache).Name));
                if (port != _gespeicherterPort) Speicher.Protokoll("Port geändert auf " + port);
                if (httpsGeaendert)
                    Speicher.Protokoll("HTTPS " + (!httpsAn ? "aus" : "an (" + (httpsModus == Https.ModusEigen ? "eigenes Zertifikat" : "Zertifikat " + httpsZertifikat) +
                        "), Port " + httpsPort));
                if (proxyGeaendert)
                    Speicher.Protokoll("Zugriff von außen (Anwendungsproxy) " + (proxyAn ? "an: Port " + proxyPort + ", Connector " + string.Join(", ", ips.ToArray()) : "aus"));
                EinstellungenLaden();
                // neue Sprache: Fenster gleich neu aufbauen (nicht, solange der Webserver testweise im Fenster läuft)
                bool fensterSprache = spracheGeaendert && L.Resolve(sprache) != L.Current;
                bool testLaeuft = _test != null && _test.Laeuft;
                // Ergebnis des Speicherns links neben den Knöpfen
                _error.SetMessage(!spracheGeaendert && !serverGeaendert ? L.T("Einstellungen gespeichert.")
                    : !spracheGeaendert ? L.F("Gespeichert. Weboberfläche: {0}", Adresse())
                    : fensterSprache && testLaeuft ? L.T("Gespeichert. Das Verwaltungsfenster wechselt die Sprache beim nächsten Öffnen, die Weboberfläche beim nächsten Laden der Seite.") : L.T("Gespeichert. Die Weboberfläche zeigt die neue Sprache beim nächsten Laden der Seite."), InfoKind.Success);
                if (fensterSprache && !testLaeuft)
                {
                    Neuaufbau = true;
                    BeginInvoke(new Action(Close));
                }
            }
            catch (Exception ex)
            {
                Speicher.Fehler("Port speichern", ex);
                _error.SetMessage(ex.Message.Split('\n')[0].Trim(), InfoKind.Error);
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
                    Text = L.T("Noch kein Konto. Admins melden sich in der Weboberfläche oben rechts mit „Anmelden“ an und können dann Themen bearbeiten, erledigen und löschen, Stammdaten pflegen und das Kundenlogo austauschen."),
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
                var text = new Label { Text = name, AutoSize = false, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, Location = new Point(S(36), S(10)), Font = new Font("Segoe UI Semibold", 9.5f), ForeColor = Ui.Text, BackColor = Ui.Card, UseMnemonic = false };
                text.Height = text.PreferredHeight + S(4);
                int nameBreite = text.PreferredWidth;
                string seit = Datum(konto.erstellt);
                var info = new Label { Text = seit.Length > 0 ? L.F("angelegt am {0}", seit) : "", AutoSize = true, ForeColor = Ui.Muted, BackColor = Ui.Card, UseMnemonic = false };
                string pwText = L.T("Kennwort ändern");
                var pw = new ModernButton(pwText, MenuHelper.Lock, false, k) { Art = KnopfArt.Zeile };
                pw.UpdateSize();
                int pwVoll = pw.Width;
                var del = new ModernButton("", MenuHelper.Delete, false, k) { Art = KnopfArt.Symbol };
                del.UpdateSize();
                _tip.SetToolTip(del, L.T("Konto löschen"));
                pw.Click += (s, e) => KontoBearbeiten(name);
                del.Click += (s, e) =>
                {
                    if (MessageBox.Show(this, L.F("Angemeldete Sitzungen dieses Kontos enden sofort.\r\n\r\nKonto „{0}“ löschen?", name), Ui.AppName,
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                    Speicher.KontoLoeschen(name);
                    Speicher.Protokoll("Konto gelöscht: " + name);
                    KontenAnzeigen();
                    Anordnen();
                    Meldung(L.F("Konto „{0}“ gelöscht.", name), InfoKind.Success);
                };
                row.Controls.Add(glyph);
                row.Controls.Add(text);
                row.Controls.Add(info);
                row.Controls.Add(pw);
                row.Controls.Add(del);
                // Mindestbreite für den Namen („Listen in Karten“, Referenz Wake on LAN 1.141): reicht der Platz nicht,
                // zuerst „Kennwort ändern“ nur als Symbol (Text im Tooltip), dann „angelegt am …“ weglassen, zuletzt den
                // Namen mit „…“ kürzen
                row.Layout += (s, e) =>
                {
                    int minName = S(120);
                    del.Location = new Point(row.Width - del.Width - S(8), (row.Height - del.Height) / 2);
                    bool nurSymbol = text.Left + minName + S(12) + pwVoll + S(8) + del.Width + S(8) > row.Width;
                    string soll = nurSymbol ? "" : pwText;
                    if (pw.Text != soll)
                    {
                        pw.Text = soll;
                        pw.UpdateSize();
                        _tip.SetToolTip(pw, nurSymbol ? pwText : null);
                    }
                    pw.Location = new Point(del.Left - S(8) - pw.Width, (row.Height - pw.Height) / 2);
                    int platz = Math.Max(S(20), pw.Left - S(12) - text.Left);
                    text.Width = Math.Min(nameBreite, platz);
                    info.Location = new Point(text.Right + S(12), text.Top + (text.Height - info.Height) / 2);
                    info.Visible = info.Text.Length > 0 && info.Right <= pw.Left - S(12);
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
                return L.Date(d);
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
                Meldung(L.F(name == null ? "Konto „{0}“ angelegt." : "Kennwort für „{0}“ geändert. Angemeldete Sitzungen dieses Kontos enden.", d.KontoName), InfoKind.Success);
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
                text = L.F("{0} offene und {1} erledigte Themen · {2} Standorte · {3} Termine", zahlen[0], zahlen[1], zahlen[2], zahlen[3]) + "\r\n" + Speicher.AnzeigeOrdner;
            }
            catch (Exception ex)
            {
                text = L.F("daten.json konnte nicht gelesen werden: {0}", ex.Message);
            }
            _dataInfo.Text = text;
            _tip.SetToolTip(_dataInfo, Speicher.AnzeigeOrdner);
        }

        private void Importieren()
        {
            using (var dlg = new OpenFileDialog
            {
                Title = L.T("Daten übernehmen"),
                Filter = L.T("Excel-Liste oder Daten (*.xlsx;*.xlsm;*.json)|*.xlsx;*.xlsm;*.json|Excel-Liste (*.xlsx;*.xlsm)|*.xlsx;*.xlsm|Daten aus dem Entwurf (*.json)|*.json|Alle Dateien (*.*)|*.*"),
                CheckFileExists = true
            })
            {
                // Startordner: der zuletzt benutzte (merkt sich Windows), sonst "Dokumente"
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                string ext = Path.GetExtension(dlg.FileName).ToLowerInvariant();
                bool excel = ext == ".xlsx" || ext == ".xlsm";
                string frage = excel
                    ? L.F("Themen und Stammdaten aus der Excel-Liste „{0}“ werden hinzugefügt. Themen, die es schon gibt, werden übersprungen. Der bisherige Stand wird vorher im Ordner Backup gesichert.\r\n\r\nJetzt übernehmen?", Path.GetFileName(dlg.FileName))
                    : L.F("Die Themen und Stammdaten aus „{0}“ ersetzen den bisherigen Stand. Er wird vorher im Ordner Backup gesichert.\r\n\r\nJetzt übernehmen?", Path.GetFileName(dlg.FileName));
                if (MessageBox.Show(this, frage, Ui.AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                    excel ? MessageBoxDefaultButton.Button1 : MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                try
                {
                    Cursor = Cursors.WaitCursor;
                    if (excel)
                    {
                        var erg = ExcelImport.Importieren(dlg.FileName);
                        DatenAnzeigen();
                        string text = L.F("{0} Themen übernommen", erg.Neu) + (erg.Vorhanden > 0 ? L.F(", {0} waren schon vorhanden", erg.Vorhanden) : "") +
                            L.F(" · neu: {0} Standorte, {1} Benutzer, {2} Termine.", erg.Standorte, erg.Benutzer, erg.Termine);
                        Meldung(text, InfoKind.Success);
                        if (erg.DatumGeschaetzt > 0)
                            MessageBox.Show(this, text + "\r\n\r\n" + L.F("Hinweis: Bei {0} von {1} erledigten Themen stand in der Excel-Liste kein festes Erledigt-Datum, sondern die Formel HEUTE(). Dort wurde ersatzweise der Wunschtermin als Erledigt-Datum eingetragen.", erg.DatumGeschaetzt, erg.Erledigt),
                                Ui.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        int n = Speicher.Importieren(dlg.FileName);
                        DatenAnzeigen();
                        Meldung(L.F("{0} Themen übernommen.", n), InfoKind.Success);
                    }
                }
                catch (Exception ex)
                {
                    Speicher.Fehler("Daten übernehmen", ex);
                    Meldung(L.F("Übernehmen fehlgeschlagen: {0}", ex.Message), InfoKind.Error);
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
                        Meldung(L.F("Update auf Version {0} installiert.", Ui.ShortVersion(v)), InfoKind.Success);
                        Speicher.Protokoll("Update auf Version " + v + " installiert");
                        break;
                    case UpdateResult.Restored:
                        Meldung(L.T("Vorherige Version wiederhergestellt."), InfoKind.Success);
                        Speicher.Protokoll("Nicht abgeschlossenes Update: vorherige Version wiederhergestellt");
                        break;
                    // Dateien fertig, aber der Dienst lief danach nicht an: nie als Erfolg melden (Meldung ohne Technik)
                    case UpdateResult.ServiceInstalled:
                        Meldung(L.F("Update auf Version {0} installiert, aber der Dienst läuft nicht. Bitte den Dienst starten; Einzelheiten stehen im Fehlerprotokoll.", Ui.ShortVersion(v)), InfoKind.Error);
                        Speicher.Fehler("Update installiert, Dienst läuft nicht: " + result, null);
                        break;
                    case UpdateResult.ServiceRestored:
                        Meldung(L.T("Vorherige Version wiederhergestellt, aber der Dienst läuft nicht. Bitte den Dienst starten; Einzelheiten stehen im Fehlerprotokoll."), InfoKind.Error);
                        Speicher.Fehler("Wiederherstellung abgeschlossen, Dienst läuft nicht: " + result, null);
                        break;
                    case UpdateResult.ServiceOld:
                        Meldung(L.T("Update nicht installiert, und der Dienst läuft nicht. Bitte den Dienst starten; Einzelheiten stehen im Fehlerprotokoll."), InfoKind.Error);
                        Speicher.Fehler("Update nicht installiert, Dienst läuft nicht: " + result, null);
                        break;
                    case UpdateResult.Failed:
                        // Meldung ohne Technik und Pfade; Einzelheiten nur ins Fehlerprotokoll
                        Meldung(L.T("Update nicht installiert – die bisherige Version läuft weiter. Einzelheiten stehen im Fehlerprotokoll."), InfoKind.Error);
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
            string last = letzte == DateTime.MinValue ? "" : L.F("Zuletzt geprüft {0}", L.Date(letzte.ToLocalTime()));
            if (_update != null && _update.Problem != null && _autoError == null) // ohne gültige Signatur: nur die Release-Seite
                return new UpdateStatus(UpdateKind.Available, L.F("Version {0} verfügbar", Ui.ShortVersion(_update.Version)), _update.Problem) { More = _update.ProblemDetail };
            if (_update != null)
                return new UpdateStatus(UpdateKind.Available, L.F("Version {0} verfügbar", Ui.ShortVersion(_update.Version)), _autoError ?? last) { More = _autoErrorMore };
            // noch nichts Fertiges veröffentlicht: neutral melden, das ist kein Fehler
            if (_updateError == UpdateCheck.NoRelease) return new UpdateStatus(UpdateKind.Unknown, L.T("Nur Vorabversionen"), L.T("Noch keine fertige Version."));
            if (_updateError != null) return new UpdateStatus(UpdateKind.Failed, L.T("Prüfung nicht möglich"), _updateError) { More = _updateErrorMore };
            // automatische Prüfung aus: das sagt die zweite Zeile, das Datum der letzten Prüfung steht im Tooltip
            bool aus = !UpdatePruefung.Auto;
            if (letzte == DateTime.MinValue) return new UpdateStatus(UpdateKind.Unknown, L.T("Noch nicht geprüft"), aus ? L.T("Automatische Prüfung aus") : "");
            return new UpdateStatus(UpdateKind.Current, L.T("Aktuell"), aus ? L.T("Automatische Prüfung aus") : last) { Tip = aus ? last : null };
        }

        /// <summary>
        /// Neueste Version auf GitHub abfragen. Automatisch höchstens alle 20 Stunden und still (Fehler ohne Meldung);
        /// von Hand (bzw. wenn der Dienst schon eine neue Version gemeldet hat) sofort.
        /// </summary>
        private async Task<UpdateStatus> CheckForUpdates(bool manual, bool force)
        {
            if (Demo.Active) return UpdateState();
            if (_updateCheck != null)
            {
                // Es läuft schon eine Prüfung (meist die nach dem Start). Von Hand: darauf warten und ihr Ergebnis zeigen,
                // nicht den alten Stand (bis 1.56 stand dort „Aktuell“); auch ein Fehler erscheint dann
                if (!manual) return UpdateState();
                _updateManual = true;
                await _updateCheck;
                return UpdateState();
            }
            if (!force && !UpdatePruefung.Faellig()) return UpdateState();
            if (!manual && !UpdatePruefung.Auto) return UpdateState();
            _updateManual = manual;
            _updateCheck = RunUpdateCheck();
            try { await _updateCheck; }
            finally { _updateCheck = null; }
            return UpdateState();
        }

        /// <summary>Eine Prüfung ausführen und das Ergebnis übernehmen; wirft keine Ausnahme (UI-Thread).</summary>
        private async Task RunUpdateCheck()
        {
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
                if (_updateManual) // erscheint im Info-Fenster
                {
                    string error = ex.Message, more = ex.Data["Detail"] as string;
                    // unbekannter Fehler mit langem Text: nur "Details" mit dem Text unter "Prüfung nicht möglich"
                    if (more == null && error != null && error != UpdateCheck.NoRelease && error.Length > 36) { more = error; error = ""; }
                    _updateError = error ?? "";
                    _updateErrorMore = more;
                }
            }
        }

        private void ShowUpdateBar(bool show)
        {
            show = show && _update != null;
            if (show)
            {
                _updateBar.Hinweis(L.F("Neue Version {0} verfügbar – installiert ist {1}.", Ui.ShortVersion(_update.Version), Ui.DisplayVersion),
                    L.F("Neue Version {0}", Ui.ShortVersion(_update.Version)), L.F("Installiert ist {0}", Ui.DisplayVersion));
                string blocker = UpdateCheck.InstallBlocker();
                // nicht abgeschlossenes Update: der Knopf bietet die Wiederherstellung an
                bool offen = blocker == UpdateCheck.PendingText;
                _updateBar.Install.Enabled = offen || (blocker == null && !string.IsNullOrEmpty(_update.ZipUrl));
                _tip.SetToolTip(_updateBar.Install, offen ? L.F("{0} Ein Klick stellt die vorherige Version wieder her.", blocker) : blocker ?? (_update.Problem != null ? _update.Problem + " " + _update.ProblemDetail :
                    string.IsNullOrEmpty(_update.ZipUrl) ? L.T("Im Release ist keine passende ZIP-Datei.") :
                    L.T("ZIP herunterladen, Verwaltungsfenster und Dienst kurz beenden, Programm und Liesmich ersetzen, alles neu starten.\r\nThemen, Einstellungen und Konten bleiben erhalten.")));
                _tip.SetToolTip(_updateBar, string.IsNullOrEmpty(_update.Notes) ? L.T("Die Änderungen stehen auf der Release-Seite.") : L.F("Änderungen:\r\n{0}", _update.Notes));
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
            string text = L.F(dienst ? "{0} wird auf Version {1} aktualisiert. Dazu werden das Verwaltungsfenster und der Dienst kurz beendet – die Weboberfläche ist für einige Sekunden nicht erreichbar. Themen, Einstellungen und Konten bleiben erhalten.\r\n\r\nJetzt aktualisieren?" : "{0} wird auf Version {1} aktualisiert. Dazu wird das Verwaltungsfenster kurz beendet. Themen, Einstellungen und Konten bleiben erhalten.\r\n\r\nJetzt aktualisieren?", Ui.AppName, Ui.ShortVersion(info.Version));
            if (!silent && MessageBox.Show(this, text, Ui.AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            _installing = true;
            _autoError = null;
            _autoErrorMore = null;
            foreach (var b in new[] { _updateBar.Install, _updateBar.Page, _updateBar.Later }) b.Enabled = false;
            string barText = _updateBar.Text;
            try
            {
                _updateBar.Text = L.F("Lade Version {0} …", Ui.ShortVersion(info.Version));
                await UpdateCheck.Install(info, percent => BeginInvoke(new Action(() => _updateBar.Text = L.F("Lade Version {0} … {1} %", Ui.ShortVersion(info.Version), percent))));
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

        /// <summary>Statuszeile über dem Footer; Erfolg verschwindet nach 5 s, Hinweise, Warnungen und Fehler bleiben.</summary>
        private void Meldung(string text, InfoKind art)
        {
            _message.SetMessage(text, art);
        }
    }

    /// <summary>Konto anlegen bzw. Kennwort ändern (Speichern/Abbrechen, Fehler in der Zeile links neben den Knöpfen).</summary>
    internal sealed class KontoDialog : FixedForm
    {
        private readonly float k;
        private readonly string _name;
        private readonly ModernTextBox _boxName, _pw1, _pw2;
        private readonly InfoBar _error;

        public string KontoName { get; private set; }

        public KontoDialog(string name, float scale)
        {
            k = scale;
            _name = name;
            Text = name == null ? L.T("Admin-Konto hinzufügen") : L.T("Kennwort ändern");
            Icon = Ui.WindowIcon();
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Ui.Back;
            Font = new Font("Segoe UI", 9.5f);
            int W = S(460);

            var card = new CardPanel(k) { Location = new Point(S(20), S(20)), Size = new Size(W - S(40), S(200)) };
            int y = S(18), lx = S(20), fx = S(160), fw = W - S(40) - fx - S(20);
            _boxName = Feld(card, L.T("Name"), lx, fx, fw, ref y, false);
            _pw1 = Feld(card, L.T("Kennwort"), lx, fx, fw, ref y, true);
            _pw2 = Feld(card, L.T("Wiederholen", "Kennwort"), lx, fx, fw, ref y, true);
            var hint = new Label
            {
                Text = L.T("Mindestens 8 Zeichen. Gespeichert wird nur ein Prüfwert, nicht das Kennwort."),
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
            var save = new ModernButton(L.T("Speichern"), MenuHelper.Save, true, k);
            var cancel = new ModernButton(L.T("Abbrechen"), '\0', false, k) { DialogResult = DialogResult.Cancel };
            ModernButton.SameWidth(cancel, save);
            // wie im Hauptfenster: „Abbrechen“ links, „Speichern“ (Primärknopf) ganz rechts, davor die Infozeile
            save.Location = new Point(W - S(20) - save.Width, by);
            cancel.Location = new Point(save.Left - S(10) - cancel.Width, by);
            _error = new InfoBar(k);
            _error.SetBounds(S(20), by, cancel.Left - S(32), save.Height);
            save.Click += (s, e) => Speichern();
            Controls.Add(_error);
            Controls.Add(save);
            Controls.Add(cancel);
            AcceptButton = save;
            CancelButton = cancel;
            foreach (var b in new[] { _boxName, _pw1, _pw2 }) b.Box.TextChanged += (s, e) => _error.Clear();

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
            if (fehler == null && _pw1.Text != _pw2.Text) fehler = L.T("Die Kennwörter stimmen nicht überein.");
            if (fehler == null && _name == null && Speicher.EinstellungenLesen().konten.Any(x => string.Equals(x.name, name, StringComparison.OrdinalIgnoreCase)))
                fehler = L.T("Ein Konto mit diesem Namen gibt es schon.");
            if (fehler != null)
            {
                _error.SetMessage(fehler, InfoKind.Error);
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
                _error.SetMessage(ex.Message, InfoKind.Error);
            }
        }
    }
}