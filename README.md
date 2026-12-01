# Simulación de Votación (Python + Unity)

Simulación multiagente de una casilla electoral. **Python decide qué pasa** (simulación de eventos discretos) y **Unity lo reproduce visualmente**.

```
Simulacion/Ih-Simulation_Core.py  ──genera──▶  Assets/StreamingAssets/eventos.json  ──lee──▶  Assets/Scripts/DirectorSimulacion.cs
        (el "cerebro")                          (la bitácora)                                  (el "proyector")
```

## Cómo correrlo

1. **Generar la jornada** (opcional; ya viene un `eventos.json` generado):
   ```bash
   python3 Simulacion/Ih-Simulation_Core.py
   ```
   Imprime la bitácora y los resultados en consola, valida el estado final y escribe `Assets/StreamingAssets/eventos.json`.
2. **Verla en Unity:** abre el proyecto, abre `Assets/Scenes/SampleScene.unity` y dale **Play**. El `DirectorSimulacion` se crea solo.
   - Botones **x1 / x2 / x5**: velocidad (minutos simulados por segundo).
   - **Pausa / Reset**: controlan la reproducción.

Para obtener otra jornada, cambia `N` (número de votantes) o `SEMILLA` en el script de Python y vuelve a correrlo. No hace falta tocar nada en C#.

## Estructura

| Archivo | Rol |
|---|---|
| [`Simulacion/Ih-Simulation_Core.py`](Simulacion/Ih-Simulation_Core.py) | Núcleo: agentes, recursos, filas, eventos (`heapq`), escrutinio y exportación a JSON. |
| [`Assets/StreamingAssets/eventos.json`](Assets/StreamingAssets/eventos.json) | Bitácora de acciones con el estado de las filas, más el resumen final. |
| [`Assets/Scripts/DatosSimulacion.cs`](Assets/Scripts/DatosSimulacion.cs) | Clases `[Serializable]` con la misma estructura que el JSON. |
| [`Assets/Scripts/DirectorSimulacion.cs`](Assets/Scripts/DirectorSimulacion.cs) | Reloj, procesamiento de eventos, escenario, cámara e interfaz. |
| [`Assets/Scripts/VotanteVisual.cs`](Assets/Scripts/VotanteVisual.cs) | El votante en pantalla: sigue una ruta de puntos, no toma decisiones. |
| [`Assets/Scripts/MirarCamara.cs`](Assets/Scripts/MirarCamara.cs) | Billboard: las etiquetas siempre miran a la cámara. |

---

## Presentación: división para 5 personas

Cada persona termina con una frase que pasa la palabra a la siguiente. Aproximadamente 2-3 minutos por persona.

### 👤 Persona 1: Visión general y arquitectura
- El reto: simular una casilla electoral con agentes (votantes).
- **Python es el cerebro** y decide todo; **Unity es el proyector** y solo dibuja. Se comunican con `eventos.json`.
- Ampliaciones del reto:
  1. Pase preferente
  2. Etapa de depósito en la urna
  3. Seis partidos más voto nulo (3%)
  4. Robo de urna
- Ventaja: con `SEMILLA = 1` el resultado se repite y se puede comprobar.

> *"Ahora veamos cómo funciona el motor de simulación en Python."*

### 👤 Persona 2: Motor de eventos discretos y recursos (Python)
- **Simulación de eventos discretos con `heapq`:** el reloj salta al siguiente evento en lugar de avanzar minuto por minuto (`while eventos: heapq.heappop(...)`).
- `nuevo_evento()` usa un `contador` para desempatar eventos del mismo minuto, porque Python no puede comparar dos objetos `Votante`.
- **Recursos:** 3 verificadores, 2 mamparas y 1 urna, guardados como listas de `True`/`False` (libre u ocupado).
- **Filas:** tres `deque` (verificación, mampara y urna).
- **Recorrido:** Llegada → Verificar (2-7 min) → Mampara (3-9 min) → camina 1 min → Urna → Sale.
- Cuando se libera un recurso se llama a `verificar(t)` o `mampara(t)` para atender al siguiente.

> *"Eso es el entorno; ahora, ¿qué decide cada agente?"*

### 👤 Persona 3: El agente votante y las ampliaciones (Python)
- **Clase `Votante`** y sus decisiones:
  - `decidir_formarse`: según el largo de la fila, abandona con 10%, 40% u 80% de probabilidad.
  - `decidir_pedir_preferencia`: el 20% son preferentes. Pasan delante de los normales, pero no de otros preferentes.
  - `decidir_voto`: 3% de voto nulo; si no, elige uno de los 6 partidos.
- **Robo de urna** (evento externo): se pierden los votos que había en la urna, la urna se repone en 5 a 10 minutos y mientras tanto los votantes esperan en `fila_urna`.
- **Validación:** los `assert` del final comprueban que todo cuadre, por ejemplo `depositados = en urna + robados`.

> *"¿Y cómo se entera Unity de todo esto?"*

### 👤 Persona 4: El puente (JSON) y el reloj de Unity
- **`registrar()`** guarda cada acción con `t`, `accion`, `votante` y `recurso`, **más una foto del orden de las tres filas**.
- Al final se exporta `eventos.json` con los `eventos` y el `resumen` del escrutinio.
- **`DatosSimulacion.cs`:** clases `[Serializable]` que replican el JSON, porque `JsonUtility` lo exige.
- **`DirectorSimulacion.cs`:**
  - Se crea solo al darle Play gracias a `[RuntimeInitializeOnLoadMethod]`.
  - `Start()` carga el JSON, construye la casilla con primitivas y acomoda la cámara.
  - **Reloj** en `Update()`: `tiempoSim` avanza y se ejecutan todos los eventos cuyo minuto ya llegó.
  - x1, x2 y x5 cambian `minutosPorSegundo`; Pausa y Reset controlan la reproducción.

> *"Ya sabemos cuándo pasa cada cosa; ahora veamos cómo se ve."*

### 👤 Persona 5: Visualización y resultados (Unity) + demo
- **`Procesar(e)`** traduce cada acción a algo visible:
  - Colores: azul = normal, morado = preferente, verde = ya votó, rojo = abandona.
  - El robo oculta la urna y muestra una alerta.
- **`AcomodarFilas()`** es la idea clave: usa el orden de las filas que manda Python, así que cuando alguien se mete con pase preferente todos se recorren solos.
- **`VotanteVisual.cs`:** títere con una cola de puntos que avanza con `MoveTowards`. Desaparece al llegar a la salida y su velocidad depende de la velocidad de la simulación.
- **`MirarCamara.cs`:** mantiene los textos de frente a la cámara.
- **`OnGUI()`:** panel con hora y contadores. Al terminar muestra el **escrutinio**: votos por partido, ganador, votos robados, participación y tiempo promedio.
- **Demo en vivo:** darle Play, subir a x5 y señalar el pase preferente, el robo de urna y el escrutinio final.

### Pregunta probable
**¿Por qué no hacerlo todo en Unity?** Separar la lógica de la visualización permite probar y validar la simulación sin gráficos (con los `assert`), y el resultado es reproducible.
