/*
 * IT-Themensammler - Weboberfläche
 * Themen eintragen und ansehen: alle. Eigene offene Themen bearbeiten und löschen: Ersteller (angemeldetes Domänenkonto
 * oder Besitzer-Schlüssel im Browser).
 * Alle Themen bearbeiten, erledigen, löschen und Verwaltung: angemeldeter Admin.
 */
"use strict";

/* Nur für die Screenshots (README): "?farbe=hell" bzw. "?farbe=dunkel" legt Hell/Dunkel fest.
 * Ohne den Zusatz folgt die Seite wie immer der Windows-Einstellung. */
(function () {
  var f = (/[?&]farbe=(hell|dunkel)(&|$)/.exec(location.search) || [])[1];
  if (!f) return;
  var dunkel = f === "dunkel", dunkelMedia = /prefers-color-scheme:\s*dark/;
  try {
    Array.prototype.forEach.call(document.styleSheets, function (ss) {
      for (var i = ss.cssRules.length - 1; i >= 0; i--) {
        var r = ss.cssRules[i];
        if (!r.media || !dunkelMedia.test(r.media.mediaText)) continue;
        var innen = Array.prototype.map.call(r.cssRules, function (x) { return x.cssText; });
        ss.deleteRule(i);
        if (dunkel) innen.forEach(function (t, k) { ss.insertRule(t, i + k); });
      }
    });
  } catch (e) { /* Stylesheet nicht lesbar: dann eben wie Windows */ }
  document.querySelectorAll("source[media]").forEach(function (q) {
    if (dunkelMedia.test(q.media)) q.media = dunkel ? "all" : "not all";
  });
})();

/* ---------- Sprache (Deutsch und Englisch) ----------
 * Einstellung im Verwaltungsfenster des Servers: automatisch (Sprache des Browsers), Deutsch oder English. Die gewählte
 * Sprache geht bei jeder Anfrage mit (X-Sprache), damit der Server seine Meldungen in derselben Sprache schreibt.
 * Alle Texte stehen in TEXTE (Deutsch und Englisch); die Seite selbst ist deutsch, data-t-Attribute nennen den Text. */

