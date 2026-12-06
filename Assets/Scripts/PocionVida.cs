using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public sealed class PocionVida : MonoBehaviour
{
    [SerializeField, Min(1f)] private float curacion = 25f;
    [SerializeField] private Transform modelo;

    [SerializeField] private AudioClip sonidoRecogida;
    [SerializeField] private GameObject efectoCuracion;

    private bool recogida;

    private void Update()
    {
        if (modelo != null)
            modelo.Rotate(0f, 65f * Time.deltaTime, 0f, Space.World);
    }

    private void OnTriggerStay(Collider otro)
    {
        if (recogida) return;

        VidaJugador jugador = otro.GetComponentInParent<VidaJugador>();
        if (jugador == null || !jugador.RecuperarVida(curacion)) return;

        recogida = true;
        Vector3 posicion = jugador.transform.position;
        SonidoCombate.Reproducir(sonidoRecogida, posicion, 0.55f);
        if (efectoCuracion != null)
        {
            Vector3 centro = jugador.TryGetComponent(out CapsuleCollider capsula)
                ? capsula.transform.TransformPoint(capsula.center)
                : posicion;
            GameObject efecto = Instantiate(efectoCuracion, centro, jugador.transform.rotation, jugador.transform);
            foreach (ParticleSystem particulas in efecto.GetComponentsInChildren<ParticleSystem>())
            {
                ParticleSystem.MainModule ajustes = particulas.main;
                ajustes.simulationSpace = ParticleSystemSimulationSpace.Local;
            }
            Destroy(efecto, 0.85f);
        }
        Destroy(gameObject);
    }
}
