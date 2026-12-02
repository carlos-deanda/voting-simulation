using System;

// Estructura del archivo eventos.json que genera Ih-Simulation_Core.py.
// JsonUtility necesita clases [Serializable] con campos publicos.

[Serializable]
public class EventoSimulacion
{
    public float t;               // minuto de la jornada (continuo: llegadas Poisson)
    public string accion;         // llega_forma, inicia_verificacion, robo, ...
    public int votante;           // id del votante (-1 si no aplica)
    public int recurso;           // verificador / mampara (0, 1, 2) o -1
    public int extra;             // dato adicional (votos perdidos, boletas en urna)
    public bool preferente;       // si el votante tiene derecho a pase preferente
    public int[] filaVerificacion; // ids en la fila de verificacion, en orden
    public int[] filaMampara;      // ids en la fila de mamparas, en orden
    public int[] filaUrna;         // ids esperando urna (solo durante el robo)
}

[Serializable]
public class ResumenSimulacion
{
    public string[] partidos;
    public int[] votos;
    public int totalVotantes;
    public int finalizaron;
    public int abandonaron;
    public int votosRobados;
    public float promedio;
}

[Serializable]
public class ArchivoSimulacion
{
    public EventoSimulacion[] eventos;
    public ResumenSimulacion resumen;
}
