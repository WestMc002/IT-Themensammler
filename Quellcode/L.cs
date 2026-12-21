// IT-Themensammler – Technik der Oberflächentexte (Deutsch im Code, Tabellen je Sprache in L.<Code>.cs)
// Copyright (C) 2026 Günther Schoder · https://www.westmc002.de
// Lizenz: GNU General Public License v3.0 oder später (siehe LICENSE)
// SPDX-License-Identifier: GPL-3.0-or-later
//
// Texte der Oberfläche nach „Sprachen › Texte und weitere Sprachen“ (Referenz KeePass Fluent Theme, L.cs; Technik wie
// RDP Pilot ab 1.79). Die Texte stehen im Code auf Deutsch: L.T("deutscher Text"), mit Platzhaltern
// L.F("… {0} …", wert). Je Sprache eine Tabelle „deutscher Text → Übersetzung“ in einer eigenen Datei L.<Code>.cs
// (partial class L mit einer Methode, die das Wörterbuch liefert); diese Datei enthält nur die Technik.
// Rückfall: Zielsprache → Englisch → deutscher Text. Fehlerprotokoll, Protokoll, Details und gespeicherte Daten
// bleiben deutsch. Die Texte der Weboberfläche selbst stehen in Resources\Web\app.js (TEXTE).
// Bis 1.50 Texte.cs mit TextId/Eintrag; umgewandelt per Skript (Globale Vorgaben\Werkzeuge\Umwandlung-L.py, 343 Texte,
// 339 Einträge nach Zusammenfassen gleicher Texte; „Wiederholen“ als Feldname mit Kontext „Kennwort“).
// Namen nach „Sprachen › Einheitliche Technik in L.cs“ (21.12.2026): Language (Code, Name, Table), AutoSetting, Find,
// Resolve, Set, ParseSetting, Current, German, T, T mit Kontext, K, F, FC, Date, De, Shown, ManualPath; für die
// Weboberfläche RequestLanguage, SetThreadLanguage, ThreadLanguage; Both für die Windows-Ereignisanzeige.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;

namespace ITThemensammler
{
    internal static partial class L
    {
        /// <summary>
        /// Eine Sprache: Code (z. B. "en", "pt-BR"), Name in der Sprache selbst (für die Auswahl) und Tabelle
        /// (null für Deutsch, die Sprache der Texte im Code).
        /// </summary>
        public sealed class Language
        {
            public readonly string Code, Name;
            public readonly Dictionary<string, string> Table;

            public Language(string code, string name, Dictionary<string, string> table)
            {
                Code = code;
                Name = name;
                Table = table;
            }
        }

        /// <summary>Wert der Einstellung "Sprache" für "Automatisch" (gespeichert wird sonst der Code).</summary>
        public const string AutoSetting = "Auto";

        /// <summary>Anleitung: Liesmich.txt (Deutsch) und Readme.txt (Englisch); beide im ZIP und im Update.</summary>
        public const string ManualGerman = "Liesmich.txt";
        public const string ManualEnglish = "Readme.txt";

        private static readonly Dictionary<string, string> en;
        private static readonly Language[] languages;
        private static volatile Language current;
        /// <summary>Sprache der laufenden Anfrage der Weboberfläche (null = die des Programms).</summary>
        [ThreadStatic] private static Language _thread;
        private static readonly CultureInfo GermanCulture = CultureInfo.GetCultureInfo("de-DE");
        private static readonly CultureInfo EnglishCulture = CultureInfo.GetCultureInfo("en-GB");

        static L()
        {
            en = En();
            // Feste Reihenfolge in der Auswahl: de, en, fr, es, pt-BR, pt-PT, it, ru, pl, sk, nl, zh-Hans, ja, tr –
            // nur die vorhandenen. Eine neue Sprache (L.<Code>.cs) kommt hier an ihren festen Platz.
            languages = new[]
            {
                new Language("de", "Deutsch", null),
                new Language("en", "English", en)
            };
            current = languages[0]; // Deutsch, bis Program die Einstellung setzt
        }

