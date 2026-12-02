"""Nucleo de simulacion electoral basado en eventos con heapq.

Ampliaciones del RETO:
1. Una nueva decision/accion: solicitar prioridad en la fila de verificacion.
2. Etapa de deposito en la urna.
3. Votacion por seis partidos, con posibilidad de voto nulo (3%).
4. Un evento externo: robo de urna, seguido de su reposicion.

Las unidades de tiempo de la simulacion son minutos.
"""

import heapq
import json
import os
import random
from collections import Counter, deque

N = 20
SEMILLA = 1
random.seed(SEMILLA)

# ---------------------------------------------------------------------------
# PROCESO DE LLEGADAS: PROCESO DE POISSON
# Las llegadas son independientes entre si y no tienen memoria (que alguien
# acabe de llegar no cambia cuando llega el siguiente). Bajo esos supuestos,
# el numero de llegadas en un intervalo de duracion dt sigue
#     P(K = k) = (lambda*dt)^k * e^(-lambda*dt) / k!      (Poisson)
# y el tiempo entre dos llegadas consecutivas sigue
#     f(x) = lambda * e^(-lambda*x),  x >= 0              (Exponencial)
# con media 1/lambda. Por eso las llegadas se generan con expovariate.
# ---------------------------------------------------------------------------
LAMBDA_LLEGADAS = 1 / 1.5  # votantes por minuto (1 llegada cada 1.5 min en promedio)

PARTIDOS = ["PAN", "PRI", "PVEM", "PT", "MC", "MORENA"]

# Recursos: True significa disponible.
verificadores = [True] * 3
mamparas = [True] * 2
urna_disponible = True

fila_verificacion = deque()
fila_mampara = deque()
fila_urna = deque()  # Espera temporalmente durante el robo.

votos_en_urna = []
votos_robados = 0
votos_depositados = 0
preferencias_solicitadas = 0

eventos = []
contador = 0

# ---------------------------------------------------------------------------
# BITACORA PARA UNITY
# Cada accion relevante se guarda con el estado de las filas en ese momento.
# Unity lee el archivo y reproduce la jornada. No cambia la logica.
# ---------------------------------------------------------------------------
bitacora = []
RUTA_SALIDA = os.path.join(
    os.path.dirname(os.path.abspath(__file__)),
    "..", "Assets", "StreamingAssets", "eventos.json"
)


def registrar(t, accion, votante=None, recurso=-1, extra=0):
    bitacora.append({
        "t": t,
        "accion": accion,
        "votante": votante.id if votante else -1,
        "recurso": recurso,
        "extra": extra,
        "preferente": bool(votante.preferente) if votante else False,
        "filaVerificacion": [v.id for v in fila_verificacion],
        "filaMampara": [v.id for v in fila_mampara],
        "filaUrna": [v.id for v in fila_urna],
    })


class Votante:
    def __init__(self, numero):
        self.id = numero
        self.estado = "En camino"
        self.llegada = None
        self.salida = None
        self.voto = None
        # Se asigna una condicion de atencion preferente al crear el agente.
        self.preferente = random.random() < 0.20

    # Decision original: formarse o abandonar en funcion de la fila.
    def decidir_formarse(self, personas_en_fila):
        if personas_en_fila < round(N * 0.20):
            probabilidad = 0.10
        elif personas_en_fila < round(N * 0.40):
            probabilidad = 0.40
        else:
            probabilidad = 0.80
        return "Abandonar" if random.random() < probabilidad else "Formarse"

    # UNICA decision nueva del agente: solicitar pase preferente.
    def decidir_pedir_preferencia(self, personas_en_fila):
        if self.preferente and personas_en_fila > 0:
            return "Pedir preferencia"
        return "Formarse normal"

    # Mecanismo de votacion: un 3% de probabilidad de voto nulo.
    def decidir_voto(self):
        if random.random() < 0.03:
            return "Nulo"
        return random.choice(PARTIDOS)


def nuevo_evento(tiempo, tipo, votante=None, recurso=-1):
    global contador
    contador += 1
    # Las llegadas son tiempos continuos; se redondea a centesimas de minuto
    # para evitar ruido de punto flotante en la bitacora.
    tiempo = round(tiempo, 2)
    # El contador resuelve empates de tiempo sin comparar objetos Votante.
    heapq.heappush(eventos, (tiempo, contador, tipo, votante, recurso))


