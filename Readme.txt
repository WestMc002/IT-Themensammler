IT-Themensammler
================
Your customer's staff enter IT topics in a list that is dealt with at the next
on-site visit. The program runs as a Windows service on one of the customer's
servers and provides the web interface on the internal network (successor of
a draft with a PowerShell web server).

The German version of this manual is Liesmich.txt. The version history is in
Liesmich.txt and in the release notes on GitHub.

Building
Run Erstellen.bat by double-clicking it. Requires .NET Framework 4.x (csc.exe).
Version number: major.minor (e.g. 1.47); the full number with date
(major.minor.year.monthday) is in the file version and in the tooltip of the
version in the About window. Versions up to 1.46 carry the long number.
The major version is set in Erstellen.bat (MAJOR); the minor version is
increased by one with every build (highest existing version + 1).
If there are errors, the old EXE stays unchanged; details are in Erstellen.log.
The web interface (Resources\Web), the icon and the GS logo are embedded in
the EXE. Erstellen.bat follows the standard template (global guidelines).

Backup
After every successful build, the whole project is copied to a separate
version folder: Backup\IT-Themensammler v<version>

Setting up at the customer
1. Copy "IT-Themensammler.exe" (and Liesmich.txt, Readme.txt) to the server
   and run it. The program asks for administrator rights.
2. Under "Admin accounts", create at least one account (name and password,
   at least 8 characters).
3. Under "Web server", change the port if needed (default 8080) and save.
4. "Set up service": the program is copied to
   C:\Program Files\IT-Themensammler and set up as the service
   "IT-Themensammler" (service name ITThemensammler):
   starts automatically (delayed) with Windows, even when no one is signed in,
   restarts after errors, firewall rule for the port (TCP only, program
   "System" = Windows web server, domain and private networks, only from the
   local subnet and private address ranges).
