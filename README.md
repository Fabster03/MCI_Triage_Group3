# MCI Triage Trainer – Gruppe 3

VR-Trainer für die Triage bei einem Massenanfall von Verletzten (MCI) nach dem **START-Protokoll**.
Projekt im Kurs *Simulation, VR and AI in Medicine*.

**Szenario:** Ein Reisebus ist in einem Straßentunnel mit einem PKW kollidiert. Der Trainee ist als
erster Rettungsdienst vor Ort und muss 5 Verletzte innerhalb von 5 Minuten untersuchen und triagieren.
Am Ende wertet das System die Entscheidungen gegen eine deterministische START-Referenz aus.

---

## Schnellstart

| | |
|---|---|
| Unity-Version | **6000.3.25f1** (Unity 6.3), URP |
| VR | OpenXR + XR Interaction Toolkit 3.3.2 (getestet für Meta Quest via Link) |
| Hauptszene | `Assets/Scenes/MainScene.unity` |

1. Repo klonen bzw. `git pull`.
2. Unity Hub → **Add → Add project from disk** → Repo-Ordner wählen → öffnen.
   Der erste Import dauert einige Minuten (der `Library`-Ordner wird lokal neu aufgebaut).
3. `Assets/Scenes/MainScene` öffnen → **Play**.
4. Mit dem Controller-Strahl auf **START** an der Tafel zielen und den Trigger drücken. Dann zu den Patienten
   gehen, **Examine** anklicken (oder per Grip auf die Kapsel greifen), untersuchen und Triage-Karte vergeben.
   **FINISH** beendet das Szenario und zeigt die Auswertung.

### Testen ohne VR-Brille (XR Interaction Simulator)

Ist beim Drücken auf Play **keine Brille verbunden**, startet automatisch der *XR Interaction Simulator*
(nur im Editor, nicht im Build). Er simuliert Headset und Controller mit Maus und Tastatur – man testet also
genau dieselbe Interaktion wie später in VR. Unten links im Game-Fenster blendet er eine Tastenübersicht ein.

| Aktion | Taste |
|---|---|
| Laufen vor / zurück / seitlich | **W / S / A / D** |
| Hoch / runter | **E / Q** |
| Umsehen | **rechte Maustaste halten** + Maus bewegen |
| Zwischen Kopf, linkem und rechtem Controller wechseln | **Tab** |
| Controller-Strahl zielen | Controller per **Tab** wählen, dann Maus bewegen |
| **Trigger** (Buttons klicken) | **T** |
| **Grip** (Patienten-Kapsel greifen → Menü öffnet sich) | **G** |
| Position / Ansicht zurücksetzen | **R** |

**Typischer Testablauf:** Tab bis der rechte Controller aktiv ist → Strahl auf **START** → **T** →
mit WASD zu einem Patienten → Strahl auf **Examine** → **T** → Untersuchungen und Triage-Farbe jeweils mit **T** anklicken →
zurück zur Tafel → **FINISH** → Report lesen.

> Die Tasten beziehen sich auf die Position auf einer **englischen** Tastatur. Auf deutschen Tastaturen sind
> u. a. **Y und Z vertauscht**; WASD, T, G, Tab und R passen.
>
> Einstellung: `Assets/XRI/Settings/Resources/XRDeviceSimulatorSettings.asset`
> (*Project Settings → XR Plug-in Management → XR Interaction Toolkit*). Das Sample liegt unter
> `Assets/Samples/XR Interaction Toolkit/3.3.2/XR Interaction Simulator/`.

### Mit Meta Quest

Quest per **Link** (Kabel) oder **Air Link** mit dem PC verbinden (Meta-Quest-Link-App muss laufen, in der Brille
Link aktivieren), dann in Unity **Play**. Der Simulator startet in dem Fall nicht.

---

## Was ist neu? (Stand: 28.12.2026)