/*TEXTE-ANFANG*/
// Alle Texte der Seite: Schlüssel: [Deutsch, Englisch]. Neue Texte immer gleich in beiden Sprachen anlegen.
var TEXTE_LISTE = {
  defaultTitle: ["IT-Themensammlung", "IT topics"],
  tabTopics: ["Themen", "Topics"],
  tabReport: ["Tagesbericht", "Daily report"],
  tabAdmin: ["Verwaltung", "Administration"],
  signIn: ["Anmelden", "Sign in"],
  pleaseSignIn: ["Bitte anmelden", "Please sign in"],
  signInNeededText: ["Die Themenliste ist nur mit dem Windows-Konto der Firma bzw. Gemeinde erreichbar. Öffnen Sie die Seite bitte an einem Arbeitsplatz im Haus. Erscheint eine Kennwortabfrage, melden Sie sich mit Ihrem Windows-Anmeldenamen und Kennwort an.", "The topic list is only available with your organisation's Windows account. Please open the page on a workstation on site. If you are asked for a password, sign in with your Windows user name and password."],
  signInWindows: ["Mit Windows-Konto anmelden", "Sign in with Windows account"],
  newTopic: ["Neues Thema eintragen", "Add a new topic"],
  urgentNotHere: ["Dringende Probleme bitte nicht hier eintragen.", "Please do not enter urgent problems here."],
  location: ["Standort", "Location"],
  user: ["Benutzer", "User"],
  preferredDate: ["Wunschtermin", "Preferred date"],
  problem: ["Problem", "Problem"],
  whatIsWrong: ["Was funktioniert nicht?", "What is not working?"],
  addTopic: ["Thema eintragen", "Add topic"],
  attachImageTip: ["Foto oder Bildschirmfoto der Fehlermeldung anhängen (auch mit Strg+V ins Feld „Problem“ einfügen)", "Attach a photo or screenshot of the error message (you can also paste it into the “Problem” field with Ctrl+V)"],
  attachImage: ["Bild anhängen …", "Attach image …"],
  dontAttachImage: ["Bild nicht anhängen", "Do not attach image"],
  filterOpen: ["Offen", "Open"],
  filterDone: ["Erledigt", "Completed"],
  filterAll: ["Alle", "All"],
  filterByDate: ["Nach Wunschtermin filtern", "Filter by preferred date"],
  filterByLocation: ["Nach Standort filtern", "Filter by location"],
  search: ["Suchen", "Search"],
  printListTip: ["Liste der angezeigten Themen drucken", "Print the list of the topics shown"],
  print: ["Drucken", "Print"],
  done: ["Erledigt", "Completed"],
  date: ["Datum", "Date"],
  day: ["Tag", "Day"],
  today: ["Heute", "Today"],
  printPdfTip: ["Drucken oder im Druckdialog „Als PDF speichern“ wählen", "Print, or choose “Save as PDF” in the print dialog"],
  printPdf: ["Drucken / PDF", "Print / PDF"],
  csvTip: ["Tabelle für Excel (CSV)", "Table for Excel (CSV)"],
  csv: ["Excel (CSV)", "Excel (CSV)"],
  copyTextTip: ["Als Text kopieren, z. B. für eine E-Mail", "Copy as text, e.g. for an email"],
  copyText: ["Text kopieren", "Copy text"],
  whatWasDone: ["Was wurde gemacht", "What was done"],
  doneBy: ["Erledigt von", "Completed by"],
  stillOpen: ["Noch offen", "Still open"],
  updateHintAction: ["Aktualisieren im Verwaltungsfenster auf dem Server („Jetzt aktualisieren“).", "Update in the admin window on the server (“Update now”)."],
  releasePage: ["Release-Seite", "Release page"],
  locationsAndGroups: ["Standorte und Gruppen", "Locations and groups"],
  locationsExplain: ["Standorte in eine Gruppe ziehen, auf einen anderen Standort gezogen auch davor bzw. dahinter einsortieren. Die Reihenfolge der Spalten und Standorte ist die Reihenfolge in der Auswahl „Standort“; Spalten am Kopf ziehen. Klick auf einen Standort: bearbeiten, umbenennen oder entfernen.", "Drag locations into a group; dropped onto another location, they are placed before or after it. The order of the columns and locations is the order in the “Location” list; drag columns by their header. Click a location to edit, rename or remove it."],
  byPlace: ["Nach Ort", "By place"],
  byType: ["Nach Art", "By type"],
  newLocation: ["Neuer Standort", "New location"],
  add: ["Hinzufügen", "Add"],
  sortAzTip: ["Standorte in allen Gruppen wieder alphabetisch sortieren", "Sort the locations in all groups alphabetically again"],
  sortAz: ["A–Z sortieren", "Sort A–Z"],
  fixedAssigned: ["fest zugeordnet", "assigned"],
  autoDetected: ["automatisch erkannt", "detected automatically"],
  usersAndDates: ["Benutzer und Termine", "Users and dates"],
  usersDatesExplain: ["Diese Listen füllen die Auswahl beim Eintragen. Vergangene Termine werden dort automatisch ausgeblendet.", "These lists fill the choices when adding a topic. Past dates are hidden there automatically."],
  users: ["Benutzer", "Users"],
  newUser: ["Neuer Benutzer", "New user"],
  firstLastName: ["Vorname Nachname", "First name Last name"],
  adSync: ["Abgleich mit dem Active Directory", "Sync with Active Directory"],
  adDaily: ["Täglich automatisch abgleichen", "Sync automatically every day"],
  adOus: ["OUs (mit Unter-OUs)", "OUs (including sub-OUs)"],
  selectOus: ["OUs auswählen", "Select OUs"],
  adExcludeLabel: ["Nicht übernehmen, wenn Name oder Anmeldename enthält", "Skip if the name or user name contains"],
  adExcludeExample: ["z. B. Sync, Service, Admin", "e.g. Sync, Service, Admin"],
  save: ["Speichern", "Save"],
  adNoDisplayName: ["Konten ohne Anzeigenamen übernehmen (mit dem Anmeldenamen)", "Include accounts without a display name (using the user name)"],
  syncNow: ["Jetzt abgleichen", "Sync now"],
  adExplain: ["Übernimmt aktive Benutzer mit Namen (Anzeigename). Nicht mehr vorhandene, deaktivierte oder ausgeschlossene fallen weg, von Hand eingetragene bleiben. Ausgeblendete AD-Benutzer (z. B. Dienst- oder Sync-Konten) werden nicht wieder eingetragen.", "Adds active users with a name (display name). Users that no longer exist, are disabled or excluded are removed; users entered by hand stay. Hidden AD users (e.g. service or sync accounts) are not added again."],
  hidden: ["Ausgeblendet", "Hidden"],
  hiddenExplain: ["Stehen nicht in der Auswahl beim Eintragen; der AD-Abgleich trägt sie nicht wieder ein.", "Not offered when adding a topic; the AD sync does not add them again."],
  dates: ["Termine", "Dates"],
  dateFormat: ["TT.MM.JJJJ", "DD.MM.YYYY"],
  newDate: ["Neuer Termin", "New date"],
  addSeries: ["Serie hinzufügen", "Add series"],
  every: ["Jeden", "Every"],
  weekOfMonth: ["Woche im Monat", "Week of the month"],
  nth1: ["1.", "1st"],
  nth2: ["2.", "2nd"],
  nth3: ["3.", "3rd"],
  nth4: ["4.", "4th"],
  nthLast: ["letzten", "last"],
  weekday: ["Wochentag", "Weekday"],
  day1: ["Montag", "Monday"],
  day2: ["Dienstag", "Tuesday"],
  day3: ["Mittwoch", "Wednesday"],
  day4: ["Donnerstag", "Thursday"],
  day5: ["Freitag", "Friday"],
  inTheMonth: ["im Monat", "of the month"],
  until: ["bis", "until"],
  lastDateOfSeries: ["Letzter Termin der Serie", "Last date of the series"],
  appearance: ["Aussehen", "Appearance"],
  textsAndDisplay: ["Texte und Anzeige", "Texts and display"],
  heading: ["Überschrift", "Heading"],
  subheading: ["Unterzeile", "Subheading"],
  customer: ["Kunde", "Customer"],
  customerExample: ["z. B. Gemeinde Musterdorf", "e.g. Sampletown Council"],
  urgentMail: ["E-Mail für dringende Probleme", "Email for urgent problems"],
  hotline: ["Hotline", "Hotline"],
  groupLocationList: ["Auswahl „Standort“ gruppieren", "Group the “Location” list"],
  groupByPlace: ["Nach Ort (z. B. Musterstadt, Beispielhausen …)", "By place (e.g. Sampletown, Exampleville …)"],
  groupByType: ["Nach Art (Verwaltung, Bauhöfe, Feuerwehren …)", "By type (administration, depots, fire brigades …)"],
  noGrouping: ["Nicht gruppieren (alphabetisch)", "No grouping (alphabetical)"],
  staffSeeDone: ["Mitarbeiter sehen erledigte Themen", "Staff can see completed topics"],
  staffSeeDoneExplain: ["Ausgeschaltet sehen Mitarbeiter nur offene Themen; Admins sehen weiterhin alle.", "When off, staff only see open topics; admins still see all."],
  staffSignIn: ["Anmeldung der Mitarbeiter", "Staff sign-in"],
  noSignIn: ["Ohne Anmeldung", "Without sign-in"],
  domainIfPossible: ["Mit Domänenkonto, wenn möglich (sonst ohne Anmeldung)", "With domain account if possible (otherwise without sign-in)"],
  domainOnly: ["Nur mit Domänenkonto", "Domain account only"],
  domainExplain: ["Mit Domänenkonto meldet der Browser den Mitarbeiter ohne Kennwortabfrage an (Arbeitsplätze in der Domäne). Eigene offene Themen kann er dann an jedem Arbeitsplatz bearbeiten und löschen.", "With a domain account, the browser signs staff in without asking for a password (workstations in the domain). They can then edit and delete their own open topics on any workstation."],
  adLocation: ["Standort aus dem Active Directory vorschlagen", "Suggest the location from Active Directory"],
  no: ["Nein", "No"],
  fromOffice: ["Aus dem Feld „Büro“", "From the “Office” field"],
  fromDepartment: ["Aus dem Feld „Abteilung“", "From the “Department” field"],
  adLocationExplain: ["Für angemeldete Mitarbeiter ohne früheres Thema: Steht im AD-Feld der Name eines Standorts, ist er im Formular vorgewählt.", "For signed-in staff without an earlier topic: if the AD field contains the name of a location, it is preselected in the form."],
  deleteDone: ["Erledigte Themen löschen", "Delete completed topics"],
  never: ["Nie", "Never"],
  monthsAfterDone: ["{0} Monate nach dem Erledigen", "{0} months after completion"],
  archiveFirst: ["Vorher ins Archiv schreiben (CSV-Datei im Datenordner)", "Write to the archive first (CSV file in the data folder)"],
  deleteExplain: ["Gelöscht wird mit dem angehängten Bild, etwa alle 6 Stunden. Die täglichen Sicherungen im Datenordner reichen noch 30 Tage zurück.", "Topics are deleted together with their attached image, about every 6 hours. The daily backups in the data folder go back another 30 days."],
  cancel: ["Abbrechen", "Cancel"],
  customerLogo: ["Kundenlogo", "Customer logo"],
  logoExplain: ["Erscheint oben in der Mitte. PNG oder JPG, am besten mit durchsichtigem Hintergrund. Ohne eigenes Logo für den Dunkelmodus wird das helle verwendet.", "Appears at the top. PNG or JPG, ideally with a transparent background. Without a separate logo for dark mode, the light one is used."],
  lightMode: ["Heller Modus", "Light mode"],
  darkMode: ["Dunkler Modus", "Dark mode"],
  noLogo: ["Kein Logo", "No logo"],
  sameAsLight: ["Wie hell", "Same as light"],
  upload: ["Hochladen …", "Upload …"],
  remove: ["Entfernen", "Remove"],
  myAccount: ["Mein Konto", "My account"],
  changePassword: ["Kennwort ändern", "Change password"],
  adPasswordExplain: ["Sie sind mit Ihrem Windows-Konto angemeldet (Admin über die AD-Gruppe). Das Kennwort ändern Sie in Windows.", "You are signed in with your Windows account (admin through the AD group). Change the password in Windows."],
  currentPassword: ["Bisheriges Kennwort", "Current password"],
  newPassword: ["Neues Kennwort", "New password"],
  repeatNewPassword: ["Neues Kennwort wiederholen", "Repeat new password"],
  adminAccounts: ["Admin-Konten", "Admin accounts"],
  adminAccountsExplain: ["Konten anlegen, löschen und Kennwörter zurücksetzen geht im Verwaltungsfenster des Programms auf dem Server.", "Create and delete accounts and reset passwords in the program's admin window on the server."],
  adminsFromAd: ["Admins aus dem Active Directory (Gruppe)", "Admins from Active Directory (group)"],
  adminGroupExample: ["z. B. IT-Themensammler-Admins", "e.g. IT-Themensammler-Admins"],
  adminGroupExplain: ["Mitglieder dieser Gruppe (auch über verschachtelte Gruppen) sind nach der Anmeldung mit dem Windows-Konto Admins – automatisch, wenn die Anmeldung der Mitarbeiter mit Domänenkonto eingeschaltet ist, sonst über „Anmelden“ › „Mit Windows-Konto“. Leer = aus. Die lokalen Konten gelten weiter.", "Members of this group (also through nested groups) are admins after signing in with their Windows account – automatically if staff sign-in with a domain account is on, otherwise through “Sign in” › “Windows account”. Empty = off. The local accounts remain valid."],
  signInAsAdmin: ["Als Admin anmelden", "Sign in as admin"],
  signInAdminText: ["Bitte den Namen und das Kennwort des Admin-Kontos eingeben.", "Please enter the name and password of the admin account."],
  httpSignInHint: ["Unverschlüsselte Verbindung (HTTP): Die Anmeldung gilt nur bis zum Schließen des Browsers, höchstens 12 Stunden.", "Unencrypted connection (HTTP): the sign-in only lasts until the browser is closed, at most 12 hours."],
  name: ["Name", "Name"],
  password: ["Kennwort", "Password"],
  or: ["oder", "or"],
  forAdGroupMembers: ["Für Mitglieder der eingestellten AD-Gruppe", "For members of the configured AD group"],
  editTopic: ["Thema bearbeiten", "Edit topic"],
  whatWasDoneQ: ["Was wurde gemacht?", "What was done?"],
  status: ["Stand", "Status"],
  statusOpen: ["Offen", "Open"],
  statusInProgress: ["In Arbeit", "In progress"],
  statusQueryToStaff: ["Rückfrage an den Mitarbeiter", "Question to the staff member"],
  statusAnswered: ["Rückfrage beantwortet", "Question answered"],
  noteOrQuery: ["Hinweis bzw. Rückfrage (sieht der Mitarbeiter)", "Note or question (visible to the staff member)"],
  noteExample: ["z. B. Ersatzteil bestellt – oder: Welcher Drucker genau?", "e.g. Spare part ordered – or: Which printer exactly?"],
  image: ["Bild", "Image"],
  view: ["Ansehen", "View"],
  delete: ["Löschen", "Delete"],
  editLocation: ["Standort bearbeiten", "Edit location"],
  place: ["Ort", "Place"],
  type: ["Art", "Type"],
  newGroupsHint: ["Neue Gruppen legst du auf der Tafel an („Gruppe hinzufügen“).", "Create new groups on the board (“Add group”)."],
  searchOu: ["OU suchen", "Search OU"],
  apply: ["Übernehmen", "Apply"],
  attachedImage: ["Angehängtes Bild", "Attached image"],
  openInNewTab: ["In neuem Tab öffnen", "Open in new tab"],
  close: ["Schließen", "Close"],
  editUser: ["Benutzer bearbeiten", "Edit user"],
  moveDate: ["Termin verschieben", "Move date"],
  previously: ["Bisher", "Previously"],
  newDateLabel: ["Neues Datum", "New date"],
  renameGroup: ["Gruppe umbenennen", "Rename group"],
  newName: ["Neuer Name", "New name"],
  groupKeepsLocations: ["Die Standorte dieser Gruppe bleiben in der Gruppe.", "The locations of this group stay in the group."],
  markDone: ["Als erledigt markieren", "Mark as completed"],
  whatWasDoneOptional: ["Was wurde gemacht? (optional)", "What was done? (optional)"],
  infoText: ["Mitarbeiter tragen hier IT-Themen ein, die beim nächsten Vor-Ort-Termin erledigt werden.", "Staff enter IT topics here that are dealt with at the next on-site visit."],
  developer: ["Entwickler", "Developer"],
  colorScheme: ["Farbschema", "Color scheme"],
  technology: ["Technik", "Technology"],
  technologyText: ["Windows-Dienst mit eingebautem Webserver", "Windows service with built-in web server"],
  ticket: ["Schnellstmöglich/Ticket", "As soon as possible/ticket"],
  statusQuery: ["Rückfrage", "Question"],
  groupGeneral: ["Allgemein", "General"],
  groupOther: ["Sonstige", "Other"],
  typeAdministration: ["Verwaltung", "Administration"],
  typeDepots: ["Bauhöfe", "Depots"],
  typeFireBrigades: ["Feuerwehren", "Fire brigades"],
  typeSchools: ["Schulen und KiTas", "Schools and daycare"],
  typeWater: ["Kläranlagen und Wasser", "Sewage and water"],
  typeCommunity: ["Gemeinschaftshäuser", "Community centres"],
  defaultSubtitle: ["Sammlung bis zum nächsten Vor-Ort-Termin", "Collected until the next on-site visit"],
  noConnectionWarn: ["Keine Verbindung zum Server. Änderungen werden gerade nicht gespeichert.", "No connection to the server. Changes are not being saved right now."],
  noConnectionRetry: ["Keine Verbindung zum Server. Bitte später erneut versuchen.", "No connection to the server. Please try again later."],
  pleaseSignInAdmin: ["Bitte als Admin anmelden.", "Please sign in as admin."],
  saveFailed: ["Speichern fehlgeschlagen.", "Saving failed."],
  serverUnreachable: ["Der Server ist nicht erreichbar.", "The server is not reachable."],
  windowsSignInFailed: ["Die Anmeldung mit dem Windows-Konto hat nicht geklappt.", "Sign-in with the Windows account did not work."],
  weekday0: ["Sonntag", "Sunday"],
  weekday1: ["Montag", "Monday"],
  weekday2: ["Dienstag", "Tuesday"],
  weekday3: ["Mittwoch", "Wednesday"],
  weekday4: ["Donnerstag", "Thursday"],
  weekday5: ["Freitag", "Friday"],
  weekday6: ["Samstag", "Saturday"],
  selectLocation: ["Bitte einen Standort wählen.", "Please choose a location."],
  enterUser: ["Bitte den Benutzer angeben.", "Please enter the user."],
  selectDate: ["Bitte einen Wunschtermin wählen.", "Please choose a preferred date."],
  describeProblem: ["Bitte das Problem beschreiben.", "Please describe the problem."],
  recentlyUsed: ["Zuletzt verwendet", "Recently used"],
  customerLogoAlt: ["Kundenlogo", "Customer logo"],
  signedInM365: ["Angemeldet mit Microsoft 365: {0}", "Signed in with Microsoft 365: {0}"],
  signedInAs: ["Angemeldet als {0}", "Signed in as {0}"],
  signOutName: ["Abmelden ({0})", "Sign out ({0})"],
  versionLabel: ["Version {0}", "Version {0}"],
  allDates: ["Alle Termine", "All dates"],
  allLocations: ["Alle Standorte", "All locations"],
  ticketPleaseReport: ["Bitte direkt{0} melden.", "Please report it directly{0}."],
  ticketByMail: [" per E-Mail an ", " by email to "],
  ticketOr: [" oder", " or"],
  ticketHotline: [" über die Telefon-Hotline {0}", " through the phone hotline {0}"],
  enteredBy: ["Eingetragen von {0}", "Entered by {0}"],
  datePassed: ["Termin vorbei", "Date passed"],
  viewImage: ["Bild ansehen", "View image"],
  reopen: ["Wieder öffnen", "Reopen"],
  markDoneTip: ["Als erledigt markieren", "Mark as completed"],
  stateDone: ["Erledigt", "Completed"],
  stateOpen: ["Offen", "Open"],
  edit: ["Bearbeiten", "Edit"],
  yourTopic: ["Ihr Thema", "Your topic"],
  noOpenTopics: ["Keine offenen Themen.", "No open topics."],
  noMatches: ["Keine passenden Einträge.", "No matching entries."],
  countOpen: ["{0} offen", "{0} open"],
  imageTitle: ["Bild – {0}, {1}", "Image – {0}, {1}"],
  chooseImage: ["Bitte ein Bild wählen (PNG, JPG, GIF oder BMP).", "Please choose an image (PNG, JPG, GIF or BMP)."],
  imageTooLarge10: ["Das Bild ist zu groß (höchstens 10 MB).", "The image is too large (10 MB at most)."],
  past: [" (vorbei)", " (past)"],
  fromAd: ["aus dem Active Directory", "from Active Directory"],
  hide: ["Ausblenden", "Hide"],
  hideTip: ["Nicht mehr in der Auswahl anzeigen; der AD-Abgleich trägt den Benutzer nicht wieder ein", "No longer offer this user; the AD sync does not add the user again"],
  ticketDateNote: ["{0} (Hinweis auf E-Mail und Hotline)", "{0} (refers to email and hotline)"],
  noEntries: ["Noch keine Einträge.", "No entries yet."],
  hiddenCount: ["Ausgeblendet ({0})", "Hidden ({0})"],
  unhide: ["Einblenden", "Show again"],
  enterNamePassword: ["Bitte Name und Kennwort eingeben.", "Please enter name and password."],
  notInAdminGroup: ["Ihr Windows-Konto gehört nicht zur Gruppe der Admins.", "Your Windows account is not in the admin group."],
  reallyRemove: ["Wirklich entfernen?", "Really remove?"],
  removedName: ["„{0}“ entfernt.", "“{0}” removed."],
  oneTopicHasLocation: ["Ein Thema hat diesen Standort; es wird beim Umbenennen mit geändert.", "One topic has this location; it is updated when you rename it."],
  nTopicsHaveLocation: ["{0} Themen haben diesen Standort; sie werden beim Umbenennen mit geändert.", "{0} topics have this location; they are updated when you rename it."],
  automaticWith: ["Automatisch ({0})", "Automatic ({0})"],
  enterName: ["Bitte einen Namen eingeben.", "Please enter a name."],
  topicsAdjusted: [" ({0} angepasst).", " ({0} updated)."],
  oneTopic: ["1 Thema", "1 topic"],
  nTopics: ["{0} Themen", "{0} topics"],
  locationRenamed: ["Standort umbenannt in „{0}“", "Location renamed to “{0}”"],
  locationSaved: ["Standort gespeichert.", "Location saved."],
  merge: ["Zusammenführen", "Merge"],
  placesNotFixed: ["Die Orte sind noch nicht festgelegt, sie sind aus den Standortnamen erkannt. Mit der ersten Änderung werden sie übernommen.", "The places are not fixed yet; they are detected from the location names. They are adopted with the first change."],
  typesNotFixed: ["Die Arten sind noch nicht festgelegt (Standardliste). Mit der ersten Änderung werden sie übernommen.", "The types are not fixed yet (default list). They are adopted with the first change."],
  noPlaceTip: ["Standorte ohne Ort – steht in der Auswahl oben", "Locations without a place – shown at the top of the list"],
  noTypeTip: ["Standorte ohne Art – steht in der Auswahl unten", "Locations without a type – shown at the bottom of the list"],
  dragToReorder: ["Ziehen, um die Reihenfolge zu ändern", "Drag to change the order"],
  renameGroupTip: ["Gruppe umbenennen", "Rename group"],
  removeGroupTip: ["Gruppe entfernen – die Standorte kommen nach „{0}“", "Remove group – the locations move to “{0}”"],
  autoDetectedSuffix: [" (automatisch erkannt)", " (detected automatically)"],
  clickToEdit: [" – klicken zum Bearbeiten", " – click to edit"],
  dragLocationsHere: ["Standorte hierher ziehen", "Drag locations here"],
  newPlace: ["Neuer Ort", "New place"],
  newType: ["Neue Art", "New type"],
  addGroup: ["Gruppe hinzufügen", "Add group"],
  locationGone: ["Diesen Standort gibt es nicht mehr.", "This location no longer exists."],
  nowInGroup: ["„{0}“ ist jetzt in „{1}“.", "“{0}” is now in “{1}”."],
  orderSaved: ["Reihenfolge gespeichert.", "Order saved."],
  sortedAz: ["Standorte wieder alphabetisch sortiert.", "Locations sorted alphabetically again."],
  groupExists: ["Die Gruppe „{0}“ gibt es schon.", "The group “{0}” already exists."],
  groupsSaved: ["Gruppen gespeichert.", "Groups saved."],
  saved: ["Gespeichert.", "Saved."],
  enterDateFormat: ["Bitte das Datum als TT.MM.JJJJ eingeben.", "Please enter the date as DD.MM.YYYY."],
  nameChangedInTopics: ["Der Name wird auch in {0} geändert.", "The name is also changed in {0}."],
  noTopicsForUser: ["Zu diesem Benutzer gibt es noch keine Themen.", "There are no topics for this user yet."],
  nameFromAd: [" Der Name stammt aus dem Active Directory: Der alte Name wird ausgeblendet, damit der Abgleich ihn nicht wieder einträgt.", " The name comes from Active Directory: the old name is hidden so that the sync does not add it again."],
  savedTopicsAdjusted: ["Gespeichert – {0} angepasst.", "Saved – {0} updated."],
  noOpenTopicOnDate: ["Kein offenes Thema hat diesen Wunschtermin.", "No open topic has this preferred date."],
  oneOpenTopicMoves: ["Ein offenes Thema hat diesen Wunschtermin und wird mit verschoben.", "One open topic has this preferred date and is moved too."],
  nOpenTopicsMove: ["{0} offene Themen haben diesen Wunschtermin und werden mit verschoben.", "{0} open topics have this preferred date and are moved too."],
  dateUnchanged: ["Termin unverändert.", "Date unchanged."],
  dateMovedTo: ["Termin auf {0} verschoben", "Date moved to {0}"],
  enterSeriesEnd: ["Bitte das Enddatum der Serie als TT.MM.JJJJ eingeben.", "Please enter the end date of the series as DD.MM.YYYY."],
  noMatchingDate: ["Im gewählten Zeitraum liegt kein passender Termin.", "There is no matching date in the chosen period."],
  datesAdded: ["{0} Termine hinzugefügt.", "{0} dates added."],
  savedAdminGroup: ["Gespeichert – Mitglieder von „{0}“ sind Admins.", "Saved – members of “{0}” are admins."],
  savedNoAdAdmins: ["Gespeichert – keine Admins aus dem AD.", "Saved – no admins from AD."],
  timeFormat: ["{0}, {1} Uhr", "{0}, {1}"],
  newVersionAvailable: ["Neue Version {0} verfügbar – installiert ist {1}.", "New version {0} available – installed is {1}."],
  noOuSelected: ["Noch keine OU ausgewählt.", "No OU selected yet."],
  lastSync: ["Letzter Abgleich: {0}", "Last sync: {0}"],
  notSyncedYet: ["Noch nicht abgeglichen.", "Not synced yet."],
  adResult: ["{0} neu, {1} entfernt ({2} aktive Benutzer im AD)", "{0} new, {1} removed ({2} active users in AD)"],
  errorPrefix: ["Fehler: {0}", "Error: {0}"],
  max50Exclusions: ["Bitte höchstens 50 Ausschlüsse eintragen.", "Please enter 50 exclusions at most."],
  rulesSaved: ["Gespeichert. Die Regeln gelten ab dem nächsten Abgleich.", "Saved. The rules apply from the next sync."],
  selectOuFirst: ["Bitte zuerst mindestens eine OU auswählen.", "Please select at least one OU first."],
  syncRunning: ["Abgleich läuft …", "Syncing …"],
  syncDone: ["Abgleich fertig: {0}", "Sync finished: {0}"],
  loadingOus: ["OUs werden geladen …", "Loading OUs …"],
  noOusFound: ["Keine OUs gefunden.", "No OUs found."],
  imageTooLarge3: ["Das Bild ist zu groß (höchstens 3 MB).", "The image is too large (3 MB at most)."],
  logoSaved: ["Logo gespeichert.", "Logo saved."],
  logoRemoved: ["Logo entfernt.", "Logo removed."],
  min8Chars: ["Bitte mindestens 8 Zeichen verwenden.", "Please use at least 8 characters."],
  passwordsDiffer: ["Die Kennwörter stimmen nicht überein.", "The passwords do not match."],
  passwordChanged: ["Kennwort geändert.", "Password changed."],
  enterQueryAsNote: ["Bitte die Rückfrage als Hinweis eintragen.", "Please enter the question as a note."],
  reallyDelete: ["Wirklich löschen?", "Really delete?"],
  replaceImage: ["Ersetzen …", "Replace …"],
  attach: ["Anhängen …", "Attach …"],
  imageSaving: ["Bild wird gespeichert …", "Saving image …"],
  imageSaved: ["Bild gespeichert.", "Image saved."],
  imageRemoved: ["Bild entfernt.", "Image removed."],
  clipboardImage: ["Bild aus der Zwischenablage", "Image from the clipboard"],
  clipboardImageAttached: ["Bild aus der Zwischenablage angehängt.", "Image from the clipboard attached."],
  reportByMailHotline: ["Bitte per E-Mail oder Hotline melden.", "Please report it by email or hotline."],
  savedUploading: ["Gespeichert. Bild wird hochgeladen …", "Saved. Uploading image …"],
  savedWithImage: ["Gespeichert, mit Bild.", "Saved, with image."],
  savedImageFailed: ["Das Thema ist gespeichert, das Bild aber nicht: {0}", "The topic is saved, but the image is not: {0}"],
  reportTitle: ["Tagesbericht {0}", "Daily report {0}"],
  createdBy: [" von {0}", " by {0}"],
  doneThatDay: ["erledigt an diesem Tag", "completed that day"],
  stillOpenLower: ["noch offen", "still open"],
  openDatePassed: ["offen, Termin vorbei", "open, date passed"],
  newlyAdded: ["neu eingetragen", "newly added"],
  nothingDoneThatDay: ["An diesem Tag wurde nichts als erledigt markiert.", "Nothing was marked as completed that day."],
  createdFooter: ["Erstellt {0} · {1}", "Created {0} · {1}"],
  csvArea: ["Bereich", "Section"],
  csvDoneOn: ["Erledigt am", "Completed on"],
  csvStatus: ["Stand", "Status"],
  csvNote: ["Hinweis", "Note"],
  csvFileName: ["Tagesbericht", "Daily-report"],
  csvDownloaded: ["CSV-Datei heruntergeladen.", "CSV file downloaded."],
  textDone: ["Erledigt ({0}):", "Completed ({0}):"],
  textNothing: ["- nichts", "- nothing"],
  textOpen: ["Noch offen ({0}):", "Still open ({0}):"],
  textNote: ["Hinweis", "Note"],
  textCopied: ["Text kopiert – z. B. in eine E-Mail einfügen.", "Text copied – paste it into an email, for example."],
  copyFailed: ["Kopieren nicht möglich.", "Copying is not possible."],
  schemeDark: ["dunkel", "dark"],
  schemeLight: ["hell", "light"],
  followsWindows: [" (folgt Windows)", " (follows Windows)"]
};
var TEXTE = { de: {}, en: {} };
Object.keys(TEXTE_LISTE).forEach(function (k) { TEXTE.de[k] = TEXTE_LISTE[k][0]; TEXTE.en[k] = TEXTE_LISTE[k][1]; });
/*TEXTE-ENDE*/

