# FoodDatabase – Entwicklungs-Status & Kontext

**Datum**: 2026-12-31  
**Projekt**: C# / ASP.NET Core 8 / Blazor Server + SQLite (TrueNAS Docker)  
**Status**: Agent-Orchester (feature-crew: Hauptsession · implementer · reviewer) mit Git-basiertem Workflow  
**Aktueller Branch**: `chore/aufraeumen-teil2` (PR offen zur Abnahme) · PR #23 (Altlasten aufräumen) ist gemergt

---

## ⏭️ NÄCHSTE SCHRITTE (in dieser Reihenfolge)

Offen zur Abnahme: **PR Aufräumen Teil 2** (`chore/aufraeumen-teil2`). **Nach dem Merge: lokale `fooddatabase.db` mit `dotnet ef database update --project src/App` aktualisieren** (Migrationen `NaehrwertEinsZuEins` und `NaehrwertOptional`, letztere ändert nur den Snapshot). Die Liste der Überträge ist damit leer.

**Korrektur zur Roadmap-Bezeichnung**: Bis 19.09.2026 stand hier „WP4 UC4". Laut `UI-PHASE-PLAN.md:156` besteht WP4 nur aus UC2/6/9/10 – **WP4 ist damit fertig**. UC4 gehört zu **WP5** (`UI-PHASE-PLAN.md:164`).

1. **Nächstes Feature: WP6 – Dashboard, UI für UC7 (Verfallswarnungen) und UC8 (Einkaufsliste)** (UI-Regel, Code zuerst). Beide Services existieren (`EinkaufslistenService`, 17 Tests). Vor dem Planen am Code prüfen, was sie anbieten, nicht an dieser Datei.

2. *(erledigt, Nummer frei)*

3. **Kein Use-Case: Lagerbestand-Export.** Die frühere Bezeichnung „WP4 UC3“ war falsch, denn UC3 ist „Nährwerte verwalten“ (fertig). Laut `requirements/analysis.md` gehört Export/Import nicht zu v1.0.

4. **Optional, UC4-Entwurfsdiagramme**: `architecture-class-uc4.drawio` und `database-schema-uc4-update.drawio` sind inhaltlich Stand Juni 2026 und nicht an den heutigen Code angeglichen. `rel3` ist seit dem Aufräum-PR 1:1.

5. **Restlich vage**: „einzelne Begründungen in der UC10-Filter-Sektion sind schwächer als die Aussage“. Ohne konkrete Stelle ist das nicht abarbeitbar, erst beim nächsten Anfassen der UC10-Seite.

---

## 📊 GESAMT-STATUS

### Service-Schicht (100 % ✅)
10/10 Use-Cases implementiert · alle Service-, Integrations- und UI-Tests grün (Zählung siehe Test-Status)

### UI-Schicht
```
✅ WP-Shell: Bootstrap 5.3.3, Off-Canvas Navigation
✅ WP3: UI Lebensmittel
✅ WP4 UC1: Lebensmittel-Katalog (LebensmittelListe/Form/Detail)
✅ WP4 UC2: Lagerbestand (LagerbestandBearbeiten + ProduktInstanzForm)
✅ WP4 UC9: Lagerorte (LagerortListe + LagerortForm) – nur Liste + Neu; Service kann kein Update/Delete – Doku vollständig seit 19.09.2026 · Umlaute + ß erlaubt seit 16.10.2026 · per FK an ProduktInstanz seit 28.11.2026
✅ WP4 UC6: Verbrauch ausbuchen (VerbrauchListe + VerbrauchZeile) – Doku vollständig seit 11.09.2026
✅ WP4 UC10: MHD-Sichten (Filterleiste + Packungsliste) – Doku vollständig seit 19.09.2026
➖ Lagerbestand-Export: kein Use-Case, laut requirements/analysis.md außerhalb v1.0
             (CSV/PDF erst Phase 2+). Früher fälschlich „WP4 UC3“ genannt.
✅ WP5 Teil 1: Rezepte-UI (RezeptListe/Form/Detail + RezeptNährwertAnzeige eingebettet, Portionen-Fix) – 18.10.2026
✅ WP5 Teil 2: Zutaten-CRUD (UC4) – Bearbeitungsmodus auf /rezepte/{id}, leeres Rezept → Löschen-Modal – 27.11.2026
⏳ WP6: UI Dashboard (UC7/UC8) – beide Services fertig, UI offen
```

