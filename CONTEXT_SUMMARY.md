# FoodDatabase – Entwicklungs-Status & Kontext

**Datum**: 2027-01-02  
**Projekt**: C# / ASP.NET Core 8 / Blazor Server + SQLite (TrueNAS Docker)  
**Status**: Agent-Orchester (feature-crew: Hauptsession · implementer · reviewer) mit Git-basiertem Workflow  
**Aktueller Branch**: `fix/navigation-menue` (Menülinks, PR offen, wartet auf den Merge durch den User) · danach `feat/sortiment-und-rezepthinweis` neu von `master`

---

## ⏭️ NÄCHSTE SCHRITTE (in dieser Reihenfolge)

**Ziel: Der letzte Schritt ist der Container samt Deployment auf TrueNAS.** Der Fahrplan steht ausführlich in `.agents/plans/fahrplan-deployment.md` (nur lokal auf diesem Rechner). Jede Zeile ist eine eigene PR mit eigenem Detailplan und eigener Sitzung:

| # | PR | Kern |
| --- | --- | --- |
| 1 | Menülinks reparieren ✅ | fertig am 02.01.2027, siehe „Zuletzt fertiggestellt“ |
| 2 | Plan B | **als Nächstes**, siehe Punkt 1 unten |
| 3 | Umstieg auf .NET 10 | .NET 8 bekommt seit 10.11.2026 keine Sicherheitsupdates mehr. Der User installiert vorher das .NET 10 SDK (vorhanden ist nur 9) |
| 4 | Datenbankstart und Backup | Die App legt die Datenbank beim Start an bzw. migriert sie. Tägliches Backup und eines vor jeder Migration, dazu feste Kultur `de-DE` |
| 5 | Abschluss (WP7) | Kern-Workflows im Browser, `README.md` neu |
| 6 | Container | Dockerfile, Compose, GitHub-Pipeline, Anleitung |

**User-Entscheidungen**: Die App prüft beim Start selbst, ob eine Datenbank existiert, und legt sie sonst an, auch im Container · Backup automatisch in einen Ordner auf dem Speicherpool, die letzten 14 bleiben · TrueNAS 24.10 oder neuer. **Noch zu bestätigen**: Das Image baut eine GitHub-Pipeline (ein Gratis-Konto reicht), Alternative ist der Build auf dem PC.

1. **Plan B umsetzen**: `.agents/plans/plan-b-sortiment-und-rezepthinweis.md`, Branch `feat/sortiment-und-rezepthinweis` (neu von `master`). Inhalt: Lebensmittel aus dem Sortiment nehmen (bleibt im Rezept), Einkaufshinweis im Rezept, mit Migration. Der Plan ist freigegeben, liegt nur lokal auf diesem Rechner (`.agents/` steht in `.gitignore`) und wurde vor PR A geschrieben. Seine Annahmen vor dem Start am Code prüfen.

Lokale `fooddatabase.db`, falls seit PR #25 noch nicht geschehen: `dotnet ef database update --project src/App` (Migration `MindestbestandAmLebensmittel`). Ohne sie scheitert jeder Zugriff auf Lebensmittel.

2. **Danach PR 3 bis 6** aus der Tabelle oben.

3. **`README.md` ist stark veraltet** (51 Tests, UC2 bis UC9 „TODO“). Gehört zu PR 5.

4. **`architecture-components.drawio`**: `arrow1` bis `arrow3` zeigen auf nicht vorhandene Elemente. Bestand schon vor WP6. Gehört zu PR 5.

5. **Optional, UC4-Entwurfsdiagramme**: `architecture-class-uc4.drawio` und `database-schema-uc4-update.drawio` sind inhaltlich Stand Juni 2026 und nicht an den heutigen Code angeglichen. `rel3` ist seit dem Aufräum-PR 1:1.

6. **Restlich vage**: „einzelne Begründungen in der UC10-Filter-Sektion sind schwächer als die Aussage“. Ohne konkrete Stelle ist das nicht abarbeitbar, erst beim nächsten Anfassen der UC10-Seite.

7. **Kleinigkeiten aus PR A, optional**: Der Löschdialog auf `/warnungen` nennt die betroffene Packung nicht. `LagerbestandService.RemoveFromBestandAsync` ignoriert den Rückgabewert von `DeleteAsync` (keine Seite ruft die Methode auf).