| Commit | Inhalt |
|---|---|
| `29cbcfd` | **Triage-Logik:** Patientenmodell, START-Engine, Szenario-Session mit Timer, Event-Log, Auswertung, Beispielszenario, 30 Unit-Tests |
| `4fa8744` | Automatische Unity-6.3-Upgrades (Materialien/Settings) – keine inhaltlichen Änderungen |
| `8e4e68d` | **Platzhalter-Szene:** 5 Patienten-Kapseln, Untersuchungsmenü, Triage-Karten, Einsatz-Tafel mit Timer und Report, PlayMode-Test |
| `2d16f4c` | **Testen ohne Brille:** XR Interaction Simulator; **Tunnel-Collider aktiviert** (vorher fiel man durch den Boden); alte `Main Camera` deaktiviert |
| `4f66bf6` | **Erstes Charaktermodell (P01)** mit Animationen Aufstehen/Idle/Gehen; „Ask to walk“ lässt die Figur aufstehen und gehen |
| `58d2a41` / `3457a6a` | **Deform-Package** sowie echte **Modelle für Bus und PKW** |
| `7374c1a` | **Reparatur der `MainScene`:** versehentlich mitcommittete Merge-Konfliktmarker entfernt |
| `14090e9` | **Unfallschaden:** Auto zurückgesetzt (Lücke zum Bus), eingedrückte Fronten an Bus und Auto per Deform, Platzhalter-Quader entfernt |
| `2a36dba` | **Kommunikations-Prototyp** (eigene Testszene, Funkmeldung mit 0–10 Punkten) |
| `49cd61e` | **Charakter P02** mit offener Unterschenkelfraktur, Blutlache |
| `fc3fc89` | **Sound (SLR-04):** Tunnel-Ambiente, Sirene, zischendes Auto, Atemgeräusche nach Atemfrequenz, Patientenrufe, UI-Töne. **Nutzertest:** Teilnehmer-ID und Übung/Test auf der Tafel, `sessions_summary.csv`, Testprotokoll und Fragebogen in `Docs/UserTest/` |
| `029c50c` | **Debriefing-Dashboard:** Tafel mit zwei Seiten (Setup / Debriefing); nach FINISH Kennzahlen, Tabelle pro Patient (eigene vs. richtige Farbe, Ergebnis, Entscheidungszeit, übersprungene START-Schritte), Reihenfolge und Lernhinweise |
| `1d5e2b2` | **Szenen-Layout:** Patienten um PKW und Bus verteilt (Suchen nötig), Collider an Bus und PKW, Augenhöhe im Simulator 1,67 m statt 1,48 m; Menü *MCI Triage → Apply Scene Layout* |
| `ee58db2` | **Feinschliff:** Tafel blickdicht und rechts vom Start (verdeckt nicht mehr P01), Patienten-Labels erst ab 4,5 m Nähe |
| `c014353` | **Kopf-Kollision:** auch WASD im Simulator und echtes Laufen im Raum führen nicht mehr durch Bus, PKW und Tunnelwände |
| *neu* | **Sound vereinfacht:** Zischen am PKW und Atemgeräusche entfernt, Sirene durchgehend und gleich laut. Selbst aufgenommene Stimmen, jeder Satz hat einen festen Moment (Ruf / Examine / nach dem Tag) |

Alles Projekteigene liegt unter **`Assets/MciTriage/`**. Details zur internen Struktur:
[`Assets/MciTriage/README.md`](Assets/MciTriage/README.md).

---

## Wie es funktioniert

```
 VR / UI                     Bindeglied                    Logik (reines C#)
┌────────────────────┐     ┌──────────────────────┐     ┌──────────────────────────────┐
│ Patienten-Kapseln  │◀────│ PatientAvatar        │◀────│ ScenarioSession              │
│ Untersuchungsmenü  │────▶│ PatientPanel         │────▶│  • Befunde zur aktuellen Zeit│
│ Einsatz-Tafel      │     │ ScenarioBoard        │     │  • Timer / Zeitlimit         │
└────────────────────┘     │ ScenarioController   │     │  • EventLog (alle Aktionen)  │
                           └──────────────────────┘     ├──────────────────────────────┤
                                                        │ StartTriageEngine (Referenz) │
                                                        │ TriageEvaluator (Report)     │
                                                        └──────────────────────────────┘
```