### Test-Status (verifiziert 2026-12-31, `dotnet test` vom Repo-Root, gezählt in Testfällen)
```
Unit:          318 Testfälle ✅  (Services + Formatter)
Integration:    20 Testfälle ✅  (2 EfRepository + 1 LagerortService/SQLite + 3 ProduktInstanz-Lagerort/SQLite + 9 Nährwert-Lebensmittel/SQLite + 5 LebensmittelUpdate/SQLite)
UI (bUnit):    244 Testfälle ✅  (davon Rezept-UI 110)
────────────────────────────────────
TOTAL:         582 Testfälle ✅  (0 rot)
```
UI-Aufschlüsselung nach Testdatei: LebensmittelListe 20 · LebensmittelForm 23 · LebensmittelDetail 22 · LagerbestandBearbeiten 21 · ProduktInstanzForm 21 · VerbrauchListe 10 · LagerortListe 5 · LagerortForm 3 · NavMenu 6 · MainLayout 3 · Rezept-UI 110 (Detail 52 · Liste 23 · Form 20 · NährwertAnzeige 15). Die frühere Aufschlüsselung nach UC ging nicht auf (Summe 247 statt 241), deshalb jetzt pro Datei.

### Infrastruktur
```
✅ ASP.NET Core 8 + Blazor Server
✅ SQLite mit Entity Framework Core + Migrations
✅ 13 Business Services implementiert + Dependency Injection
✅ Bootstrap 5.3.3 lokal (kein CDN)
✅ Responsive Layout (768px Breakpoint)
✅ Code-Style Standards enforced (explizite Typen, is null/is not null)
```

---

## ⚠️ FALLSTRICKE (nicht wieder hineinlaufen)

- **`_Imports.razor` braucht `@using Microsoft.AspNetCore.Components.Web`.** Ohne diesen Import werden `@onclick`/`@oninput`-Handler zwar kompiliert, aber zur Runtime nie registriert — ein Silent Failure ohne Compilerfehler. Das war die Ursache von 22 roten UI-Tests (behoben 2026-08-08, Commit `a991f07`). Den Import niemals entfernen.
- **`core.ignorecase=true` im Repo.** Datei-Umbenennungen, die nur die Groß-/Kleinschreibung ändern, landen mit `git add -A` **nicht** im Index — git hängt die Datei still wieder unter dem alten Pfad ein. Solche Renames brauchen ein explizites `git mv` über einen Zwischennamen und einen eigenen Commit. Auf einem case-sensitiven Linux-/Docker-Checkout führt unbemerkte Drift sonst zu 404s (passiert bei `UC6-VerbrauchAusbuchen.html`, behoben in `96546da`).
- **bUnit MainLayout**: `Body` als Parameter setzen, nicht `.AddChildContent()`.
- **Agenten, die `.drawio`- oder HTML-Dateien über ein XML-Werkzeug neu schreiben, zerstören den Diff.** Passiert am 11.09.2026: Ein Durchlauf wurde mit `ElementTree` gespeichert statt gezielt editiert — Ergebnis waren 115 geänderte Zeilen, wo eine einzige zu ändern war, alle XML-Kommentare gelöscht, Zeilenenden von LF auf CRLF gekippt und ein doppelt escapetes `&amp;#10;` im Label. Der Auftrag an schreibende Agenten muss deshalb ausdrücklich sagen: gezielte String-Ersetzungen, kein Neuschreiben, XML-Werkzeuge nur zum Prüfen. Kontrolle: `git diff --stat` muss zur Größe der Aufgabe passen.
- **Testzahlen aus Commit-Messages sind keine Quelle.** Die UC9-Doku trug über ein Jahr „18 Tests",
  weil die Commit-Message von `0df33ea` das sagte — die Datei enthielt schon damals 24. Zahlen
  gehören gegen die Testdateien gezählt (`grep -c "\[Fact\]"`), nicht aus der Historie abgeschrieben.
- **Spitze Klammern in `<pre>`-Blöcken und `.drawio`-Labels escapen.** `DbSet<Lagerort>` rendert
  im Browser als „(DbSet)", ein unescapetes `<Lagerort>` in einer `.drawio` macht die Datei zu
  ungültigem XML, das draw.io nicht mehr öffnet. Beides lag seit Juni im Repo.
