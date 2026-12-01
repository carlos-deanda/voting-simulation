using UnityEngine;

// Mantiene las etiquetas de texto mirando a la camara.
public class MirarCamara : MonoBehaviour
{
    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam != null) transform.rotation = cam.transform.rotation;
    }
}
