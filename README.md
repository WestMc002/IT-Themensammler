# IT-Themensammler

**Deutsch** · [English](README.en.md)

<table>
  <tr>
    <td><img src="Screenshots/hell.png" alt="Themen, hell"></td>
    <td><img src="Screenshots/dunkel.png" alt="Themen, dunkel"></td>
  </tr>
  <tr>
    <td align="center">Hell</td>
    <td align="center">Dunkel</td>
  </tr>
</table>

<details>
<summary>Weitere Screenshots</summary>

<table>
  <tr>
    <td><img src="Screenshots/anmeldung-hell.png" alt="Anmeldung, hell"></td>
    <td><img src="Screenshots/anmeldung-dunkel.png" alt="Anmeldung, dunkel"></td>
  </tr>
  <tr>
    <td align="center">Anmeldung</td>
    <td align="center">Anmeldung</td>
  </tr>
</table>

<table>
  <tr>
    <td><img src="Screenshots/bericht-hell.png" alt="Tagesbericht, hell"></td>
    <td><img src="Screenshots/bericht-dunkel.png" alt="Tagesbericht, dunkel"></td>
  </tr>
  <tr>
    <td align="center">Tagesbericht</td>
    <td align="center">Tagesbericht</td>
  </tr>
</table>

<table>
  <tr>
    <td><img src="Screenshots/verwaltung-hell.png" alt="Verwaltung, hell"></td>
    <td><img src="Screenshots/verwaltung-dunkel.png" alt="Verwaltung, dunkel"></td>
  </tr>
  <tr>
    <td align="center">Verwaltung</td>
    <td align="center">Verwaltung</td>
  </tr>
</table>

<table>
  <tr>
    <td><img src="Screenshots/verwaltungsfenster-hell.png" alt="Verwaltungsfenster, hell"></td>
    <td><img src="Screenshots/verwaltungsfenster-dunkel.png" alt="Verwaltungsfenster, dunkel"></td>
  </tr>
  <tr>
    <td align="center">Verwaltungsfenster</td>
    <td align="center">Verwaltungsfenster</td>
  </tr>
</table>

<table>
  <tr>
    <td><img src="Screenshots/info-hell.png" alt="Info, hell"></td>
    <td><img src="Screenshots/info-dunkel.png" alt="Info, dunkel"></td>
  </tr>
  <tr>
    <td align="center">Info</td>
    <td align="center">Info</td>
  </tr>
</table>

Die Screenshots zeigen erfundene Beispieldaten und die deutsche Oberfläche. Sie entstehen automatisch beim Erstellen (`"IT-Themensammler.exe" --screenshots`).
</details>