- **`@wert:Format` ist in Razor kein Format-Specifier.** Implizite Razor-Ausdrücke enden am
  Doppelpunkt; `@datum:D` gibt das Datum samt Uhrzeit aus und hängt ein literales „:D" an.
  Richtig ist `@datum.ToString("dd.MM.yyyy")`. Das Projekt hat keine Culture konfiguriert —
  `"D"` oder `"d"` zögen die OS-Culture des Servers und lieferten auf einem englischen Host
  englische Datumsnamen in einer deutschen Oberfläche.
- **Ein grüner Test beweist nichts, solange nicht geprüft ist, ob er rot werden kann.** Bei
  UC10 lief ein Test namens „IsCaseSensitive" durch einen Codezweig ohne Stringvergleich. Wo
  ein Test eine Designentscheidung absichern soll, lohnt die Gegenprobe: Entscheidung im Code
  umdrehen, prüfen, dass **genau** dieser Test fällt, Änderung zurücknehmen.
- **Der EF-InMemory-Provider verdeckt Übersetzungsfehler nach SQLite.** Er wertet LINQ in C# aus; SQLite übersetzt `ToLower()` in `lower()`, das nur ASCII faltet. `l.Name.ToLower().Contains("öl")` fand „Ölkeller" in den Unit-Tests, in der echten App nicht (behoben 16.10.2026, `5608ee6`). Alles, was von DB-seitigem String-Verhalten abhängt (Case, Collation, Umlaute), braucht einen Test gegen SQLite `:memory:` — Muster: `src/Tests/Integration/LagerortServiceSqliteTests.cs`.
- **Eine Mängelliste deckt nicht alle Stellen ab, die dieselbe Aussage tragen.** Bei UC9/UC10 (16.10.2026) erzeugte eine korrigierte Datumsangabe einen Widerspruch zur zweiten Angabe derselben Seite, die nicht auf der Liste stand. Bei Datum-/Stand-Korrekturen im Auftrag alle Vorkommen per grep mitnennen.
- **Ladeverhalten steht im DbContext, nicht im Repository.** `FoodDatabaseContext.cs:110` hat `AutoInclude()` für `RezeptZutat.Lebensmittel` — eine Plan-Annahme in WP5 Teil 1 war daran falsch.
- **Blazor-Formulare nie direkt an geladene Entities binden.** Der `FoodDatabaseContext` lebt pro Circuit; was das Formular in die Entity schreibt, ist für EF bereits eine Änderung — der Service sieht beim Update den neuen Wert als „alten“ (Duplikat-Prüfung wirkungslos), und nach Abbrechen landet die Eingabe mit dem nächsten `SaveChanges` irgendeines Services in der DB. Formular auf eine Kopie binden (Muster: `RezeptForm.razor`).

---

## 🎯 WORKFLOW

**Agent-Orchester feature-crew** (Start: `cd feature-crew; claude` · Crew unverändert und englisch in `feature-crew/` · Projektregeln mit Vorrang in `CLAUDE.md`, Konventionen in `docs/PROJECT-PROFILE.md`): Hauptsession (opus, plant und gibt frei) · `implementer` (sonnet, Tests → Code → Doku) · `reviewer` (opus, ein Review über den ganzen Diff; bis zu 3 Versuche, dann User-Eskalation).

**Wichtige Abweichung für UI-Arbeit**: Laut Schicht-Regel in `docs/PROJECT-PROFILE.md` gilt bei WP3–WP6 **Code zuerst, dann Tests** — `implementer`: Code-Commit → grüner Test-Commit → 4-Teil-Doku-Commit, danach `reviewer` → PR. TDD (Tests zuerst) gilt nur für die Service-Schicht. Der Plan nennt die geltende Schicht-Regel.

**Git**: Feature-Branch → Pull Request über die GitHub App `claudecodeagents[bot]` → Review und Merge durch den User. Nie direkt auf `master`.

---

## ✅ ZULETZT FERTIGGESTELLT: Aufräumen Teil 2 (31.12.2026)

**Geliefert**:
- **Models (TDD)**:
  - `MhdTextFormatter.GetMhdText(DateTime)` rechnet über `.Date` gegen `DateTime.Today`. Die beiden Views rechnen nicht mehr selbst.
  - Ein Verfallsdatum mit Uhrzeit von gestern zeigt jetzt „vor 1 Tag abgelaufen“ statt „Heute ablaufend“. Damit passt der Text zur roten Zeilenfärbung.
  - `LebensmittelKatalog.Nährwert` ist `Nährwert?`. Migration `NaehrwertOptional` mit leerem Up/Down, nur der Snapshot ändert sich.
