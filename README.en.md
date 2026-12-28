# IT-Themensammler

[Deutsch](README.md) · **English**

<table>
  <tr>
    <td><img src="Screenshots/hell.png" alt="Topics, light mode"></td>
    <td><img src="Screenshots/dunkel.png" alt="Topics, dark mode"></td>
  </tr>
  <tr>
    <td align="center">Light</td>
    <td align="center">Dark</td>
  </tr>
</table>

<details>
<summary>More screenshots</summary>

<table>
  <tr>
    <td><img src="Screenshots/anmeldung-hell.png" alt="Sign-in, light mode"></td>
    <td><img src="Screenshots/anmeldung-dunkel.png" alt="Sign-in, dark mode"></td>
  </tr>
  <tr>
    <td align="center">Sign-in</td>
    <td align="center">Sign-in</td>
  </tr>
</table>

<table>
  <tr>
    <td><img src="Screenshots/bericht-hell.png" alt="Daily report, light mode"></td>
    <td><img src="Screenshots/bericht-dunkel.png" alt="Daily report, dark mode"></td>
  </tr>
  <tr>
    <td align="center">Daily report</td>
    <td align="center">Daily report</td>
  </tr>
</table>

<table>
  <tr>
    <td><img src="Screenshots/verwaltung-hell.png" alt="Administration, light mode"></td>
    <td><img src="Screenshots/verwaltung-dunkel.png" alt="Administration, dark mode"></td>
  </tr>
  <tr>
    <td align="center">Administration</td>
    <td align="center">Administration</td>
  </tr>
</table>

<table>
  <tr>
    <td><img src="Screenshots/verwaltungsfenster-hell.png" alt="Admin window, light mode"></td>
    <td><img src="Screenshots/verwaltungsfenster-dunkel.png" alt="Admin window, dark mode"></td>
  </tr>
  <tr>
    <td align="center">Admin window</td>
    <td align="center">Admin window</td>
  </tr>
</table>

<table>
  <tr>
    <td><img src="Screenshots/info-hell.png" alt="About, light mode"></td>
    <td><img src="Screenshots/info-dunkel.png" alt="About, dark mode"></td>
  </tr>
  <tr>
    <td align="center">About</td>
    <td align="center">About</td>
  </tr>
</table>

The screenshots show made-up sample data and the German interface; the program also comes in English. They are created automatically when building (`"IT-Themensammler.exe" --screenshots`).
</details>

Author: Günther Schoder · [www.westmc002.de](https://www.westmc002.de)

Collects the IT topics of a customer's staff until the IT service provider's next on-site visit – instead of notes, e-mails and an Excel list.
A Windows service with a built-in web server: staff enter their topics in the browser, the technician works through them on site and creates the daily report.
Web interface and management window in Windows 11 style (light and dark).
The admin window and the web interface are available in German and English (automatic by default: Windows display language or browser language).

## Features

- **Enter topics** – location, name, preferred date and description, without sign-in or with the Windows account; location and name are suggested next time. Urgent problems point to the provider's e-mail and hotline
- **Own topics** – staff can edit and delete their own topics while they are open
- **Status and screenshot** – "in progress" or a question back to the employee with a note; attach a picture (file or pasted screenshot), re-encoded on the server without metadata
- **Complete and report** – close topics with "what was done"; daily summary for printing, as PDF, CSV or text
- **Locations and groups** – selection grouped by place or type, recently used on top; managed on a drag-and-drop board with rename and merge (topics included)
- **Sign-in** – admins with local accounts (PBKDF2 passwords, lockout after failed attempts); staff optionally signed in silently with their domain account (Kerberos/NTLM); from outside with Microsoft 365 via Microsoft Entra application proxy (header-based single sign-on)
- **Active Directory** – take the user list from selected OUs and synchronise it daily, with exclusion rules; suggest the location from the AD field "office" or "department"
- **Per customer** – heading, customer logo (light and dark), e-mail and hotline for urgent problems, whether staff see completed topics, retention period for completed topics (delete, optionally archive as CSV)
- **Windows service** – starts with Windows, restarts on failure, firewall rule; set up, update and remove in the management window
- **Monitoring** – `/api/status` for monitoring tools, Windows event log entries, log file and daily backup of the data
- **Updates** – checks GitHub for a new version shortly after every start; "Update now" updates program and service, optionally automatically when idle; only signed updates are installed
- **Import** – topics and master data from the previous Excel list
- **Languages** – German and English, for the admin window and the web interface

## Installation

1. Download `IT-Themensammler-<version>.zip` from the [Releases](https://github.com/WestMc002/IT-Themensammler/releases).
2. Unzip it into a folder of its own and start `IT-Themensammler.exe` (asks for administrator rights).
3. In the management window check the port, click "Set up service" and create an admin account.
4. Open the address (e.g. `http://server:8080`) in the browser, sign in as admin and add locations, users and dates under "Administration".

Requirements: Windows 10/11 or Windows Server with .NET Framework 4.x.
The service copies itself to `C:\Program Files\IT-Themensammler`; the data is stored in `C:\ProgramData\IT-Themensammler` (readable by administrators and SYSTEM only).

## Building from source

Run `Erstellen.bat`. It uses the C# compiler of the .NET Framework 4 that comes with Windows – no Visual Studio needed.
The version is counted up automatically (shown as major.minor, e.g. 1.47; the file version is major.minor.year.monthday) and the previous EXE is backed up to `Backup`; on request the screenshots are recreated (needs Microsoft Edge or Google Chrome).
Details on domain sign-in, Active Directory, monitoring and updates are in `Readme.txt` (German: `Liesmich.txt`).

## Project structure

| Path | Content |
|---|---|
| `Quellcode` | C# source (WinForms, Windows service, web server, .NET Framework 4), texts in German in the code with an English table (`L.cs`, `L.en.cs`) and `app.manifest` |
| `Resources` | icon, GS logo, sample data `Demo.json` for the screenshots and the web interface `Web`, embedded into the EXE |
| `Screenshots` | images for this page (sample data) |
| `Release` | signed release package: ZIP and manifest with the signed SHA-256 |
| `Erstellen.bat` | build script |
| `Liesmich.txt` | manual and version history (German) |
| `Readme.txt` | manual (English) |

## License

GNU General Public License v3.0 or later – [LICENSE](LICENSE).

© 2026 Günther Schoder

**Exception:** The GS logo (`Resources/GS-Logo.png`) is excluded from the GPL. All rights reserved; it may only be redistributed unchanged together with this program.

Windows, Active Directory, Microsoft 365 and Microsoft Entra are trademarks of Microsoft Corporation. This project is not affiliated with or endorsed by Microsoft.