function browserSprache() {
  var l = (navigator.languages && navigator.languages[0]) || navigator.language || "";
  return /^de\b/i.test(l) ? "de" : "en";
}
var SPRACHE = (function () {
  var s = gemerkt("sprache"); // zuletzt vom Server eingestellte Sprache (leer = nach dem Browser)
  return s === "de" || s === "en" ? s : browserSprache();
})();

// Text in der aktuellen Sprache; {0}, {1} … werden durch die weiteren Argumente ersetzt
function tx(k) {
  var s = (TEXTE[SPRACHE] || TEXTE.de)[k];
  if (s === undefined) s = TEXTE.de[k] !== undefined ? TEXTE.de[k] : k;
  for (var i = 1; i < arguments.length; i++) s = s.split("{" + (i - 1) + "}").join(String(arguments[i]));
  return s;
}

// feste Texte der Seite (data-t, data-t-title, data-t-placeholder, data-t-alt, data-t-aria) in die aktuelle Sprache setzen
function texteAnwenden() {
  document.documentElement.lang = SPRACHE;
  document.querySelectorAll("[data-t]").forEach(function (el) {
    var a = el.getAttribute("data-t-args");
    el.textContent = a ? tx(el.getAttribute("data-t"), a) : tx(el.getAttribute("data-t"));
  });
  [["data-t-title", "title"], ["data-t-placeholder", "placeholder"], ["data-t-alt", "alt"], ["data-t-aria", "aria-label"]].forEach(function (p) {
    document.querySelectorAll("[" + p[0] + "]").forEach(function (el) { el.setAttribute(p[1], tx(el.getAttribute(p[0]))); });
  });
}

// Sprache aus dem Gesamtstand des Servers übernehmen ("" = nach dem Browser); true = sie hat sich geändert
function spracheAusStand() {
  var gew = (stand.aussehen || {}).sprache;
  if (gew === undefined) return false;
  merken("sprache", gew === "de" || gew === "en" ? gew : "");
  var ziel = gew === "de" || gew === "en" ? gew : browserSprache();
  if (ziel === SPRACHE) return false;
  SPRACHE = ziel;
  texteAnwenden();
  return true;
}

var TICKET = "ticket";
function ticketText() { return tx("ticket"); }
function statusText(s) { return { arbeit: tx("statusInProgress"), rueckfrage: tx("statusQuery"), beantwortet: tx("statusAnswered") }[s] || ""; }

// Standardnamen der Gruppen und Texte, die gespeichert deutsch bleiben (Vergleich und Speicherung), nur anders angezeigt
var DEUTSCHE_NAMEN = {
  "Allgemein": "groupGeneral", "Sonstige": "groupOther", "Verwaltung": "typeAdministration", "Bauhöfe": "typeDepots",
  "Feuerwehren": "typeFireBrigades", "Schulen und KiTas": "typeSchools", "Kläranlagen und Wasser": "typeWater",
  "Gemeinschaftshäuser": "typeCommunity", "IT-Themensammlung": "defaultTitle",
  "Sammlung bis zum nächsten Regeltermin": "defaultSubtitle", "Sammlung bis zum nächsten Vor-Ort-Termin": "defaultSubtitle"
};
function anzeigeName(n) { return SPRACHE !== "de" && DEUTSCHE_NAMEN[n] ? tx(DEUTSCHE_NAMEN[n]) : n; }

function $(id) { return document.getElementById(id); }

var stand = {
  daten: { stammdaten: { standorte: [], benutzer: [], termine: [] }, anfragen: [] },
  aussehen: {}, admin: null, programm: {}
};
var filterStatus = "offen";
var aktuelleId = null;
var loeschenBereit = false;
var seite = "themen";

/* ---------- Server ---------- */

async function api(pfad, methode, body, typ, schluessel) {
  var opt = { method: methode || "GET", headers: { "X-Sprache": SPRACHE }, credentials: "same-origin", cache: "no-store" };
  if (opt.method !== "GET") opt.headers["X-Themensammler"] = "1";
  if (schluessel) opt.headers["X-Themen-Schluessel"] = schluessel;
  if (body !== undefined) {
    if (typ) { opt.headers["Content-Type"] = typ; opt.body = body; }
    else { opt.headers["Content-Type"] = "application/json"; opt.body = JSON.stringify(body); }
  }
  var a;
  try {
    a = await fetch(pfad, opt);
  } catch (e) {
    warnung(tx("noConnectionWarn"));
    throw new Error(tx("noConnectionRetry"));
  }
  warnung("");
  var json = null;
  try { json = await a.json(); } catch (e) { json = null; }
  if (a.status === 401) {
    stand.admin = null;
    anzeigen();
    throw new Error((json && json.fehler) || tx("pleaseSignInAdmin"));
  }
  if (!a.ok) {
    var f = new Error((json && json.fehler) || tx("saveFailed"));
    f.status = a.status;
    throw f;
  }
  return json;
}

// "1 Thema" bzw. "n Themen"
function themenAnzahl(n) { return n === 1 ? tx("oneTopic") : tx("nTopics", n); }

// Der Server antwortet mit dem neuen Gesamtstand: übernehmen und neu zeichnen.
async function senden(pfad, methode, body, typ, schluessel) {
  stand = await api(pfad, methode, body, typ, schluessel);
  eigeneAufraeumen();
  anzeigen();
}

/* ---------- Eigene Themen ----------
 * Beim Eintragen schickt der Server einmalig einen Besitzer-Schlüssel. Er bleibt nur in diesem Browser
 * und erlaubt, das eigene Thema zu bearbeiten oder zu löschen, solange es offen ist. */

function eigene() {
  try { return JSON.parse(localStorage.getItem("themen.eigene") || "{}") || {}; } catch (e) { return {}; }
}
function eigeneSpeichern(o) { try { localStorage.setItem("themen.eigene", JSON.stringify(o)); } catch (e) { } }
function schluesselVon(id) { return eigene()[id] || ""; }
function istEigen(a) { return !a.erledigtAm && (a.eigen || !!schluesselVon(a.id)); }
function eigeneAufraeumen() {
  // Schlüssel zu gelöschten oder erledigten Themen werden nicht mehr gebraucht
  var o = eigene(), offen = {}, geaendert = false;
  daten().anfragen.forEach(function (a) { if (!a.erledigtAm) offen[a.id] = true; });
  Object.keys(o).forEach(function (id) { if (!offen[id]) { delete o[id]; geaendert = true; } });
  if (geaendert) eigeneSpeichern(o);
}

/* ---------- Anmeldung mit dem Domänenkonto ----------
 * Der Browser meldet sich unter /api/domaene per Windows-Anmeldung (Kerberos/NTLM) an, auf Arbeitsplätzen in der Domäne
 * ohne Kennwortabfrage. Klappt das nicht (Rechner ohne Domäne), wird es bei "wenn möglich" erst nach 12 Stunden erneut versucht. */

var domaeneVersuch = 0;

var domaeneFehler = "";      // Grund der letzten gescheiterten Domänen-Anmeldung
var domaeneAbgemeldet = false; // nach "Abmelden" bis zum Neuladen nicht still wieder anmelden

async function domaeneAnmelden() {
  var a;
  domaeneFehler = "";
  try {
    a = await fetch("/api/domaene", { method: "POST", headers: { "X-Themensammler": "1", "X-Sprache": SPRACHE }, credentials: "same-origin", cache: "no-store" });
  } catch (e) {
    console.error(e);
    domaeneFehler = tx("serverUnreachable");
    return false;
  }
  var json = null;
  try { json = await a.json(); } catch (e) { json = null; }
  if (!a.ok || !json || !json.daten) {
    domaeneFehler = (json && json.fehler) || tx("windowsSignInFailed");
    return false;
  }
  domaeneAbgemeldet = false;
  stand = json;
  eigeneAufraeumen();
  if (stand.mitarbeiter && !trimmen($("n-benutzer").value)) $("n-benutzer").value = stand.mitarbeiter.name;
  anzeigen();
  return true;
}

async function domaeneAutomatisch() {
  var art = (stand.aussehen || {}).mitarbeiterAnmeldung || "aus";
  if (art === "aus" || stand.mitarbeiter || stand.admin || domaeneAbgemeldet) return;
  if (Date.now() - domaeneVersuch < 10 * 60000) return; // höchstens alle 10 Minuten
  if (art === "domaene" && Date.now() - Number(gemerkt("domaeneFehl") || 0) < 12 * 3600000) return;
  domaeneVersuch = Date.now();
  if (await domaeneAnmelden()) merken("domaeneFehl", "");
  else if (art === "domaene") merken("domaeneFehl", String(Date.now()));
}

async function neuLaden() {
  // Netzwerkfehler: die Warnung ist schon gesetzt; Skriptfehler beim Zeichnen nicht verschlucken
  try { await senden("/api/daten"); } catch (e) { console.error(e); }
}

function merken(k, v) { try { localStorage.setItem("themen." + k, v); } catch (e) { } }
function gemerkt(k) { try { return localStorage.getItem("themen." + k) || ""; } catch (e) { return ""; } }

function warnung(text) {
  $("verbindung").textContent = text;
  $("verbindung").hidden = !text;
}

/* ---------- Hilfen ---------- */

function zweistellig(n) { return (n < 10 ? "0" : "") + n; }
function isoDatum(d) { return d.getFullYear() + "-" + zweistellig(d.getMonth() + 1) + "-" + zweistellig(d.getDate()); }
function heute() { return isoDatum(new Date()); }
// Datum deutsch 07.12.2026, englisch 07/12/2026 (Tag vor Monat); Wochentag ausgeschrieben
function datumTeile(p) { return SPRACHE === "de" ? p[2] + "." + p[1] + "." + p[0] : p[2] + "/" + p[1] + "/" + p[0]; }
function datumLang(iso) {
  var p = iso.split("-");
  var d = new Date(+p[0], +p[1] - 1, +p[2]);
  return tx("weekday" + d.getDay()) + ", " + datumTeile(p);
}
function datumKurz(iso) {
  if (!iso) return "";
  return datumTeile(iso.substring(0, 10).split("-"));
}
function terminText(w) { return w === TICKET ? ticketText() : /^\d{4}-\d{2}-\d{2}$/.test(w || "") ? datumLang(w) : (w || ""); }
function datumEingabe(text) {
  var m = /^(\d{1,2})[./](\d{1,2})[./](\d{4})$/.exec(text.trim());
  if (!m) return "";
  var d = new Date(+m[3], +m[2] - 1, +m[1]);
  if (d.getMonth() !== +m[2] - 1 || d.getDate() !== +m[1]) return "";
  return isoDatum(d);
}
function enthaelt(liste, w) { return liste.indexOf(w) !== -1; }
function eindeutig(liste) { return liste.filter(function (w, i) { return liste.indexOf(w) === i; }); }
function nachName(a, b) { return a.localeCompare(b, "de"); }

/* Reihenfolge der Standorte innerhalb einer Gruppe: alphabetisch (nach dem angezeigten Namen) oder – nach Drag and Drop
 * in der Verwaltung – wie in der Liste der Stammdaten. anzeige(s) = angezeigter Name. */
function standortReihe(liste, anzeige) {
  var sd = daten().stammdaten;
  if (sd.eigeneReihenfolge) return liste.slice().sort(function (a, b) { return sd.standorte.indexOf(a) - sd.standorte.indexOf(b); });
  return liste.slice().sort(function (a, b) { return anzeige(a).localeCompare(anzeige(b), "de"); });
}
function sortiereTermin(a, b) {
  if (a === TICKET) return b === TICKET ? 0 : -1;
  if (b === TICKET) return 1;
  return a < b ? -1 : a > b ? 1 : 0;
}
function leeren(el) { while (el.firstChild) el.removeChild(el.firstChild); }
function neuesEl(tag, klasse, text) {
  var e = document.createElement(tag);
  if (klasse) e.className = klasse;
  if (text !== undefined) e.textContent = text;
  return e;
}
function trimmen(s) { return (s || "").replace(/^\s+|\s+$/g, ""); }
function pruefeEintrag(e) {
  e.benutzer = trimmen(e.benutzer);
  e.problem = trimmen(e.problem);
  if (!e.standort) throw new Error(tx("selectLocation"));
  if (!e.benutzer) throw new Error(tx("enterUser"));
  if (!e.wunschtermin) throw new Error(tx("selectDate"));
  if (!e.problem) throw new Error(tx("describeProblem"));
  return e;
}
// Meldung im Aussehen der Infozeile (app.css .meldung): Erfolg grün und nach 5 Sekunden weg; Fehler rot und
// laufende Vorgänge („bleibt“, Hinweis) bleiben stehen (Globale Richtlinien › Info- und Statuszeilen)
function setzeMeldung(el, text, fehler, bleibt) {
  if (el._ausblenden) { clearTimeout(el._ausblenden); el._ausblenden = null; }
  el.textContent = text;
  el.title = text || ""; // einzeilig mit „…“, der ganze Text im Tooltip
  el.classList.toggle("fehler", !!fehler);
  el.classList.toggle("laufend", !fehler && !!bleibt); // laufender Vorgang: Hinweis in Akzentfarbe
  if (text && !fehler && !bleibt) {
    el._ausblenden = setTimeout(function () {
      el._ausblenden = null;
      if (el.textContent === text && !el.classList.contains("fehler")) el.textContent = "";
    }, 5000);
  }
}
function daten() { return stand.daten; }

/* ---------- Anzeige ---------- */

function optionen(select, werte, wert) {
  leeren(select);
  werte.forEach(function (w) {
    var o = document.createElement("option");
    o.value = w[0];
    o.textContent = w[1];
    select.appendChild(o);
  });
  if (wert !== undefined && wert !== "" && werte.some(function (w) { return w[0] === wert; })) select.value = wert;
}
function terminOptionen(aktuell) {
  var h = heute(), liste = [], t = daten().stammdaten.termine;
  t.forEach(function (x) { if (x >= h || x === aktuell) liste.push([x, datumLang(x)]); });
  if (aktuell && aktuell !== TICKET && !enthaelt(t, aktuell)) liste.unshift([aktuell, datumLang(aktuell)]);
  liste.push([TICKET, ticketText()]);
  return liste;
}
/* ---------- Standorte gruppieren (nach Ort oder Art, je Kunde einstellbar) ---------- */

var STANDARD_ARTEN = ["Verwaltung", "Bauhöfe", "Feuerwehren", "Schulen und KiTas", "Kläranlagen und Wasser", "Gemeinschaftshäuser"];

// Art aus dem Namen ableiten (Vorschlag; gilt nur, wenn es die Gruppe gibt)
function artVorschlag(name) {
  var n = name.toLowerCase();
  if (/feuerwehr|ffw/.test(n)) return "Feuerwehren";
  if (/bauhof|wertstoff|recycling/.test(n)) return "Bauhöfe";
  if (/kl(ä|ae)ranlage|wasser|pumpwerk|abwasser/.test(n)) return "Kläranlagen und Wasser";
  if (/schule|kita|kinderg|krippe|hort|mittagsbetreuung/.test(n)) return "Schulen und KiTas";
  if (/rathaus|verwaltung|amt\b|ewo|kasse|k(ä|ae)mmerei|standesamt|b(ü|ue)rgerb(ü|ue)ro|rente|bauamt|vg\b/.test(n)) return "Verwaltung";
  if (/gemeindezentrum|gemeinschaftshaus|b(ü|ue)rgerhaus|halle|b(ü|ue)cherei|vereinsheim|dorfgemeinschaft/.test(n)) return "Gemeinschaftshäuser";
  return "";
}