5. Give the address shown (e.g. http://server:8080/) to the staff.
To try it out without the service: "Test run" – the web server then only runs
while the admin window is open. If the service is set up, its firewall rule
also covers the test run.
New version: run the new EXE and choose "Update service".
"Remove" deletes the service, the firewall rule, the HTTPS binding and the
program folder under C:\Program Files – the data is kept.

Language
The admin window and the web interface are available in German and English.
The setting is in the admin window, card "General", under "Language"
(applied with "Save"):
- "Automatic" (default): the admin window follows the Windows display
  language, the web interface follows the browser language (German if it is
  German, otherwise English).
- "Deutsch" or "English": the admin window and the web interface always use
  this language.
The admin window switches right after saving, the web interface the next time
the page loads. The log, the error log, technical details ("Details") and
stored data (e.g. the default group names, the archive) stay German. The
manual comes as Liesmich.txt (German) and Readme.txt (English); "Manual" in
the About window opens the matching one.

Data
All data is stored in %ProgramData%\IT-Themensammler (readable only by
administrators and SYSTEM):
  daten.json           topics and master data (locations, users, dates)
  einstellungen.json   port, texts, admin accounts (passwords only as a hash)
  Kundenlogo-*.png     uploaded customer logo (light/dark)
  Backup\              daily copy of daten.json, kept for 30 days
  Anhaenge\            images attached to topics (<topic ID>.jpg)
  Archiv\              Themen-<year>.csv: topics deleted after the deletion period
  Protokoll.log        sign-ins and changes (who, what, when)
  Fehler.log           errors with details
Include the folder in the customer's data backup.
Importing data: admin window › Backup and restore › "Import data" ›
"Import …"
- Excel list (.xlsm or .xlsx, the previous topic list):
  sheet "Anfragen" from row 3 (location, user, preferred date, problem,
  completed, date) and sheet "Daten" (locations, users, dates). The topics
  are added, existing ones are skipped (importing several times does not
  create duplicates). If the completion date only contains the formula
  TODAY() instead of a fixed date, the preferred date is used as the
  completion date. Excel does not have to be installed for this.
- daten.json from the previous draft: replaces the existing data.
The existing data is backed up to the Backup folder first.

Web interface
Anyone on the internal network can add and view topics (without signing in).
Own topics: whoever adds a topic can edit and delete it in the same browser
while it is open ("Edit", "Your topic"). For this, the browser receives a
secret owner key when the topic is added (the server only stores its hash).
Topics of others and completed topics can only be changed by an admin, as can
all topics from the Excel import. With domain sign-in (see below), this also
works through the account, i.e. on any workstation.

Staff sign-in (Administration › Appearance)
- Without sign-in: as before.
- With domain account if possible: the browser signs the staff member in
  silently with their Windows account (Kerberos, otherwise NTLM). Their name
  is shown at the top right, and "User" is filled in (display name from AD).
  If this does not work (computer not in the domain), the page can still be
  used without sign-in; the next attempt is made after 12 hours at the
  earliest.
- Domain account only: without sign-in, no topics are shown and none can be
  added.
Requirements:
- The server running the service is a member of the domain (the service runs
  as LocalSystem and reads names from AD with it).
- The browser must treat the address as intranet, otherwise it asks for a
  password: with the short name (http://server:8080) this is usually already
  the case; for the full name (server.council.local) or an IP address, assign
  zone 1 (intranet) by GPO "Site to Zone Assignment List".
  Firefox: network.negotiate-auth.trusted-uris.
- Own DNS name (e.g. topics.council.local) instead of the server name: create
  an SPN, otherwise only NTLM works:
  setspn -S HTTP/topics.council.local SERVERNAME
Admins from Active Directory (Administration › My account › Admin accounts):
enter the group (e.g. IT-Themensammler-Admins, also DOMAIN\Group) and save.
Members (also through nested groups) are admins after signing in with their
Windows account: automatically if staff sign-in with a domain account is on,
otherwise through "Sign in" › "Sign in with Windows account". The local
accounts remain as emergency access. If the group is changed or cleared,
these sessions end immediately; anyone removed from the group is no longer an
admin from their next sign-in. The password of a Windows account is changed
in Windows, not here.
Windows sign-in only applies to the address /api/domaene; everything else
(including /api/status) works without Windows sign-in. The session lasts
10 hours from the last action. Sign-ins are recorded in Protokoll.log.
HTTPS (encrypted connection)
Admin window › card "Web server" › "HTTPS":
- "Own certificate": IT-Themensammler creates a certificate for this
  computer (full and short name, valid for 10 years, key not exportable).
  "Export certificate" saves it as a .cer file. Distribute it via Group
  Policy (Computer Configuration › Policies › Windows Settings › Security
  Settings › Public Key Policies › Trusted Root Certification Authorities);
  domain PCs then show no warning.
- "Certificate from the computer store": e.g. from the domain's
  certification authority (AD CS, has to be installed separately). The
  certificate needs the computer name as a subject alternative name (DNS),
  a private key and the purpose server authentication. When the
  certification authority renews it, the service picks up the new one
  automatically (at start and every 6 hours).
HTTPS runs on its own port (default 8443); the previous port redirects to
HTTPS, so old links keep working. The firewall rule allows both ports.
Devices outside the domain don't know the certificate and show a warning.
If HTTPS fails (e.g. certificate expired), the HTTP port only shows an error
page, so that passwords are not sent unencrypted; the reason is in Event Viewer
(ID 1104) and in Fehler.log.
External access (application proxy) stays on HTTP.
Without HTTPS
From version 1.55, unencrypted HTTP is only available after switching it on
explicitly: "Web server" card › "Allow unencrypted on the home network (HTTP)"
(off by default). Without HTTPS and without this switch the web interface is
off, and "Save" says so. Over HTTP, anyone on the same network can read
passwords and sign-ins; sign-ins therefore only last until the browser is
closed, at most 12 hours, and the sign-in pages show a notice. From version
1.56, sign-ins over HTTP are never valid over HTTPS and vice versa; sign in
once again after switching to HTTPS. Existing
installations without HTTPS get the switch turned on once when updating to
1.55, so nothing stops working.
External access with Microsoft 365 (Entra application proxy)
Staff can also reach the web interface from outside through a Microsoft
address (…msappproxy.net, HTTPS) and sign in there with their Microsoft 365
account (with MFA). IT-Themensammler receives the sign-in from the
application proxy in headers; AD and Microsoft 365 do not have to be
synchronized for this. Requirement: Microsoft Entra ID P1 (included e.g. in
Microsoft 365 Business Premium).
1. Install the "Microsoft Entra private network connector" on the server's
   network (Entra admin center › Global Secure Access or Application proxy ›
   download connector).
2. Admin window › "External access (Microsoft 365)": switch on, port
   (default 8081), internal IP address(es) of the connector server, save.
   The service restarts; the firewall rule for this port only allows the
   connector IPs. IT-Themensammler also rejects requests from other
   addresses itself (log: "abgewiesen").
3. Entra admin center › Enterprise applications › New application ›
   "Add an on-premises application":
   - Internal URL: http://<server>:8081/
   - External URL: as you like (…msappproxy.net)
   - Pre-authentication: Microsoft Entra ID
4. In the application › Single sign-on › "Header-based": create two headers
   (names as in the admin window):
   - X-Themensammler-UPN  = user.userprincipalname
   - X-Themensammler-Name = user.displayname
5. Assign the users and groups that may access it.
Through the application proxy:
- Every staff member is signed in with Microsoft 365 (even with the setting
  "Without sign-in" on site); their name is shown at the top right.
- Own open topics: the domain and Microsoft 365 accounts are matched to the
  same person through the email address or UPN in AD. Anyone who adds a
  topic on site can therefore also edit it from outside and vice versa
  (maintain email or UPN for the user in AD).
- Admins: members of the AD group for admins (see above) are automatically
  admins through the application proxy as well, if their Microsoft 365
  account can be matched to an AD account. The local admin accounts also
  work ("Sign in").
- The AD matching and groups are read again every 10 minutes.
Image for a topic: when adding a topic, choose "Attach image …" or paste a
screenshot into the "Problem" field with Ctrl+V (PNG, JPG, GIF, BMP, up to
10 MB, one image per topic). The image is checked on the server, scaled down
(longest edge 2000 pixels) and saved as JPG without extra information (e.g.
location). Anyone who can see the topic can view it; the creator (while the
topic is open) and any admin can replace and remove it via "Edit".
The images are stored in the Anhaenge folder and are not part of the daily
backup of daten.json.

Admins sign in at the top right with "Sign in" and can then:
- mark topics as completed (with "What was done?"), reopen, edit and delete
  them
- maintain locations, users and dates on the "Administration" tab
  (dates also as a series, e.g. every 2nd Tuesday of the month)
- move dates (Administration › Dates › "Edit"): enter the new date; open
  topics with this preferred date move along, completed ones keep their
  date. If the new date already exists, both are merged.
- arrange locations and groups on a board (Administration › Locations and
  groups), switchable "By place" / "By type": one column per group.
  Drag a location into a column = assign it (green edge; grey edge =
  detected automatically from the name). Drag it onto another location =
  place it before (upper half) or after (lower half); this order then also
  applies to the list when adding a topic, "Sort A–Z" sorts alphabetically
  again. Drag a column header = order of the groups in the list. ✎ renames a
  group, × removes it, "Add group" creates a new one. Click a location (also
  on a tablet): change its name, place and type or remove it. When renaming,
  all topics with this location are updated; if the new name already exists,
  both can be merged.
- users from Active Directory (Administration › Users › "Sync with Active
  Directory"): select OUs (each including sub-OUs), "Sync now" or "Sync
  automatically every day". Active accounts with a display name (or first
  and last name) are added; accounts without a name (service and function
  accounts) only with the switch for this (see rules below). Users from an
  earlier sync that are missing or disabled in AD are removed; users entered
  by hand stay. AD users have the button "Hide" instead of "Remove" (e.g. for
  service or sync accounts): they disappear from the list, and the sync does
  not add them again. They are listed collapsed below the list under
  "Hidden (n)" and can be shown again there. If the sync does not find a
  single user, the list remains unchanged. The service reads AD with the
  server's computer account (no separate service account needed).
- group the "Location" list, per customer under Administration › Appearance:
  by place (Sampletown, Exampleville …; within the place shortened to "Depot",
  "Sewage plant" …), by type (Administration, Depots, Fire brigades, Schools
  and daycare, Sewage and water, Community centres, Other) or alphabetically.
  Place and type are suggested from the name and can be changed on the
  board. "Recently used" is always at the top (the user's last location and
  the 3 most frequent ones), from 9 locations upwards. The suggestions are
  based on German location names (e.g. Feuerwehr, Bauhof, Schule).
- under Administration › Appearance, decide whether staff see completed
  topics ("Staff can see completed topics"). When off, the server only sends
  open topics to staff, and the choice Open/Completed/All disappears.
- set the status of an open topic (topic › "Edit"): Open, In progress or
  Question to the staff member, plus a note (e.g. "Spare part ordered" or
  the question). Everyone sees the status and note in the list. If the staff
  member edits their topic after a question, it shows "Question answered".
  Completing the topic clears the status.
- rename users (Administration › Users › "Edit"): the name is also changed in
  all topics; if the new name already exists, both can be merged. For AD
  users, the old name is hidden.
- rules for the AD sync: "Skip if the name or user name contains" (several
  terms separated by commas, e.g. Sync, Service) and "Include accounts
  without a display name" (then with the user name, e.g. Administrator).
- suggest the location from Active Directory (Administration › Appearance):
  field "Office" or "Department". Applies to signed-in staff (domain account
  or Microsoft 365) if the value matches exactly one location and the staff
  member has not added a topic yet.
- delete completed topics after a period (Administration › Appearance:
  never, 6, 12, 24 or 36 months after completion), optionally writing them to
  the archive first (Archiv\Themen-<year>.csv in the data folder). The service
  checks about every 6 hours; the topic's image is deleted with it. The
  topics remain in the daily backups for up to 30 more days.
- change the heading, subheading, customer and the email and hotline for
  urgent problems. Email and hotline are empty after setup – please fill them
  in, otherwise the note for urgent problems is missing from the form.
  The customer appears in the daily report, in the name of the CSV file and
  in the title of the browser tab.
- upload the customer logo (PNG or JPG, separately for light and dark); it
  is shown at the top left of the web interface (without a logo, the program
  icon)
- change their own password
The sign-in lasts 30 minutes from the last action. After 5 failed attempts it
is blocked for 2 minutes. If an account is deleted or its password is reset
in the admin window, signed-in sessions of this account end immediately.
"Daily report" tab (admins only): choose a day (default today) and create a
summary – what was completed that day (with "What was done" and "Completed
by"), what is still open, and figures. Output as a printout or PDF (choose
"Save as PDF" in the print dialog), as CSV for Excel or as text to paste
into an email.
"Print" prints the list currently shown (e.g. all open topics for a date)
for the on-site visit.

Monitoring
- Status address for monitoring programs (PRTG, Checkmk, Uptime Kuma, RMM …):
  http://<server>:<port>/api/status
  Response HTTP 200 with "status":"ok" if the web server is running and the
  data is readable, otherwise HTTP 503 with "status":"fehler" and the error
  message. Also the version, computer, port, start time, uptime and number of
  open topics. Without sign-in, without topic contents.
- Windows Event Viewer, log "Application", source "IT-Themensammler"
  (each entry in both languages, German first, English below, regardless of
  the "Language" setting):
    1000  Information  service started
    1001  Information  service stopped
    1002  Information  service set up
    1003  Information  service updated
    1004  Information  service removed
    1100  Error        web server could not start (e.g. port in use)
    1101  Warning      error in a request (details in Fehler.log)
    1102  Error        daten.json or einstellungen.json not readable
    1103  Warning      sync of the users with Active Directory failed
    1104  Warning      HTTPS not set up, web interface blocked
  Warnings and errors with the same ID at most every 10 minutes.
- Additionally in the monitoring program: service "ITThemensammler" running.
- If the service fails, Windows restarts it (after 1, 1 and 5 minutes).

Updates
- Shortly after every start (about 15 seconds), the program quietly checks
  the public GitHub page of the program for a new version – the service and
  the admin window (without sign-in, no data is sent). After that, the
  service checks every 6 hours if the last check was more than 20 hours ago.
  If there is a new version, admins see a note at the top of Administration in
  the web interface; the log says "Update verfügbar".
- When there is a new version, the admin window shows the bar "New version x
  available" at the top with "Update now", "Release page" and "Later". The
  switches "Check automatically" and "Update automatically" are in the admin
  window, card "Updates" (applied with "Save", they also apply to the
  service). The About window (click on the version) shows the status and the
  last check plus "Check now"; if the automatic check is off, it says
  "Automatic check off" (the date of the last check in the tooltip). If the
  check is not possible, a short message is shown there (e.g. "No
  connection.");
  "Details" expands the exact error text, which can be selected and copied.
- "Update automatically" (default: off, only together with "Check
  automatically"): a new version is installed without asking. The service
  does this; it waits until nothing is going on (admin window closed, no AD
  sync, no change in the web interface in the last 5 minutes) and otherwise
  tries again every 5 minutes. Activity in the web interface delays the update
  by 24 hours at most. The service stops briefly and then restarts on its
  own; the result is in the log. Without a running service, the admin window
  updates itself and restarts. If it is located under "Program Files" and does
  not run as a service, Windows asks for administrator rights each time.
- "Update now" downloads the release ZIP, closes the admin window and the
  service, replaces the program and the manual in the service's program folder
  (C:\Program Files\IT-Themensammler, with a backup, back to the old version
  on errors), restarts the service and the admin window and reports the
  result there. The web interface is unavailable for a few seconds; topics,
  settings and accounts are kept.
- Signed updates: besides the ZIP, every release contains
  "IT-Themensammler-<version>.manifest" with the checksum (SHA-256) of the
  ZIP, signed with the publisher's key, which is not stored on GitHub.
  The update is only installed if the signature is valid and the checksum
  matches the ZIP; otherwise the About window shows e.g. "Not signed." or
  "Invalid signature." and only the release page remains. The update checks
  the signature and checksum again in a separate folder under %ProgramData%
  that only SYSTEM and administrators can write to, and only takes
  IT-Themensammler.exe, Liesmich.txt and Readme.txt from the ZIP. Only one
  update runs at a time. Readme.txt only reaches the server by update with
  the second update after 1.43 (the update is still prepared by the previous
  version); until then it is only in the ZIP.
- In the project folder (with Erstellen.bat), nothing is ever replaced
  automatically.

Security
The connection is HTTP on the internal network. Passwords are only stored as
a PBKDF2 hash. Requests that change data need their own header (protection
against other websites); uploaded images are checked and saved again as PNG,
SVG is not allowed.
Staff: sign-in with the domain account or from outside with the Microsoft 365
account through the Entra application proxy (see above).

Design: admin window in Windows 11 style (light/dark design and accent color
from Windows). Footer: year and program name on the left, the website
[www.westmc002.de](https://www.westmc002.de) on the right (a click opens it).
Web interface with a green accent color and the program icon, light/dark
follows Windows.

Former name
Up to version 1.22, the program name had an additional suffix. New versions
move such an installation themselves on the first start (also with the
automatic update): data from %ProgramData%\<old name> to
%ProgramData%\IT-Themensammler, the program to C:\Program Files\
IT-Themensammler, the service (the service name stays ITThemensammler) and
the firewall rules. The service restarts briefly once; the log says
"Daten … übernommen" or "Programm … umgezogen". If a service of the old
version is still running, the admin window only takes over the data with
"Update service".