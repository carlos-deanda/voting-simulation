# INE Project: Polling Station Simulation (Multi-Agent Systems)

## What this is

A multi-agent simulation of one Mexican polling station (casilla) during election day, from 8:00 to 18:00, then closing, counting, the official tally sheet (acta) and sending results to PREP. Course: *Modelación de sistemas multiagentes con gráficas computacionales* (Tec de Monterrey, Sem 5). The challenge comes from INEGI Aguascalientes.

**Python decides what happens; Unity only shows it.** Python runs the simulation and writes an event log; Unity replays that log as 3D animation. Unity never makes decisions.

Read `PLAN.md` before doing anything. It splits the work across 5 people, holds the contracts between parts, and is where every task gets ticked off.

## What the brief requires (graded)

| Requirement | Where it is covered |
|---|---|
| At least 2 agent types, each with states, decision rules and actions | Votante (Person 2) + Presidente, Secretario, Escrutador (Person 3) |
| Agents perceive their environment, communicate, and decide on their own | Queues and booths are perceived; officials and voters exchange messages (Person 3) |
| At least 4 random events, using justified distributions (not everything Normal) | Party choice, leaving the queue, invalid ID, fainting (Persons 1 and 2) |
| At least 1 extraordinary external event that agents adapt to | Earthquake alert; ballot-box theft as a second (Person 3) |
| Real INE polling-station data | Person 1 → `Simulacion/parametros.py` |
| Indicators and charts: waiting times, queue lengths, voters served, stage durations, votes by party, gender and age, turnout | Charts and presentation (Santiago) |
| Extra credit: one citizen at home on a second computer, consistent with the main simulation | Person 5 |

## Architecture

```
Simulacion/parametros.py ──▶ Simulacion/modelo_mesa.py ──writes──▶ Assets/StreamingAssets/eventos.json ──▶ Unity (DirectorSimulacion.cs)
   (INE data, distributions)   (Mesa model: agents, queues)  └─writes──▶ resultados/metricas.csv ──▶ analisis/graficas.ipynb

Casa/ciudadano.py (second computer) ──POST /llegada──▶ Flask server inside the main simulation
```

- **Mesa model**, one step = one simulated minute. Arrivals per step are drawn from Poisson(λ(t)), where λ depends on the hour (peak times).
- `Simulacion/Ih-Simulation_Core.py` is the **old** heapq version. Leave it working until the Mesa model replaces it, then the team decides whether to delete it.

## Files and owners

Each person owns their files. To change someone else's file, ask them first.

| Path | Owner |
|---|---|
| `Simulacion/parametros.py`, `analisis/encuesta_salida.ipynb` | Person 1 |
| `Simulacion/modelo_mesa.py`, `Simulacion/agentes/votante.py`, `Simulacion/servidor.py` | Person 2 |
| `Simulacion/agentes/funcionarios.py`, `Simulacion/eventos_externos.py` | Person 3 |
| `Assets/Scripts/*.cs`, `Assets/StreamingAssets/eventos_mock.json` | Person 4 |
| `Casa/` | Person 5 |
| `analisis/graficas.ipynb`, the slides | Santiago |
| `PLAN.md` "Contracts" section | Everyone: change it only after the team agrees |

## Contracts (stop and ask before changing them)

Four pieces connect one person's work to another's. They're defined in `PLAN.md` → "Contracts":

1. The actions in `eventos.json` (Persons 2 and 3 write it, Person 4 reads it)
2. The columns of `resultados/metricas.csv` (Person 2 writes it, Santiago reads it)
3. The names in `parametros.py` (Person 1 writes it, Persons 2 and 3 read it)
4. The body of `POST /llegada` (Person 5 sends it, Person 2 receives it)

If your task needs a contract changed, **stop**. Say what change and why. The team agrees, someone updates `PLAN.md`, and only then does anyone change code. Adding a new optional field is fine without asking, as long as you note it in `PLAN.md`.

## How to work

1. Find your section in `PLAN.md`. Work only on your tasks unless asked.
2. Before building, say in a few sentences what you'll do and why. Then build.
3. Tick off each box (`- [ ]` → `- [x]`) in `PLAN.md` once it's finished **and** checked. If a task turns out wrong or bigger, edit the plan too, not just the code.
4. If something you need from another person isn't ready, work against the mock or placeholder listed in your section. Don't wait.
5. At the end of a session, update the "Status" table at the top of `PLAN.md`.

## Rules

- **Language:** code identifiers, comments and on-screen text in Spanish, matching the existing code (`Votante`, `fila_verificacion`, `decidir_voto`). These docs and commit messages can be in English.
- **Reproducible:** every random draw goes through the model's seeded generator (`self.random` in Mesa, or `numpy.random.default_rng(semilla)`). Never call the global `random` directly in new code. The same seed must give the same day.
- **Justify distributions:** each random process has a comment stating its distribution, its parameters and a one-line reason. Person 1's table in `PLAN.md` is the source.
- **Time:** minutes from opening (0 = 8:00, 600 = 18:00). Floats are allowed; round event times to 2 decimals in the log.
- **Consistency checks:** keep `assert` checks at the end of a run (everyone who arrived either voted or left; votes deposited = votes in the box + votes stolen; every queue is empty at closing). A run that breaks one is a bug.
- **Unity only replays.** No simulation logic in C#. If Unity needs to know something, Python adds it to `eventos.json`.
- **Commits:** one branch per person (`p2/votante`, `p4/unity-sismo`, ...), conventional messages (`feat:`, `fix:`, `docs:`). Merge to `main` only when your part runs end to end.

## Commands

```bash
# Old version (works today)
python3 Simulacion/Ih-Simulation_Core.py

# Mesa version (once it exists)
python3 -m venv .venv && source .venv/bin/activate
pip install -r requirements.txt          # mesa, numpy, pandas, matplotlib, flask
python3 Simulacion/modelo_mesa.py --semilla 1 --sismo   # writes eventos.json and metricas.csv
```

Unity: open `Assets/Scenes/SampleScene.unity` and press Play. `DirectorSimulacion` creates itself and reads `Assets/StreamingAssets/eventos.json`.

## Presentation

The template has 10 slides (`Estructura presentacion`): title with a team photo, objective, polling-station background (INE data), agent modelling (state diagram, attributes table, decision rules), results and charts, demo, conclusions, and the thank-you to INEGI Aguascalientes. Each person presents their own part; see `PLAN.md`.