// Orte automatisch erkennen (nur solange keine Ort-Gruppen festgelegt sind):
// was nach "Freiwillige Feuerwehr" steht, und Endungen, die bei mehreren Standorten vorkommen
function erkannteOrte() {
  var zaehler = {}, orte = [];
  daten().stammdaten.standorte.forEach(function (s) {
    var m = /^(freiwillige\s+)?feuerwehr\s+(.+)$/i.exec(s.trim());
    if (m) orte.push(m[2].trim());
    var w = s.trim().split(/\s+/);
    if (w.length > 1) { var l = w[w.length - 1]; zaehler[l] = (zaehler[l] || 0) + 1; }
  });
  Object.keys(zaehler).forEach(function (k) { if (zaehler[k] > 1 && /^[A-ZÄÖÜ]/.test(k)) orte.push(k); });
  return eindeutig(orte).sort(nachName);
}

// Aktuelle Gruppen: festgelegte (Verwaltung › Gruppen) oder, solange keine festgelegt sind, die erkannten bzw. Standardliste
function gruppen() {
  var sd = daten().stammdaten;
  var g = {
    sammelOrt: sd.sammelOrt || "Allgemein",
    sammelArt: sd.sammelArt || "Sonstige",
    orte: (sd.ortGruppen || []).length ? sd.ortGruppen.slice() : erkannteOrte(),
    arten: (sd.artGruppen || []).length ? sd.artGruppen.slice() : STANDARD_ARTEN.slice(),
    orteFest: !!(sd.ortGruppen || []).length,
    artenFest: !!(sd.artGruppen || []).length
  };
  g.orte = g.orte.filter(function (o) { return o !== g.sammelOrt; });
  g.arten = g.arten.filter(function (o) { return o !== g.sammelArt; });
  return g;
}

function ortVorschlag(name, g) {
  var liste = g.orte.slice().sort(function (a, b) { return b.length - a.length; }); // längere zuerst ("Ober-Beispielhausen" vor "Beispielhausen")
  for (var i = 0; i < liste.length; i++) {
    var k = liste[i].replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
    if (new RegExp("(^|[\\s/(-])" + k + "($|[\\s/)-])", "i").test(name)) return liste[i];
  }
  return g.sammelOrt;
}
function artVorschlagIn(name, g) {
  var v = artVorschlag(name);
  return enthaelt(g.arten, v) ? v : g.sammelArt;
}
function ortVon(name, g) {
  g = g || gruppen();
  var fest = (daten().stammdaten.orte || {})[name];
  return fest && (fest === g.sammelOrt || enthaelt(g.orte, fest)) ? fest : ortVorschlag(name, g);
}
function artVon(name, g) {
  g = g || gruppen();
  var fest = (daten().stammdaten.arten || {})[name];
  return fest && (fest === g.sammelArt || enthaelt(g.arten, fest)) ? fest : artVorschlagIn(name, g);
}

// Anzeigename in der Ort-Gruppe ohne den Ort ("Bauhof Musterstadt" unter "Musterstadt" → "Bauhof")
function kurzName(name, ort, g) {
  if (ort === g.sammelOrt) return name;
  var k = ort.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
  var kurz = name.replace(new RegExp("(^|\\s)" + k + "(?=$|\\s)", "i"), " ").replace(/\s+/g, " ").trim();
  return kurz.length ? kurz : name;
}

// Häufigste Standorte (über alle Themen)
function haeufigsteStandorte(anzahl) {
  var z = {};
  daten().anfragen.forEach(function (a) { if (a.standort) z[a.standort] = (z[a.standort] || 0) + 1; });
  return Object.keys(z).sort(function (a, b) { return z[b] - z[a] || a.localeCompare(b, "de"); }).slice(0, anzahl);
}

// Auswahl "Standort" füllen: oben "Zuletzt verwendet", darunter nach Ort/Art gruppiert (Einstellung im Admin-Bereich)
function standortAuswahl(select, wert, mitZuletzt) {
  var liste = daten().stammdaten.standorte.slice();
  if (wert && !enthaelt(liste, wert)) liste.push(wert);
  var art = (stand.aussehen || {}).gruppierung || "ort";
  leeren(select);
  var option = function (ziel, value, text) {
    var o = document.createElement("option");
    o.value = value;
    o.textContent = text;
    if (text !== value) o.title = value;
    ziel.appendChild(o);
  };
  if (mitZuletzt) {
    var oben = [];
    var letzter = letzterStandort($("n-benutzer").value);
    if (letzter && enthaelt(liste, letzter)) oben.push(letzter);
    haeufigsteStandorte(3).forEach(function (s) { if (enthaelt(liste, s) && !enthaelt(oben, s)) oben.push(s); });
    if (oben.length && liste.length > 8) {
      var g0 = document.createElement("optgroup");
      g0.label = tx("recentlyUsed");
      oben.forEach(function (s) { option(g0, s, s); });
      select.appendChild(g0);
    }
  }
  if (art === "keine") {
    standortReihe(liste, function (s) { return s; }).forEach(function (s) { option(select, s, s); });
  } else {
    var gs = gruppen(), inhalt = {};
    liste.forEach(function (s) {
      var g = art === "art" ? artVon(s, gs) : ortVon(s, gs);
      (inhalt[g] = inhalt[g] || []).push(s);
    });
    // Reihenfolge wie unter Verwaltung › Gruppen: Sammelgruppe "Allgemein" oben, "Sonstige" unten
    var reihe = art === "art" ? gs.arten.concat([gs.sammelArt]) : [gs.sammelOrt].concat(gs.orte);
    reihe.filter(function (g) { return inhalt[g]; }).forEach(function (g) {
      var og = document.createElement("optgroup");
      og.label = anzeigeName(g);
      var name = function (s) { return art === "ort" ? kurzName(s, g, gs) : s; };
      standortReihe(inhalt[g], name).forEach(function (s) { option(og, s, name(s)); });
      select.appendChild(og);
    });
  }
  if (wert && enthaelt(liste, wert)) select.value = wert;
}

function standortOptionen(aktuell) {
  var l = daten().stammdaten.standorte.slice();
  if (aktuell && !enthaelt(l, aktuell)) l.unshift(aktuell);
  return l.map(function (s) { return [s, s]; });
}
function feldListe(name) { return daten().anfragen.map(function (a) { return a[name]; }); }

function kopfZeichnen() {
  var a = stand.aussehen || {}, p = stand.programm || {};
  $("titel").textContent = anzeigeName(a.titel || "IT-Themensammlung");
  $("untertitel").textContent = anzeigeName(a.untertitel || "");
  document.title = anzeigeName(a.titel || "IT-Themensammlung") + (a.kunde ? " · " + a.kunde : "");
  var v = encodeURIComponent(a.logoStand || "");
  // Kundenlogo oben links statt des Programm-Icons (ohne Logo bleibt das Icon)
  var mitLogo = !!(a.logoHell || a.logoDunkel);
  $("kunde-bild").hidden = !mitLogo;
  $("marke-icon").hidden = mitLogo;
  if (mitLogo) {
    var hell = "/logo/kunde-hell.png?v=" + v, dunkel = "/logo/kunde-dunkel.png?v=" + v;
    if ($("kunde-hell").getAttribute("src") !== hell) $("kunde-hell").setAttribute("src", hell);
    if ($("kunde-dunkel").getAttribute("srcset") !== dunkel) $("kunde-dunkel").setAttribute("srcset", dunkel);
    $("kunde-hell").alt = a.kunde || tx("customerLogoAlt");
  }
  var admin = !!stand.admin, ma = stand.mitarbeiter;
  $("ich").hidden = !ma || admin;
  $("ich").textContent = ma ? ma.name : "";
  $("ich").title = ma ? tx(ma.quelle === "m365" ? "signedInM365" : "signedInAs", ma.konto) : "";
  if (ma && !trimmen($("n-benutzer").value)) $("n-benutzer").value = ma.name;
  $("seite-themen").classList.toggle("gesperrt", !!stand.anmeldungNoetig);
  $("anmeldung-noetig").hidden = !stand.anmeldungNoetig;
  $("anmelden").hidden = admin;
  // Admin über den Anwendungsproxy (Microsoft 365 + AD-Gruppe): keine eigene Sitzung, daher kein "Abmelden"
  $("abmelden").hidden = !admin || !!stand.adminAutomatisch;
  $("an-windows-zeile").hidden = !(stand.aussehen || {}).adAdmins;
  $("k-form").hidden = !!stand.adminAd;
  $("k-ad").hidden = !stand.adminAd;
  $("abmelden").textContent = admin ? tx("signOutName", stand.admin) : "";
  $("reiter-verwaltung").hidden = !admin;
  $("reiter-bericht").hidden = !admin;
  if (!admin && seite !== "themen") reiter("themen");
  $("version-knopf").textContent = "v" + (p.version || "");
  $("info-version").textContent = tx("versionLabel", p.version || "");
  $("info-version").title = p.build ? "Build " + p.build : "";
  $("info-firma").textContent = p.firma || "";
  document.querySelectorAll(".prog-name").forEach(function (e) { e.textContent = p.name || "IT-Themensammler"; });
}

// Standort, den dieser Benutzer zuletzt angegeben hat (aus seinem neuesten Thema), sonst leer
function letzterStandort(name) {
  name = trimmen(name).toLowerCase();
  if (!name) return "";
  var liste = daten().anfragen.filter(function (a) { return a.benutzer.toLowerCase() === name && a.standort; });
  if (!liste.length) return "";
  // neuestes zuerst: nach Erfassungszeit, ohne Zeit (z. B. aus der Excel-Liste) nach Reihenfolge der Eingabe
  var neuestes = liste[liste.length - 1];
  liste.forEach(function (a) { if (a.erfasst && (!neuestes.erfasst || a.erfasst >= neuestes.erfasst)) neuestes = a; });
  return neuestes.standort;
}
var standortVonHand = false;

// Standort aus dem Active Directory (Büro bzw. Abteilung), wenn der angemeldete Mitarbeiter für sich selbst einträgt
function adStandort(name) {
  var ma = stand.mitarbeiter;
  if (!ma || !ma.standort) return "";
  return trimmen(name).toLowerCase() === (ma.name || "").toLowerCase() ? ma.standort : "";
}

function standortVorschlagen() {
  var sel = $("n-standort"), n = $("n-benutzer").value;
  var s = standortVonHand ? sel.value : (letzterStandort(n) || adStandort(n) || sel.value);
  standortAuswahl(sel, s, true); // "Zuletzt verwendet" für diesen Benutzer neu aufbauen
}

function auswahlZeichnen() {
  standortAuswahl($("n-standort"), $("n-standort").value || letzterStandort($("n-benutzer").value) || adStandort($("n-benutzer").value) || gemerkt("standort"), true);
  optionen($("n-termin"), terminOptionen(), $("n-termin").value);
  ticketHinweis();

  var dl = $("benutzer-liste");
  leeren(dl);
  eindeutig(daten().stammdaten.benutzer).sort(nachName).forEach(function (n) {
    var o = document.createElement("option");
    o.value = n;
    dl.appendChild(o);
  });

  var t = eindeutig(feldListe("wunschtermin")).sort(sortiereTermin).map(function (w) { return [w, terminText(w)]; });
  optionen($("f-termin"), [["", tx("allDates")]].concat(t), $("f-termin").value);
  var o = eindeutig(feldListe("standort")).sort(nachName).map(function (s) { return [s, s]; });
  optionen($("f-standort"), [["", tx("allLocations")]].concat(o), $("f-standort").value);
}

function ticketHinweis() {
  var ticket = $("n-termin").value === TICKET;
  var a = stand.aussehen || {};
  // Hinweis immer sichtbar; bei "Schnellstmöglich/Ticket" hervorgehoben und Eintragen gesperrt
  $("n-ticket").hidden = !a.ticketMail && !a.hotline;
  $("n-ticket").classList.toggle("aktiv", ticket);
  $("n-absenden").disabled = ticket;
  var el = $("n-ticket-text");
  leeren(el);
  // "Bitte direkt{0} melden.": vor und nach {0} stehen die Textteile der Sprache, dazwischen E-Mail und Hotline
  var rahmen = tx("ticketPleaseReport").split("{0}");
  el.appendChild(document.createTextNode(rahmen[0]));
  if (a.ticketMail) {
    el.appendChild(document.createTextNode(tx("ticketByMail")));
    var link = neuesEl("a", "", a.ticketMail);
    link.href = "mailto:" + a.ticketMail;
    el.appendChild(link);
  }
  if (a.hotline) el.appendChild(document.createTextNode((a.ticketMail ? tx("ticketOr") : "") + tx("ticketHotline", a.hotline)));
  el.appendChild(document.createTextNode(rahmen[1] || ""));
}

function tabelleZeichnen() {
  var suche = trimmen($("f-suche").value).toLowerCase();
  var fT = $("f-termin").value, fS = $("f-standort").value, h = heute();
  var admin = !!stand.admin;
  // Darf der Mitarbeiter erledigte Themen sehen? (Verwaltung › Aussehen; der Server liefert sie dann gar nicht erst)
  var mitErledigten = admin || (stand.aussehen || {}).erledigteSichtbar !== false;
  $("segment").hidden = !mitErledigten;
  if (!mitErledigten && filterStatus !== "offen") {
    filterStatus = "offen";
    document.querySelectorAll("#segment button").forEach(function (x) { x.classList.toggle("aktiv", x.getAttribute("data-status") === "offen"); });
  }
  var treffer = daten().anfragen.filter(function (a) {
    if (filterStatus === "offen" && a.erledigtAm) return false;
    if (filterStatus === "erledigt" && !a.erledigtAm) return false;
    if (fT && a.wunschtermin !== fT) return false;
    if (fS && a.standort !== fS) return false;
    return !suche || (a.standort + " " + a.benutzer + " " + a.problem + " " + (a.notiz || "") + " " + (a.hinweis || "") + " " + statusText(a.status)).toLowerCase().indexOf(suche) !== -1;
  }).sort(function (a, b) {
    if (!!a.erledigtAm !== !!b.erledigtAm) return a.erledigtAm ? 1 : -1;
    if (a.erledigtAm) return a.erledigtAm < b.erledigtAm ? 1 : a.erledigtAm > b.erledigtAm ? -1 : 0;
    return sortiereTermin(a.wunschtermin, b.wunschtermin) || a.standort.localeCompare(b.standort, "de");
  });

  var tbody = $("zeilen");
  leeren(tbody);
  treffer.forEach(function (a) {
    var z = tbody.insertRow(-1);
    if (a.erledigtAm) z.className = "fertig";
    z.insertCell(-1).textContent = a.standort;
    var bz = z.insertCell(-1);
    bz.textContent = a.benutzer;
    if (a.ersteller) bz.title = tx("enteredBy", a.ersteller.replace(/^ad:/, ""));
    var t = z.insertCell(-1);
    if (a.wunschtermin === TICKET) t.appendChild(neuesEl("span", "marke-klein ticket", ticketText()));
    else t.textContent = terminText(a.wunschtermin);
    if (!a.erledigtAm && a.wunschtermin !== TICKET && a.wunschtermin < h) {
      t.appendChild(document.createElement("br"));
      t.appendChild(neuesEl("span", "marke-klein spaet", tx("datePassed")));
    }
    var pz = z.insertCell(-1);
    pz.appendChild(neuesEl("div", "text", a.problem));
    standZeichnen(pz, a);
    if (a.notiz) pz.appendChild(neuesEl("div", "text loesung", a.notiz));
    if (a.bild) {
      var bb = neuesEl("button", "bild-knopf", tx("viewImage"));
      bb.type = "button";
      bb.onclick = function () { bildOeffnen(a); };
      pz.appendChild(bb);
    }

    var cb = document.createElement("input");
    cb.type = "checkbox";
    cb.checked = !!a.erledigtAm;
    cb.disabled = !admin;
    cb.title = admin ? tx(a.erledigtAm ? "reopen" : "markDoneTip") : tx(a.erledigtAm ? "stateDone" : "stateOpen");
    cb.setAttribute("aria-label", cb.title);
    cb.onclick = function () {
      if (cb.checked) {
        cb.checked = false; // Haken erst nach dem Dialog setzen
        erledigenOeffnen(a);
      } else {
        zuruecknehmen(a.id, cb);
      }
    };
    var kasten = neuesEl("label", "check");
    kasten.appendChild(cb);
    kasten.appendChild(document.createElement("span"));
    var hz = z.insertCell(-1);
    hz.className = "haken";
    hz.appendChild(kasten);

    var dz = z.insertCell(-1);
    dz.className = "datum";
    dz.textContent = datumKurz(a.erledigtAm);
    if (a.erledigtAm && a.erledigtVon) dz.appendChild(neuesEl("span", "von", a.erledigtVon));

    var mz = z.insertCell(-1);
    mz.className = "mehr";
    if (admin || istEigen(a)) {
      var b = neuesEl("button", "", tx("edit"));
      b.type = "button";
      b.onclick = function () { bearbeiten(a.id); };
      mz.appendChild(b);
      if (!admin) mz.appendChild(neuesEl("span", "eigen-marke", tx("yourTopic")));
    }
  });
  if (!treffer.length) {
    var td = tbody.insertRow(-1).insertCell(-1);
    td.colSpan = 7;
    td.className = "leer";
    td.textContent = filterStatus === "offen" && !suche && !fT && !fS ? tx("noOpenTopics") : tx("noMatches");
  }
  var offen = daten().anfragen.filter(function (a) { return !a.erledigtAm; }).length;
  $("anzahl").textContent = tx("countOpen", offen);
}

