using System.Collections.Generic;
using UnityEngine;

public class LlavesJugador : MonoBehaviour
{
    private readonly HashSet<string> llaves = new HashSet<string>();

    public int CantidadLlaves => llaves.Count;

    public bool TieneLlave(string id)
    {
        return !string.IsNullOrWhiteSpace(id) && llaves.Contains(id);
    }

    public bool AgregarLlave(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return false;
        bool agregada = llaves.Add(id);
        if (agregada) Debug.Log("Llave obtenida: " + id);
        return agregada;
    }
}

