using UnityEngine;
using UnityEngine.InputSystem;

public class CamaraSeguir : MonoBehaviour
{
    [Header("Seguimiento")]
    [SerializeField] private Transform jugador;
    [SerializeField] private float suavizado = 8f;
    [SerializeField] private float alturaObjetivo = 1f;

    [Header("Rotación orbital")]
    [SerializeField] private float sensibilidadRotacion = 0.15f;
    [SerializeField] private float inclinacionMinima = 20f;
    [SerializeField] private float inclinacionMaxima = 75f;

    private float distancia;
    private float yaw;
    private float pitch;
    private bool orbitaInicializada;
    private Rigidbody jugadorRigidbody;

    private void Start()
    {
        jugadorRigidbody = jugador != null
            ? jugador.GetComponentInParent<Rigidbody>()
            : null;

        if (jugadorRigidbody != null)
            jugadorRigidbody.interpolation = RigidbodyInterpolation.Interpolate;

        InicializarOrbita();
    }

    private void LateUpdate()
    {
        if (jugador == null)
            return;

        if (!orbitaInicializada && !InicializarOrbita())
            return;

        // Mantén presionado el botón central del mouse y arrastra para rotar.
        if (Mouse.current != null && Mouse.current.middleButton.isPressed)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            yaw += delta.x * sensibilidadRotacion;
            pitch -= delta.y * sensibilidadRotacion;
            pitch = Mathf.Clamp(pitch, inclinacionMinima, inclinacionMaxima);
        }

        Quaternion rotacionOrbita = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 desplazamiento = rotacionOrbita * Vector3.back * distancia;
        Vector3 posicionObjetivo = jugador.position + desplazamiento;

        transform.position = Vector3.Lerp(
            transform.position,
            posicionObjetivo,
            suavizado * Time.deltaTime
        );

        Vector3 puntoMira = jugador.position + Vector3.up * alturaObjetivo;
        Vector3 direccionMira = puntoMira - transform.position;

        if (direccionMira.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(direccionMira, Vector3.up);
    }

    private bool InicializarOrbita()
    {
        if (jugador == null)
            return false;

        Vector3 desplazamiento = transform.position - jugador.position;
        distancia = desplazamiento.magnitude;

        if (distancia < 0.1f)
            distancia = 8f;

        yaw = Mathf.Atan2(-desplazamiento.x, -desplazamiento.z) * Mathf.Rad2Deg;
        pitch = Mathf.Asin(Mathf.Clamp(displacementYRatio(desplazamiento), -1f, 1f)) * Mathf.Rad2Deg;
        pitch = Mathf.Clamp(pitch, inclinacionMinima, inclinacionMaxima);

        orbitaInicializada = true;
        return true;
    }

    private float displacementYRatio(Vector3 desplazamiento)
    {
        return distancia > 0.001f ? desplazamiento.y / distancia : 0f;
    }
}