- **Logik → Darstellung:** `PatientAvatar` liest jeden Frame die aktuellen Befunde und überträgt sie auf die
  Figur (steht/liegt, Atembewegung im Takt der Atemfrequenz, Hautfarbe, Triage-Karte auf der Brust).
- **Darstellung → Logik:** Jeder Button im Untersuchungsmenü ruft eine Funktion am `ScenarioController` auf.
  Diese gibt den Befund zurück und schreibt die Aktion mit Zeitstempel ins Event-Log.
- **Auswertung:** Bei Szenarioende berechnet `TriageEvaluator` aus dem Event-Log den Report. Event-Log (CSV) und
  Report (TXT) werden gespeichert unter
  `%USERPROFILE%\AppData\LocalLow\<Company>\<Product>\MciTriageLogs\`.

Die Logik (`Scripts/Core`) hat **keine Unity-Abhängigkeit** und ist vollständig getestet. Die Darstellung kann
ausgetauscht werden (z. B. Mixamo-Figuren statt Kapseln), ohne die Logik anzufassen. Alle fünf Patienten nutzen
Charaktermodelle (`Assets/MciTriage/Art/Patients/<ID>/`).

---

## Unfallszene: Fahrzeuge und Deformation

Bus (`RoAZ_5236`) und PKW (`Vehicle_Car_T13`) liegen unter `MCI_Incident → Vehicles`. Die Unfallschäden entstehen
mit dem **Deform-Package** (`Packages/com.beans.deform`) und werden per Menü erzeugt:

**MCI Triage → Apply Crash Deformation**

1. entfernt alte Platzhalter-Quader und einen vorherigen Crash-Aufbau,
2. backt geriggte Teile (der Bus ist ein SkinnedMesh) in statische Meshes
   (`Assets/MciTriage/Art/Vehicles/BakedMeshes/`; die Originale werden nur deaktiviert),
3. setzt das Auto entlang seiner Längsachse zurück, bis **60 cm Abstand** zum Bus bestehen
   (nur wenn der Abstand kleiner ist – von Hand verschobene Positionen bleiben),
4. bestimmt den Aufprallpunkt aus der Geometrie und legt pro Fahrzeug unter `Vehicles/CrashDeformers` drei
   Deformer an, die alle Teile im Aufprallbereich verwenden (Räder, Reifen, Bremsen ausgenommen):

| Objekt | Wirkung | Im Inspector anpassen |
|---|---|---|
| `1 Crumple` | Knitter im Blech (3D-Perlin-Noise) | *Magnitude* = Stärke |
| `2 Dent` | Stauchung entlang der Aufprallrichtung | **Scale Z**: kleiner = tiefere Delle |
| `3 Mask` | begrenzt beides auf eine Kugel um den Aufprall | Radien; Objekt verschieben = Zone verschieben |

Änderungen an diesen Objekten sind sofort im Editor sichtbar. Erneutes Ausführen des Menüs setzt sie auf die
Standardwerte (`CrashDeformationBuilder.cs`) zurück.

> Fallstricke, falls ihr selbst mit Deform arbeitet: Die **Sphere Mask schützt standardmäßig das Innere** der
> Kugel (für „nur hier verformen“ → *Invert*), **Normals Recalculation = Auto** glättet harte Kanten im ganzen
> Mesh, **Noise-Mode „Normal“** reißt Low-Poly-Meshes an Nähten auf, und **geriggte Modelle** müssen erst
> gebacken werden.

---

## Die Patienten

Die Kategorie wird **nicht eingetragen**, sondern von der START-Engine aus den Werten berechnet.
Werte sind ein erster Entwurf und sollten fachlich geprüft werden.

| | Beschreibung | Schlüsselbefund | START |
|---|---|---|---|
| P01 | Mann ~35, Fahrer des PKW, läuft neben seinem Auto herum, keine sichtbaren Verletzungen, aufgeregt | gehfähig | 🟢 Grün |
| P02 | Frau ~58, offene Unterschenkelfraktur, blutet | AF 24, Puls tastbar, folgt Aufforderungen | 🟡 Gelb → 🔴 Rot nach 150 s, **außer Blutung wurde gestillt** |
| P03 | Busfahrer ~45, Thoraxtrauma | AF 36/min | 🔴 Rot |
| P04 | Frau ~22, hinten aus dem Bus geschleudert, liegt reglos neben dem Heck zwischen Bus und SUV, keine sichtbare Atmung | atmet erst nach Atemwege freimachen | 🔴 Rot |
| P05 | Mann ~70, eingeklemmt, schweres Kopftrauma | atmet auch nach Freimachen nicht | ⚫ Schwarz |

**Wo sie liegen** (Menü *MCI Triage → Apply Scene Layout*, Positionen in `SceneLayoutTool.cs`): Zwei am PKW –
P01 steht rechts neben dem Auto, P05 liegt eingeklemmt unter der linken Front. Drei am Bus – P03 links neben
dem Bus, P02 rechts daneben (vom Start aus hinter dem Auto verdeckt), P04 neben dem Heck, verdeckt durch den SUV
(`Car_03_SUV`) und nur von hinten erreichbar. Man sieht also nicht
alle auf einen Blick und muss um die Fahrzeuge herumgehen. Bus und PKW haben Box-Collider, man kann nicht
mehr durch sie hindurchlaufen – auch nicht mit WASD im Simulator oder beim echten Laufen im Raum: `HeadCollision`
(hängt sich zur Laufzeit ans XR-Rig) schiebt das Rig zurück, sobald der Körper in einer Box steckt. Die Namensschilder („Patient 1 / Examine“) erscheinen erst, wenn man näher als
4,5 m herankommt – aus der Ferne muss man die Verletzten selbst entdecken. Die Tafel steht blickdicht rechts vom
Startpunkt, damit sie nicht die Sicht in den Tunnel verdeckt.

**P04 (atmet erst nach *Open airway*) und P05 (atmet auch danach nicht):** Solange ein Patient nicht atmet, steht seine Animation still und die Haut ist
bläulich eingefärbt. Sobald er atmet, läuft die Animation und die Haut wird normal (`PatientAvatar.ApplyVisuals`).

**Werte ändern:** In Unity eine Datei in `Assets/MciTriage/Data/Patients/` anklicken → Inspector.
**Neuer Patient:** Rechtsklick → *Create → MCI Triage → Patient*, dann im Szenario `TunnelBusCrash` eintragen.

---

## Auswertung (Messgrößen)

- **Accuracy:** korrekt triagiert / alle Patienten
- **Unter- / Übertriage-Rate** (Dringlichkeit Rot > Gelb > Grün > Schwarz), kritische Untertriage gesondert
- **Entscheidungszeit** pro Patient (erster Kontakt bis Triage)
- **Protokolltreue:** wurden alle START-Schritte vor dem Taggen geprüft? Fehlende Schritte werden aufgelistet
- **Unnötige Untersuchungen** (z. B. Herzfrequenz, SpO₂ – nicht Teil von START)
- **Reihenfolge** der Triage und **versäumte Re-Triage** (Patient hat sich nach dem Taggen verschlechtert)

**Debriefing auf der Tafel:** Nach FINISH (oder Zeitablauf) wechselt die Tafel automatisch auf die Seite
*Debriefing*: vier Kennzahlen (richtig getaggt, kritische Untertriage, benötigte Zeit, Protokolltreue), pro Patient
die eigene neben der richtigen Farbe, das Ergebnis, die Entscheidungszeit als Balken (orange = über der Zielzeit
von 60 s) und die übersprungenen START-Schritte, dazu die Triage-Reihenfolge und bis zu vier Lernhinweise
(`DebriefNotes`, wichtigster zuerst). Der Button rechts oben wechselt zurück zur Seite *Setup* (Teilnehmer-ID).

---

## Sound

Erfüllt Requirement **SLR-04**. Alles außer den Stimmen wird per Code erzeugt (`ProceduralAudio`), es gibt also
keine Audiodateien mit Lizenzfragen. Die Szene muss dafür nicht geändert werden: `ScenarioController` hängt
`SceneAudio` an, jeder `PatientAvatar` hängt sich ein `PatientAudio` an.

| Geräusch | Wo | Verhalten |
|---|---|---|
| Tunnel-Ambiente | überall (2D) | tiefes Rauschen + Lüftungsbrummen, Dauerschleife |
| Sirene (Martinshorn) | überall (2D) | durchgehend und gleich laut, von START bis zum Ende des Szenarios |
| Rufe | am Patienten (3D) | nur ansprechbare Patienten (P01–P03), erster Ruf 2 s (P01), 5 s (P02), 8 s (P03) nach START, dann 15–30 s Pause, mit Triage-Tag 30–60 s |
| UI | 2D | Klick bei jedem Button, Bestätigung beim Taggen, Piepton bei START, fallender Ton bei Ende |

**Welcher Satz wann kommt:** `_01` = Rufe nach START, bis man den Patienten untersucht. `_02` = sofort beim Klick auf
*Examine*, danach statt `_01`. `_03` = etwa 1 s nach dem Triage-Tag, danach statt `_02`. `_04` hat nur P02: „I can't stand
up“, sofort nach *Ask to walk*. Code: `PatientAudio`.

**Stimmen austauschen:** Die Rufe liegen unter `Assets/MciTriage/Audio/Resources/MciTriageVoices/<PatientId>/`.
Es sind eigene Aufnahmen (Handy, zugeschnitten und in der Lautstärke angeglichen). Zum Austauschen neue Dateien
(WAV mono) gleich benennen und ersetzen. Achtung: `Tools/generate_voice_placeholders.ps1` erzeugt die früheren
Computerstimmen und überschreibt dabei die Aufnahmen. Es wird automatisch alles
geladen, was im Ordner liegt. Lautstärken sind am `SceneAudio`-Component einstellbar (im Play-Mode am
`ScenarioController`-Objekt).

---

## Nutzertest

Unterlagen: [`Docs/UserTest/TestProtocol.md`](Docs/UserTest/TestProtocol.md) (Annahme, Hypothesen, Ablauf,
Beobachtungsbogen) und [`Docs/UserTest/Questionnaire.md`](Docs/UserTest/Questionnaire.md) (SUS, NASA-TLX raw,
eigene Fragen).

- **Tafel vor START:** *Participant* mit `−`/`+` setzen (T01, T02 …) und zwischen `TEST run` und
  `PRACTICE run` umschalten. Nach einem Testdurchlauf schlägt die Tafel automatisch die nächste ID vor.
- **Logs:** `%USERPROFILE%\AppData\LocalLow\DefaultCompany\MCITriage_Group3\MciTriageLogs\`
  (der Pfad steht nach dem Durchlauf auch auf der Tafel).
  - `sessions_summary.csv`: eine Zeile pro Durchlauf mit allen Messgrößen → direkt in Excel/R/Python
  - `<Zeit>_<Szenario>_<ID>_<test|practice>_events.csv` und `…_report.txt` wie bisher
- **Vor dem Testtag** den Log-Ordner leeren oder umbenennen: Die automatischen Tests schreiben ebenfalls dorthin.

---

## Tests

Unity → *Window → General → Test Runner*

- **EditMode (59 Tests):** START-Zweige inkl. Grenzwerte, Zeitlimit, Verschlechterung, Unter-/Übertriage,
  Protokolltreue; Communication-Scorer; Sound-Generator (Länge, Schleifen ohne Knacken);
  Zusammenfassungs-CSV; Lernhinweise im Debriefing
- **PlayMode (7 Tests):** `MainSceneSmokeTests` lädt `MainScene`, klickt START, untersucht/triagiert zwei Patienten,
  FINISH, prüft den Report; `PatientWalkTests` prüft die Geh-Animation des P01-Charakters;
  `SoundAndUserTestTests` prüft Sound in der Szene (Sirene gleichmäßig, Rufe nur bei ansprechbaren Patienten und passend zu Examine und Tag, P04 atmet nach *Open airway*)
  sowie Teilnehmer-ID, Übungsdurchlauf und `sessions_summary.csv`

---

## Wichtige Hinweise fürs Team

- **Layout nach Merge oder Neubau:** Menü *MCI Triage → Apply Scene Layout* setzt Patientenpositionen, Fahrzeug-Collider
  und Augenhöhe erneut (danach Szene speichern). Bei einem Merge-Konflikt in `MainScene.unity` kann man die andere
  Version übernehmen und das Menü einfach noch einmal ausführen.
- **Platzhalter-Szene neu bauen:** Menü *MCI Triage → Build Placeholder Incident* baut Controller, Tafel und
  Patienten unter `MCI_Incident` neu (mit Rückfrage). Die Gruppe **`Vehicles` bleibt erhalten** (Modelle +
  Deformation); manuelle Änderungen an Patienten und Tafel gehen verloren.
- **UI entsteht erst zur Laufzeit** (per Code). Im Editor ohne Play sieht man die Menüs nicht.
- **Vor dem Arbeiten immer `git pull`**, und absprechen, wer gerade an `MainScene.unity` arbeitet –
  Merge-Konflikte in Szenen lassen sich kaum auflösen.
- **Niemals Konfliktmarker committen:** Vor dem Commit prüfen, dass in keiner Datei `<<<<<<<`, `=======` oder
  `>>>>>>>` steht – Suche: `git grep -n -E "^(<<<<<<<|>>>>>>>)"` (keine Ausgabe = alles gut).
  Eine Szene mit Markern lädt Unity nicht mehr korrekt.
- **Nur über Unity verschieben/umbenennen**, nicht im Explorer – sonst passen die `.meta`-Dateien nicht mehr.
- **Assets** (Mixamo-Modelle, Animationen) unter `Assets/MciTriage/Art/` ablegen; keine ZIPs committen.
- **Tunnel-Collider nicht deaktivieren:** Die drei Box Collider an `DasTunnelAsset` sind Boden und Wände – ohne sie
  fällt das XR-Rig durch den Boden. Der Mesh Collider bleibt aus (*Convex* würde den Tunnel als Block füllen).
- **Tunnelenden:** Vorne sperren Feuerwehr, Krankenwagen und Polizeiauto (`EmergencyVehicles`) den Tunnel, hinten der Stau:
  Die Autos 08–14 unter `Traffic` stehen versetzt mit nur etwa 20 cm Abstand. `Barrier_Front` und `Barrier_Back` sind
  unsichtbare Box Collider dahinter und nur die Absicherung. Wer diese Fahrzeuge verschiebt, sollte danach die
  PlayMode-Tests laufen lassen.
- **Dunst:** Versteckt die leeren Tunnelausgänge. Einstellung unter *Window → Rendering → Lighting → Environment → Fog*
  (Linear, 4 m bis 30 m). Die `Main Camera` im XR Origin hat statt des Himmels dieselbe Farbe als Hintergrund. Wer eine
  der beiden Farben ändert, muss die andere mitändern.
- **Fahrtrichtung:** Rechtsverkehr. Autos mit negativem x fahren vom Start weg, Autos mit positivem x kommen entgegen (wie der Bus).
- **Autos:** 14 Stück, Prefabs aus `Assets/MciTriage/Art/Vehicles/CarPack/Prefabs`, jedes mit einem Box Collider. Quelle:
  „Generic passenger car pack“ von Comrade1280, Sketchfab, CC BY 4.0,
  https://sketchfab.com/3d-models/generic-passenger-car-pack-20f9af9b8a404d5cb022ac6fe87f21f5
- **Einsatzfahrzeuge:** 3 Prefabs aus `Assets/MciTriage/Art/Vehicles/EmergencyPack/Prefabs`, ebenfalls mit Box Collider. Quelle:
  „Generic civil service vehicles pack“ von Comrade1280, Sketchfab, CC BY 4.0,
  https://sketchfab.com/3d-models/generic-civil-service-vehicles-pack-8ff2a13f30914932a70c7950cfa58465
- **„Modified“-Dateien ohne Inhalt:** Unity speichert Dateien mit anderen Zeilenenden (LF statt CRLF). Zeigt
  `git diff` für eine Datei nichts an, ist es nur das – mit `git restore <datei>` zurücksetzen oder ignorieren.

---

## Stand gegenüber MVP

| MVP-Anforderung | Stand |
|---|---|
| Ein Incident mit 3–5 Patienten | ✅ Tunnel, verunfallter Bus + PKW mit Schäden, 5 Patienten |
| START-Protokoll, deterministische Referenz | ✅ `StartTriageEngine` |
| Patientenkarten mit Vitalwerten | ✅ Untersuchungsmenü pro Patient |
| Zeitgesteuerte Triage-Entscheidungen | ✅ Zeitlimit 5 min, Zeit pro Patient |
| Event-Logging | ✅ zentrales Log, CSV-Export |
| Ergebnis-Dashboard | ✅ Debriefing-Seite auf der Tafel (Kennzahlen, Tabelle pro Patient, Reihenfolge, Lernhinweise) |
| Zustandsänderungen | ✅ P02 verschlechtert sich (Erweiterung) |

## Offene Punkte / nächste Schritte

- [x] Interaktion im Simulator getestet (Laufen, Buttons per Strahl, Triage, Report)
- [ ] Test mit echtem Headset: Lesbarkeit, Wege im Tunnel, Bedienkomfort
- [x] Alte `Main Camera` deaktiviert (ggf. ganz löschen)
- [x] Tunnel-Collider (Boden + Wände) aktiviert
- [x] Echte Fahrzeugmodelle mit Unfallschäden (Deform)
- [x] Charaktermodelle für alle fünf Patienten
- [x] Patienten um PKW und Bus verteilt (P05 liegt jetzt unter dem Auto), Fahrzeug-Collider, Augenhöhe 1,67 m
- [ ] P01 ist mit Skalierung 1,19 ca. 1,94 m groß – ggf. auf ~1,10 (≈ 1,80 m) reduzieren
- [x] Felgen am PKW geprüft: in der Szene sitzen alle vier Räder korrekt (nur der Original-Import war versetzt)
- [ ] Repo-Hygiene: `patients/` im Root (ZIP + FBX-Duplikate, 19 MB), `.DS_Store`-Dateien, `.vscode/`;
      Fahrzeugmodelle nach `Assets/MciTriage/Art/` verschieben (in Unity!)
- [x] Grafisches Ergebnis-Dashboard (Debriefing)
- [ ] Patientenwerte fachlich prüfen / mit Quelle belegen
- [x] Teilnehmer-ID vor Start eingeben (für die Evaluation)
- [x] NASA-TLX- und Usability-Fragebogen (`Docs/UserTest/`, auf Papier oder als Online-Formular)
- [x] Sound (SLR-04)
- [ ] Patientenstimmen selbst einsprechen (aktuell Platzhalter aus der Sprachausgabe)
- [ ] Nutzertest durchführen und im Report auswerten
- [x] XR Interaction Simulator zum Testen ohne Brille
- [ ] `.gitattributes` für Unity (verhindert Phantom-Änderungen durch Zeilenenden LF/CRLF)
- [ ] Aufräumen: `quick-tunnel.zip` und `quick-tunnel/` im Root sind Duplikate von `Assets/Tunnel/`
