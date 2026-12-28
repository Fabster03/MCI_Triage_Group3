# User Test Protocol – MCI Triage Trainer

Draft for the team. Adjust numbers and wording before the test day.

## 1. Assumption under test

The course asks us to evaluate at least one important technical or user assumption.
Our main assumption:

> **A trainee who knows the START algorithm can apply it correctly in the VR trainer
> within the time limit, without the interface getting in the way.**

We split it into three measurable hypotheses:

| ID | Hypothesis | Measure | Target |
|---|---|---|---|
| H1 | Trainees triage correctly in VR | `accuracy` in `sessions_summary.csv` (test run) | mean ≥ 80 %, no critical under-triage in ≥ 80 % of participants |
| H2 | The interface is usable | System Usability Scale (SUS) | mean SUS ≥ 68 (above average) |
| H3 | The interface does not add much workload | NASA-TLX (raw), mean of 6 scales | mean ≤ 50 / 100 |

Also reported (not tested): duration, mean decision time per patient, protocol adherence,
unnecessary assessments, triage order, and the open-question answers.

## 2. Participants

- 5–8 people, e.g. fellow students. Prefer people with a medical or first-aid background.
- Before the test, everyone gets the same 1-page START summary (2 min to read), so the test measures
  the trainer and not prior knowledge.
- Participation is voluntary, and they can stop at any time (especially if they feel motion sick).
- No names in the data: only the participant ID (T01, T02, …). The name–ID list stays on paper.

## 3. Setup (before the first participant)

1. Open the project and `Assets/Scenes/MainScene.unity`.
2. Delete or rename the old log folder, so the summary only contains study runs:
   `%USERPROFILE%\AppData\LocalLow\DefaultCompany\MCITriage_Group3\MciTriageLogs\`
   (the automated tests also write runs there).
3. Press Play. On the board, set **Participant** to `T01` with `−` / `+`.
4. Headset: Meta Quest via Link. Without headset: XR Interaction Simulator (see README).
5. Check the sound (headphones or headset speakers): tunnel ambience, patients calling.
6. Have ready: printed questionnaires (or the online form), START summary, consent sheet, timer.

## 4. Procedure (about 20 minutes per participant)

| Step | Time | What happens |
|---|---|---|
| 1 | 2 min | Welcome, consent, explain that we test the trainer, not the person. |
| 2 | 2 min | Read the START summary. |
| 3 | 4 min | **Practice run:** on the board switch to `PRACTICE run`, press START. The experimenter explains movement, rays, the examination menu and tagging. Stop with FINISH when the participant is comfortable. |
| 4 | 1 min | Switch back to `TEST run`. Check that the ID is still correct. Press RESTART. |
| 5 | max 5 min | **Test run:** the participant triages alone. No help, no hints. The experimenter only notes observations (see sheet below). |
| 6 | 1 min | Show the results on the board (debriefing). |
| 7 | 5 min | Questionnaire: demographics, SUS, NASA-TLX, open questions (`Questionnaire.md`). |
| 8 | 1 min | Thank you. After a test run the board suggests the next ID automatically. |

## 5. Data

| Source | File | Content |
|---|---|---|
| Trainer | `MciTriageLogs/sessions_summary.csv` | one row per run: accuracy, under/over-triage, critical under-triage, times, adherence … |
| Trainer | `MciTriageLogs/<time>_<scenario>_<ID>_<run>_events.csv` | every action with time stamp |
| Trainer | `…_report.txt` | the same summary that is shown on the board |
| Questionnaire | paper or online form | SUS, NASA-TLX, open answers, per participant ID |
| Experimenter | observation sheet | problems, questions, motion sickness, comments |

Analysis: only `run_type = test` rows. Report mean, SD, min and max per measure (n is small, so no
significance tests). SUS score: odd items `score − 1`, even items `5 − score`, sum × 2.5.
NASA-TLX raw: mean of the six scales (0–100).

## 6. Observation sheet (one per participant)

| | |
|---|---|
| Participant ID | |
| Date / time | |
| Device | Quest / Simulator |
| Practice run duration | |
| Needed help with (test run) | |
| Interaction problems (rays, buttons, walking) | |
| Motion sickness (none / mild / stopped) | |
| Comments | |

## 7. Risks and ethics

- Cybersickness: seated or standing in a clear area, stop immediately on request.
- The scene shows injured people (blood, open fracture). Mention this before the start.
- The data is pseudonymous (ID only) and is used for this course project only.
