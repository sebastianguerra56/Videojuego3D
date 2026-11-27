using UnityEngine;

public class ProyectilJefe : MonoBehaviour
{
    [SerializeField] private float radioColision = 0.25f;
    [SerializeField] private float tiempoVida = 6f;

    private Vector3 direccion;
    private float velocidad;
    private float danio;
    private Transform propietario;
    private bool configurado;

    public void Configurar(Vector3 direccionVuelo, float velocidadVuelo, float danioImpacto, Transform quienDispara)
    {
        direccion = direccionVuelo.normalized;
        velocidad = velocidadVuelo;
        danio = danioImpacto;
        propietario = quienDispara;
        configurado = true;
        Destroy(gameObject, tiempoVida);
    }

    private void Update()
    {
        if (!configurado) return;
        Vector3 tramo = direccion * velocidad * Time.deltaTime;
        float distancia = tramo.magnitude;
        if (distancia <= 0f) return;

        RaycastHit[] impactos = Physics.SphereCastAll(transform.position, radioColision, direccion, distancia, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(impactos, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit impacto in impactos)
        {
            Transform golpeado = impacto.transform;
            if (propietario != null && (golpeado == propietario || golpeado.IsChildOf(propietario)))
                continue;

            VidaJugador vida = golpeado.GetComponentInParent<VidaJugador>();
            if (vida != null) vida.RecibirDanio(danio);
            Destroy(gameObject);
            return;
        }

        transform.position += tramo;
        if (direccion.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(direccion);
    }
}