def llegada_votante(votante, t):
    global preferencias_solicitadas
    votante.llegada = t
    personas_en_fila = len(fila_verificacion)

    if votante.decidir_formarse(personas_en_fila) == "Abandonar":
        votante.estado = "Abandonó"
        votante.salida = t
        print(f"{t:7.2f} | Votante {votante.id:02d} abandona la casilla")
        registrar(t, "abandona", votante)
        return

    votante.estado = "Esperando verificación"
    if votante.decidir_pedir_preferencia(personas_en_fila) == "Pedir preferencia":
        preferencias_solicitadas += 1
        # Prioridad frente a la fila normal, pero sin rebasar a otros
        # votantes preferentes que ya estaban esperando.
        posicion = next(
            (i for i, esperando in enumerate(fila_verificacion)
             if not esperando.preferente),
            len(fila_verificacion),
        )
        fila_verificacion.insert(posicion, votante)
        print(f"{t:7.2f} | Votante {votante.id:02d} solicita pase preferente")
        registrar(t, "llega_preferente", votante)
    else:
        fila_verificacion.append(votante)
        print(f"{t:7.2f} | Votante {votante.id:02d} se forma")
        registrar(t, "llega_forma", votante)

    verificar(t)


def verificar(t):
    for i, libre in enumerate(verificadores):
        if libre and fila_verificacion:
            votante = fila_verificacion.popleft()
            verificadores[i] = False
            votante.estado = "Verificando"
            duracion = random.randint(2, 7)
            nuevo_evento(t + duracion, "Verificar", votante, i)
            print(f"{t:7.2f} | Votante {votante.id:02d} inicia verificación {i + 1}")
            registrar(t, "inicia_verificacion", votante, i)


def mampara(t):
    for i, libre in enumerate(mamparas):
        if libre and fila_mampara:
            votante = fila_mampara.popleft()
            mamparas[i] = False
            votante.estado = "En mampara"
            votante.voto = votante.decidir_voto()
            duracion = random.randint(3, 9)
            nuevo_evento(t + duracion, "Mampara", votante, i)
            print(f"{t:7.2f} | Votante {votante.id:02d} inicia mampara {i + 1}")
            registrar(t, "inicia_mampara", votante, i)


def depositar(votante, t):
    global votos_depositados
    if not urna_disponible:
        votante.estado = "Esperando urna"
        fila_urna.append(votante)
        print(f"{t:7.2f} | Votante {votante.id:02d} espera reposición de urna")
        registrar(t, "espera_urna", votante)
        return

    votos_en_urna.append(votante.voto)
    votos_depositados += 1
    print(f"{t:7.2f} | Votante {votante.id:02d} deposita su boleta")
    registrar(t, "deposita", votante, extra=len(votos_en_urna))
    salir(votante, t)


def robo_urna(t):
    global urna_disponible, votos_robados
    urna_disponible = False
    perdidos = len(votos_en_urna)
    votos_robados += perdidos
    votos_en_urna.clear()
    print(f"{t:7.2f} | ROBO DE URNA: {perdidos} votos perdidos")
    registrar(t, "robo", extra=perdidos)
    nuevo_evento(t + random.randint(5, 10), "Urna repuesta")


def reponer_urna(t):
    global urna_disponible
    urna_disponible = True
    print(f"{t:7.2f} | Funcionarios reponen la urna")
    registrar(t, "urna_repuesta")
    while fila_urna:
        depositar(fila_urna.popleft(), t)


def salir(votante, t):
    votante.estado = "Finalizado"
    votante.salida = t
    print(f"{t:7.2f} | Votante {votante.id:02d} sale de la casilla")
    registrar(t, "sale", votante)


# Llegadas segun un proceso de Poisson: tiempos entre llegadas ~ Exponencial(lambda).
votantes = [Votante(i + 1) for i in range(N)]
tiempo_llegada = 0.0
entre_llegadas = []
for votante in votantes:
    delta = random.expovariate(LAMBDA_LLEGADAS)
    entre_llegadas.append(delta)
    tiempo_llegada += delta
    nuevo_evento(tiempo_llegada, "Llegada", votante)

