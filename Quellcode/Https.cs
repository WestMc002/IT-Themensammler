// IT-Themensammler – HTTPS für die Weboberfläche: Zertifikat erzeugen bzw. auswählen und an den Port binden (http.sys)
// Copyright (C) 2026 Günther Schoder · https://www.westmc002.de
// Lizenz: GNU General Public License v3.0 oder später (siehe LICENSE)
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;

namespace ITThemensammler
{
    /// <summary>
    /// HTTPS über den Webserver von Windows (http.sys). Zwei Wege: ein selbst erzeugtes Zertifikat (10 Jahre gültig, per
    /// Gruppenrichtlinie als vertrauenswürdig verteilen) oder ein Zertifikat aus dem Computerspeicher (z. B. von der
    /// Zertifizierungsstelle der Domäne). Verlängert die Zertifizierungsstelle das Zertifikat, wird der Nachfolger
    /// (gleicher Inhaber und Aussteller) automatisch übernommen. Alles hier braucht Administratorrechte bzw. SYSTEM.
    /// </summary>
    internal static class Https
    {
        public const string ModusEigen = "eigen";
        public const string ModusSpeicher = "speicher";
        public const int StandardPort = 8443;
        /// <summary>Anzeigename des selbst erzeugten Zertifikats (daran erkennt der Themensammler es wieder).</summary>
        public const string EigenerName = "IT-Themensammler";
        /// <summary>Kennung der Bindung in http.sys (fest, damit eigene Bindungen von fremden unterscheidbar sind).</summary>
        private const string AppId = "{6f0c1d2e-8a4b-4c7d-9e35-b1a2c3d4e5f6}";
        private const string ServerAuth = "1.3.6.1.5.5.7.3.1";

        private static string CertReq { get { return Path.Combine(Environment.SystemDirectory, "certreq.exe"); } }

        public static bool An(Einstellungen e)
        {
            return e.httpsModus == ModusEigen || e.httpsModus == ModusSpeicher;
        }

        // ------------------------------------------------------------------ Zertifikate

        /// <summary>Alle Zertifikate im Computerspeicher (Eigene Zertifikate), die für den Webserver taugen.</summary>
        public static List<X509Certificate2> Auswahl()
        {
            var liste = new List<X509Certificate2>();
            var store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
            try
            {
                store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
                foreach (X509Certificate2 c in store.Certificates)
                    if (Tauglich(c)) liste.Add(c);
            }
            catch { }
            finally { store.Close(); }
            return liste.OrderBy(c => Name(c), StringComparer.OrdinalIgnoreCase).ThenByDescending(c => c.NotAfter).ToList();
        }

        /// <summary>Gültig, mit privatem Schlüssel und für die Serverauthentifizierung (oder ohne Einschränkung).</summary>
        private static bool Tauglich(X509Certificate2 c)
        {
            try
            {
                if (c.Archived || !c.HasPrivateKey || DateTime.Now < c.NotBefore || DateTime.Now >= c.NotAfter) return false;
                foreach (X509Extension x in c.Extensions)
                {
                    var eku = x as X509EnhancedKeyUsageExtension;
                    if (eku == null) continue;
                    foreach (var o in eku.EnhancedKeyUsages)
                        if (o.Value == ServerAuth) return true;
                    return false;
                }
                return true;
            }
            catch { return false; }
        }

        /// <summary>Name für die Anzeige: DNS-Name bzw. Inhaber.</summary>
        public static string Name(X509Certificate2 c)
        {
            // zuerst der Inhaber (CN): GetNameInfo(DnsName) liefert bei mehreren alternativen Namen nicht unbedingt den
            // ersten (beim eigenen Zertifikat erschien "localhost" statt des Rechnernamens)
            string n = c.GetNameInfo(X509NameType.SimpleName, false);
            if (string.IsNullOrEmpty(n)) n = c.GetNameInfo(X509NameType.DnsName, false);
            return string.IsNullOrEmpty(n) ? c.Thumbprint : n;
        }

