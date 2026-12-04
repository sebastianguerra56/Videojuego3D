using System.Collections;
using UnityEngine;

[RequireComponent(typeof(EsqueletoEnemigo))]
public sealed class AtaqueMago : MonoBehaviour
{
    [SerializeField] private BolaFuego bolaFuego;
    [SerializeField] private Transform origen;
    [SerializeField, Min(0f)] private float preparacion = 0.65f;

    [Header("Sonidos")]
    [SerializeField] private AudioClip sonidoDisparo;
    [SerializeField] private AudioClip sonidoDanio;

    private Coroutine lanzamiento;
    public bool Preparando => lanzamiento != null;

    public bool IntentarLanzar(Transform objetivo)
    {
        if (Preparando || bolaFuego == null || origen == null || objetivo == null)
            return false;

        VidaJugador jugador = objetivo.GetComponentInParent<VidaJugador>();
        if (jugador == null || jugador.EstaMuerto || OrigenBloqueado())
            return false;

        Collider colisionador = jugador.GetComponent<Collider>();
        Vector3 punto = colisionador != null ? colisionador.bounds.center : objetivo.position + Vector3.up;
        if (Physics.Linecast(origen.position, punto, BolaFuego.MascaraObstaculos, QueryTriggerInteraction.Ignore))
            return false;

        lanzamiento = StartCoroutine(Lanzar(jugador, punto));
        return true;
    }

    private IEnumerator Lanzar(VidaJugador jugador, Vector3 punto)
    {
        yield return new WaitForSeconds(preparacion);
        lanzamiento = null;
        if (jugador == null || jugador.EstaMuerto || OrigenBloqueado())
            yield break;

        Vector3 direccion = punto - origen.position;
        if (direccion.sqrMagnitude < 0.001f)
            direccion = origen.forward;

        Instantiate(bolaFuego, origen.position, Quaternion.LookRotation(direccion)).Volar(jugador);
        SonidoCombate.Reproducir(sonidoDisparo, origen.position, 0.48f);
    }

    private bool OrigenBloqueado()
    {
        Vector3 pecho = new Vector3(transform.position.x, origen.position.y, transform.position.z);
        return Physics.Linecast(pecho, origen.position, BolaFuego.MascaraObstaculos, QueryTriggerInteraction.Ignore);
    }

    public void ReproducirDanio()
    {
        SonidoCombate.Reproducir(sonidoDanio, transform.position, 0.36f);
    }

    public void Cancelar()
    {
        if (lanzamiento == null) return;
        StopCoroutine(lanzamiento);
        lanzamiento = null;
    }

    private void OnDisable()
    {
        Cancelar();
    }
}
