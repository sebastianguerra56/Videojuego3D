using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class Jugador : MonoBehaviour
{
    private enum EjeBala
    {
        Y,
        Z
    }

    [Header("Cámara y punto de disparo")]
    [SerializeField] private Transform camara;
    [SerializeField] private Transform puntoDisparo;

    [Header("Movimiento")]
    [SerializeField] private float velocidad = 5f;
    [SerializeField] private float multiplicadorCorrer = 1.7f;
    [SerializeField] private float velocidadGiro = 12f;

    [Header("Disparo")]
    [SerializeField] private float alcanceDisparo = 50f;
    [SerializeField] private float danioDisparo = 20f;
    [SerializeField, Min(0f)] private float intervaloDisparo = 0.3f;
    [SerializeField] private LayerMask capasDisparo = ~0;
    [SerializeField] private GameObject prefabBalaSangre;
    [SerializeField] private EjeBala ejeFrontalBala = EjeBala.Y;
    [SerializeField, Min(1f)] private float velocidadBalaSangre = 60f;

    [Header("Sonidos")]
    [SerializeField] private AudioClip sonidoDisparo;
    [SerializeField] private AudioClip sonidoLanzarPoder;
    [SerializeField] private AudioClip sonidoExplosionPoder;

    [Header("Poder de sangre")]
    [SerializeField] private float radioImpactoPoder = 3f;
    [SerializeField] private float alcancePoder = 12f;
    [SerializeField] private float danioPoder = 30f;
    [SerializeField] private float recargaPoder = 10f;
    [SerializeField] private float duracionVueloPoder = 0.7f;
    [SerializeField] private float alturaArcoPoder = 2f;
    [SerializeField] private LayerMask capasEnemigos;
    [SerializeField] private GameObject prefabPoder;
    [SerializeField] private GameObject prefabExplosion;
    [SerializeField] private float duracionEfectoExplosion = 3f;
    [SerializeField] private float fuerzaEmpujePoder = 2f;
    [SerializeField] private float duracionEmpujePoder = 0.2f;
    [SerializeField] private LayerMask capasImpactoPoder = ~0;

    [Header("Animación")]
    [SerializeField] private Animator animator;

    private static readonly int VelocidadHash =
        Animator.StringToHash("Velocidad");

    private static readonly int DispararHash =
        Animator.StringToHash("Disparar");
    [SerializeField] private float zonaMuerta = 0.15f;

    private float proximoDisparo;
    private float proximoPoder;
    private bool poderEnVuelo;

    public float TiempoRestantePoder => Mathf.Max(0f, proximoPoder - Time.time);
    public float RecargaPoder => recargaPoder;

    private Rigidbody cuerpo;
    private ControllerPlayer controles;
    private Camera camaraComponente;

    private void Awake()
    {
        cuerpo = GetComponent<Rigidbody>();
        controles = new ControllerPlayer();

        // Si no asignas el Animator en el Inspector, lo busca en el modelo hijo.
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator == null)
            Debug.LogWarning("No se encontró un Animator en Jugador ni en sus hijos.");

        if (camara == null && Camera.main != null)
            camara = Camera.main.transform;

        if (camara != null)
            camaraComponente = camara.GetComponent<Camera>();

        cuerpo.constraints |= RigidbodyConstraints.FreezeRotationX
                           | RigidbodyConstraints.FreezeRotationZ;
    }

    private void OnEnable()
    {
        controles.Player.Enable();
    }

    private void OnDisable()
    {
        controles.Player.Disable();
    }

    private void OnDestroy()
    {
        controles.Dispose();
    }

    private void Update()
    {
        if (controles.Player.Atacar.WasPressedThisFrame())
            Disparar();

        if (controles.Player.Habilidad.WasPressedThisFrame())
            UsarPoder();
    }

    private void FixedUpdate()
    {
        if (camara == null)
            return;

        Vector2 entrada = controles.Player.Moverse.ReadValue<Vector2>();
        entrada = Vector2.ClampMagnitude(entrada, 1f);

        if (entrada.magnitude < zonaMuerta)
            entrada = Vector2.zero;

        Vector3 adelante = Vector3.ProjectOnPlane(
            camara.forward, Vector3.up).normalized;

        Vector3 derecha = Vector3.ProjectOnPlane(
            camara.right, Vector3.up).normalized;

        Vector3 direccionSinNormalizar =
            adelante * entrada.y + derecha * entrada.x;

        float intensidadMovimiento = Mathf.Clamp01(direccionSinNormalizar.magnitude);
        Vector3 direccionMovimiento = intensidadMovimiento > 0.001f
            ? direccionSinNormalizar.normalized
            : Vector3.zero;

        bool estaCorriendo = controles.Player.Correr.IsPressed();

        float velocidadActual = estaCorriendo
            ? velocidad * multiplicadorCorrer
            : velocidad;

        Vector3 velocidadVertical = cuerpo.linearVelocity;

        cuerpo.linearVelocity = new Vector3(
            direccionMovimiento.x * velocidadActual * intensidadMovimiento,
            velocidadVertical.y,
            direccionMovimiento.z * velocidadActual * intensidadMovimiento
        );

        if (animator != null)
        {
            float valorAnimacion = intensidadMovimiento > 0.01f ? 1f : 0f;
            animator.SetFloat(VelocidadHash, valorAnimacion);
        }

        // La orientación sigue el punto del suelo bajo el mouse, incluso en reposo.
        if (IntentarObtenerPuntoMouse(out Vector3 puntoMouse))
        {
            Vector3 origenApuntado = puntoDisparo != null
                ? puntoDisparo.position
                : cuerpo.position;

            Vector3 direccionMouse = puntoMouse - origenApuntado;
            direccionMouse.y = 0f;

            if (direccionMouse.sqrMagnitude > 0.001f)
            {
                Quaternion giroObjetivo = Quaternion.LookRotation(direccionMouse);

                cuerpo.MoveRotation(giroObjetivo);
            }
            else
            {
                cuerpo.angularVelocity = Vector3.zero;
            }
        }
        else
        {
            cuerpo.angularVelocity = Vector3.zero;
        }
    }

    private bool IntentarObtenerPuntoMouse(out Vector3 punto)
    {
        punto = Vector3.zero;

        if (camaraComponente == null || Mouse.current == null)
            return false;

        Ray rayo = camaraComponente.ScreenPointToRay(
            Mouse.current.position.ReadValue()
        );

        Plane planoSuelo = new Plane(Vector3.up, cuerpo.position);

        if (!planoSuelo.Raycast(rayo, out float distancia))
            return false;

        punto = rayo.GetPoint(distancia);
        return true;
    }

    private void Disparar()
    {
        if (Time.time < proximoDisparo ||
            puntoDisparo == null ||
            camaraComponente == null ||
            Mouse.current == null)
        {
            return;
        }

        Ray rayoCamara = camaraComponente.ScreenPointToRay(
            Mouse.current.position.ReadValue()
        );

        Plane planoSuelo = new Plane(Vector3.up, transform.position);

        if (!planoSuelo.Raycast(rayoCamara, out float distancia))
            return;

        Vector3 puntoObjetivo = rayoCamara.GetPoint(distancia);
        Vector3 direccion = puntoObjetivo - puntoDisparo.position;
        direccion.y = 0f;

        if (direccion.sqrMagnitude < 0.001f)
            return;

        direccion.Normalize();
        proximoDisparo = Time.time + intervaloDisparo;

        // Alinea inmediatamente el cuerpo con la dirección real del disparo.
        cuerpo.rotation = Quaternion.LookRotation(direccion);
        cuerpo.angularVelocity = Vector3.zero;

        // Reproduce el estado de disparo del Animator Controller.
        if (animator != null)
        {
            animator.ResetTrigger(DispararHash);
            animator.SetTrigger(DispararHash);
        }

        Ray rayoDisparo = new Ray(puntoDisparo.position, direccion);
        SonidoCombate.Reproducir(sonidoDisparo, rayoDisparo.origin, 0.4f);
        Vector3 finalDisparo =
            puntoDisparo.position + direccion * alcanceDisparo;

        EsqueletoEnemigo enemigoImpactado = null;
        JefeRedBoar jefeImpactado = null;

        if (Physics.Raycast(rayoDisparo, out RaycastHit impacto, alcanceDisparo, capasDisparo))
        {
            finalDisparo = impacto.point;
            enemigoImpactado = impacto.collider.GetComponentInParent<EsqueletoEnemigo>();
            jefeImpactado = impacto.collider.GetComponentInParent<JefeRedBoar>();
        }

        bool impactoEnemigo = (enemigoImpactado != null && !enemigoImpactado.EstaMuerto)
            || (jefeImpactado != null && jefeImpactado.EstaActivado && !jefeImpactado.EstaMuerto);

        if (enemigoImpactado != null)
            enemigoImpactado.RecibirDanio(danioDisparo);
        else if (jefeImpactado != null)
            jefeImpactado.RecibirDanio(danioDisparo);

        if (prefabBalaSangre != null)
            StartCoroutine(MostrarBalaSangre(rayoDisparo.origin, finalDisparo, direccion, impactoEnemigo));
        else if (impactoEnemigo)
            SonidoCombate.ReproducirEvento("ImpactoBala", finalDisparo, 0.55f);
    }

    private IEnumerator MostrarBalaSangre(Vector3 inicio, Vector3 final, Vector3 direccion, bool impactoEnemigo)
    {
        Quaternion rotacion = ejeFrontalBala == EjeBala.Z
            ? Quaternion.LookRotation(direccion)
            : Quaternion.FromToRotation(Vector3.up, direccion);
        GameObject bala = Instantiate(prefabBalaSangre, inicio, rotacion);
        float velocidadBala = Mathf.Max(1f, velocidadBalaSangre);
        float duracion = Vector3.Distance(inicio, final) / velocidadBala;

        // También se limpia si el jugador desaparece durante el vuelo.
        Destroy(bala, duracion + 0.1f);

        while (bala != null && bala.transform.position != final)
        {
            yield return null;
            if (bala != null)
            {
                bala.transform.position = Vector3.MoveTowards(
                    bala.transform.position, final, velocidadBala * Time.deltaTime);
            }
        }

        if (bala == null)
            yield break;

        if (impactoEnemigo)
            SonidoCombate.ReproducirEvento("ImpactoBala", final, 0.55f);

        Destroy(bala);
    }

    private void UsarPoder()
    {
        if (poderEnVuelo)
            return;

        if (Time.time < proximoPoder)
        {
            Debug.Log($"Poder recargando: {proximoPoder - Time.time:F1} s");
            return;
        }

        if (camaraComponente == null ||
            Mouse.current == null ||
            prefabPoder == null)
        {
            Debug.LogWarning(
                "Asigna la cámara, el punto de disparo y el prefab del poder."
            );
            return;
        }

        Ray rayoCamara = camaraComponente.ScreenPointToRay(
            Mouse.current.position.ReadValue()
        );

        Plane planoSuelo = new Plane(Vector3.up, transform.position);

        if (!planoSuelo.Raycast(rayoCamara, out float distancia))
            return;

        Vector3 destino = rayoCamara.GetPoint(distancia);
        Vector3 desdeJugador = destino - transform.position;
        desdeJugador.y = 0f;

        if (desdeJugador.magnitude > alcancePoder)
        {
            destino = transform.position +
                      desdeJugador.normalized * alcancePoder;
        }

        proximoPoder = Time.time + recargaPoder;
        StartCoroutine(LanzarPoder(destino));
    }

    private IEnumerator LanzarPoder(Vector3 destino)
    {
        poderEnVuelo = true;

        Vector3 inicio = puntoDisparo != null
            ? puntoDisparo.position
            : transform.position + Vector3.up;

        // El proyectil avanza horizontalmente a la altura del punto de disparo.
        Vector3 finVuelo = new Vector3(destino.x, inicio.y, destino.z);
        Vector3 direccionVuelo = (finVuelo - inicio).normalized;

        GameObject proyectil = Instantiate(
            prefabPoder,
            inicio,
            Quaternion.identity
        );
        SonidoCombate.Reproducir(sonidoLanzarPoder, inicio, 0.25f);

        // El movimiento y la detección se hacen por código.
        // Esto evita que el prefab empuje a los objetos al tocarlos.
        foreach (Collider col in proyectil.GetComponentsInChildren<Collider>())
            col.enabled = false;

        foreach (Rigidbody rb in proyectil.GetComponentsInChildren<Rigidbody>())
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        if (direccionVuelo.sqrMagnitude > 0.001f)
        {
            proyectil.transform.rotation =
                Quaternion.LookRotation(direccionVuelo);
        }

        Vector3 posicionAnterior = inicio;
        Vector3 puntoImpacto = destino;
        float tiempo = 0f;
        float duracion = Mathf.Max(0.05f, duracionVueloPoder);
        bool choco = false;

        while (tiempo < duracion)
        {
            tiempo += Time.deltaTime;
            float avance = Mathf.Clamp01(tiempo / duracion);

            Vector3 siguientePosicion =
                Vector3.Lerp(inicio, finVuelo, avance);

            Vector3 tramo = siguientePosicion - posicionAnterior;

            if (tramo.sqrMagnitude > 0.0001f)
            {
                RaycastHit[] impactos = Physics.RaycastAll(
                    posicionAnterior,
                    tramo.normalized,
                    tramo.magnitude,
                    capasImpactoPoder,
                    QueryTriggerInteraction.Collide
                );

                float distanciaCercana = float.MaxValue;
                RaycastHit impactoCercano = default;
                bool encontroImpacto = false;

                foreach (RaycastHit impacto in impactos)
                {
                    Transform objetoImpactado = impacto.transform;

                    // Ignora al propio jugador y sus objetos hijos.
                    if (objetoImpactado == transform ||
                        objetoImpactado.IsChildOf(transform))
                    {
                        continue;
                    }

                    if (impacto.distance < distanciaCercana)
                    {
                        distanciaCercana = impacto.distance;
                        impactoCercano = impacto;
                        encontroImpacto = true;
                    }
                }

                if (encontroImpacto)
                {
                    puntoImpacto = impactoCercano.point;
                    proyectil.transform.position = puntoImpacto;
                    choco = true;
                    break;
                }
            }

            proyectil.transform.position = siguientePosicion;
            posicionAnterior = siguientePosicion;

            yield return null;
        }

        Destroy(proyectil);

        if (!choco)
            puntoImpacto = destino;

        SonidoCombate.Reproducir(sonidoExplosionPoder, puntoImpacto, 0.75f);

        if (prefabExplosion != null)
        {
            GameObject efecto = Instantiate(
                prefabExplosion,
                puntoImpacto,
                Quaternion.identity
            );

            Destroy(efecto, duracionEfectoExplosion);
        }

        Collider[] enemigos = Physics.OverlapSphere(
            puntoImpacto,
            radioImpactoPoder,
            capasEnemigos
        );

        HashSet<EsqueletoEnemigo> enemigosAlcanzados =
            new HashSet<EsqueletoEnemigo>();
        HashSet<JefeRedBoar> jefesAlcanzados = new HashSet<JefeRedBoar>();

        foreach (Collider col in enemigos)
        {
            EsqueletoEnemigo enemigo =
                col.GetComponentInParent<EsqueletoEnemigo>();
            JefeRedBoar jefe = col.GetComponentInParent<JefeRedBoar>();

            if (enemigo != null && enemigosAlcanzados.Add(enemigo))
            {
                enemigo.RecibirPoder(
                    danioPoder,
                    puntoImpacto,
                    fuerzaEmpujePoder,
                    duracionEmpujePoder
                );

                Debug.Log("El poder explotó e impactó a: " + enemigo.name);
            }
            else if (jefe != null && jefesAlcanzados.Add(jefe))
            {
                jefe.RecibirDanio(danioPoder);
            }
        }

        poderEnVuelo = false;
    }
}