8. **Seitentitel fehlen**: 11 Seiten unter `Pages/Lager`, `Pages/Lebensmittel` und `Pages/Rezepte` haben kein `<PageTitle>`. Der Browser-Tab behält dort den Titel der vorher besuchten Seite, etwa „Startseite“ auf `/rezepte`. Aufgefallen am 02.01.2027, passt zu PR 5.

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
✅ WP4 UC9: Lagerorte (LagerortListe + LagerortForm) – Liste, Neu, Umbenennen, Löschen mit Umlagern (seit 01.01.2027) – Doku vollständig seit 19.09.2026 · Umlaute + ß erlaubt seit 16.10.2026 · per FK an ProduktInstanz seit 28.11.2026
✅ WP4 UC6: Verbrauch ausbuchen (VerbrauchListe + VerbrauchZeile) – Doku vollständig seit 11.09.2026
✅ WP4 UC10: MHD-Sichten (Filterleiste + Packungsliste) – Doku vollständig seit 19.09.2026
➖ Lagerbestand-Export: kein Use-Case, laut requirements/analysis.md außerhalb v1.0
             (CSV/PDF erst Phase 2+). Früher fälschlich „WP4 UC3“ genannt.
✅ WP5 Teil 1: Rezepte-UI (RezeptListe/Form/Detail + RezeptNährwertAnzeige eingebettet, Portionen-Fix) – 18.10.2026
✅ WP5 Teil 2: Zutaten-CRUD (UC4) – Bearbeitungsmodus auf /rezepte/{id}, leeres Rezept → Löschen-Modal – 27.11.2026
✅ WP6: Dashboard (UC7/UC8) – /warnungen, /einkaufsliste, Kacheln auf der Startseite, Mindestbestand am Lebensmittel – 01.01.2027
✅ Plan A: Abgelaufen zählt wie verbraucht, Löschen auf /warnungen – 01.01.2027
```

### Test-Status (verifiziert 2027-01-02, `dotnet test` vom Repo-Root, gezählt in Testfällen)
```
Unit:          366 Testfälle ✅  (Services + Formatter)
Integration:    31 Testfälle ✅  (2 EfRepository + 1 Einkaufslisten/SQLite + 10 LagerortService/SQLite + 4 ProduktInstanz-Lagerort/SQLite + 9 Nährwert-Lebensmittel/SQLite + 5 LebensmittelUpdate/SQLite)
UI (bUnit):    299 Testfälle ✅  (davon Rezept-UI 110)
────────────────────────────────────
TOTAL:         696 Testfälle ✅  (0 rot)
```
UI-Aufschlüsselung nach Testdatei: LebensmittelListe 20 · LebensmittelForm 28 · LebensmittelDetail 24 · LagerbestandBearbeiten 21 · ProduktInstanzForm 21 · VerbrauchListe 10 · LagerortListe 15 · LagerortForm 7 · NavMenu 7 · MainLayout 3 · Home 11 · Warnungen 15 · Einkaufsliste 7 · Rezept-UI 110 (Detail 52 · Liste 23 · Form 20 · NährwertAnzeige 15). Die frühere Aufschlüsselung nach UC ging nicht auf (Summe 247 statt 241), deshalb jetzt pro Datei.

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
- **`FindAsync` ist keine Existenzprüfung.** Der Context lebt pro Circuit, `FindAsync` liefert geladene Entities ohne Datenbankabfrage, auch wenn ein anderer Tab die Zeile gelöscht hat. Das Speichern scheitert dann, und die Änderung bleibt im Context hängen, sodass auch alle weiteren Speichervorgänge des Circuits scheitern. Zum Prüfen `FirstOrDefaultAsync` oder `ReloadAsync` nehmen und mit zwei Contexten gegen SQLite testen (Muster: `LagerortServiceSqliteTests.cs`).
- **bUnit führt kein Bootstrap-JavaScript aus.** Was von Bootstrap abhängt (Menü, Off-Canvas), muss im Browser geprüft werden. Lässt sich das Chrome-Fenster nicht verkleinern, die App per iframe gleicher Herkunft in 500 px Breite einbetten.
- **`data-bs-dismiss` nie auf einen Link setzen, der navigieren soll.** Bootstrap ruft bei `<a>` `preventDefault()` auf, und Blazor navigiert dann nicht. Das Menü schließt deshalb `wwwroot/navmenu.js`.

---

## 🎯 WORKFLOW

**Agent-Orchester feature-crew** (Start: `cd feature-crew; claude` · Crew unverändert und englisch in `feature-crew/` · Projektregeln mit Vorrang in `CLAUDE.md`, Konventionen in `docs/PROJECT-PROFILE.md`): Hauptsession (opus, plant und gibt frei) · `implementer` (sonnet, Tests → Code → Doku) · `reviewer` (opus, ein Review über den ganzen Diff; bis zu 3 Versuche, dann User-Eskalation).

**Wichtige Abweichung für UI-Arbeit**: Laut Schicht-Regel in `docs/PROJECT-PROFILE.md` gilt bei WP3–WP6 **Code zuerst, dann Tests** — `implementer`: Code-Commit → grüner Test-Commit → 4-Teil-Doku-Commit, danach `reviewer` → PR. TDD (Tests zuerst) gilt nur für die Service-Schicht. Der Plan nennt die geltende Schicht-Regel.

**Git**: Feature-Branch → Pull Request über die GitHub App `claudecodeagents[bot]` → Review und Merge durch den User. Nie direkt auf `master`.

---

## ✅ ZULETZT FERTIGGESTELLT: Menülinks repariert (02.01.2027)

**Geliefert**: Die 8 Links in `NavMenu.razor` tragen kein `data-bs-dismiss` mehr und navigieren wieder. `wwwroot/navmenu.js` schließt das mobile Menü beim Klick. Doku: UI-Shell, UC6, UC9, Overview, `blazor-shell-architecture.md`. **695 → 696 Tests.**

**Lauf**: Versuch 1 war `PASS`. Schicht-Regel UI, Test-Commit `c725a69`. In Chrome bei 1200 und 500 px mit allen 8 Links geprüft, dazu X und ESC.

**Prozess-Lehre**: Der alte Test schrieb das fehlerhafte Attribut fest und war grün. Ein Markup-Test belegt kein Klickverhalten.

---

## ✅ VORLETZT FERTIGGESTELLT: Plan A, abgelaufene Packungen und Lagerorte (01.01.2027)

**Geliefert**:
- **Services und Model (TDD)**:
  - `ProduktInstanz.IstAbgelaufen(heute)` ist die eine Regel: abgelaufen ab dem Tag nach dem MHD. Bestand, Mindestbestand-Badge und Einkaufsliste zählen Abgelaufenes nicht mit, Verbrauchen überspringt es.
  - `ILagerortService` kann `RenameAsync`, `GetAnzahlPackungenAsync` und `DeleteAsync` mit Umlagern.
  - `EfRepository.DeleteAsync` erkennt Zeilen, die ein anderer Tab schon gelöscht hat, und liefert `false`.
- **UI**: Löschen abgelaufener Packungen auf `/warnungen`, Umbenennen und Löschen auf `/lagerorte`, `/lagerorte/{id}/bearbeiten`.
- **Doku**: UC2, UC6 bis UC10, Overview, Sequenzdiagramme UC6 bis UC9, `analysis.md`. **629 → 695 Tests.**

**User-Entscheidungen**: abgelaufen = verbraucht, gelöscht wird nur durch den User · Löschen eines belegten Lagerorts verlangt ein Ziel · abgelaufene Packungen sind nicht bearbeitbar.

**Lauf**: Versuch 1 und 2 lieferten Mängel, vor allem bei parallelen Änderungen aus zwei Tabs, Versuch 3 war `PASS`. Gemischte Schicht-Regel: roter Commit `e8410d9`, UI-Test-Commit `695428f`. In der laufenden App gegen eine temporäre DB geprüft.

**Prozess-Lehre**: Bei jedem Service, der prüft und dann schreibt, gehört der Fall „ein anderer Tab hat es schon gelöscht“ von Anfang an in die Testfälle des Plans.

---

## ✅ FRÜHER FERTIGGESTELLT: WP6 Dashboard (01.01.2027)

**Geliefert**:
- **Services und Model (TDD)**:
  - Der Mindestbestand steht jetzt am Lebensmittel (`LebensmittelKatalog.MindestbestandMenge`, 0 = nicht überwacht) statt an der Packung. Vorher ließ er sich nirgends eingeben, und mit der letzten Packung verschwand er. Migration `MindestbestandAmLebensmittel`.
  - Die Einkaufsliste geht vom Katalog aus und enthält auch komplett verbrauchte Lebensmittel. Auslöser ist `<=`, das Badge auf `/verbrauchen` bleibt bei `<`.
  - `VerfallsdatumWarnungDto` liefert Menge, Einheit und Lagerort. `GetEinkaufslistenEintraegeAsync` ist entfallen.
- **UI**: `/warnungen`, `/einkaufsliste`, zwei Kacheln auf der Startseite, Feld „Mindestbestand“ im Lebensmittel-Formular und in der Detailansicht.
- **Doku**: Sequenzdiagramme UC7 und UC8 neu. Die nie gebauten Entities `Einkaufsliste`, `EinkaufsListenEintrag` und `VerfallsdatumWarnung` sind aus Diagrammen und `analysis.md` entfernt. **582 → 629 Tests.**

**User-Entscheidungen**: kein Abhaken auf der Einkaufsliste (`analysis.md` angepasst) · Mindestbestand am Lebensmittel · alles in einer PR.

**Lauf**: Versuch 1 lieferte zwei Doku-Mängel (UC1-Sequenz ohne Mindestbestand, alte UC2-Testzahlen), Versuch 2 war `PASS`. Gemischte Schicht-Regel: roter Commit `3591e3d`, UI-Test-Commit `3066d68`.

**Prozess-Lehren**:
- Vor einer reinen UI-Aufgabe prüfen, ob die Daten dafür überhaupt entstehen. Hier war der Service grün getestet, sein Eingangswert aber in der App immer 0.
- Ein Gerüst ohne Logik im roten Commit lässt die Tests an Assertions scheitern statt am Compiler. Das muss der Plan ausdrücklich freigeben.

---

## ✅ FRÜHER FERTIGGESTELLT: Aufräumen Teil 2 (31.12.2026)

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

## ✅ FRÜHER FERTIGGESTELLT: Altlasten aufgeräumt (31.12.2026)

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
WP4 fertig (UC2/6/9/10). Export kein Use-Case (außerhalb v1.0). WP5 und WP6 fertig. Plan A fertig. Nächste Pakete: siehe Fahrplan unter „Nächste Schritte“, zuletzt WP7 (Abschluss).

### Phase 2: UI Rezepte (WP5)
Teil 1 ✅ (18.10.2026), Teil 2 Zutaten-CRUD ✅ (27.11.2026) — WP5 fertig.
Abhängigkeit: WP4 fertig ✅.
- **UC4**: Rezepte CRUD UI (Liste, Form, Detail)
- **UC5**: Rezept-Nährwerte automatisch berechnen (UI)
- Service-Layer bereits implementiert ✅

### Phase 3: UI Dashboard (WP6) ✅ (01.01.2027)
- **UC7**: Verfallsdatum-Warnungen Dashboard
- **UC8**: Einkaufslisten Generator UI

### Phase 4: Infrastruktur & Deployment
Abhängigkeit: Alle UI-Komponenten komplett.
- **TrueNAS Docker**: Dockerfile (ASP.NET Core 8), Docker Compose (App + SQLite), Container-Deployment, Networking + optional SSL/Reverse Proxy. Referenz: `diagrams/architecture-deployment.drawio` (teilweise vorhanden)
- **Performance**: DB-Indexing, Blazor SSR vs. Server, Caching, Load Testing (3 gleichzeitige Nutzer), Monitoring/Logging (optional)

---

## 📁 WICHTIGE DATEIEN

**Steuerung**: `feature-crew/` (unveränderte Crew, englisch: `CLAUDE.md`, `.claude/agents/`, `docs/QUALITY-BAR.md`, `docs/PLAN-FORMAT.md`) · `CLAUDE.md` (Projektregeln, Vorrang) · `docs/PROJECT-PROFILE.md` · `UI-PHASE-PLAN.md` (WP-Zuschnitt, UI-Reihenfolge)

**Dokumentation**: `docs/architecture-overview.html` (Master) · `docs/features/UC*.html` · `requirements/use-cases.drawio` (Status-Diagramm) · `requirements/analysis.md` (v1.0-Scope)

**Code**: `src/App/Services/Classes/*.cs` (alle fertig) · `src/App/Components/Pages/*/*.razor` · `src/Tests/` (Unit + Integration + bUnit)