        /// <summary>Alle Sprachen in der festen Reihenfolge (für die Auswahl).</summary>
        public static Language[] Languages { get { return (Language[])languages.Clone(); } }

        /// <summary>Sprache für Texte in diesem Thread: die der Anfrage der Weboberfläche, sonst die des Programms.</summary>
        public static Language Current { get { return _thread ?? current; } }

        /// <summary>Die Oberfläche ist deutsch (z. B. für Liesmich.txt und das Datumsformat).</summary>
        public static bool German { get { return Current.Table == null; } }

        /// <summary>
        /// Unterstützte Sprache zu einem Code oder einer Einstellung, sonst null. Vergleicht den ganzen Code und den Teil
        /// vor dem Bindestrich ("en-US" → "en"). Meldet das System nur "pt", gilt Portugiesisch (Brasilien), solange es
        /// nur eine Fassung gibt.
        /// </summary>
        public static Language Find(string code)
        {
            if (string.IsNullOrEmpty(code)) return null;
            string c = code.Trim().Replace('_', '-');
            if (c.Length == 0) return null;
            foreach (var l in languages) if (string.Equals(l.Code, c, StringComparison.OrdinalIgnoreCase)) return l;
            int dash = c.IndexOf('-');
            string head = dash > 0 ? c.Substring(0, dash) : c;
            foreach (var l in languages) if (string.Equals(l.Code, head, StringComparison.OrdinalIgnoreCase)) return l;
            foreach (var l in languages) if (l.Code.StartsWith(head + "-", StringComparison.OrdinalIgnoreCase)) return l; // "pt" → "pt-BR"
            return null;
        }

        /// <summary>Sprache, die "Automatisch" im Fenster ergibt: die Anzeigesprache von Windows; gibt es sie nicht, Englisch.</summary>
        public static Language AutoLanguage
        {
            get
            {
                Language l = null;
                try { l = Find(Thread.CurrentThread.CurrentUICulture.Name); }
                catch { }
                return l ?? Find("en");
            }
        }

        /// <summary>Sprache zu einer Einstellung: Code einer vorhandenen Sprache, sonst automatisch.</summary>
        public static Language Resolve(string setting)
        {
            if (string.Equals((setting ?? "").Trim(), AutoSetting, StringComparison.OrdinalIgnoreCase)) return AutoLanguage;
            return Find(setting) ?? AutoLanguage;
        }

        /// <summary>Sprache des Programms festlegen (Code oder "Auto").</summary>
        public static void Set(string setting)
        {
            current = Resolve(setting);
        }

        /// <summary>
        /// Wert aus und für einstellungen.json: Code einer vorhandenen Sprache, sonst "Auto" (bis 1.50 stand für
        /// "Automatisch" ein leerer Wert; ältere Versionen lesen "Auto" ebenfalls als automatisch).
        /// </summary>
        public static string ParseSetting(string value)
        {
            var l = Find(value);
            return l != null ? l.Code : AutoSetting;
        }

        // ---------------------------------------------------------------- Weboberfläche: Sprache je Anfrage

        /// <summary>
        /// Sprache einer Anfrage: die von der Seite mitgeschickte Einstellung (X-Sprache: Code oder leer), sonst die erste
        /// Sprache des Browsers (Accept-Language); ist sie nicht vorhanden, Englisch.
        /// </summary>
        public static Language RequestLanguage(string header, string acceptLanguage)
        {
            var l = Find(header);
            if (l != null) return l;
            foreach (string teil in (acceptLanguage ?? "").Split(','))
            {
                string code = teil.Split(';')[0].Trim();
                if (code.Length == 0 || code == "*") continue;
                return Find(code) ?? Find("en");
            }
            return Find("en");
        }