// Stand eines offenen Themas (In Arbeit, Rückfrage …) mit dem Hinweis des Technikers
function standZeichnen(zelle, a) {
  if (a.erledigtAm || (!a.status && !a.hinweis)) return;
  var d = neuesEl("div", "stand-zeile");
  if (statusText(a.status)) d.appendChild(neuesEl("span", "marke-klein stand-" + a.status, statusText(a.status)));
  if (a.hinweis) d.appendChild(neuesEl("span", "text stand-hinweis", a.hinweis));
  zelle.appendChild(d);
}

function bildAdresse(a) { return "/api/anfragen/" + a.id + "/bild?v=" + encodeURIComponent(a.bild || ""); }
function bildOeffnen(a) {
  $("bild-titel").textContent = tx("imageTitle", a.benutzer, a.standort);
  $("bild-gross").setAttribute("src", bildAdresse(a));
  $("bild-neu").setAttribute("href", bildAdresse(a));
  dialogOeffnen("bild-dialog");
}
// Bild prüfen, bevor es hochgeladen wird; liefert eine Fehlermeldung oder ""
function bildFehler(datei) {
  if (!datei) return "";
  if (!/^image\/(png|jpeg|gif|bmp)$/.test(datei.type || "")) return tx("chooseImage");
  if (datei.size > 10 * 1024 * 1024) return tx("imageTooLarge10");
  return "";
}
function bildSenden(id, datei) {
  return senden("/api/anfragen/" + id + "/bild", "PUT", datei, datei.type, stand.admin ? "" : schluesselVon(id));
}

function listeZeichnen(name) {
  var ul = $("l-" + name), werte = daten().stammdaten[name], h = heute();
  leeren(ul);
  var sd = daten().stammdaten;
  werte.forEach(function (w) {
    var vorbei = name === "termine" && w < h;
    var li = neuesEl("li", vorbei ? "vorbei" : "");
    var text = neuesEl("span", "eintrag", (name === "termine" ? datumLang(w) : w) + (vorbei ? tx("past") : ""));
    var knoepfe = neuesEl("span", "knoepfe");
    if (name === "benutzer" && enthaelt(sd.adBenutzer || [], w)) text.appendChild(neuesEl("span", "zuordnung", tx("fromAd")));
    if (name === "termine") {
      var tb = neuesEl("button", "", tx("edit"));
      tb.type = "button";
      tb.onclick = function () { terminOeffnen(w); };
      knoepfe.appendChild(tb);
    }
    if (name === "benutzer") {
      var nb = neuesEl("button", "", tx("edit"));
      nb.type = "button";
      nb.onclick = function () { benutzerOeffnen(w); };
      knoepfe.appendChild(nb);
    }
    // Benutzer aus dem AD werden ausgeblendet statt gelöscht (der Abgleich würde sie sonst wieder eintragen)
    var ad = name === "benutzer" && enthaelt(sd.adBenutzer || [], w);
    var b = neuesEl("button", "", tx(ad ? "hide" : "remove"));
    b.type = "button";
    if (ad) b.title = tx("hideTip");
    b.onclick = function () {
      listeAendern(name, function (l) { return l.filter(function (x) { return x !== w; }); });
    };
    knoepfe.appendChild(b);
    li.appendChild(text);
    li.appendChild(knoepfe);
    ul.appendChild(li);
  });
  if (name === "termine") ul.appendChild(neuesEl("li", "fest", tx("ticketDateNote", ticketText())));
  else if (!werte.length) ul.appendChild(neuesEl("li", "fest", tx("noEntries")));
  if (name === "benutzer") ausgeblendeteZeichnen();
}

// Ausgeblendete AD-Benutzer: zusammengeklappt unter der Liste, mit "Einblenden"
function ausgeblendeteZeichnen() {
  var sd = daten().stammdaten, aus = (sd.adAusgeschlossen || []).slice().sort(nachName), ul = $("l-ausgeblendet");
  $("b-ausgeblendet").hidden = !aus.length;
  $("b-ausgeblendet-titel").textContent = tx("hiddenCount", aus.length);
  leeren(ul);
  aus.forEach(function (w) {
    var li = neuesEl("li");
    var text = neuesEl("span", "eintrag", w);
    text.appendChild(neuesEl("span", "zuordnung", tx("fromAd")));
    var knoepfe = neuesEl("span", "knoepfe");
    var b = neuesEl("button", "", tx("unhide"));
    b.type = "button";
    b.onclick = function () {
      listeAendern("benutzer", function (l) { if (!enthaelt(l, w)) l.push(w); return l.sort(nachName); });
    };
    knoepfe.appendChild(b);
    li.appendChild(text);
    li.appendChild(knoepfe);
    ul.appendChild(li);
  });
}

function aussehenZeichnen(erzwingen) {
  var a = stand.aussehen || {};
  // Eingaben nicht überschreiben, solange der Admin gerade etwas ändert
  if (erzwingen || !aussehenGeaendert) {
    $("a-titel").value = a.titel || "";
    $("a-untertitel").value = a.untertitel || "";
    $("a-kunde").value = a.kunde || "";
    $("a-mail").value = a.ticketMail || "";
    $("a-hotline").value = a.hotline || "";
    $("a-gruppierung").value = a.gruppierung || "ort";
    $("a-erledigte").checked = a.erledigteSichtbar !== false;
    $("a-anmeldung").value = a.mitarbeiterAnmeldung || "aus";
    $("a-adstandort").value = a.adStandortFeld || "";
    var lm = String(a.loeschMonate || 0), ls = $("a-loeschfrist");
    if (!Array.prototype.some.call(ls.options, function (o) { return o.value === lm; })) {
      var lo = document.createElement("option"); // von Hand in der einstellungen.json gesetzter Wert
      lo.value = lm; lo.textContent = tx("monthsAfterDone", lm);
      ls.appendChild(lo);
    }
    ls.value = lm;
    $("a-archiv").checked = a.loeschArchiv !== false;
    $("a-archiv").disabled = lm === "0";
    if (document.activeElement !== $("a-admingruppe")) $("a-admingruppe").value = a.adAdminGruppe || "";
    aussehenGeaendert = false;
  }
  var v = encodeURIComponent(a.logoStand || "");
  logoVorschau("hell", a.logoHell, "/logo/kunde-hell.png?v=" + v, tx("noLogo"));
  logoVorschau("dunkel", a.logoDunkel, "/logo/kunde-dunkel.png?v=" + v, tx(a.logoHell ? "sameAsLight" : "noLogo"));
}
function logoVorschau(art, vorhanden, url, leer) {
  var img = $("lv-" + art);
  img.hidden = !vorhanden;
  if (vorhanden && img.getAttribute("src") !== url) img.setAttribute("src", url);
  $("lv-" + art + "-leer").hidden = vorhanden;
  $("lv-" + art + "-leer").textContent = leer;
  $("ll-" + art).disabled = !vorhanden;
}

function anzeigen() {
  spracheAusStand();
  kopfZeichnen();
  auswahlZeichnen();
  tabelleZeichnen();
  if (stand.admin && seite === "bericht") berichtZeichnen();
  if (stand.admin) {
    tafelZeichnen();
    adZeichnen();
    updateZeichnen();
    listeZeichnen("benutzer");
    listeZeichnen("termine");
    aussehenZeichnen(false);
  }
}

/* ---------- Anmelden ---------- */

function dialogOeffnen(id) {
  var d = $(id);
  if (!d.open) d.showModal();
}
function dialogSchliessen(id) {
  var d = $(id);
  if (d.open) d.close();
}
function dialogOffen() {
  return Array.prototype.some.call(document.querySelectorAll("dialog"), function (d) { return d.open; });
}
document.querySelectorAll("[data-schliessen]").forEach(function (b) {
  b.onclick = function () { b.closest("dialog").close(); };
});

$("anmelden").onclick = function () {
  setzeMeldung($("an-meldung"), "", true);
  $("an-kennwort").value = "";
  if (!$("an-name").value) $("an-name").value = gemerkt("admin");
  dialogOeffnen("anmelde-dialog");
  ($("an-name").value ? $("an-kennwort") : $("an-name")).focus();
};
$("anmelde-form").onsubmit = async function (ev) {
  ev.preventDefault();
  var name = trimmen($("an-name").value), k = $("an-kennwort").value;
  if (!name || !k) { setzeMeldung($("an-meldung"), tx("enterNamePassword"), true); return; }
  try {
    await senden("/api/anmelden", "POST", { name: name, kennwort: k });
    merken("admin", name);
    $("an-kennwort").value = "";
    dialogSchliessen("anmelde-dialog");
  } catch (e) {
    $("an-kennwort").value = "";
    setzeMeldung($("an-meldung"), e.message, true);
    $("an-kennwort").focus();
  }
};
$("abmelden").onclick = async function () {
  domaeneAbgemeldet = true;
  try { await senden("/api/abmelden", "POST", {}); } catch (e) { warnung(e.message); }
};
// Admins der AD-Gruppe: mit dem Windows-Konto anmelden
$("an-windows").onclick = async function () {
  setzeMeldung($("an-meldung"), "", true);
  if (await domaeneAnmelden() && stand.admin) dialogSchliessen("anmelde-dialog");
  else setzeMeldung($("an-meldung"), stand.admin ? "" : (domaeneFehler || tx("notInAdminGroup")), true);
};

/* ---------- Stammdaten ---------- */

// Stammdaten mit allen Feldern kopieren (für PUT /api/stammdaten)
function stammKopie() {
  var s = daten().stammdaten;
  return {
    standorte: s.standorte.slice(), benutzer: s.benutzer.slice(), termine: s.termine.slice(),
    orte: Object.assign({}, s.orte || {}), arten: Object.assign({}, s.arten || {}),
    eigeneReihenfolge: !!s.eigeneReihenfolge
  };
}

var zuordnungName = "";
var standortLoeschenBereit = false;
// Standort entfernen (zweiter Klick bestätigt); die Themen behalten ihren Standort-Text
$("z-loeschen").onclick = async function () {
  if (!standortLoeschenBereit) {
    standortLoeschenBereit = true;
    this.textContent = tx("reallyRemove");
    return;
  }
  var name = zuordnungName;
  if (await listeAendern("standorte", function (l) { return l.filter(function (x) { return x !== name; }); })) {
    dialogSchliessen("z-dialog");
    setzeMeldung($("g-meldung"), tx("removedName", name), false);
  }
};
var zusammenfuehren = false;
function zuordnenOeffnen(name) {
  zuordnungName = name;
  zusammenfuehren = false;
  standortLoeschenBereit = false;
  $("z-loeschen").textContent = tx("remove");
  $("z-speichern").textContent = tx("save");
  var sd = daten().stammdaten, gs = gruppen();
  $("z-neu").value = name;
  var n = daten().anfragen.filter(function (a) { return a.standort === name; }).length;
  $("z-hinweis").hidden = !n;
  $("z-hinweis").textContent = n === 1 ? tx("oneTopicHasLocation") : tx("nTopicsHaveLocation", n);
  var fuellen = function (sel, liste, fest, vorschlag) {
    leeren(sel);
    var o = document.createElement("option");
    o.value = "";
    o.textContent = tx("automaticWith", anzeigeName(vorschlag));
    sel.appendChild(o);
    liste.forEach(function (x) { var e = document.createElement("option"); e.value = x; e.textContent = anzeigeName(x); sel.appendChild(e); });
    sel.value = fest && enthaelt(liste, fest) ? fest : "";
  };
  fuellen($("z-ort"), [gs.sammelOrt].concat(gs.orte), (sd.orte || {})[name], ortVorschlag(name, gs));
  fuellen($("z-art"), gs.arten.concat([gs.sammelArt]), (sd.arten || {})[name], artVorschlagIn(name, gs));
  setzeMeldung($("z-meldung"), "", true);
  dialogOeffnen("z-dialog");
  $("z-neu").focus();
}
$("z-neu").addEventListener("input", function () {
  // anderer Name: Zusammenführen erneut bestätigen
  if (zusammenfuehren) { zusammenfuehren = false; $("z-speichern").textContent = tx("save"); setzeMeldung($("z-meldung"), "", true); }
});
$("z-form").onsubmit = async function (ev) {
  ev.preventDefault();
  var ort = $("z-ort").value, art = $("z-art").value, alt = zuordnungName, neu = trimmen($("z-neu").value);
  if (!neu) { setzeMeldung($("z-meldung"), tx("enterName"), true); return; }
  try {
    await senden("/api/standort", "POST", { alt: alt, neu: neu, ort: ort, art: art, zusammenfuehren: zusammenfuehren });
    dialogSchliessen("z-dialog");
    var r = stand.neu || {};
    // Standort im Formular "Neues Thema" mitziehen
    if (gemerkt("standort") === alt) merken("standort", r.standort || neu);
    setzeMeldung($("g-meldung"), r.standort && r.standort !== alt
      ? tx("locationRenamed", r.standort) + (r.themen ? tx("topicsAdjusted", themenAnzahl(r.themen)) : ".")
      : tx("locationSaved"), false);
  } catch (e) {
    if (e.status === 409) {
      zusammenfuehren = true;
      $("z-speichern").textContent = tx("merge");
    }
    setzeMeldung($("z-meldung"), e.message, true);
  }
};

/* ---------- Standorte und Gruppen: Tafel mit Drag and Drop ----------
 * Je Gruppe eine Spalte. Standort in eine Spalte ziehen = fest zuordnen; Spaltenkopf ziehen = Reihenfolge.
 * Klick auf einen Standort öffnet "Standort bearbeiten" (dort auch Ort/Art wählen – so geht es auch auf dem Tablet). */

var tafelAnsicht = null;   // "ort" | "art"; anfangs wie unter Aussehen eingestellt
var gezogen = null;        // { art: "standort" | "gruppe", name }

function tafelArt() {
  if (!tafelAnsicht) tafelAnsicht = (stand.aussehen || {}).gruppierung === "art" ? "art" : "ort";
  return tafelAnsicht;
}