        /// <summary>Alternative DNS-Namen (SAN) außer dem angezeigten Namen.</summary>
        private static List<string> WeitereNamen(X509Certificate2 c, string name)
        {
            var liste = new List<string>();
            try
            {
                foreach (X509Extension x in c.Extensions)
                {
                    if (x.Oid == null || x.Oid.Value != "2.5.29.17") continue;
                    // Format: "DNS Name=a, DNS Name=b" bzw. "DNS-Name=a, …" (Bezeichnung je nach Windows-Sprache)
                    foreach (string teil in x.Format(false).Split(new[] { ',', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        int gleich = teil.IndexOf('=');
                        if (gleich < 0) continue;
                        string wert = teil.Substring(gleich + 1).Trim();
                        if (wert.Length > 0 && !string.Equals(wert, name, StringComparison.OrdinalIgnoreCase) &&
                            !liste.Contains(wert, StringComparer.OrdinalIgnoreCase)) liste.Add(wert);
                    }
                }
            }
            catch { }
            return liste;
        }

        /// <summary>Eine Zeile für das Verwaltungsfenster: Name, Aussteller, gültig bis.</summary>
        public static string Beschreibung(X509Certificate2 c)
        {
            string aussteller = c.Subject == c.Issuer ? L.T("diesem Rechner (eigenes Zertifikat)") : c.GetNameInfo(X509NameType.SimpleName, true);
            string name = Name(c);
            var weitere = WeitereNamen(c, name);
            if (weitere.Count > 0) name += " · " + L.F("auch {0}", string.Join(", ", weitere.ToArray()));
            return L.F("{0} · ausgestellt von {1} · gültig bis {2}", name, aussteller, c.NotAfter.ToShortDateString());
        }

        /// <summary>Selbst erzeugtes Zertifikat (das am längsten gültige) oder null.</summary>
        public static X509Certificate2 Eigenes()
        {
            return Auswahl().Where(c => c.FriendlyName == EigenerName && c.Subject == c.Issuer)
                .OrderByDescending(c => c.NotAfter).FirstOrDefault();
        }

        /// <summary>Eigenes Zertifikat; fehlt es oder läuft es in 30 Tagen ab, wird ein neues erzeugt.</summary>
        public static X509Certificate2 EigenesSicherstellen()
        {
            var c = Eigenes();
            if (c == null || c.NotAfter < DateTime.Now.AddDays(30)) c = EigenesErzeugen();
            return c;
        }

        /// <summary>Gewähltes Zertifikat aus dem Speicher; nach einer Verlängerung der Nachfolger (gleicher Inhaber und Aussteller).</summary>
        public static X509Certificate2 AusSpeicher(string fingerabdruck)
        {
            if (string.IsNullOrEmpty(fingerabdruck)) return null;
            string inhaber = null, aussteller = null;
            var store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
            try
            {
                // auch archivierte: das gewählte Zertifikat ist nach einer Verlängerung archiviert
                store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly | OpenFlags.IncludeArchived);
                foreach (X509Certificate2 c in store.Certificates)
                    if (string.Equals(c.Thumbprint, fingerabdruck, StringComparison.OrdinalIgnoreCase))
                    {
                        inhaber = c.Subject;
                        aussteller = c.Issuer;
                        break;
                    }
            }
            catch { }
            finally { store.Close(); }
            if (inhaber == null) return null;
            return Auswahl().Where(c => c.Subject == inhaber && c.Issuer == aussteller).OrderByDescending(c => c.NotAfter).FirstOrDefault();
        }

        /// <summary>Zertifikat laut Einstellungen; erzeugen = fehlendes eigenes Zertifikat anlegen (bzw. eines, das bald abläuft).</summary>
        public static X509Certificate2 Ermitteln(Einstellungen e, bool erzeugen)
        {
            if (e.httpsModus == ModusSpeicher) return AusSpeicher(e.httpsZertifikat);
            if (e.httpsModus != ModusEigen) return null;
            return erzeugen ? EigenesSicherstellen() : Eigenes();
        }

        /// <summary>Namen des Rechners für das eigene Zertifikat: voller Name, kurzer Name, localhost.</summary>
        public static List<string> Namen()
        {
            var namen = new List<string>();
            try
            {
                var p = IPGlobalProperties.GetIPGlobalProperties();
                string host = (p.HostName ?? "").Trim().ToLowerInvariant();
                string domaene = (p.DomainName ?? "").Trim().TrimEnd('.').ToLowerInvariant();
                if (host.Length > 0 && domaene.Length > 0) namen.Add(host + "." + domaene);
                if (host.Length > 0) namen.Add(host);
            }
            catch { }
            namen.Add(Environment.MachineName.ToLowerInvariant());
            namen.Add("localhost");
            return namen.Where(n => Rx.IsMatch(n, "^[a-z0-9]([a-z0-9.-]{0,251}[a-z0-9])?$")).Distinct().ToList();
        }

        /// <summary>Eigenes Zertifikat mit certreq erzeugen (Computerspeicher, Schlüssel nicht exportierbar, 10 Jahre).</summary>
        public static X509Certificate2 EigenesErzeugen()
        {
            var namen = Namen();
            var inf = new StringBuilder();
            inf.Append("[Version]\r\nSignature=\"$Windows NT$\"\r\n\r\n[NewRequest]\r\n");
            inf.Append("Subject = \"CN=" + namen[0] + "\"\r\n");
            inf.Append("FriendlyName = \"" + EigenerName + "\"\r\n");
            inf.Append("KeyAlgorithm = RSA\r\nKeyLength = 2048\r\nHashAlgorithm = sha256\r\nKeySpec = 1\r\nKeyUsage = 0xa0\r\n");
            inf.Append("MachineKeySet = TRUE\r\nExportable = FALSE\r\n");
            inf.Append("ProviderName = \"Microsoft RSA SChannel Cryptographic Provider\"\r\n");
            inf.Append("RequestType = Cert\r\nValidityPeriod = Years\r\nValidityPeriodUnits = 10\r\n\r\n");
            inf.Append("[EnhancedKeyUsageExtension]\r\nOID = " + ServerAuth + "\r\n\r\n");
            inf.Append("[Extensions]\r\n2.5.29.17 = \"{text}\"\r\n");
            for (int i = 0; i < namen.Count; i++)
                inf.Append("_continue_ = \"dns=" + namen[i] + (i < namen.Count - 1 ? "&" : "") + "\"\r\n");
            // im geschützten Datenordner, nicht im Temp-Ordner des Benutzers: dort könnte ein anderes Programm die Vorgabe austauschen
            Speicher.OrdnerAnlegen();
            string ordner = Path.Combine(Speicher.Ordner, "Zertifikat-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(ordner);
            try
            {
                string infPfad = Path.Combine(ordner, "zertifikat.inf"), reqPfad = Path.Combine(ordner, "zertifikat.req");
                File.WriteAllText(infPfad, inf.ToString(), Encoding.ASCII);
                string aus;
                if (DienstSteuerung.Ausfuehren(CertReq, "-new -q -machine \"" + infPfad + "\" \"" + reqPfad + "\"", true, out aus) != 0)
                    throw new InvalidOperationException(L.F("Das Zertifikat konnte nicht erzeugt werden: {0}", Speicher.Einzeilig(aus ?? "").Trim()));
            }
            finally
            {
                try { Directory.Delete(ordner, true); } catch { }
            }
            var c = Eigenes();
            if (c == null) throw new InvalidOperationException(L.F("Das Zertifikat konnte nicht erzeugt werden: {0}", "certreq"));
            Speicher.Protokoll("HTTPS: eigenes Zertifikat erzeugt (" + string.Join(", ", namen.ToArray()) + ", gültig bis " +
                c.NotAfter.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ")");
            return c;
        }

        // ------------------------------------------------------------------ Bindung an den Port (http.sys)

        /// <summary>Zertifikat ermitteln (ggf. erzeugen) und an den Port binden. Wirft eine verständliche Ausnahme.</summary>
        public static X509Certificate2 Einrichten(Einstellungen e, int port)
        {
            var c = Ermitteln(e, true);
            if (c == null)
                throw new InvalidOperationException((e.httpsModus == ModusSpeicher ? L.T("Das gewählte Zertifikat ist nicht mehr im Computerspeicher oder nicht mehr gültig.") : L.T("Kein gültiges Zertifikat für HTTPS gefunden.")));
            Binden(port, c);
            // verlängertes Zertifikat der Zertifizierungsstelle: den Nachfolger merken (Anzeige im Verwaltungsfenster)
            if (e.httpsModus == ModusSpeicher && !string.Equals(c.Thumbprint, e.httpsZertifikat, StringComparison.OrdinalIgnoreCase))
            {
                string neu = c.Thumbprint;
                Speicher.EinstellungenAendern(x => x.httpsZertifikat = neu);
                Speicher.Protokoll("HTTPS: verlängertes Zertifikat übernommen (" + Name(c) + ", gültig bis " +
                    c.NotAfter.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ")");
            }
            return c;
        }

        private static string[] Adressen(int port)
        {
            string p = port.ToString(CultureInfo.InvariantCulture);
            return new[] { "0.0.0.0:" + p, "[::]:" + p };
        }

        /// <summary>Bindung am Port fehlt nach einem gescheiterten Zertifikatswechsel (HTTPS dort ausgefallen).</summary>
        internal sealed class AusgefallenException : InvalidOperationException
        {
            public AusgefallenException(string text) : base(text) { }
        }

        private static string Zeigen(string ipport)
        {
            string aus;
            DienstSteuerung.Ausfuehren(DienstSteuerung.Netsh, "http show sslcert ipport=" + ipport, true, out aus);
            return aus ?? "";
        }

        private static bool Hat(string ausgabe, string thumbprint)
        {
            return ausgabe.IndexOf(thumbprint, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static int Anlegen(string ipport, string thumbprint, bool update)
        {
            string aus;
            return DienstSteuerung.Ausfuehren(DienstSteuerung.Netsh, "http " + (update ? "update" : "add") + " sslcert ipport=" + ipport +
                " certhash=" + thumbprint + " appid=" + AppId + " certstorename=MY", true, out aus);
        }

        /// <summary>
        /// Zertifikat für IPv4 und IPv6 an den Port binden; fremde Bindungen (z. B. IIS) bleiben unangetastet.
        /// Wechsel des Zertifikats (ab 1.53, Befund P2): zuerst „netsh http update sslcert“ (ersetzt ohne Lücke); geht das
        /// nicht (ältere Windows-Versionen), die alte Bindung merken, löschen, neu anlegen und bei einem Fehler die alte wieder
        /// anlegen. Der tatsächlich erreichte Zustand steht in der Ausnahme bzw. im Protokoll.
        /// </summary>
        public static void Binden(int port, X509Certificate2 c)
        {
            foreach (string ipport in Adressen(port))
            {
                // IPv6 ist Zugabe: scheitert die Bindung dort, läuft HTTPS trotzdem über IPv4
                bool ipv6 = ipport.StartsWith("[", StringComparison.Ordinal);
                string aus = Zeigen(ipport);
                bool vorhanden = aus.IndexOf('{') >= 0;
                bool eigene = aus.IndexOf(AppId, StringComparison.OrdinalIgnoreCase) >= 0;
                if (vorhanden && !eigene)
                {
                    if (ipv6) continue;
                    throw new InvalidOperationException(L.F("Für Port {0} ist schon ein Zertifikat eines anderen Programms hinterlegt (z. B. IIS). Bitte einen anderen HTTPS-Port wählen.", port));
                }
                if (vorhanden && Hat(aus, c.Thumbprint)) continue; // schon richtig
                if (!vorhanden)
                {
                    if (Anlegen(ipport, c.Thumbprint, false) != 0 && !ipv6)
                        throw new InvalidOperationException(L.F("Das Zertifikat ließ sich nicht an Port {0} binden.", port));
                    continue;
                }

                // eigene Bindung mit anderem Zertifikat: ersetzen
                var alt = Regex.Match(aus, @"\b[0-9a-fA-F]{40}\b");
                if (Anlegen(ipport, c.Thumbprint, true) == 0 && Hat(Zeigen(ipport), c.Thumbprint)) continue;

                string tmp;
                DienstSteuerung.Ausfuehren(DienstSteuerung.Netsh, "http delete sslcert ipport=" + ipport, true, out tmp);
                if (Anlegen(ipport, c.Thumbprint, false) == 0 && Hat(Zeigen(ipport), c.Thumbprint)) continue;

                // neue Bindung gescheitert: die alte wiederherstellen
                bool zurueck = alt.Success && Anlegen(ipport, alt.Value, false) == 0 && Hat(Zeigen(ipport), alt.Value);
                Speicher.Protokoll("HTTPS: Zertifikatswechsel an " + ipport + " gescheitert, " +
                    (zurueck ? "bisherige Bindung wiederhergestellt" : "bisherige Bindung NICHT wiederhergestellt – HTTPS dort ausgefallen"));
                if (ipv6) continue;
                if (zurueck) throw new InvalidOperationException(L.F("Das neue Zertifikat ließ sich nicht an Port {0} binden, das bisherige bleibt in Gebrauch.", port));
                throw new AusgefallenException(L.F("Das neue Zertifikat ließ sich nicht an Port {0} binden, und das bisherige ließ sich nicht wiederherstellen. HTTPS ist ausgefallen.", port));
            }
        }

        /// <summary>Eigene Bindung am Port entfernen (HTTPS aus, anderer Port, Dienst entfernt).</summary>
        public static void Loesen(int port)
        {
            foreach (string ipport in Adressen(port))
            {
                try
                {
                    string aus;
                    DienstSteuerung.Ausfuehren(DienstSteuerung.Netsh, "http show sslcert ipport=" + ipport, true, out aus);
                    if ((aus ?? "").IndexOf(AppId, StringComparison.OrdinalIgnoreCase) >= 0)
                        DienstSteuerung.Ausfuehren(DienstSteuerung.Netsh, "http delete sslcert ipport=" + ipport, true, out aus);
                }
                catch { }
            }
        }
    }
}