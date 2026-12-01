using System.Collections.Generic;
using UnityEngine;

// Representacion visual de un votante. No decide nada:
// solo camina hacia los puntos que le indica el DirectorSimulacion.
public class VotanteVisual : MonoBehaviour
{
    public int id;

    readonly Queue<Vector3> ruta = new Queue<Vector3>();
    bool destruirAlTerminar;
    Renderer cuerpo;

    public void Inicializar(int numero, Color color)
    {
        id = numero;
        cuerpo = GetComponent<Renderer>();
        CambiarColor(color);
    }

    public void CambiarColor(Color color)
    {
        if (cuerpo != null)
        {
            cuerpo.material.SetColor("_BaseColor", color);
            cuerpo.material.color = color;
        }
    }

    // Reemplaza el recorrido actual.
    public void IrA(params Vector3[] puntos)
    {
        ruta.Clear();
        AgregarRuta(puntos);
    }

    // Agrega puntos al final del recorrido actual.
    public void AgregarRuta(params Vector3[] puntos)
    {
        foreach (var p in puntos)
        {
            ruta.Enqueue(new Vector3(p.x, transform.position.y, p.z));
        }
    }

    public void SalirYDesaparecer(params Vector3[] puntos)
    {
        AgregarRuta(puntos);
        destruirAlTerminar = true;
    }

    void Update()
    {
        if (ruta.Count == 0)
        {
            if (destruirAlTerminar)
            {
                DirectorSimulacion.Instancia?.OlvidarVotante(id);
                Destroy(gameObject);
            }
            return;
        }

        float velocidad = DirectorSimulacion.VelocidadActual;
        Vector3 destino = ruta.Peek();
        transform.position = Vector3.MoveTowards(transform.position, destino, velocidad * Time.deltaTime);

        if ((transform.position - destino).sqrMagnitude < 0.0004f)
        {
            ruta.Dequeue();
        }
    }
}