function tafelZeichnen() {
  var art = tafelArt(), gs = gruppen(), sd = daten().stammdaten;
  document.querySelectorAll("#t-ansicht button").forEach(function (x) { x.classList.toggle("aktiv", x.getAttribute("data-ansicht") === art); });
  var sammel = art === "ort" ? gs.sammelOrt : gs.sammelArt;
  var spalten = art === "ort" ? [gs.sammelOrt].concat(gs.orte) : gs.arten.concat([gs.sammelArt]);
  var fest = art === "ort" ? gs.orteFest : gs.artenFest;
  $("t-az").hidden = !sd.eigeneReihenfolge;
  $("t-hinweis").hidden = fest;
  $("t-hinweis").textContent = tx(art === "ort" ? "placesNotFixed" : "typesNotFixed");

  var inhalt = {};
  spalten.forEach(function (g) { inhalt[g] = []; });
  sd.standorte.forEach(function (s) {
    var g = art === "ort" ? ortVon(s, gs) : artVon(s, gs);
    (inhalt[g] = inhalt[g] || []).push(s);
  });

  var t = $("tafel");
  leeren(t);
  spalten.forEach(function (g) {
    var istSammel = g === sammel;
    var sp = neuesEl("div", "spalte" + (istSammel ? " sammel" : ""));
    var kopf = neuesEl("div", "spalte-kopf");
    var titel = neuesEl("span", "spalte-titel", anzeigeName(g));
    titel.title = tx(istSammel ? (art === "ort" ? "noPlaceTip" : "noTypeTip") : "dragToReorder");
    kopf.appendChild(titel);
    kopf.appendChild(neuesEl("span", "spalte-zahl", String(inhalt[g].length)));
    var ub = neuesEl("button", "spalte-knopf", "✎");
    ub.type = "button";
    ub.title = tx("renameGroupTip");
    ub.onclick = function () { umbenennenOeffnen(art, g); };
    kopf.appendChild(ub);
    if (!istSammel) {
      var wb = neuesEl("button", "spalte-knopf", "×");
      wb.type = "button";
      wb.title = tx("removeGroupTip", anzeigeName(sammel));
      wb.onclick = function () { gruppenAendern(art, "weg", g); };
      kopf.appendChild(wb);
      kopf.draggable = true;
      kopf.ondragstart = function (e) {
        gezogen = { art: "gruppe", name: g };
        e.dataTransfer.effectAllowed = "move";
        e.dataTransfer.setData("text/plain", g);
        sp.classList.add("gezogen");
      };
      kopf.ondragend = function () { sp.classList.remove("gezogen"); gezogen = null; };
    }
    sp.appendChild(kopf);

    var anzeige = function (s) { return art === "ort" ? kurzName(s, g, gs) : s; };
    standortReihe(inhalt[g], anzeige).forEach(function (s) {
      var fix = art === "ort" ? (sd.orte || {})[s] === g : (sd.arten || {})[s] === g;
      var k = neuesEl("div", "kaertchen" + (fix ? "" : " auto"));
      k.draggable = true;
      k.tabIndex = 0;
      k.title = s + (fix ? "" : tx("autoDetectedSuffix")) + tx("clickToEdit");
      k.appendChild(neuesEl("span", "k-name", art === "ort" ? kurzName(s, g, gs) : s));
      k.appendChild(neuesEl("span", "k-info", anzeigeName(art === "ort" ? artVon(s, gs) : ortVon(s, gs))));
      k.onclick = function () { zuordnenOeffnen(s); };
      k.onkeydown = function (e) { if (e.key === "Enter" || e.key === " ") { e.preventDefault(); zuordnenOeffnen(s); } };
      k.ondragstart = function (e) {
        gezogen = { art: "standort", name: s };
        e.dataTransfer.effectAllowed = "move";
        e.dataTransfer.setData("text/plain", s);
        setTimeout(function () { k.classList.add("gezogen"); }, 0);
      };
      k.ondragend = function () { k.classList.remove("gezogen"); gezogen = null; };
      // auf ein anderes Kärtchen ziehen: davor bzw. dahinter einsortieren (obere bzw. untere Hälfte)
      k.ondragover = function (e) {
        if (!gezogen || gezogen.art !== "standort" || gezogen.name === s) return;
        e.preventDefault();
        e.stopPropagation();
        e.dataTransfer.dropEffect = "move";
        var r = k.getBoundingClientRect(), nach = e.clientY > r.top + r.height / 2;
        k.classList.toggle("einfuegen-vor", !nach);
        k.classList.toggle("einfuegen-nach", nach);
        sp.classList.add("ueber");
      };
      k.ondragleave = function () { k.classList.remove("einfuegen-vor", "einfuegen-nach"); };
      k.ondrop = function (e) {
        e.preventDefault();
        e.stopPropagation();
        var nach = k.classList.contains("einfuegen-nach");
        k.classList.remove("einfuegen-vor", "einfuegen-nach");
        sp.classList.remove("ueber");
        var z = gezogen;
        gezogen = null;
        if (z && z.art === "standort" && z.name !== s) verschieben(z.name, art, g, s, nach);
      };
      sp.appendChild(k);
    });
    if (!inhalt[g].length) sp.appendChild(neuesEl("div", "spalte-leer", tx("dragLocationsHere")));

    sp.ondragover = function (e) {
      if (!gezogen) return;
      if (gezogen.art === "gruppe" && (istSammel || gezogen.name === g)) return;
      e.preventDefault();
      e.dataTransfer.dropEffect = "move";
      sp.classList.add("ueber");
    };
    sp.ondragleave = function (e) { if (!sp.contains(e.relatedTarget)) sp.classList.remove("ueber"); };
    sp.ondrop = function (e) {
      e.preventDefault();
      sp.classList.remove("ueber");
      var z = gezogen;
      gezogen = null;
      if (!z) return;
      if (z.art === "standort") verschieben(z.name, art, g, null, true);
      else gruppenAendern(art, "vor", z.name, g);
    };
    t.appendChild(sp);
  });

  // neue Gruppe
  var neu = neuesEl("form", "spalte neu-spalte");
  var feld = document.createElement("input");
  feld.type = "text";
  feld.maxLength = 50;
  feld.placeholder = tx(art === "ort" ? "newPlace" : "newType");
  feld.title = feld.placeholder;
  var nb = neuesEl("button", "knopf neben klein", tx("addGroup"));
  neu.appendChild(feld);
  neu.appendChild(nb);
  neu.onsubmit = async function (e) {
    e.preventDefault();
    var w = trimmen(feld.value);
    if (w) await gruppenAendern(art, "neu", null, w);
  };
  t.appendChild(neu);
}

document.querySelectorAll("#t-ansicht button").forEach(function (b) {
  b.onclick = function () {
    tafelAnsicht = b.getAttribute("data-ansicht");
    tafelZeichnen();
  };
});

/*
 * Standort per Drag and Drop verschieben: fest der Gruppe zuordnen und – auf ein Kärtchen gezogen – davor bzw. dahinter
 * einsortieren (ziel = Standort, nach = dahinter). In eine freie Stelle der Spalte gezogen: ans Ende der Gruppe.
 * Die Reihenfolge gilt dann für die Auswahl beim Eintragen; "A–Z" stellt wieder alphabetisch.
 */
async function verschieben(name, art, gruppe, ziel, nach) {
  var m = $("g-meldung");
  try {
    await senden("/api/daten");
    var gs = gruppen(), neu = stammKopie();
    if (!enthaelt(neu.standorte, name)) throw new Error(tx("locationGone"));
    var vorher = art === "ort" ? ortVon(name, gs) : artVon(name, gs);
    (art === "ort" ? neu.orte : neu.arten)[name] = gruppe;
    neu.ortGruppen = gs.orte;
    neu.artGruppen = gs.arten;
    neu.sammelOrt = gs.sammelOrt;
    neu.sammelArt = gs.sammelArt;
    if (ziel || neu.eigeneReihenfolge) {
      var gruppeVon = function (x) { return art === "ort" ? ortVon(x, gs) : artVon(x, gs); };
      var reihe;
      if (neu.eigeneReihenfolge) {
        reihe = neu.standorte.filter(function (x) { return x !== name; });
      } else {
        // erste eigene Reihenfolge: Ausgangspunkt ist die bisherige alphabetische Anzeige aller Gruppen
        var alleGruppen = art === "ort" ? [gs.sammelOrt].concat(gs.orte) : gs.arten.concat([gs.sammelArt]);
        reihe = [];
        alleGruppen.forEach(function (gr) {
          var inGr = neu.standorte.filter(function (x) { return x !== name && gruppeVon(x) === gr; });
          reihe = reihe.concat(standortReihe(inGr, function (x) { return art === "ort" ? kurzName(x, gr, gs) : x; }));
        });
        neu.standorte.forEach(function (x) { if (x !== name && !enthaelt(reihe, x)) reihe.push(x); });
      }
      var mitglieder = reihe.filter(function (x) { return gruppeVon(x) === gruppe; });
      var bezug = ziel || mitglieder[mitglieder.length - 1];
      var i = bezug ? reihe.indexOf(bezug) : -1;
      if (i < 0) reihe.push(name);
      else reihe.splice(ziel && !nach ? i : i + 1, 0, name);
      neu.standorte = reihe;
      neu.eigeneReihenfolge = true;
    }
    await senden("/api/stammdaten", "PUT", neu);
    setzeMeldung(m, vorher !== gruppe ? tx("nowInGroup", name, anzeigeName(gruppe)) : tx("orderSaved"), false);
  } catch (e) {
    setzeMeldung(m, e.message, true);
  }
}

// Wieder alphabetisch sortieren
async function alphabetisch() {
  try {
    await senden("/api/daten");
    var neu = stammKopie();
    neu.standorte.sort(nachName);
    neu.eigeneReihenfolge = false;
    await senden("/api/stammdaten", "PUT", neu);
    setzeMeldung($("g-meldung"), tx("sortedAz"), false);
  } catch (e) {
    setzeMeldung($("g-meldung"), e.message, true);
  }
}
$("t-az").onclick = alphabetisch;

/*
 * Gruppen ändern (neu, verschieben, umbenennen, entfernen). Die Gruppenlisten werden dabei festgeschrieben.
 * Beim Umbenennen bleiben die Standorte der Gruppe darin (sie werden fest zugeordnet); beim Entfernen fallen
 * feste Zuordnungen zu dieser Gruppe weg, die Standorte landen dann automatisch in der passenden bzw. der Sammelgruppe.
 */
async function gruppenAendern(art, aktion, name, neuerName) {
  var m = $("g-meldung");
  try {
    await senden("/api/daten");
    var gs = gruppen(), neu = stammKopie();
    var liste = (art === "ort" ? gs.orte : gs.arten).slice();
    var sammel = art === "ort" ? gs.sammelOrt : gs.sammelArt;
    var zuordnung = art === "ort" ? neu.orte : neu.arten;
    var i = liste.indexOf(name);
    if (aktion === "neu") {
      if (!neuerName) return;
      if (enthaelt(liste, neuerName) || neuerName === sammel) throw new Error(tx("groupExists", neuerName));
      liste.push(neuerName);
    } else if (aktion === "hoch" && i > 0) {
      liste.splice(i - 1, 0, liste.splice(i, 1)[0]);
    } else if (aktion === "runter" && i >= 0 && i < liste.length - 1) {
      liste.splice(i + 1, 0, liste.splice(i, 1)[0]);
    } else if (aktion === "vor" && i >= 0) {
      // vor die Zielgruppe schieben; Ziel = Sammelgruppe: ganz nach vorn (Ort) bzw. ans Ende (Art)
      liste.splice(i, 1);
      var z = liste.indexOf(neuerName);
      if (z < 0) { if (art === "ort") liste.unshift(name); else liste.push(name); }
      else liste.splice(z, 0, name);
    } else if (aktion === "weg") {
      liste.splice(i, 1);
      Object.keys(zuordnung).forEach(function (s) { if (zuordnung[s] === name) delete zuordnung[s]; });
    } else if (aktion === "umbenennen") {
      if (!neuerName || neuerName === name) return;
      if (enthaelt(liste, neuerName) || neuerName === sammel) throw new Error(tx("groupExists", neuerName));
      if (i >= 0) liste[i] = neuerName;
      // Standorte der Gruppe mitnehmen (feste Zuordnungen zur Sammelgruppe zeigen auf den neuen Namen)
      daten().stammdaten.standorte.forEach(function (s) {
        if (name === sammel ? zuordnung[s] === name : (art === "ort" ? ortVon(s, gs) : artVon(s, gs)) === name) zuordnung[s] = neuerName;
      });
      if (name === sammel) {
        if (art === "ort") neu.sammelOrt = neuerName; else neu.sammelArt = neuerName;
      }
    }
    neu.ortGruppen = art === "ort" ? liste : gs.orte;
    neu.artGruppen = art === "art" ? liste : gs.arten;
    if (!neu.sammelOrt) neu.sammelOrt = gs.sammelOrt;
    if (!neu.sammelArt) neu.sammelArt = gs.sammelArt;
    await senden("/api/stammdaten", "PUT", neu);
    setzeMeldung(m, tx("groupsSaved"), false);
  } catch (e) {
    setzeMeldung(m, e.message, true);
  }
}

var umbenennen = null;
function umbenennenOeffnen(art, name) {
  umbenennen = { art: art, name: name };
  $("u-alt").textContent = anzeigeName(name);
  $("u-neu").value = name;
  setzeMeldung($("u-meldung"), "", true);
  dialogOeffnen("u-dialog");
  $("u-neu").select();
}
$("u-form").onsubmit = async function (ev) {
  ev.preventDefault();
  var neu = trimmen($("u-neu").value);
  if (!neu) { setzeMeldung($("u-meldung"), tx("enterName"), true); return; }
  dialogSchliessen("u-dialog");
  await gruppenAendern(umbenennen.art, "umbenennen", umbenennen.name, neu);
};

async function listeAendern(name, fn) {
  var m = $(name === "standorte" ? "g-meldung" : "d-meldung");
  try {
    await senden("/api/daten"); // erst den neuesten Stand holen
    var neu = stammKopie();
    neu[name] = fn(neu[name]);
    await senden("/api/stammdaten", "PUT", neu);
    setzeMeldung(m, tx("saved"), false);
    return true;
  } catch (e) {
    setzeMeldung(m, e.message, true);
    return false;
  }
}

document.querySelectorAll("form.neu").forEach(function (f) {
  f.onsubmit = async function (ev) {
    ev.preventDefault();
    var eingabe = f.querySelector("input");
    var name = f.getAttribute("data-liste");
    var wert = trimmen(eingabe.value);
    if (!wert) return;
    if (name === "termine") {
      wert = datumEingabe(wert);
      if (!wert) { setzeMeldung($("d-meldung"), tx("enterDateFormat"), true); return; }
    }
    await listeAendern(name, function (l) { if (!enthaelt(l, wert)) l.push(wert); return l; });
    eingabe.value = "";
    eingabe.focus();
  };
});

// Benutzer umbenennen: der Name wird auch in allen Themen geändert; gibt es den neuen Namen schon, auf Nachfrage zusammenführen
var benutzerAlt = "", benutzerZusammen = false;
function benutzerOeffnen(name) {
  benutzerAlt = name;
  benutzerZusammen = false;
  $("bn-neu").value = name;
  $("bn-speichern").textContent = tx("save");
  var n = daten().anfragen.filter(function (a) { return a.benutzer === name; }).length;
  var ad = enthaelt(daten().stammdaten.adBenutzer || [], name);
  $("bn-hinweis").textContent = (n ? tx("nameChangedInTopics", themenAnzahl(n)) : tx("noTopicsForUser")) + (ad ? tx("nameFromAd") : "");
  setzeMeldung($("bn-meldung"), "", true);
  dialogOeffnen("bn-dialog");
  $("bn-neu").select();
}
$("bn-neu").addEventListener("input", function () {
  benutzerZusammen = false;
  $("bn-speichern").textContent = tx("save");
  setzeMeldung($("bn-meldung"), "", true);
});
$("bn-form").onsubmit = async function (ev) {
  ev.preventDefault();
  var neu = trimmen($("bn-neu").value);
  if (!neu) { setzeMeldung($("bn-meldung"), tx("enterName"), true); return; }
  if (neu === benutzerAlt) { dialogSchliessen("bn-dialog"); return; }
  try {
    await senden("/api/benutzer", "POST", { alt: benutzerAlt, neu: neu, zusammenfuehren: benutzerZusammen });
    var e = stand.neu || {};
    if (gemerkt("benutzer") === benutzerAlt) merken("benutzer", e.benutzer || neu);
    dialogSchliessen("bn-dialog");
    setzeMeldung($("d-meldung"), e.themen ? tx("savedTopicsAdjusted", themenAnzahl(e.themen)) : tx("saved"), false);
  } catch (x) {
    if (x.status === 409) {
      benutzerZusammen = true;
      $("bn-speichern").textContent = tx("merge");
    }
    setzeMeldung($("bn-meldung"), x.message, true);
  }
};

// Termin verschieben (offene Themen mit diesem Wunschtermin ziehen mit)
var terminAlt = "";
function terminOeffnen(iso) {
  terminAlt = iso;
  var p = iso.split("-");
  $("td-alt").textContent = datumLang(iso);
  $("td-neu").value = datumTeile(p);
  var n = daten().anfragen.filter(function (a) { return a.wunschtermin === iso && !a.erledigtAm; }).length;
  $("td-hinweis").textContent = n === 0 ? tx("noOpenTopicOnDate") : n === 1 ? tx("oneOpenTopicMoves") : tx("nOpenTopicsMove", n);
  setzeMeldung($("td-meldung"), "", true);
  dialogOeffnen("td-dialog");
  $("td-neu").select();
}
$("td-form").onsubmit = async function (ev) {
  ev.preventDefault();
  var neu = datumEingabe($("td-neu").value);
  if (!neu) { setzeMeldung($("td-meldung"), tx("enterDateFormat"), true); return; }
  try {
    await senden("/api/termin", "POST", { alt: terminAlt, neu: neu });
    dialogSchliessen("td-dialog");
    var r = stand.neu || {};
    setzeMeldung($("d-meldung"), neu === terminAlt ? tx("dateUnchanged")
      : tx("dateMovedTo", datumLang(neu)) + (r.themen ? tx("topicsAdjusted", themenAnzahl(r.themen)) : "."), false);
  } catch (e) {
    setzeMeldung($("td-meldung"), e.message, true);
  }
};

