# MCI Triage – Logikschicht

```
Scripts/Core      MciTriage.Core      reines C#, keine Unity-Abhängigkeit (noEngineReferences)
  Model/          PatientFindings, PatientDefinition (+ zeitgesteuerte Zustandsänderungen), Enums
  Triage/         StartTriageEngine – deterministische START-Referenzklassifikation inkl. Entscheidungspfad
  Logging/        EventLog – zentrales Event-Log, CSV-Export
  Scenario/       ScenarioDefinition, ScenarioSession (Timer, Aktionen, Logging), IClock
  Evaluation/     TriageEvaluator → SessionReport (Accuracy, Unter-/Übertriage, Zeit, Protokolltreue)
Scripts/Runtime   MciTriage.Runtime   Unity-Anbindung
                  PatientData / ScenarioData (ScriptableObjects), ScenarioController (MonoBehaviour)
Data/             Beispielszenario „Busunfall im Tunnel“ mit 5 Patienten
Tests/EditMode    NUnit-Tests (Window > General > Test Runner > EditMode)
```

## Datenfluss

UI/VR-Interaktion → `ScenarioController` → `ScenarioSession` → `EventLog`
→ bei Szenarioende `TriageEvaluator.Evaluate(scenario, log)` → `SessionReport`.

Die Auswertung arbeitet ausschließlich auf dem Event-Log. Gespeicherte Logs lassen sich
deshalb später neu auswerten, auch wenn sich Bewertungsregeln ändern.

## Benutzung in der Szene

1. Leeres GameObject anlegen, `ScenarioController` hinzufügen, `TunnelBusCrash` als Scenario zuweisen.
2. Interaktionsskripte rufen nur `ApproachPatient`, `Assess`, `PerformIntervention`,
   `AssignTriage` und `FinishScenario` am Controller auf.
3. Am Ende landen `*_events.csv` und `*_report.txt` in
   `Application.persistentDataPath/MciTriageLogs` (Windows: `%USERPROFILE%\AppData\LocalLow\<Company>\<Product>\`).

## Platzhalter-Szene

Menü **MCI Triage → Build Placeholder Incident** baut in der offenen Szene das Objekt `MCI_Incident`:
ScenarioController, Einsatz-Tafel (Briefing, START/FINISH, Timer, Report) und die 5 Patienten mit
`PatientAvatar` (Kapsel bzw. Charaktermodell, falls vorhanden). Erneutes Ausführen fragt nach und baut alles neu –
**außer der Gruppe `Vehicles`** (Bus- und PKW-Modelle inkl. Deformation), die erhalten bleibt.

Menü **MCI Triage → Apply Crash Deformation** (`Scripts/Editor/CrashDeformationBuilder.cs`) erzeugt die
Unfallschäden an Bus und PKW mit dem Deform-Package (Details in der Haupt-README).

- `PatientAvatar` überträgt die Befunde auf die Darstellung (stehen/liegen, Atembewegung, Hautfarbe,
  Triage-Karte). Für echte Figuren wird nur `ApplyVisuals` auf Animator-Parameter umgestellt.
- `PatientPanel` ist das Untersuchungsmenü (öffnet per „Examine“-Button oder Grip auf die Kapsel).
- UI wird zur Laufzeit per Code erzeugt (`UiKit`), daher im Editor erst im Play-Mode sichtbar.
- PlayMode-Smoke-Test (`Tests/PlayMode`) startet die MainScene und spielt einen Kurzdurchlauf über die Buttons.

## Bewertungsregeln (Kurzfassung)

- Referenz = START-Kategorie **zum Zeitpunkt der letzten Zuweisung** (Patienten können sich verschlechtern).
- Dringlichkeit: Rot > Gelb > Grün > Schwarz. Zugewiesen weniger dringlich = Untertriage, dringlicher = Übertriage.
- Accuracy = korrekt / alle Patienten; Unter-/Übertriage-Rate = Anteil an triagierten Patienten.
- Protokolltreue: Alle Schritte des START-Referenzpfads wurden vor dem Taggen geprüft
  (Perfusion zählt per Radialispuls *oder* Rekapillarisierungszeit).

## Kommunikation (Funkmeldung, Prototyp)

- Testszene: `Assets/Scenes/CommunicationScene.unity` (Desktop-Canvas, noch nicht in der MainScene / nicht in VR).
- `CommunicationScorer` bewertet eine getippte Meldung deterministisch mit 0–10 Punkten:
  Patienten-ID (2), Triage-Kategorie (2), bis zu 2 Befunde (je 1), Anforderung (2), Kürze (2 bei ≤ 15 Wörtern, 1 bei ≤ 30).
  Ein Wort (≥ 3 Buchstaben), das 3× oder öfter vorkommt, gilt als Gaming → 0 Punkte.
- Stichwörter zählen nur als ganze Wörter („red“ trifft nicht „required“); überlappende Stichwörter
  werden einmal gezählt, längstes zuerst („not breathing“ = ein Befund). Listen sind im Inspector editierbar.
- `CommunicationUI` verbindet Eingabefeld, Senden-Button und Feedback-Text. `scoreText` ist optional;
  ohne eigenes Feld steht die Punktzahl über dem Feedback.
- Ergebnis wird bisher nur per `Debug.Log` ausgegeben, noch nicht im `EventLog`/`TriageEvaluator`.
- Tests: `Tests/EditMode/CommunicationScorerTests.cs`.

## Voice communication (test scene, not in the MainScene yet)

- Setup: download the Whisper model (`Assets/StreamingAssets/Whisper/README.md`), install [Ollama](https://ollama.com)
  and run `ollama pull llama3.2:3b`. Without Ollama the offline rules answer; without the Whisper model nothing works.
- Try it: open `Assets/Scenes/VoiceTestScene.unity`, press Play, choose a patient, hold SPACE and speak English.
- `VoiceConversation` records and recognizes speech, `VoiceUnderstanding` extracts facts, `VoiceReportScorer` gives 0-10 points.
  Unclear speech is answered with "Please repeat that."; missing information never is.
- Log: one JSON line per utterance in `<persistentDataPath>/MciTriageLogs/*_voice.jsonl` (text only, no audio).
- `please_repeat.wav` is a placeholder made with the macOS voice "Samantha"; replace it with an own recording.
