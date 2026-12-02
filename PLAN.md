# Plan: INE Polling Station Simulation

How the work is split, in what order, and what "done" means. Rules for working live in `AGENTS.md`.

**How to use this file:** find your section, tick a box (`- [ ]` → `- [x]`) when the task is finished and checked, and update your row in "Status" at the end of each session. Write your name next to your person number.

## Status

| Who | Part | Status | Blocked by |
|---|---|---|---|
| Person 1: ________ | INE data and statistics | not started | none |
| Person 2: ________ | Mesa core and the Voter agent | not started | none (placeholder values until Person 1 is done) |
| Person 3: ________ | Officials and external events | not started | Person 2's model skeleton (2.1) |
| Person 4: ________ | Unity visualization | not started | none (mock file) |
| Person 5: ________ | Extra credit: citizen at home | not started | none (fake server) |
| Santiago (extra) | Charts and presentation | not started | none (fake CSV) |
| Everyone | Contracts agreed | proposed | none |

## Stages

| Stage | Goal | Done when |
|---|---|---|
| **1** | Contracts agreed and everyone unblocked | All 4 contracts ticked. Every person has something running on a mock or placeholder. |
| **2** | The full day runs in Mesa | `modelo_mesa.py --sismo` runs 8:00 → PREP with real INE parameters, all `assert` checks pass, and Unity replays it. |
| **3** | Analysis, polish and rehearsal | Charts and the many-seed comparison done, slides finished, demo rehearsed (two laptops if the extra credit is in). |

---

## Contracts

These are **proposals**. Discuss them as a team, adjust, then tick "Agreed". After that, change them only with the team's OK (see `AGENTS.md`).

### C1. `eventos.json` (Persons 2 and 3 write it → Person 4 reads it)

Same shape as today, so Unity keeps working: `{ "eventos": [...], "resumen": {...} }`. Each event:

| Field | Type | Meaning |
|---|---|---|
| `t` | float | minute from opening (0 = 8:00) |
| `accion` | string | one of the actions below |
| `votante` | int | voter id, -1 if none |
| `agente` | string | **new:** `"presidente"`, `"secretario"`, `"escrutador_1"`, ... or `""` |
| `recurso` | int | verifier or booth index, -1 if none |
| `extra` | int | extra number (votes lost, ballots in the box, ...) |
| `preferente` | bool | voter has the priority pass |
| `filaVerificacion`, `filaMampara`, `filaUrna` | int[] | ids in each queue, in order, at that moment |

Actions. ✅ = already exists in Unity, 🆕 = new:

- Voter: ✅ `llega_forma`, ✅ `llega_preferente`, ✅ `abandona`, ✅ `inicia_verificacion`, ✅ `fin_verificacion`, ✅ `inicia_mampara`, ✅ `camina_urna`, ✅ `espera_urna`, ✅ `deposita`, ✅ `sale`, 🆕 `credencial_rechazada`, 🆕 `pierde_paciencia`, 🆕 `desmayo`, 🆕 `atendido_desmayo`, 🆕 `evacua`, 🆕 `regresa`, 🆕 `no_regresa`, 🆕 `llegada_remota` (the Person 5 citizen)
- Officials and polling station: ✅ `robo`, ✅ `urna_repuesta`, 🆕 `alerta_sismica`, 🆕 `casilla_suspendida`, 🆕 `casilla_reanudada`, 🆕 `cierre_casilla`, 🆕 `inicia_escrutinio`, 🆕 `fin_escrutinio`, 🆕 `acta_llenada`, 🆕 `envio_prep`
- `resumen` adds 🆕 `listaNominal`, `participacion`, `duracionEtapas` (`{"votacion":…, "escrutinio":…, "acta":…, "prep":…}`), and `sismo` (bool).

- [ ] Agreed (date: ______)

### C2. `resultados/metricas.csv` (Person 2 writes it → Santiago reads it)