// Serie: jeden n-ten (bzw. letzten) Wochentag im Monat ab heute bis zum Enddatum
$("serie-form").onsubmit = async function (ev) {
  ev.preventDefault();
  var bis = datumEingabe($("serie-bis").value);
  if (!bis) { setzeMeldung($("d-meldung"), tx("enterSeriesEnd"), true); return; }
  var nr = +$("serie-nr").value, tag = +$("serie-tag").value, h = heute(), termine = [];
  var d = new Date();
  for (var m = 0; m < 60; m++) {
    var jahr = d.getFullYear(), monat = d.getMonth() + m;
    var kandidaten = [];
    for (var t = 1; t <= 31; t++) {
      var x = new Date(jahr, monat, t);
      if (x.getMonth() !== ((monat % 12) + 12) % 12) break;
      if (x.getDay() === tag) kandidaten.push(x);
    }
    var gewaehlt = nr === 5 ? kandidaten[kandidaten.length - 1] : kandidaten[nr - 1];
    if (!gewaehlt) continue;
    var iso = isoDatum(gewaehlt);
    if (iso > bis) break;
    if (iso >= h) termine.push(iso);
  }
  if (!termine.length) { setzeMeldung($("d-meldung"), tx("noMatchingDate"), true); return; }
  await listeAendern("termine", function (l) {
    termine.forEach(function (x) { if (!enthaelt(l, x)) l.push(x); });
    return l;
  });
  $("serie-bis").value = "";
  setzeMeldung($("d-meldung"), tx("datesAdded", termine.length), false);
};

/* ---------- Admins aus einer AD-Gruppe ---------- */

$("ag-speichern").onclick = async function () {
  var g = trimmen($("a-admingruppe").value);
  try {
    await senden("/api/admingruppe", "PUT", { gruppe: g });
    setzeMeldung($("ag-meldung"), g ? tx("savedAdminGroup", g) : tx("savedNoAdAdmins"), false);
  } catch (e) {
    setzeMeldung($("ag-meldung"), e.message, true);
  }
};

/* ---------- Benutzer aus dem Active Directory (OUs, täglich) ---------- */

var adOffenGesetzt = false;

function zeitText(iso) {
  var m = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2})/.exec(iso || "");
  return m ? tx("timeFormat", datumTeile([m[1], m[2], m[3]]), m[4] + ":" + m[5]) : "";
}

function updateZeichnen() {
  var u = stand.admin ? stand.update : null;
  $("update-hinweis").hidden = !u;
  if (!u) return;
  $("update-text").textContent = tx("newVersionAvailable", u.version, (stand.programm || {}).version || "?");
  $("update-seite").href = /^https:\/\/github\.com\//.test(u.seite || "") ? u.seite : "https://github.com/WestMc002/IT-Themensammler/releases";
}

function adZeichnen() {
  var ad = stand.ad;
  if (!ad) return;
  if (!adOffenGesetzt) { $("ad-bereich").open = ad.ous.length > 0; adOffenGesetzt = true; }
  $("ad-abgleich").checked = ad.abgleich;
  $("ad-ohnenamen").checked = !!ad.ohneNamen;
  if (document.activeElement !== $("ad-ausschluss")) $("ad-ausschluss").value = (ad.ausschluss || []).join(", ");
  var ul = $("ad-ous");
  leeren(ul);
  ad.ous.forEach(function (o) {
    var li = neuesEl("li");
    var t = neuesEl("span", "eintrag", o.pfad);
    t.title = o.dn;
    var b = neuesEl("button", "", tx("remove"));
    b.type = "button";
    b.onclick = function () { adSpeichern(ad.ous.map(function (x) { return x.dn; }).filter(function (x) { return x !== o.dn; }), ad.abgleich); };
    li.appendChild(t);
    li.appendChild(b);
    ul.appendChild(li);
  });
  if (!ad.ous.length) ul.appendChild(neuesEl("li", "fest", tx("noOuSelected")));
  var fehler = /^Fehler/.test(ad.ergebnis || "");
  $("ad-stand").textContent = ad.letzter
    ? tx("lastSync", zeitText(ad.letzter)) + (fehler ? "" : " – " + adErgebnisText(ad.ergebnis))
    : (fehler ? "" : tx("notSyncedYet"));
  if (fehler) setzeMeldung($("ad-meldung"), adErgebnisText(ad.ergebnis), true);
}

// Ergebnis des AD-Abgleichs: der Server speichert es deutsch, angezeigt wird es in der eingestellten Sprache
function adErgebnisText(s) {
  var m = /^(\d+) neu, (\d+) entfernt \((\d+) aktive Benutzer im AD\)$/.exec(s || "");
  if (m) return tx("adResult", m[1], m[2], m[3]);
  m = /^Fehler: ([\s\S]*)$/.exec(s || "");
  return m ? tx("errorPrefix", m[1]) : (s || "");
}

async function adSpeichern(ous, abgleich) {
  try {
    await senden("/api/ad", "PUT", { ous: ous, abgleich: abgleich });
    setzeMeldung($("ad-meldung"), tx("saved"), false);
    return true;
  } catch (e) {
    setzeMeldung($("ad-meldung"), e.message, true);
    return false;
  }
}

// Regeln für den Abgleich: Ausschluss nach Namen, Konten ohne Anzeigenamen
async function adRegelnSpeichern() {
  var teile = eindeutig($("ad-ausschluss").value.split(/[,;\n]/).map(trimmen).filter(function (x) { return !!x; }));
  if (teile.length > 50) { setzeMeldung($("ad-meldung"), tx("max50Exclusions"), true); return; }
  try {
    await senden("/api/ad", "PUT", {
      ous: stand.ad.ous.map(function (x) { return x.dn; }), abgleich: stand.ad.abgleich,
      ausschluss: teile, ohneNamen: $("ad-ohnenamen").checked
    });
    $("ad-ausschluss").value = (stand.ad.ausschluss || []).join(", ");
    setzeMeldung($("ad-meldung"), tx("rulesSaved"), false);
  } catch (e) {
    setzeMeldung($("ad-meldung"), e.message, true);
  }
}
$("ad-regeln-speichern").onclick = adRegelnSpeichern;
$("ad-ohnenamen").onchange = adRegelnSpeichern;
$("ad-ausschluss").addEventListener("keydown", function (ev) {
  if (ev.key === "Enter") { ev.preventDefault(); adRegelnSpeichern(); }
});

$("ad-abgleich").onchange = function () {
  if (this.checked && !stand.ad.ous.length) {
    this.checked = false;
    setzeMeldung($("ad-meldung"), tx("selectOuFirst"), true);
    return;
  }
  adSpeichern(stand.ad.ous.map(function (x) { return x.dn; }), this.checked);
};

$("ad-jetzt").onclick = async function () {
  var b = this;
  if (!stand.ad.ous.length) { setzeMeldung($("ad-meldung"), tx("selectOuFirst"), true); return; }
  b.disabled = true;
  setzeMeldung($("ad-meldung"), tx("syncRunning"), false, true);
  try {
    await senden("/api/ad/abgleichen", "POST");
    setzeMeldung($("ad-meldung"), tx("syncDone", adErgebnisText((stand.neu || {}).ad || "")), false);
  } catch (e) {
    setzeMeldung($("ad-meldung"), e.message, true);
  } finally {
    b.disabled = false;
  }
};

$("ad-waehlen").onclick = async function () {
  var baum = $("ad-baum");
  leeren(baum);
  baum.appendChild(neuesEl("li", "fest", tx("loadingOus")));
  setzeMeldung($("ad-dmeldung"), "", true);
  $("ad-suche").value = "";
  dialogOeffnen("ad-dialog");
  var gewaehlt = stand.ad.ous.map(function (x) { return x.dn; });
  try {
    var r = await api("/api/ad/ous");
    leeren(baum);
    r.ous.forEach(function (o) {
      var teile = o.pfad.split(" › ");
      var li = neuesEl("li");
      li.style.setProperty("--tiefe", String(Math.max(0, teile.length - 2)));
      li.setAttribute("data-suche", o.pfad.toLowerCase());
      var l = document.createElement("label");
      l.className = "ad-ou";
      l.title = o.dn;
      var c = document.createElement("input");
      c.type = "checkbox";
      c.value = o.dn;
      c.checked = enthaelt(gewaehlt, o.dn);
      l.appendChild(c);
      l.appendChild(document.createTextNode(" " + teile[teile.length - 1]));
      li.appendChild(l);
      baum.appendChild(li);
    });
    if (!r.ous.length) baum.appendChild(neuesEl("li", "fest", tx("noOusFound")));
    $("ad-suche").focus();
  } catch (e) {
    leeren(baum);
    setzeMeldung($("ad-dmeldung"), e.message, true);
  }
};

$("ad-suche").oninput = function () {
  var q = trimmen(this.value).toLowerCase();
  document.querySelectorAll("#ad-baum li[data-suche]").forEach(function (li) {
    li.hidden = !!q && li.getAttribute("data-suche").indexOf(q) < 0;
  });
};

$("ad-form").onsubmit = async function (ev) {
  ev.preventDefault();
  var ous = [];
  document.querySelectorAll("#ad-baum input[type=checkbox]").forEach(function (c) { if (c.checked) ous.push(c.value); });
  if (await adSpeichern(ous, stand.ad.abgleich && ous.length > 0)) dialogSchliessen("ad-dialog");
};

/* ---------- Aussehen und Kundenlogo ---------- */

var aussehenGeaendert = false;
$("a-loeschfrist").addEventListener("change", function () { $("a-archiv").disabled = this.value === "0"; });
["a-titel", "a-untertitel", "a-kunde", "a-mail", "a-hotline", "a-gruppierung", "a-erledigte", "a-anmeldung", "a-adstandort", "a-loeschfrist", "a-archiv"].forEach(function (id) {
  $(id).addEventListener("change", function () { aussehenGeaendert = true; setzeMeldung($("a-meldung"), "", false); });
  $(id).addEventListener("input", function () { aussehenGeaendert = true; setzeMeldung($("a-meldung"), "", false); });
});
$("a-form").onsubmit = async function (ev) {
  ev.preventDefault();
  try {
    await senden("/api/aussehen", "PUT", {
      titel: trimmen($("a-titel").value), untertitel: trimmen($("a-untertitel").value), kunde: trimmen($("a-kunde").value),
      ticketMail: trimmen($("a-mail").value), hotline: trimmen($("a-hotline").value),
      gruppierung: $("a-gruppierung").value, erledigteSichtbar: $("a-erledigte").checked,
      mitarbeiterAnmeldung: $("a-anmeldung").value, adStandortFeld: $("a-adstandort").value,
      loeschMonate: parseInt($("a-loeschfrist").value, 10) || 0, loeschArchiv: $("a-archiv").checked
    });
    aussehenZeichnen(true);
    setzeMeldung($("a-meldung"), tx("saved"), false);
  } catch (e) {
    setzeMeldung($("a-meldung"), e.message, true);
  }
};
$("a-abbrechen").onclick = function () {
  aussehenZeichnen(true);
  setzeMeldung($("a-meldung"), "", false);
};

["hell", "dunkel"].forEach(function (art) {
  $("lu-" + art).onchange = async function () {
    var datei = this.files[0];
    this.value = "";
    if (!datei) return;
    if (datei.size > 3 * 1024 * 1024) { setzeMeldung($("l-meldung"), tx("imageTooLarge3"), true); return; }
    try {
      await senden("/api/logo/" + art, "PUT", datei, datei.type || "application/octet-stream");
      setzeMeldung($("l-meldung"), tx("logoSaved"), false);
    } catch (e) {
      setzeMeldung($("l-meldung"), e.message, true);
    }
  };
  $("ll-" + art).onclick = async function () {
    try {
      await senden("/api/logo/" + art, "DELETE");
      setzeMeldung($("l-meldung"), tx("logoRemoved"), false);
    } catch (e) {
      setzeMeldung($("l-meldung"), e.message, true);
    }
  };
});

/* ---------- Kennwort ---------- */

$("k-form").onsubmit = async function (ev) {
  ev.preventDefault();
  var m = $("k-meldung"), neu = $("k-neu").value;
  if (neu.length < 8) { setzeMeldung(m, tx("min8Chars"), true); return; }
  if (neu !== $("k-wdh").value) { setzeMeldung(m, tx("passwordsDiffer"), true); return; }
  try {
    await senden("/api/kennwort", "POST", { alt: $("k-alt").value, neu: neu });
    ["k-alt", "k-neu", "k-wdh"].forEach(function (id) { $(id).value = ""; });
    setzeMeldung(m, tx("passwordChanged"), false);
  } catch (e) {
    setzeMeldung(m, e.message, true);
  }
};

/* ---------- Bearbeiten und Erledigen ---------- */

function erledigenOeffnen(a) {
  aktuelleId = a.id;
  $("e-problem").textContent = a.problem;
  $("e-notiz").value = a.notiz || "";
  setzeMeldung($("e-meldung"), "", true);
  dialogOeffnen("e-dialog");
  $("e-notiz").focus();
}

async function zuruecknehmen(id, cb) {
  try {
    await senden("/api/anfragen/" + id + "/erledigt", "POST", { erledigt: false });
  } catch (e) {
    cb.checked = true;
    warnung(e.message);
  }
}

$("e-form").onsubmit = async function (ev) {
  ev.preventDefault();
  try {
    await senden("/api/anfragen/" + aktuelleId + "/erledigt", "POST", { erledigt: true, notiz: trimmen($("e-notiz").value) });
    dialogSchliessen("e-dialog");
  } catch (x) {
    setzeMeldung($("e-meldung"), x.message, true);
  }
};

function bearbeiten(id) {
  var a = daten().anfragen.filter(function (x) { return x.id === id; })[0];
  if (!a) return;
  aktuelleId = id;
  loeschenBereit = false;
  $("b-loeschen").textContent = tx("delete");
  setzeMeldung($("b-meldung"), "", true);
  standortAuswahl($("b-standort"), a.standort, false);
  $("b-benutzer").value = a.benutzer;
  optionen($("b-termin"), terminOptionen(a.wunschtermin), a.wunschtermin);
  $("b-problem").value = a.problem;
  $("b-notiz").value = a.notiz || "";
  $("b-notiz-feld").hidden = !a.erledigtAm || !stand.admin;
  $("b-stand-felder").hidden = !!a.erledigtAm || !stand.admin;
  $("b-status").value = a.status || "offen";
  // "Rückfrage beantwortet" setzt nur der Mitarbeiter (durch Bearbeiten seines Themas)
  $("b-status").querySelector("option[value=beantwortet]").hidden = a.status !== "beantwortet";
  $("b-hinweis").value = a.hinweis || "";
  bildFeldZeichnen(a);
  dialogOeffnen("b-dialog");
  $("b-problem").focus();
}

$("b-form").onsubmit = async function (ev) {
  ev.preventDefault();
  try {
    var e = pruefeEintrag({
      standort: $("b-standort").value, benutzer: $("b-benutzer").value,
      wunschtermin: $("b-termin").value, problem: $("b-problem").value
    });
    if (!$("b-notiz-feld").hidden) e.notiz = trimmen($("b-notiz").value);
    if (!$("b-stand-felder").hidden) {
      e.status = $("b-status").value;
      e.hinweis = trimmen($("b-hinweis").value);
      if (e.status === "rueckfrage" && !e.hinweis) throw new Error(tx("enterQueryAsNote"));
    }
    await senden("/api/anfragen/" + aktuelleId, "PUT", e, undefined, stand.admin ? "" : schluesselVon(aktuelleId));
    dialogSchliessen("b-dialog");
  } catch (x) {
    setzeMeldung($("b-meldung"), x.message, true);
  }
};
$("b-loeschen").onclick = async function () {
  if (!loeschenBereit) {
    loeschenBereit = true;
    $("b-loeschen").textContent = tx("reallyDelete");
    return;
  }
  try {
    await senden("/api/anfragen/" + aktuelleId, "DELETE", undefined, undefined, stand.admin ? "" : schluesselVon(aktuelleId));
    dialogSchliessen("b-dialog");
  } catch (x) {
    setzeMeldung($("b-meldung"), x.message, true);
  }
};

