using UnityEngine;

public sealed class BolaFuego : MonoBehaviour
{
    [SerializeField, Min(0f)] private float danio = 20f;
    [SerializeField, Min(0.1f)] private float radioExplosion = 2.5f;
    [SerializeField, Min(0.1f)] private float velocidad = 9f;
    [SerializeField, Min(0.1f)] private float alcance = 15f;
    [SerializeField, Min(0.01f)] private float radioImpacto = 0.22f;
    [SerializeField] private GameObject efectoExplosion;

    [SerializeField] private AudioClip sonidoExplosion;

    private VidaJugador jugador;
    private Collider[] collidersJugador;
    private float distanciaRestante;
    private int mascaraImpacto;

    internal static int MascaraObstaculos => Physics.DefaultRaycastLayers
        & ~LayerMask.GetMask("Jugador", "Enemy");

    public void Volar(VidaJugador objetivo)
    {
        jugador = objetivo;
        collidersJugador = objetivo.GetComponentsInChildren<Collider>();
        mascaraImpacto = MascaraObstaculos | LayerMask.GetMask("Jugador");
        distanciaRestante = alcance;
    }

    private void FixedUpdate()
    {
        float paso = Mathf.Min(distanciaRestante, velocidad * Time.fixedDeltaTime);
        if (paso <= 0f) return;

        Vector3 origen = transform.position;
        if (Physics.CheckSphere(origen, radioImpacto, mascaraImpacto, QueryTriggerInteraction.Ignore))
        {
            Explotar(origen);
            return;
        }

        if (Physics.SphereCast(origen, radioImpacto, transform.forward, out RaycastHit impacto,
                paso, mascaraImpacto, QueryTriggerInteraction.Ignore))
        {
            Explotar(origen + transform.forward * impacto.distance);
            return;
        }

        transform.position += transform.forward * paso;
        distanciaRestante -= paso;
        if (distanciaRestante <= 0f)
            Explotar(transform.position);
    }

    private void Explotar(Vector3 centro)
    {
        SonidoCombate.Reproducir(sonidoExplosion, centro, 0.60f);

        if (efectoExplosion != null)
        {
            GameObject efecto = Instantiate(efectoExplosion, centro, Quaternion.identity);
            Destroy(efecto, 2f);
        }

        if (jugador != null && !jugador.EstaMuerto)
        {
            foreach (Collider col in collidersJugador)
            {
                if (col == null || !col.enabled || col.isTrigger || !col.gameObject.activeInHierarchy)
                    continue;

                Vector3 punto = col.ClosestPoint(centro);
                if ((punto - centro).sqrMagnitude > radioExplosion * radioExplosion ||
                    Physics.Linecast(centro, punto, MascaraObstaculos, QueryTriggerInteraction.Ignore))
                    continue;

                jugador.RecibirDanio(danio);
                break;
            }
        }

        Destroy(gameObject);
    }
}