- **UI**:
  - Die Filterleiste auf `/lagerbestand` bleibt beim Laden stehen.
  - Bei den Tests sind zwei `WaitForAssertion`-Wrapper entfernt.
  - Neue Tests: vollständige Packungszeile samt Link, generischer Speicherfehler in `RezeptDetail` und die Filterleiste beim Laden.
- **Doku**: Die Tabellenköpfe auf UC2/3/5/6/8/9/10 sind lesbar (Seiten-CSS). UC4 hat helle `th` und bleibt unverändert, `shared.css` ebenso. UC3, UC10 und die Overview sind nachgezogen. **571 → 582 Tests.**

**Lauf**: Versuch 1 war `PASS`. Gemischte Schicht-Regel: roter Commit `547a222` (TDD), UI-Test-Commit `4170b4e`. Gegenprobe zur Filterleiste: Mit `@if (!lädt)` fällt genau der neue Test.

**Prozess-Lehre**: Eine pauschale CSS-Lösung aus einer Notiz („eine Regel in `shared.css`“) erst gegen alle Seiten prüfen. Hier hätte sie UC4 weiß auf weiß gemacht.

---

## ✅ VORLETZT FERTIGGESTELLT: Altlasten aufgeräumt (31.12.2026)

**Geliefert**:
- **Code** (ohne Verhaltensänderung):
  - `RezeptDetail.razor` speichert mit einem einzigen `catch (Exception)` statt drei mit gleichem Rumpf.
  - In `src/App` steht `var` nur noch bei LINQ-Ergebnissen, sonst explizite Typen (Services, zwei Lager-Razor, `EfRepository`, `Program.cs`).
- **Doku**:
  - Der UC1-Interface-Block entspricht `ILebensmittelService`, die UC1-UI steht auf ✅.
  - Unter `docs/` gibt es keinen `<style>`-Block mehr (UC4 → `uc4-rezepte.css`, neu `ui-shell-layout.css`, `TEMPLATE.html` mit Platzhalter-Link). UC7 verlinkt seine CSS.
  - Die offenen UC5-Fragen sind geklärt: Pro-Portion-Werte gibt es, einen Cache nicht.
  - Der Export ist nicht mehr als „UC3“ geführt.
- **Diagramme**:
  - `use-cases.drawio`: UC7 und UC8 weiß („Service fertig, UI TODO“), die Legende hat eine weiße Kategorie und keine driftenden Testzahlen mehr.
  - UC5-Sequenz: Szenario 3 zeigt jetzt `nährwertVersion` und `@key`.
  - UC4-Sequenz: Der Titel ist vollständig.
  - `rel3` ist 1:1.

Weiter **571 Tests**, keine Testdatei geändert.

**Lauf**:
- Versuch 1 lieferte zwei Mängel. Durch den neuen CSS-Link waren die UC7-Tabellenköpfe schwarz auf schwarz, und `var mindestbestand` war kein LINQ-Ergebnis. Versuch 2 war `PASS`.
- Vorher kam ein Planfehler ans Licht: Der Plan übernahm „UC8-Service TODO“ aus dieser Datei, der Service existiert aber. Korrigiert in `57f7e19`.

**Prozess-Lehre**: Eine Status-Aussage aus `CONTEXT_SUMMARY.md` ist keine Quelle für einen Plan. Vor dem Planen am Code prüfen, ob ein Service existiert, etwa per Registrierung in `Program.cs`. Ebenso kann das Verlinken einer bisher toten Stylesheet-Datei die Darstellung ändern. Das gehört vor dem Commit im Browser geprüft.

---

## ✅ FRÜHER FERTIGGESTELLT: LebensmittelForm bindet an eine Kopie (31.12.2026)