One row per voter per run: `semilla, escenario (normal|sismo), votante_id, genero, edad, preferente, llegada, inicio_verificacion, fin_verificacion, inicio_mampara, salida, espera_total, estado_final (voto|abandona|rechazado|desmayo|no_regresa), partido, evacuado, remoto`

Plus `resultados/filas.csv`, one row per minute: `semilla, escenario, t, fila_verificacion, fila_mampara, fila_urna, mamparas_ocupadas, llegadas_minuto`

- [ ] Agreed (date: ______)

### C3. `Simulacion/parametros.py` (Person 1 writes it → Persons 2 and 3 read it)

| Name | Example | Meaning |
|---|---|---|
| `SECCION`, `TIPO_CASILLA` | `"0123"`, `"B"` | which polling station |
| `LISTA_NOMINAL` | `750` | registered voters |
| `VOTARON_REAL` | `420` | who actually voted (INE) |
| `APERTURA_MIN`, `CIERRE_MIN` | `0`, `600` | 8:00 and 18:00 |
| `LAMBDA_POR_HORA` | list of 10 values | voters per minute for each hour; their total over the day ≈ `VOTARON_REAL` |
| `PROB_PARTIDOS` | `{"MORENA": 0.41, ..., "Nulo": 0.03}` | from the real results; adds up to 1 |
| `PROB_GENERO` | `{"F": 0.52, "M": 0.48}` | from INE's breakdown of registered voters |
| `EDADES` | age groups with probabilities | same |
| `T_VERIFICACION`, `T_MAMPARA`, `PACIENCIA` | `("lognormal", mu, sigma)` style tuples | distribution name and parameters |
| `P_CREDENCIAL_INVALIDA`, `P_DESMAYO_MIN` | `0.02`, `0.0005` | Bernoulli probabilities |
| `N_VERIFICADORES`, `N_MAMPARAS` | `1`, `2` | resources |

- [ ] Agreed (date: ______)

### C4. `POST /llegada` (Person 5 sends it → Person 2's server receives it)

```json
{ "id": "casa-1", "edad": 34, "genero": "F", "preferencia": "MC",
  "hora_salida_casa": 182.5, "tiempo_viaje": 14.2, "hora_llegada": 196.7,
  "motivo": "clima despejado, 1.2 km, tiempo libre" }
```

Answer: `{"ok": true, "t_simulacion": 196.7}`, or `409` if the polling station is closed or suspended. Then the citizen decides what to do next.

- [ ] Agreed (date: ______)

---

## Distributions (Person 1 confirms, everyone uses)

| Process | Distribution | Why | Where |
|---|---|---|---|
| Arrivals per minute | Poisson(λ(t)), time between arrivals Exponential | Arrivals are independent and memoryless; λ changes by hour for peak times | Person 2 |
| ID verification time | Lognormal | Always positive and right-skewed: most are quick, a few take long | Person 2 |
| Time in the booth | Gamma (or Triangular) | Positive, with a minimum, a typical value and a maximum | Person 2 |
| Patience | Exponential | Memoryless giving up | Person 2 |
| Party chosen | Categorical | Real INE results for the station | Person 2 |
| Gender and age | Categorical | INE breakdown of registered voters | Person 2 |
| Invalid ID | Bernoulli | Rare yes/no event | Person 2 |
| Fainting | Bernoulli per minute, higher for 60+ | Rare, more likely for older voters and long waits | Person 2 |
| Earthquake: start and duration | Uniform start time; duration Triangular | One-off event with a bounded duration | Person 3 |
| Returning after evacuation | Bernoulli, depends on time already waited | The voter weighs how much time they've already invested | Person 3 |
| Counting time | Normal per ballot (N large → central limit theorem) | A sum of many small independent times | Person 3 |

---

## 👤 Person 1: INE data and statistics

**Presents:** the polling station's background (slide 3) and why each distribution was chosen.