# UNICO evento externo. La reposicion es consecuencia del robo.
nuevo_evento(random.uniform(15, tiempo_llegada + 10), "Robo")

# El reloj avanza al siguiente evento de heapq, sin iterar minuto por minuto.
while eventos:
    t, _, tipo, votante, recurso = heapq.heappop(eventos)

    # En el RETO final estos cambios de estado se podran enviar a Unity.
    if tipo == "Llegada":
        llegada_votante(votante, t)
    elif tipo == "Verificar":
        verificadores[recurso] = True
        votante.estado = "Esperando mampara"
        fila_mampara.append(votante)
        registrar(t, "fin_verificacion", votante, recurso)
        verificar(t)
        mampara(t)
    elif tipo == "Mampara":
        mamparas[recurso] = True
        votante.estado = "Caminando a la urna"
        nuevo_evento(t + 1, "Urna", votante)
        registrar(t, "camina_urna", votante, recurso)
        mampara(t)
    elif tipo == "Urna":
        depositar(votante, t)
    elif tipo == "Robo":
        robo_urna(t)
    elif tipo == "Urna repuesta":
        reponer_urna(t)
    else:
        raise ValueError(f"Tipo de evento no reconocido: {tipo}")

# Resultados: los que abandonan no alteran el tiempo medio de votacion.
finalizados = [v for v in votantes if v.estado == "Finalizado"]
abandonaron = [v for v in votantes if v.estado == "Abandonó"]
promedio = (
    sum(v.salida - v.llegada for v in finalizados) / len(finalizados)
    if finalizados else 0
)

print("\nRESULTADOS")
for votante in votantes:
    duracion = votante.salida - votante.llegada
    print(f"Votante {votante.id:02d}: {duracion:.2f} minutos ({votante.estado})")

print(f"\nVotantes totales: {N}")
print(f"Finalizaron: {len(finalizados)}")
print(f"Abandonaron: {len(abandonaron)}")
print(f"Participación: {len(finalizados) / N * 100:.1f}%")
print(f"Solicitudes de pase preferente: {preferencias_solicitadas}")
print(f"Tiempo promedio de quienes votaron: {promedio:.2f} minutos")
print(f"Tiempo medio entre llegadas: {sum(entre_llegadas) / N:.2f} min "
      f"(teorico 1/lambda = {1 / LAMBDA_LLEGADAS:.2f} min)")

print("\nESCRUTINIO")
conteo = Counter(votos_en_urna)
for opcion in PARTIDOS + ["Nulo"]:
    print(f"{opcion:7}: {conteo[opcion]}")

print(f"\nVotos actualmente en urna: {len(votos_en_urna)}")
print(f"Votos perdidos por robo: {votos_robados}")
print(f"Total de boletas depositadas: {votos_depositados}")

# Comprobaciones de consistencia del estado final.
assert len(finalizados) + len(abandonaron) == N
assert votos_depositados == len(finalizados)
assert votos_depositados == len(votos_en_urna) + votos_robados
assert sum(conteo.values()) == len(votos_en_urna)
assert all(verificadores) and all(mamparas)
assert urna_disponible and not fila_verificacion and not fila_mampara and not fila_urna
print("\nValidación final: OK")

# Exportar la bitacora y el resumen para Unity.
resumen = {
    "partidos": PARTIDOS + ["Nulo"],
    "votos": [conteo[opcion] for opcion in PARTIDOS + ["Nulo"]],
    "totalVotantes": N,
    "finalizaron": len(finalizados),
    "abandonaron": len(abandonaron),
    "votosRobados": votos_robados,
    "promedio": round(promedio, 2),
}
os.makedirs(os.path.dirname(RUTA_SALIDA), exist_ok=True)
with open(RUTA_SALIDA, "w", encoding="utf-8") as archivo:
    json.dump({"eventos": bitacora, "resumen": resumen}, archivo, indent=1)
print(f"Bitacora exportada: {len(bitacora)} acciones -> {os.path.normpath(RUTA_SALIDA)}")