**Geliefert**: `LebensmittelService.UpdateLebensmittelAsync` prüft jetzt zuerst und lädt erst danach die Entity per Id. Dann überträgt er `Name`, `Einheit` und `Kategorie` und speichert die geladene Instanz. Eine unbekannte Id wirft `ArgumentException`. Damit funktioniert Update auch mit einer losgelösten Kopie, ohne EF-Tracking-Konflikt im circuit-weiten Context. `LebensmittelForm` bindet im Bearbeiten-Modus an eine Kopie, deshalb hinterlassen Abbrechen und fehlgeschlagenes Speichern nichts in der DB. Ist die Id unbekannt oder schlägt das Laden fehl, erscheint eine Meldung ohne Formular (vorher Absturz bzw. leeres Formular, in `RezeptForm` ebenso behoben). Nach einem Speicherfehler bleibt „Speichern“ klickbar. Der tote `ValidationException`-catch ist samt Test entfernt. `RezeptService` nutzt `is null`. Die alte Notiz „Duplikat-Prüfung greift nicht“ war falsch, denn Lebensmittel haben keine Duplikat-Prüfung. Neue SQLite-Tests: `LebensmittelUpdateSqliteTests` (5). **550 → 571 Tests.**

**Lauf**: Versuch 1 war `PASS`. Gemischte Schicht-Regel: TDD für den Service (roter Commit `4aa6b40`), danach UI mit Code zuerst (Test-Commit `a9e1c01`).

**Prozess-Lehre**: Wo eine Kopie an ein generisches `Update(entity)` geht, kollidiert sie mit der schon getrackten Instanz. Der Fix gehört deshalb in den Service (laden → Felder übertragen), nicht nur ins Formular.

---

## ✅ FRÜHER FERTIGGESTELLT: UC4-Diagramme wieder wohlgeformtes XML (31.12.2026)

**Geliefert**: `diagrams/architecture-class-uc4.drawio` und `diagrams/database-schema-uc4-update.drawio` parsen wieder. Ursache war in beiden Dateien `--` in XML-Kommentaren und ein unmaskiertes `&` in einem Titel. Die alte Notiz „kaputte Umlaute“ war falsch, die Datei ist sauberes UTF-8. Im ER-Entwurf steht Nährwert ↔ LebensmittelKatalog jetzt als 1:1, im Label und in der Notiz-Box. Damit passt der Entwurf zum eigenen Feld `LebensmittelId (FK, UNIQUE)`. Alle 15 `.drawio` unter `diagrams/` und `requirements/` sind gültiges XML. `sequence-uc4-rezepte.drawio` war schon vorher repariert (`6e859f9`). Keine Code- oder Teständerung, weiter **550 Tests**.

**Lauf**: Versuch 1 war `PASS`.

**Prüfbefehl** für künftige Diagramm-Änderungen: `Get-ChildItem diagrams, requirements -Filter *.drawio | % { [xml](Get-Content $_.FullName -Raw -Encoding UTF8) }`. Ein Fehler beim Parsen ist ein Mangel.

---

## ✅ FRÜHER FERTIGGESTELLT: Nährwert ↔ LebensmittelKatalog als echte 1:1-Beziehung (31.12.2026)

**Geliefert**: `FoodDatabaseContext` konfiguriert `Nährwert → LebensmittelKatalog` jetzt mit `WithOne(l => l.Nährwert)` statt `WithMany()`. Vorher sah EF in `LebensmittelKatalog.Nährwert` eine zweite Beziehung mit der Pflicht-Spalte `NährwertId`. Damit ließ sich auf SQLite mit Fremdschlüsseln kein Lebensmittel ohne vorhandenen Nährwert anlegen, und den Nährwert gab es ohne das Lebensmittel nicht. Migration `NaehrwertEinsZuEins` entfernt FK, Index und Spalte. Neue Integrationstests gegen SQLite `:memory:` (`NährwertLebensmittelSqliteTests`, 8). Der `PRAGMA foreign_keys = OFF`-Umweg in `ProduktInstanzLagerortSqliteTests` ist weg. Doku: UC3-Seite, Overview, `database-schema.drawio` (Feldname `FK LebensmittelId`). **542 → 550 Tests.**

**Lauf**: Versuch 1 lieferte einen Doku-Mangel (veralteter XML-Kommentar „genau ein Nährwert“ in `Nährwert.cs`), Versuch 2 war `PASS`.

**Prozess-Lehre**: Ein Workaround im Test (hier `PRAGMA foreign_keys = OFF`) ist ein Hinweis auf einen Produktivfehler. Er gehört sofort als Nächster Schritt notiert, nicht still hingenommen.

---

## ✅ FRÜHER FERTIGGESTELLT: UC9→UC10-Integration — Lagerort als Fremdschlüssel (28.11.2026)

