using System.Collections.Generic;
using UnityEngine;

public class HitboxArmaEsqueleto : MonoBehaviour
{
    [SerializeField] private float danio = 10f;

    private Collider hitbox;
    private bool golpeActivo;
    private readonly HashSet<VidaJugador> jugadoresGolpeados = new();

    private void Awake()
    {
        hitbox = GetComponent<Collider>();
        hitbox.isTrigger = true;
        hitbox.enabled = false;
    }

    public void ActivarGolpe()
    {
        jugadoresGolpeados.Clear();
        golpeActivo = true;
        hitbox.enabled = true;
    }

    public void DesactivarGolpe()
    {
        golpeActivo = false;
        hitbox.enabled = false;
    }

    private void OnTriggerStay(Collider otro)
    {
        if (!golpeActivo)
            return;

        VidaJugador vida = otro.GetComponentInParent<VidaJugador>();

        if (vida == null || vida.EstaMuerto || danio <= 0f || !jugadoresGolpeados.Add(vida))
            return;

        SonidoCombate.ReproducirEvento("GolpeEsqueleto", otro.ClosestPoint(transform.position), 0.65f);
        vida.RecibirDanio(danio);
    }
}
