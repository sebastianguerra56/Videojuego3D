using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class HabitacionCombate : MonoBehaviour
{
    [Header("Activacion")]
    [SerializeField] private SpawnerEnemigo spawnerNormal;
    [Tooltip("Collider sólido de la entrada; déjalo desactivado en la escena.")]
    [SerializeField] private Collider barreraEntrada;
    [SerializeField, Min(0f)] private float demoraCierreEntrada = 0.35f;

    [Header("Recompensa por completar")]
    [SerializeField, Min(0)] private int bajasParaObtenerLlave = 10;
    [SerializeField] private LlaveRecogible prefabLlaveRecompensa;
    [SerializeField] private Transform puntoAparicionLlave;

    [Header("Enemigo especial (opcional)")]
    [SerializeField] private EsqueletoEnemigo prefabEspecial;
    [SerializeField] private Transform puntoSpawnEspecial;

    private readonly HashSet<EsqueletoEnemigo> enemigosRegistrados = new HashSet<EsqueletoEnemigo>();
    private int bajas;
    private bool iniciada;
    private bool completada;

    private void Awake()
    {
        Collider colliderActivacion = GetComponent<Collider>();
        colliderActivacion.isTrigger = true;
        if (barreraEntrada == null)
        {
            foreach (Collider colliderHijo in GetComponentsInChildren<Collider>(true))
            {
                if (colliderHijo != colliderActivacion && colliderHijo.gameObject.name == "Barrera")
                {
                    barreraEntrada = colliderHijo;
                    break;
                }
            }
        }
        if (barreraEntrada != null)
        {
            barreraEntrada.isTrigger = false;
            barreraEntrada.enabled = false;
        }
        if (spawnerNormal != null)
            spawnerNormal.EnemigoGenerado += RegistrarEnemigo;
    }

    private void OnDestroy()
    {
        if (spawnerNormal != null)
            spawnerNormal.EnemigoGenerado -= RegistrarEnemigo;

        foreach (EsqueletoEnemigo enemigo in enemigosRegistrados)
            if (enemigo != null) enemigo.AlMorir -= RegistrarMuerte;
    }

    private void OnTriggerEnter(Collider other)
    {
        VidaJugador vida = other.GetComponentInParent<VidaJugador>();
        if (iniciada || vida == null) return;

        iniciada = true;
        if (barreraEntrada != null) StartCoroutine(CerrarEntradaDespuesDePausa());

        int enemigosEspeciales = prefabEspecial != null ? 1 : 0;
        int limiteNormales = bajasParaObtenerLlave > 0
            ? Mathf.Max(0, bajasParaObtenerLlave - enemigosEspeciales)
            : int.MaxValue;
        if (spawnerNormal != null)
            spawnerNormal.ActivarSpawning(limiteNormales);
        else if (limiteNormales > 0)
            Debug.LogWarning("HabitacionCombate: asigna el spawner normal.", this);

        if (prefabEspecial != null)
            CrearEnemigoEspecial(vida.transform);

        if (bajasParaObtenerLlave == 0 && prefabEspecial == null)
            Debug.LogWarning("Esta habitación no tiene objetivo de bajas ni enemigo especial.", this);
    }

    private IEnumerator CerrarEntradaDespuesDePausa()
    {
        if (demoraCierreEntrada > 0f)
            yield return new WaitForSeconds(demoraCierreEntrada);
        if (!completada && barreraEntrada != null)
            barreraEntrada.enabled = true;
    }

    private void RegistrarEnemigo(EsqueletoEnemigo enemigo)
    {
        if (enemigo == null || !enemigosRegistrados.Add(enemigo)) return;
        enemigo.AlMorir += RegistrarMuerte;
    }

    private void RegistrarMuerte(EsqueletoEnemigo enemigo)
    {
        if (!enemigosRegistrados.Remove(enemigo)) return;

        enemigo.AlMorir -= RegistrarMuerte;
        bajas++;
        Debug.Log($"Bajas en habitación: {bajas}/{bajasParaObtenerLlave}", this);

        if (!completada && bajasParaObtenerLlave > 0 && bajas >= bajasParaObtenerLlave)
        {
            completada = true;
            if (barreraEntrada != null) barreraEntrada.enabled = false;
            if (spawnerNormal != null) spawnerNormal.DesactivarSpawning();
            AparecerLlaveRecompensa();
        }
    }

    private void AparecerLlaveRecompensa()
    {
        if (prefabLlaveRecompensa == null)
        {
            Debug.LogWarning("Asigna el prefab de la llave que se obtiene al completar esta habitación.", this);
            return;
        }

        Vector3 posicion = puntoAparicionLlave != null
            ? puntoAparicionLlave.position
            : transform.position + Vector3.up * 0.5f;
        LlaveRecogible llave = Instantiate(prefabLlaveRecompensa, posicion, Quaternion.identity);
        llave.ReproducirAparicion();
    }

    private void CrearEnemigoEspecial(Transform jugador)
    {
        Vector3 posicion = puntoSpawnEspecial != null
            ? puntoSpawnEspecial.position
            : transform.position + transform.forward * 4f;
        EsqueletoEnemigo enemigo = Instantiate(prefabEspecial, posicion, Quaternion.identity);
        enemigo.ConfigurarObjetivo(jugador);
        RegistrarEnemigo(enemigo);
    }
}