**Geliefert**: `ProduktInstanz` verweist über `LagerortId` (FK, `Restrict`, `AutoInclude`) auf die UC9-Tabelle `Lagerorte`, der String und `LagerortKonstanten` sind weg. Migration `LagerortFremdschluessel` ohne Seed und ohne Datenumzug (User-Entscheidung: DB fängt neu an). `ProduktInstanzService` und `LagerbestandService` nehmen `int lagerortId`, unbekannte oder archivierte Lagerorte werfen `ArgumentException`. Das Packungs-Formular hat ein Dropdown mit den vorhandenen Lagerorten plus „Neuer Lagerort…“ (Textfeld, angelegt über `GetOrCreateAsync`). Ist die Liste leer, ist „Neu“ vorausgewählt. Lagerort-Fehler stehen am Feld und sperren den Speichern-Button nicht. Filter auf `/lagerbestand` und die Packungszeilen auf `/lebensmittel/{id}` nutzen die echten Lagerorte. Nebenbei bereinigt: `database-schema.drawio` und `architecture-class.drawio` zeigen die Code-Felder (alter Punkt 2). **509 → 542 Tests.**

**Lauf**: Versuch 1 lieferte vier Doku-Mängel (Status, Verweis, Testzahl, Zeilenzahl), Versuch 2 war `PASS`. Ein Formalverstoß blieb, vom User akzeptiert und in der PR benannt: Der neue SQLite-Test wurde zwischen rotem und grünem Commit im Arrange geändert (zirkulärer FK, behoben 31.12.2026).

**Prozess-Lehren**:
- Scheitert ein roter Commit am Compiler, sind auch die neuen Tests nie gelaufen. Ein Fehler im Arrange fällt dann erst im grünen Commit auf, und die Korrektur verletzt die Unveränderlichkeit. Bei neuen Integrationstests den Arrange vorab gegen den alten Stand prüfen, soweit er kompiliert.
---


## 🚀 ROADMAP (nach Abschluss von UC6)

### Phase 1: UI-Komponenten (aktuell)
WP4 fertig (UC2/6/9/10). Export kein Use-Case (außerhalb v1.0). WP5 fertig. Nächstes Paket: WP6.

### Phase 2: UI Rezepte (WP5)
Teil 1 ✅ (18.10.2026), Teil 2 Zutaten-CRUD ✅ (27.11.2026) — WP5 fertig.
Abhängigkeit: WP4 fertig ✅.
- **UC4**: Rezepte CRUD UI (Liste, Form, Detail)
- **UC5**: Rezept-Nährwerte automatisch berechnen (UI)
- Service-Layer bereits implementiert ✅

### Phase 3: UI Dashboard (WP6)
Abhängigkeit: WP4 + WP5 komplett.
- **UC7**: Verfallsdatum-Warnungen Dashboard
- **UC8**: Einkaufslisten Generator UI (Service-Layer fertig)

### Phase 4: Infrastruktur & Deployment
Abhängigkeit: Alle UI-Komponenten komplett.
- **TrueNAS Docker**: Dockerfile (ASP.NET Core 8), Docker Compose (App + SQLite), Container-Deployment, Networking + optional SSL/Reverse Proxy. Referenz: `diagrams/architecture-deployment.drawio` (teilweise vorhanden)
- **Performance**: DB-Indexing, Blazor SSR vs. Server, Caching, Load Testing (3 gleichzeitige Nutzer), Monitoring/Logging (optional)

---

## 📁 WICHTIGE DATEIEN

**Steuerung**: `feature-crew/` (unveränderte Crew, englisch: `CLAUDE.md`, `.claude/agents/`, `docs/QUALITY-BAR.md`, `docs/PLAN-FORMAT.md`) · `CLAUDE.md` (Projektregeln, Vorrang) · `docs/PROJECT-PROFILE.md` · `UI-PHASE-PLAN.md` (WP-Zuschnitt, UI-Reihenfolge)

**Dokumentation**: `docs/architecture-overview.html` (Master) · `docs/features/UC*.html` · `requirements/use-cases.drawio` (Status-Diagramm) · `requirements/analysis.md` (v1.0-Scope)

**Code**: `src/App/Services/Classes/*.cs` (alle fertig) · `src/App/Components/Pages/*/*.razor` · `src/Tests/` (Unit + Integration + bUnit)