// Bild im Bearbeiten-Dialog: ansehen, anhängen bzw. ersetzen, entfernen (wirkt sofort, ohne "Speichern")
function bildFeldZeichnen(a) {
  $("b-bild-ansehen").hidden = !a.bild;
  $("b-bild-weg").hidden = !a.bild;
  $("b-bild-text").textContent = tx(a.bild ? "replaceImage" : "attach");
  setzeMeldung($("b-bild-meldung"), "", false);
}
function aktuellesThema() { return daten().anfragen.filter(function (x) { return x.id === aktuelleId; })[0]; }
$("b-bild-ansehen").onclick = function () { var a = aktuellesThema(); if (a) bildOeffnen(a); };
$("b-bild").onchange = async function () {
  var datei = this.files[0], m = $("b-bild-meldung");
  this.value = "";
  if (!datei) return;
  var f = bildFehler(datei);
  if (f) { setzeMeldung(m, f, true); return; }
  setzeMeldung(m, tx("imageSaving"), false, true);
  try {
    await bildSenden(aktuelleId, datei);
    var a = aktuellesThema();
    if (a) bildFeldZeichnen(a);
    setzeMeldung(m, tx("imageSaved"), false);
  } catch (x) {
    setzeMeldung(m, x.message, true);
  }
};
$("b-bild-weg").onclick = async function () {
  var m = $("b-bild-meldung");
  try {
    await senden("/api/anfragen/" + aktuelleId + "/bild", "DELETE", undefined, undefined, stand.admin ? "" : schluesselVon(aktuelleId));
    var a = aktuellesThema();
    if (a) bildFeldZeichnen(a);
    setzeMeldung(m, tx("imageRemoved"), false);
  } catch (x) {
    setzeMeldung(m, x.message, true);
  }
};

/* ---------- Neues Thema ---------- */

// Bild zum neuen Thema: gewählt oder mit Strg+V ins Feld "Problem" eingefügt; hochgeladen wird es nach dem Eintragen
var neuesBild = null;
function neuesBildSetzen(datei) {
  var f = bildFehler(datei);
  if (f) { setzeMeldung($("n-meldung"), f, true); return; }
  neuesBild = datei || null;
  $("n-bild-info").hidden = !neuesBild;
  $("n-bild-name").textContent = neuesBild ? (neuesBild.name || tx("clipboardImage")) : "";
}
$("n-bild").onchange = function () { var d = this.files[0]; this.value = ""; if (d) neuesBildSetzen(d); };
$("n-bild-weg").onclick = function () { neuesBildSetzen(null); };
$("n-problem").addEventListener("paste", function (ev) {
  var liste = (ev.clipboardData || {}).items || [];
  for (var i = 0; i < liste.length; i++) {
    if (liste[i].kind === "file" && /^image\//.test(liste[i].type)) {
      var d = liste[i].getAsFile();
      if (d) { ev.preventDefault(); neuesBildSetzen(d); setzeMeldung($("n-meldung"), tx("clipboardImageAttached"), false); }
      return;
    }
  }
});

$("neu-form").onsubmit = async function (ev) {
  ev.preventDefault();
  var m = $("n-meldung");
  try {
    var e = pruefeEintrag({
      standort: $("n-standort").value, benutzer: $("n-benutzer").value,
      wunschtermin: $("n-termin").value, problem: $("n-problem").value
    });
    if (e.wunschtermin === TICKET) throw new Error(tx("reportByMailHotline"));
    stand = await api("/api/anfragen", "POST", e);
    if (stand.neu && stand.neu.id && stand.neu.schluessel) {
      var o = eigene();
      o[stand.neu.id] = stand.neu.schluessel;
      eigeneSpeichern(o);
    }
    var neueId = (stand.neu || {}).id || "", bild = neuesBild;
    eigeneAufraeumen();
    anzeigen();
    merken("benutzer", e.benutzer);
    merken("standort", e.standort);
    standortVonHand = false;
    $("n-problem").value = "";
    neuesBildSetzen(null);
    setzeMeldung(m, tx("saved"), false);
    $("n-problem").focus();
    if (bild && neueId) {
      setzeMeldung(m, tx("savedUploading"), false, true);
      try {
        await bildSenden(neueId, bild);
        setzeMeldung(m, tx("savedWithImage"), false);
      } catch (y) {
        setzeMeldung(m, tx("savedImageFailed", y.message), true);
      }
    }
  } catch (x) {
    setzeMeldung(m, x.message, true);
  }
};

/* ---------- Filter, Reiter, Info ---------- */

document.querySelectorAll("#segment button").forEach(function (b, i, alle) {
  b.onclick = function () {
    filterStatus = b.getAttribute("data-status");
    alle.forEach(function (x) { x.classList.toggle("aktiv", x === b); });
    tabelleZeichnen();
  };
});
$("n-termin").onchange = ticketHinweis;
// Benutzer gewählt: Standort vom letzten Mal vorschlagen (bis der Standort von Hand geändert wird)
$("n-benutzer").addEventListener("input", standortVorschlagen);
$("n-benutzer").addEventListener("change", standortVorschlagen);
$("n-standort").addEventListener("change", function () { standortVonHand = true; });
["n-standort", "n-benutzer", "n-termin", "n-problem"].forEach(function (id) {
  ["input", "change"].forEach(function (art) { $(id).addEventListener(art, function () { setzeMeldung($("n-meldung"), "", false); }); });
});
$("f-termin").onchange = tabelleZeichnen;
$("f-standort").onchange = tabelleZeichnen;
$("f-suche").oninput = tabelleZeichnen;
$("drucken").onclick = function () { window.print(); };

function reiter(name) {
  seite = name;
  ["themen", "bericht", "verwaltung"].forEach(function (n) {
    $("reiter-" + n).classList.toggle("aktiv", n === name);
    $("seite-" + n).hidden = n !== name;
  });
  document.body.classList.toggle("druck-bericht", name === "bericht");
  if (name === "verwaltung") aussehenZeichnen(true);
  if (name === "bericht") {
    if (!$("r-datum").value) $("r-datum").value = heute();
    berichtZeichnen();
  }
}
$("reiter-themen").onclick = function () { reiter("themen"); };
$("reiter-bericht").onclick = function () { reiter("bericht"); };
$("reiter-verwaltung").onclick = function () { reiter("verwaltung"); };

// Reiterleiste auf schmalen Bildschirmen: weich ausblendender Rand, wo es seitlich weitergeht
function reiterRand() {
  var r = document.querySelector(".reiter");
  if (!r) return;
  var rest = r.scrollWidth - r.clientWidth;
  r.classList.toggle("mehr-links", rest > 1 && r.scrollLeft > 1);
  r.classList.toggle("mehr-rechts", rest > 1 && r.scrollLeft < rest - 1);
}
(function () {
  var r = document.querySelector(".reiter");
  if (!r) return;
  r.addEventListener("scroll", reiterRand, { passive: true });
  window.addEventListener("resize", reiterRand);
  // Texte und sichtbare Reiter ändern sich (Anmeldung, Sprache): jede Größenänderung neu prüfen
  if (window.ResizeObserver) {
    var ro = new ResizeObserver(reiterRand);
    ro.observe(r);
    Array.prototype.forEach.call(r.children, function (k) { ro.observe(k); });
  }
  reiterRand();
})();

/* ---------- Tagesbericht ---------- */

// Was wurde am gewählten Tag erledigt, was ist noch offen (Grundlage für Anzeige, CSV und Text)
function berichtDaten() {
  var tag = $("r-datum").value || heute(), h = heute();
  var nachStandort = function (a, b) { return a.standort.localeCompare(b.standort, "de") || a.benutzer.localeCompare(b.benutzer, "de"); };
  var erledigt = daten().anfragen.filter(function (a) { return a.erledigtAm === tag; }).sort(nachStandort);
  var offen = daten().anfragen.filter(function (a) { return !a.erledigtAm; }).sort(function (a, b) {
    return sortiereTermin(a.wunschtermin, b.wunschtermin) || nachStandort(a, b);
  });
  var neu = daten().anfragen.filter(function (a) { return (a.erfasst || "").substring(0, 10) === tag; }).length;
  var vorbei = offen.filter(function (a) { return a.wunschtermin !== TICKET && a.wunschtermin < h; }).length;
  var a = stand.aussehen || {};
  return {
    tag: tag, erledigt: erledigt, offen: offen, neu: neu, vorbei: vorbei,
    titel: tx("reportTitle", anzeigeName(a.titel || "IT-Themensammlung")),
    kunde: a.kunde || "",
    erstellt: new Date().toLocaleString(SPRACHE === "de" ? "de-DE" : "en-GB", { dateStyle: "short", timeStyle: "short" }) + (stand.admin ? tx("createdBy", stand.admin) : "")
  };
}

function berichtZeichnen() {
  var b = berichtDaten();
  $("b-titel").textContent = b.titel;
  $("b-unter").textContent = (b.kunde ? b.kunde + " · " : "") + datumLang(b.tag);
  var z = $("b-zahlen");
  leeren(z);
  [[b.erledigt.length, tx("doneThatDay")], [b.offen.length, tx("stillOpenLower")], [b.vorbei, tx("openDatePassed")], [b.neu, tx("newlyAdded")]].forEach(function (x) {
    var d = document.createElement("div");
    d.appendChild(neuesEl("strong", "", String(x[0])));
    d.appendChild(neuesEl("span", "", x[1]));
    z.appendChild(d);
  });

  var tb = $("b-erledigt");
  leeren(tb);
  b.erledigt.forEach(function (a) {
    var r = tb.insertRow(-1);
    r.insertCell(-1).textContent = a.standort;
    r.insertCell(-1).textContent = a.benutzer;
    r.insertCell(-1).appendChild(neuesEl("div", "text", a.problem));
    r.insertCell(-1).appendChild(neuesEl("div", "text", a.notiz || "–"));
    r.insertCell(-1).textContent = a.erledigtVon || "";
  });
  if (!b.erledigt.length) {
    var c = tb.insertRow(-1).insertCell(-1);
    c.colSpan = 5; c.className = "leer"; c.textContent = tx("nothingDoneThatDay");
  }

  var to = $("b-offen");
  leeren(to);
  b.offen.forEach(function (a) {
    var r = to.insertRow(-1);
    r.insertCell(-1).textContent = a.standort;
    r.insertCell(-1).textContent = a.benutzer;
    var t = r.insertCell(-1);
    t.textContent = terminText(a.wunschtermin);
    if (a.wunschtermin !== TICKET && a.wunschtermin < heute()) {
      t.appendChild(document.createElement("br"));
      t.appendChild(neuesEl("span", "marke-klein spaet", tx("datePassed")));
    }
    var pz = r.insertCell(-1);
    pz.appendChild(neuesEl("div", "text", a.problem));
    standZeichnen(pz, a);
  });
  if (!b.offen.length) {
    var c2 = to.insertRow(-1).insertCell(-1);
    c2.colSpan = 4; c2.className = "leer"; c2.textContent = tx("noOpenTopics");
  }
  $("b-fuss").textContent = tx("createdFooter", b.erstellt, (stand.programm || {}).name || "IT-Themensammler");
}

function csvFeld(v) {
  v = String(v == null ? "" : v);
  return /[";\r\n]/.test(v) ? '"' + v.replace(/"/g, '""') + '"' : v;
}

function herunterladen(name, inhalt, typ) {
  var url = URL.createObjectURL(new Blob([inhalt], { type: typ }));
  var link = document.createElement("a");
  link.href = url;
  link.download = name;
  document.body.appendChild(link);
  link.click();
  document.body.removeChild(link);
  setTimeout(function () { URL.revokeObjectURL(url); }, 2000);
}

$("r-datum").onchange = berichtZeichnen;
$("r-heute").onclick = function () { $("r-datum").value = heute(); berichtZeichnen(); };
$("r-drucken").onclick = function () { berichtZeichnen(); window.print(); };

// CSV für Excel: Semikolon, UTF-8 mit BOM (Umlaute), eine Zeile pro Thema
$("r-csv").onclick = function () {
  var b = berichtDaten(), zeilen = [[tx("csvArea"), tx("location"), tx("user"), tx("preferredDate"), tx("problem"), tx("whatWasDone"), tx("csvDoneOn"), tx("doneBy"), tx("csvStatus"), tx("csvNote")]];
  b.erledigt.forEach(function (a) { zeilen.push([tx("stateDone"), a.standort, a.benutzer, terminText(a.wunschtermin), a.problem, a.notiz, datumKurz(a.erledigtAm), a.erledigtVon, "", ""]); });
  b.offen.forEach(function (a) { zeilen.push([tx("stateOpen"), a.standort, a.benutzer, terminText(a.wunschtermin), a.problem, "", "", "", statusText(a.status), a.hinweis || ""]); });
  var text = "\ufeff" + zeilen.map(function (z) { return z.map(csvFeld).join(";"); }).join("\r\n") + "\r\n";
  var kd = b.kunde.replace(/[\\/:*?"<>|\s]+/g, "-").replace(/^-+|-+$/g, "");
  herunterladen(tx("csvFileName") + "-" + (kd ? kd + "-" : "") + b.tag + ".csv", text, "text/csv;charset=utf-8");
  setzeMeldung($("r-meldung"), tx("csvDownloaded"), false);
};

// Als Text kopieren (z. B. in eine E-Mail an den Kunden). Über HTTP gibt es keine Zwischenablage-Schnittstelle,
// deshalb der Weg über ein unsichtbares Textfeld.
$("r-kopieren").onclick = function () {
  var b = berichtDaten(), z = [];
  z.push(b.titel + (b.kunde ? " – " + b.kunde : ""));
  z.push(datumLang(b.tag));
  z.push("");
  z.push(tx("textDone", b.erledigt.length));
  if (!b.erledigt.length) z.push(tx("textNothing"));
  b.erledigt.forEach(function (a) {
    z.push("- " + a.standort + ", " + a.benutzer + ": " + a.problem.replace(/\s*\n\s*/g, " ") + (a.notiz ? "\n  → " + a.notiz.replace(/\s*\n\s*/g, " ") : ""));
  });
  z.push("");
  z.push(tx("textOpen", b.offen.length));
  if (!b.offen.length) z.push(tx("textNothing"));
  b.offen.forEach(function (a) {
    z.push("- " + a.standort + ", " + a.benutzer + " (" + terminText(a.wunschtermin) + "): " + a.problem.replace(/\s*\n\s*/g, " ")
      + (statusText(a.status) || a.hinweis ? "\n  [" + (statusText(a.status) || tx("textNote")) + (a.hinweis ? ": " + a.hinweis.replace(/\s*\n\s*/g, " ") : "") + "]" : ""));
  });
  var feld = document.createElement("textarea");
  feld.value = z.join("\n");
  feld.setAttribute("readonly", "");
  feld.className = "kopierfeld";
  document.body.appendChild(feld);
  feld.select();
  var ok = false;
  try { ok = document.execCommand("copy"); } catch (e) { ok = false; }
  document.body.removeChild(feld);
  setzeMeldung($("r-meldung"), tx(ok ? "textCopied" : "copyFailed"), !ok);
};

$("version-knopf").onclick = function () {
  $("info-schema").textContent = tx(matchMedia("(prefers-color-scheme: dark)").matches ? "schemeDark" : "schemeLight") + tx("followsWindows");
  dialogOeffnen("info");
};
$("info").addEventListener("click", function (ev) { if (ev.target === this) this.close(); });

/* ---------- Start ---------- */

texteAnwenden(); // gemerkte bzw. Browser-Sprache, bis der Server die Einstellung liefert

// „Weboberflächen: HTTP im Heimnetz“: Hinweis bei unverschlüsselter Verbindung auf den Anmeldeseiten
if (location.protocol === "http:") document.querySelectorAll(".http-hinweis").forEach(function (el) { el.hidden = false; });

var jahr = String(new Date().getFullYear());
$("jahr").textContent = jahr;
$("info-jahr").textContent = jahr;
$("n-benutzer").value = gemerkt("benutzer");
$("domaene-knopf").onclick = async function () {
  setzeMeldung($("domaene-meldung"), "", false);
  domaeneVersuch = Date.now();
  if (!(await domaeneAnmelden())) setzeMeldung($("domaene-meldung"), tx("windowsSignInFailed"), true);
};
// Startseite per Adresse wählbar (z. B. …/#verwaltung); Bericht und Verwaltung nur für Admins
neuLaden().then(function () {
  var start = location.hash.replace("#", "");
  if (stand.admin && (start === "bericht" || start === "verwaltung")) reiter(start);
  // nur für die Screenshots („?farbe=…#anmelden“): Anmeldefenster mit allen Wegen zeigen
  if (!stand.admin && start === "anmelden" && /[?&]farbe=(hell|dunkel)(&|$)/.test(location.search)) {
    $("anmelden").onclick();
    $("an-windows-zeile").hidden = false;
  }
  return domaeneAutomatisch();
});
setInterval(function () { if (!dialogOffen() && !document.hidden) neuLaden().then(domaeneAutomatisch); }, 30000);
document.addEventListener("visibilitychange", function () {
  if (!document.hidden && !dialogOffen()) neuLaden();
});