        /// <summary>Sprache einer Anfrage für diesen Thread setzen (null = zurück zur Sprache des Programms).</summary>
        public static void SetThreadLanguage(Language language)
        {
            _thread = language;
        }

        /// <summary>Sprache der laufenden Anfrage (null = keine).</summary>
        public static Language ThreadLanguage { get { return _thread; } }

        // ---------------------------------------------------------------- Texte

        /// <summary>
        /// Text in der aktuellen Sprache (fehlt er, englisch, sonst deutsch). Unbekannte Texte (z. B. Meldungen von Windows)
        /// bleiben unverändert.
        /// </summary>
        public static string T(string de)
        {
            var cur = Current;
            if (de == null || cur.Table == null) return de;
            string s;
            if (cur.Table.TryGetValue(de, out s)) return s;
            if (cur.Table != en && en.TryGetValue(de, out s)) return s;
            return de;
        }

        /// <summary>
        /// Gleicher deutscher Text mit anderer Bedeutung: Kontext trennt nur die Tabelleneinträge und wird nicht angezeigt.
        /// Rückfall Zielsprache → Englisch (beide mit Kontext) → deutscher Text.
        /// </summary>
        public static string T(string de, string kontext)
        {
            var cur = Current;
            if (de == null || cur.Table == null) return de;
            string key = K(de, kontext), s;
            if (cur.Table.TryGetValue(key, out s)) return s;
            if (cur.Table != en && en.TryGetValue(key, out s)) return s;
            return de;
        }

        /// <summary>Tabellenschlüssel für einen Text mit Kontext (wie gettext).</summary>
        public static string K(string de, string kontext)
        {
            return kontext + "\u0004" + de;
        }

        /// <summary>Deutsch gespeicherter Text in der Oberflächensprache; unbekannte Texte bleiben.</summary>
        public static string Shown(string german)
        {
            return T(german);
        }

        /// <summary>Text mit Platzhaltern {0}, {1} … in der aktuellen Sprache.</summary>
        public static string F(string de, params object[] args)
        {
            return string.Format(CultureInfo.InvariantCulture, T(de), args);
        }

        /// <summary>Text mit Kontext und Platzhaltern.</summary>
        public static string FC(string de, string kontext, params object[] args)
        {
            return string.Format(CultureInfo.InvariantCulture, T(de, kontext), args);
        }

        /// <summary>Derselbe Text auf Deutsch (z. B. für das Protokoll).</summary>
        public static string De(string de, params object[] args)
        {
            return string.Format(CultureInfo.InvariantCulture, de, args);
        }

        /// <summary>
        /// Deutsch und Englisch in einem Text, Deutsch zuerst, darunter Englisch (Windows-Ereignisanzeige, unabhängig von
        /// der Spracheinstellung; „Sprachen › Windows-Ereignisanzeige“).
        /// </summary>
        public static string Both(string de, params object[] args)
        {
            string e;
            if (!en.TryGetValue(de, out e)) e = de;
            return string.Format(CultureInfo.InvariantCulture, de, args) + "\r\n" + string.Format(CultureInfo.InvariantCulture, e, args);
        }

        /// <summary>Datum in der aktuellen Sprache (deutsch 01.12.2026, sonst 1 Dec 2026).</summary>
        public static string Date(DateTime value)
        {
            return German ? value.ToString("dd.MM.yyyy", GermanCulture) : value.ToString("d MMM yyyy", EnglishCulture);
        }

        /// <summary>Anleitung in der aktuellen Sprache: Liesmich.txt (Deutsch) bzw. Readme.txt; fehlt sie, die andere.</summary>
        public static string ManualPath(string ordner)
        {
            string de = Path.Combine(ordner, ManualGerman), enPfad = Path.Combine(ordner, ManualEnglish);
            string erst = German ? de : enPfad, dann = German ? enPfad : de;
            return File.Exists(erst) || !File.Exists(dann) ? erst : dann;
        }
    }
}