- [ ] 1.1 Pick the polling station (ideally where a teammate votes); write down the state, district, section and type
- [ ] 1.2 From INE: registered voters, number who voted, turnout, votes by party, and the winner; screenshot or save the source pages
- [ ] 1.3 From INE: gender and age breakdown of registered voters for the section (or the closest level that's published)
- [ ] 1.4 Arrivals by hour: find or justify a peak-hour shape (published reports, news, or a stated assumption) → `LAMBDA_POR_HORA`
- [ ] 1.5 Service times: find or justify the parameters (time yourself, published studies, or stated assumptions)
- [ ] 1.6 Write `Simulacion/parametros.py` following contract C3, with a source or reason in a comment on every value
- [ ] 1.7 Confirm or adjust the distributions table above; write the one-line reasons for the slides
- [ ] 1.8 Exit-poll notebook `analisis/encuesta_salida.ipynb`: sample n voters from a run, estimate p̂ for each party, give a 95% confidence interval with the finite-population correction `E = z·√(p̂(1−p̂)/n · (N−n)/(N−1))`, and show the sample size needed for E = 5%
- [ ] 1.9 Compare the simulated results against the real INE results (turnout and votes by party)
- [ ] 1.10 Slides: polling-station background and distributions

## 👤 Person 2: Mesa core and the Voter agent

**Presents:** the architecture, the Voter agent (state diagram, attributes table, decision rules).

Already done in the old heapq version: Poisson arrivals with Exponential gaps between arrivals (λ = 1/1.5).

- [ ] 2.1 Skeleton: `requirements.txt`, `Simulacion/modelo_mesa.py` with `CasillaModel` (one step = 1 min, 0–600), queues, verifiers, booths, ballot box, seeded generator, command-line flags `--semilla` and `--sismo`. **Push this early: Person 3 builds on it.**
- [ ] 2.2 Arrivals: Poisson(λ(t)) per step from `LAMBDA_POR_HORA`, using placeholders until 1.6 is done
- [ ] 2.3 `Votante` agent with the states from slide 4: En espera → En verificación → Esperando mampara → Votando → Voto emitido, plus Retirado and Evacuando
- [ ] 2.4 Attributes from slide 5: id, age, gender, patience, preferred party, valid ID, time waited, state
- [ ] 2.5 Decision rules from slide 6: join or leave based on queue length, give up when time waited > patience, use the priority pass, choose a party (+ null vote)
- [ ] 2.6 Random events: invalid ID (rejected → Retirado), fainting (leaves the queue, the president is told)
- [ ] 2.7 Log every action with `agente` and the queue snapshots (contract C1); write `eventos.json`
- [ ] 2.8 Write `metricas.csv` and `filas.csv` (contract C2); a `--corridas 30` flag runs many seeds, with and without the earthquake
- [ ] 2.9 Keep and extend the end-of-run `assert` checks
- [ ] 2.10 Flask `Simulacion/servidor.py`: `POST /llegada` (contract C4) adds a voter at the current minute (with Person 5)
- [ ] 2.11 Slides: architecture, the voter agent's diagram and tables

## 👤 Person 3: Official agents and external events

**Presents:** the official agents, how the system responds to the earthquake, and closing → PREP.

- [ ] 3.1 `Presidente` agent: opens the station, calls the next voter, decides what to do in an emergency (suspend, evacuate, reopen), and sends results to PREP
- [ ] 3.2 `Secretario` agent: checks voter IDs against the list (works with the verification step), fills in the official tally sheet (acta)
- [ ] 3.3 `Escrutador` agents: count votes by party at closing; time is Normal per ballot
- [ ] 3.4 Messages between agents (a simple inbox on each agent): voter → secretary (shows ID), secretary → president (ID rejected), voter → president (fainting), president → everyone (alert or reopening)
- [ ] 3.5 External event, earthquake: alert at a random time → every agent evacuates → station suspended for a Triangular duration → reopen → each voter decides to return or not
- [ ] 3.6 Move the ballot-box theft into Mesa as a second external event (optional, with a flag)
- [ ] 3.7 Closing at 18:00: anyone already in line still votes, then count → acta → PREP, logging each stage's duration in `resumen.duracionEtapas`
- [ ] 3.8 State tables for each official (states, decision rules, actions), in the same style as slides 4–6
- [ ] 3.9 Slides: officials and the earthquake response

## 👤 Person 4: Unity visualization

**Presents:** the live demo.

- [ ] 4.1 Change `t` to `float` in `DatosSimulacion.cs` (✅ done), and add the `agente` field and the new `resumen` fields (contract C1)
- [ ] 4.2 Hand-write `Assets/StreamingAssets/eventos_mock.json` with a few events of each new action, to build without waiting for Python
- [ ] 4.3 Official figures at their posts: president, secretary, ballot counters
- [ ] 4.4 Animations: rejected ID (red, leaves), losing patience, fainting (falls, gets help), `llegada_remota` (a different color, comes in from outside)
- [ ] 4.5 Earthquake: shaking camera, an alert banner, everyone walks to a safe zone, returns or leaves
- [ ] 4.6 Closing stage: doors close, counting at the table, the tally sheet appears, a "Sent to PREP" banner
- [ ] 4.7 Panel: hour clock (8:00–18:00), queues, voted / left / rejected, current stage, final results with turnout against the registered voters
- [ ] 4.8 Switch to the real `eventos.json` from Person 2 and check the whole day plays without errors
- [ ] 4.9 Record a backup video of the demo in case the live demo fails

## 👤 Person 5: Extra credit, the citizen at home on a second computer

**Presents:** the extra-credit part, live on two laptops.

- [ ] 5.1 `Casa/ciudadano.py`: a separate Mesa (or plain Python) simulation with **one** citizen at home and their surroundings: distance, transport, weather, free time, how badly they want to vote
- [ ] 5.2 Decision rule: weigh these factors into a probability of going, then draw it (state the formula and the reasons in a comment)
- [ ] 5.3 States: En casa → Decidiendo → Viajando → Llegó (or No va). Travel time depends on distance, transport and weather
- [ ] 5.4 Fake server `Casa/servidor_falso.py` that just prints what it receives, to test before Person 2's is ready
- [ ] 5.5 Send `POST /llegada` (contract C4) to the main computer's IP; handle a 409 answer (closed or suspended) with a decision: wait, go home, or try again
- [ ] 5.6 Consistency check: departure time + travel time = arrival time in the main simulation; the log on both computers shows the same times
- [ ] 5.7 Keep the main simulation in time with the clock (1 simulated minute = X real seconds) so the citizen arrives during the live run
- [ ] 5.8 Two-laptop rehearsal on the same Wi-Fi; write the setup steps in `Casa/README.md`
- [ ] 5.9 Slides: the decision model, the consistency check, and what changes in the system when one person's decision changes

## ⭐ Santiago (extra): charts and presentation

- [ ] S.1 `analisis/graficas.ipynb` reading `metricas.csv` and `filas.csv`; start on a fake CSV with the C2 columns
- [ ] S.2 Charts: waiting-time histogram, queue length over the day, arrivals by hour (peak times), votes by party and the winner, voters by gender and age (including 60+), abandonment and rejections, turnout against registered voters, stage durations
- [ ] S.3 Many-seed comparison (30 seeds): normal day against the earthquake day, as box plots with means and confidence intervals
- [ ] S.4 Results slide following the template questions: who won, how many were registered, how many voted, by gender, older adults, how many left, average waiting time
- [ ] S.5 Assemble the full deck following the template (title with a team photo, objective, background, agents, results, demo, conclusions, thank-you to INEGI Aguascalientes)
- [ ] S.6 Conclusions: what the indicators show and how the earthquake changed the day
- [ ] S.7 Rehearse the handover between presenters

---

## Final check before presenting

- [ ] The full day runs from a fresh clone following `AGENTS.md` → Commands
- [ ] Every requirement in `AGENTS.md` → "What the brief requires" has a slide or demo moment
- [ ] The same seed gives the same day (run it twice, compare the totals)
- [ ] The demo works offline, and the backup video is on someone's laptop
