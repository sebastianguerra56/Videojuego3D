using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SpawnerEnemigo : MonoBehaviour
{
    [Header("Enemigo")]
    [SerializeField] private EsqueletoEnemigo prefabEnemigo;
    [SerializeField] private Transform jugador;

    [Header("Generación")]
    [SerializeField] private Transform[] puntosSpawn;
    [SerializeField] private float intervaloSpawn = 4f;
    [SerializeField] private int maxEnemigosVivos = 5;
    [SerializeField, Min(1)] private int enemigosPorIntervalo = 2;
    [SerializeField] private float distanciaMinimaJugador = 8f;
    [SerializeField, Min(0f)] private float separacionSiRepitePunto = 2f;
    [SerializeField] private bool activarAlInicio = true;

    private readonly HashSet<EsqueletoEnemigo> enemigosGenerados = new HashSet<EsqueletoEnemigo>();
    private Coroutine rutinaSpawn;
    private bool activo;

    public event Action<EsqueletoEnemigo> EnemigoGenerado;

    private void Start()
    {
        if (activarAlInicio) ActivarSpawning();
    }

    public void ActivarSpawning(int limiteTotal = int.MaxValue)
    {
        if (activo || limiteTotal <= 0) return;
        activo = true;

        if (jugador == null)
        {
            GameObject objetoJugador = GameObject.FindGameObjectWithTag("Player");
            if (objetoJugador != null) jugador = objetoJugador.transform;
        }

        rutinaSpawn = StartCoroutine(GenerarEnemigos(limiteTotal));
    }

    public void DesactivarSpawning()
    {
        activo = false;
        if (rutinaSpawn != null)
        {
            StopCoroutine(rutinaSpawn);
            rutinaSpawn = null;
        }
    }

    private IEnumerator GenerarEnemigos(int restantes)
    {
        while (activo && restantes > 0)
        {
            if (prefabEnemigo == null || puntosSpawn == null || puntosSpawn.Length == 0)
            {
                Debug.LogWarning("Asigna el prefab enemigo y al menos un punto de spawn.", this);
                break;
            }

            int espaciosDisponibles = maxEnemigosVivos - ContarEnemigosVivos();
            int cantidadAparecer = Mathf.Min(enemigosPorIntervalo, espaciosDisponibles, restantes);
            HashSet<Transform> puntosUsados = new HashSet<Transform>();

            for (int i = 0; i < cantidadAparecer; i++)
            {
                if (!CrearEnemigo(puntosUsados)) break;
                restantes--;
            }

            if (restantes == 0) break;
            yield return new WaitForSeconds(intervaloSpawn);
        }

        activo = false;
        rutinaSpawn = null;
    }

    private int ContarEnemigosVivos()
    {
        int vivos = 0;
        foreach (EsqueletoEnemigo enemigo in enemigosGenerados)
            if (enemigo != null && !enemigo.EstaMuerto) vivos++;
        return vivos;
    }

    private bool CrearEnemigo(HashSet<Transform> puntosUsados)
    {
        List<Transform> puntosValidos = new List<Transform>();
        List<Transform> puntosLibres = new List<Transform>();

        foreach (Transform punto in puntosSpawn)
        {
            if (punto == null) continue;
            if (jugador != null && Vector3.Distance(punto.position, jugador.position) < distanciaMinimaJugador)
                continue;

            puntosValidos.Add(punto);
            if (!puntosUsados.Contains(punto)) puntosLibres.Add(punto);
        }

        if (puntosValidos.Count == 0)
        {
            Debug.LogWarning("No hay puntos de spawn suficientemente lejos del jugador.", this);
            return false;
        }

        // Dentro de la misma oleada, prioriza un punto distinto para cada enemigo.
        List<Transform> candidatos = puntosLibres.Count > 0 ? puntosLibres : puntosValidos;
        Transform puntoElegido = candidatos[UnityEngine.Random.Range(0, candidatos.Count)];
        puntosUsados.Add(puntoElegido);

        Vector3 posicionSpawn = puntoElegido.position;
        if (puntosLibres.Count == 0 && separacionSiRepitePunto > 0f)
        {
            // Si no hay suficientes puntos, desplaza el siguiente enemigo en el plano del suelo.
            Vector2 desplazamiento = UnityEngine.Random.insideUnitCircle.normalized * separacionSiRepitePunto;
            posicionSpawn += new Vector3(desplazamiento.x, 0f, desplazamiento.y);
        }

        Quaternion rotacion = puntoElegido.rotation;
        if (jugador != null)
        {
            Vector3 direccion = jugador.position - posicionSpawn;
            direccion.y = 0f;
            if (direccion.sqrMagnitude > 0.001f) rotacion = Quaternion.LookRotation(direccion);
        }

        EsqueletoEnemigo enemigo = Instantiate(prefabEnemigo, posicionSpawn, rotacion);
        enemigosGenerados.Add(enemigo);
        if (jugador != null) enemigo.ConfigurarObjetivo(jugador);
        EnemigoGenerado?.Invoke(enemigo);
        return true;
    }
}
