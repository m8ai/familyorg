# Familien-Daten

Lokale WPF-App (.NET 11) zum Verwalten von Zugangsdaten für Alexander, Tatjana, Maximilian und Emilia.
Keine Cloud, kein Netzwerk, keine Telemetrie.

## Bedienung

- **Spalten** = Familienmitglieder. **Klick auf den Kreis** wählt ein Bild; „Bild entfernen“ erscheint, sobald eins gesetzt ist.
  Name direkt im Kopf änderbar.
- **Zeilen** = Bereiche. Neuen Bereich oben rechts eintragen und „Bereich hinzufügen“ (oder Enter).
  **Doppelklick auf den Bereichsnamen** benennt ihn um (Enter, Esc oder Wegklicken beendet).
  Pfeile sortieren, Papierkorb löscht (mit Rückfrage).
- **Zellen**: Login (Personen-Symbol) und Passwort (Schloss-Symbol), getrennt durch feine Linien.
  Passwort ist verdeckt – Auge bzw. Klick auf das Feld zeigt und bearbeitet es.
  Notizen aus früheren Versionen werden nicht mehr angezeigt, bleiben aber in `daten.json` erhalten.
  Kopier-Knöpfe legen Login/Passwort in die Zwischenablage; ein kopiertes Passwort wird nach 30 Sekunden wieder gelöscht.
- **Speichern** passiert automatisch kurz nach jeder Änderung (siehe Statuszeile unten).

## Starten

Voraussetzung: .NET 11 SDK (`dotnet --list-sdks`).

```powershell
dotnet run --project src/FamilienDaten.App
```

Tests:

```powershell
dotnet test
```

## Veröffentlichen (eine einzelne EXE)

```powershell
dotnet publish src/FamilienDaten.App -c Release -r win-x64 -o publish
```

Ergebnis: `publish\FamilienDaten.exe` (ca. 120 KB). Sie enthält **kein** eigenes .NET, sondern nutzt die auf dem
PC installierte **.NET 11 Desktop Runtime** (beim SDK dabei). Fehlt sie auf einem PC, bietet Windows beim Start den Download an.

## Wo liegen die Daten?

**Im selben Ordner wie die EXE:**

```
<Ordner der EXE>\
  FamilienDaten.exe
  daten.json        alle Daten
  daten.json.bak    Stand vor dem letzten Speichern
  avatare\          Avatar-Bilder
```

- Die EXE daher in einen Ordner legen, in den du schreiben darfst (z. B. `Dokumente\FamilienDaten`),
  **nicht** nach `C:\Programme`.
- Liegt beim ersten Start noch keine `daten.json` neben der EXE, übernimmt die App einmalig die Daten
  vom früheren Ort `%LOCALAPPDATA%\FamilienDaten` (dort bleiben sie unverändert liegen und können danach gelöscht werden).

Passwörter stehen **verschlüsselt** in `daten.json` (Windows DPAPI, gebunden an deinen Windows-Benutzer).
Login, Notiz und Bereichsnamen stehen im Klartext.

## Sichern

Den ganzen Ordner der EXE kopieren (EXE, `daten.json`, `avatare\`).

**Wichtig:** Wegen der DPAPI-Verschlüsselung lassen sich die Passwörter nur **unter demselben Windows-Benutzer
auf demselben PC** wieder lesen. Nach einer Windows-Neuinstallation oder auf einem anderen Rechner sind sie
nicht mehr entschlüsselbar (die App startet dann mit einer Fehlermeldung und verändert die Datei nicht).
Für ein rechnerunabhängiges Backup die Passwörter zusätzlich in einem Passwortmanager führen.

## Aufbau

```
src/FamilienDaten.Core    Modell, JSON-Speicher, ViewModels (ohne WPF, testbar)
src/FamilienDaten.App     WPF-Oberfläche, DPAPI, Dialoge, Zwischenablage, Logo (Assets/)
tests/FamilienDaten.Tests MSTest
```

Nur Microsoft-Pakete (MSTest für die Tests), keine weiteren Abhängigkeiten.