Autor: Günther Schoder · [www.westmc002.de](https://www.westmc002.de)

Sammelt die IT-Themen der Mitarbeiter bis zum nächsten Vor-Ort-Termin des IT-Dienstleisters – statt Zetteln, E-Mails und einer Excel-Liste.
Ein Windows-Dienst mit eingebautem Webserver: Die Mitarbeiter tragen ihre Themen im Browser ein, der Techniker arbeitet sie beim Termin ab und erstellt den Tagesbericht.
Weboberfläche und Verwaltungsfenster im Design von Windows 11 (hell und dunkel), auf Deutsch und Englisch.

## Funktionen

- **Themen eintragen** – Standort, Name, Wunschtermin und Beschreibung, ohne Anmeldung oder mit dem Windows-Konto; Standort und Name werden für das nächste Mal vorgeschlagen. Dringende Probleme verweisen auf E-Mail und Hotline des Dienstleisters
- **Eigene Themen** – Mitarbeiter bearbeiten und löschen ihre eigenen Themen, solange sie offen sind
- **Stand und Bild** – „In Arbeit“ oder Rückfrage an den Mitarbeiter mit Hinweis; Bild anhängen (Datei oder eingefügtes Bildschirmfoto), auf dem Server ohne Metadaten neu gespeichert
- **Erledigen und Tagesbericht** – Themen mit „Was wurde gemacht?“ abschließen; Zusammenfassung des Tages zum Drucken, als PDF, CSV oder Text
- **Standorte und Gruppen** – Auswahl nach Ort oder Art gruppiert, „Zuletzt verwendet“ oben; in der Verwaltung als Tafel mit Drag and Drop, Umbenennen und Zusammenführen (auch in den Themen)
- **Anmeldung** – Admins mit lokalem Konto (Kennwörter mit PBKDF2, Sperre nach Fehlversuchen); Mitarbeiter wahlweise still mit dem Domänenkonto (Kerberos/NTLM); von außen mit Microsoft 365 über den Entra-Anwendungsproxy (headerbasiertes einmaliges Anmelden)
- **Active Directory** – Benutzerliste aus gewählten OUs übernehmen und täglich abgleichen, mit Ausschlussregeln; Standort aus dem AD-Feld „Büro“ oder „Abteilung“ vorschlagen
- **Anpassbar je Kunde** – Überschrift, Kundenlogo (hell und dunkel), E-Mail und Hotline für dringende Probleme, ob Mitarbeiter erledigte Themen sehen, Löschfrist für erledigte Themen (löschen, auf Wunsch vorher als CSV archivieren)
- **Windows-Dienst** – startet mit Windows, Neustart bei Ausfall, Firewall-Regel; einrichten, aktualisieren und entfernen im Verwaltungsfenster
- **Überwachung** – `/api/status` für das Überwachungsprogramm, Einträge in der Ereignisanzeige, Protokoll und tägliche Sicherung der Daten
- **Updates** – sucht kurz nach jedem Start auf GitHub nach einer neuen Version; „Jetzt aktualisieren“ aktualisiert Programm und Dienst, auf Wunsch automatisch, sobald nichts los ist; installiert werden nur signierte Updates
- **Übernahme** – Themen und Stammdaten aus der bisherigen Excel-Liste
- **Sprachen** – Deutsch und Englisch, für Verwaltungsfenster und Weboberfläche (standardmäßig automatisch nach Windows bzw. Browser)

## Installation

1. `IT-Themensammler-<Version>.zip` aus den [Releases](https://github.com/WestMc002/IT-Themensammler/releases) herunterladen.
2. In einen eigenen Ordner entpacken und `IT-Themensammler.exe` starten (fragt nach Administratorrechten).
3. Im Verwaltungsfenster den Port prüfen, „Dienst einrichten“ klicken und ein Admin-Konto anlegen.
4. Die Adresse (z. B. `http://server:8080`) im Browser öffnen, als Admin anmelden und unter „Verwaltung“ Standorte, Benutzer und Termine anlegen.

Voraussetzungen: Windows 10/11 oder Windows Server mit .NET Framework 4.x.
Der Dienst kopiert sich nach `C:\Program Files\IT-Themensammler`; die Daten liegen unter `C:\ProgramData\IT-Themensammler` (nur für Administratoren und SYSTEM lesbar).
Einzelheiten zu Domänen-Anmeldung, Active Directory, Überwachung und Updates stehen in der `Liesmich.txt`.

## Selbst kompilieren

`Erstellen.bat` ausführen. Sie nutzt den C#-Compiler aus dem .NET Framework 4, der bei Windows dabei ist – ein Visual Studio ist nicht nötig.
Die Version wird dabei automatisch hochgezählt (angezeigt Haupt.Neben, z. B. 1.47; in der Dateiversion Haupt.Neben.Jahr.MonatTag), die bisherige EXE wird unter `Backup` gesichert; auf Nachfrage werden die Screenshots neu erstellt (dafür wird Microsoft Edge oder Google Chrome gebraucht).

## Projektaufbau

| Pfad | Inhalt |
|---|---|
| `Quellcode` | C#-Quelldateien (WinForms, Windows-Dienst, Webserver, .NET Framework 4), Texte auf Deutsch im Code mit englischer Tabelle (`L.cs`, `L.en.cs`) und `app.manifest` |
| `Resources` | Icon, GS-Logo, Beispieldaten `Demo.json` für die Screenshots und die Weboberfläche `Web`, in die EXE eingebettet |
| `Screenshots` | Bilder für diese Seite (Beispieldaten) |
| `Release` | signiertes Release-Paket: ZIP und Manifest mit der signierten SHA-256 |
| `Erstellen.bat` | Build-Skript |
| `Liesmich.txt` | Anleitung und Versionsgeschichte (Deutsch) |
| `Readme.txt` | Anleitung (Englisch) |

## Lizenz

GNU General Public License v3.0 oder später – [LICENSE](LICENSE).

© 2026 Günther Schoder

**Ausnahme:** Das GS-Logo (`Resources/GS-Logo.png`) ist von der GPL ausgenommen. Alle Rechte vorbehalten; es darf nur zusammen mit diesem Programm in unveränderter Form weitergegeben werden.

Windows, Active Directory, Microsoft 365 und Microsoft Entra sind Marken der Microsoft Corporation. Dieses Projekt ist nicht mit Microsoft verbunden und wird nicht von Microsoft unterstützt.