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

    [Header("Dash")]
    [SerializeField, Min(0.02f)] private float duracionDash = 0.24f;
    [SerializeField, Min(0.1f)] private float velocidadDash = 18f;
    [SerializeField, Min(0.1f)] private float recargaDash = 4f;
    [SerializeField] private ParticleSystem humoDash;


    [Header("Disparo")]
    [SerializeField] private float alcanceDisparo = 50f;
    [SerializeField] private float danioDisparo = 10f;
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
    [SerializeField, Min(0.1f)] private float velocidadVueloPoder = 21.43f;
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
    public const int CargasMaximasDash = 3;
    private float finRecargaDash;
    private float finDash;
    private Vector3 direccionDash;
    private Renderer[] renderersDash;
    private bool[] visibilidadAnterior;
    private ParticleSystem humoActivo;
    private CollisionDetectionMode deteccionAnterior;
    private bool poderEnVuelo;
    private float finEmpuje;

    public float TiempoRestantePoder => Mathf.Max(0f, proximoPoder - Time.time);
    public float RecargaPoder => recargaPoder;
    public bool EstaEnDash { get; private set; }
    public int CargasDash { get; private set; } = CargasMaximasDash;
    public float TiempoRestanteDash => CargasDash < CargasMaximasDash ? Mathf.Max(0f, finRecargaDash - Time.time) : 0f;
    public float ProgresoDash => CargasDash == CargasMaximasDash
        ? 1f
        : (CargasDash + Mathf.Clamp01(1f - TiempoRestanteDash / recargaDash)) / CargasMaximasDash;


    private Rigidbody cuerpo;
    private CapsuleCollider capsulaJugador;
    private ControllerPlayer controles;
    private Camera camaraComponente;

    private void Awake()
    {
        cuerpo = GetComponent<Rigidbody>();
        capsulaJugador = GetComponent<CapsuleCollider>();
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
        TerminarDash();
    }

    private void OnDestroy()
    {
        controles.Dispose();
    }

    private void Update()
    {
        if (CargasDash < CargasMaximasDash && Time.time >= finRecargaDash)
        {
            CargasDash++;
            finRecargaDash = CargasDash < CargasMaximasDash ? Time.time + recargaDash : 0f;
        }

        if (controles.Player.Dash.WasPressedThisFrame())
        {
            Vector3 direccion = LeerMovimiento();
            IniciarDash(direccion.sqrMagnitude > 0.001f ? direccion : cuerpo.rotation * Vector3.forward);
        }

        if (EstaEnDash) return;

        if (controles.Player.Atacar.IsPressed())
            Disparar();

        if (controles.Player.Habilidad.WasPressedThisFrame())
            UsarPoder();
    }

    public void RecibirEmpuje(Vector3 direccion, float velocidad, float duracion)
    {
        if (cuerpo.isKinematic || EstaEnDash) return;

        cuerpo.AddForce(direccion * velocidad, ForceMode.VelocityChange);
        finEmpuje = Mathf.Max(finEmpuje, Time.time + duracion);
    }

    private void FixedUpdate()
    {
        if (EstaEnDash)
        {
            if (Time.fixedTime < finDash)
            {
                cuerpo.linearVelocity = direccionDash * velocidadDash + Vector3.up * cuerpo.linearVelocity.y;
                return;
            }

            TerminarDash();
        }

        if (camara == null || Time.time < finEmpuje)
            return;

        Vector3 direccionSinNormalizar = LeerMovimiento();
        float intensidadMovimiento = Mathf.Clamp01(direccionSinNormalizar.magnitude);
        Vector3 direccionMovimiento = direccionSinNormalizar.normalized;

        Vector3 velocidadVertical = cuerpo.linearVelocity;

        cuerpo.linearVelocity = new Vector3(
            direccionMovimiento.x * velocidad * intensidadMovimiento,
            velocidadVertical.y,
            direccionMovimiento.z * velocidad * intensidadMovimiento
        );

        if (animator != null)
        {
            float valorAnimacion = intensidadMovimiento > 0.01f ? 1f : 0f;
            animator.SetFloat(VelocidadHash, valorAnimacion);
        }

        if (IntentarObtenerDireccionApuntado(out Vector3 direccionMouse))
            cuerpo.MoveRotation(Quaternion.LookRotation(direccionMouse));
        else
            cuerpo.angularVelocity = Vector3.zero;
    }

    private Vector3 LeerMovimiento()
    {
        Vector2 entrada = Vector2.ClampMagnitude(controles.Player.Moverse.ReadValue<Vector2>(), 1f);
        if (entrada.magnitude < zonaMuerta) return Vector3.zero;

        Transform referencia = camara != null ? camara : transform;
        return Vector3.ProjectOnPlane(referencia.forward, Vector3.up).normalized * entrada.y +
            Vector3.ProjectOnPlane(referencia.right, Vector3.up).normalized * entrada.x;
    }

    private void IniciarDash(Vector3 direccion)
    {
        if (EstaEnDash || CargasDash <= 0 || cuerpo.isKinematic || Time.time < finEmpuje) return;

        direccionDash = Vector3.ProjectOnPlane(direccion, Vector3.up).normalized;
        if (direccionDash.sqrMagnitude < 0.001f) return;

        EstaEnDash = true;
        if (CargasDash == CargasMaximasDash)
            finRecargaDash = Time.time + recargaDash;
        CargasDash--;
        finDash = Time.time + duracionDash;

        deteccionAnterior = cuerpo.collisionDetectionMode;
        cuerpo.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        cuerpo.linearVelocity = direccionDash * velocidadDash + Vector3.up * cuerpo.linearVelocity.y;

        if (humoDash == null) return;

        if (renderersDash == null)
        {
            var modelos = new List<Renderer>();
            foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
                if (renderer is MeshRenderer or SkinnedMeshRenderer) modelos.Add(renderer);
            renderersDash = modelos.ToArray();
            visibilidadAnterior = new bool[renderersDash.Length];
        }

        for (int i = 0; i < renderersDash.Length; i++)
        {
            Renderer renderer = renderersDash[i];
            if (renderer == null) continue;
            visibilidadAnterior[i] = renderer.forceRenderingOff;
            renderer.forceRenderingOff = true;
        }

        humoActivo = Instantiate(humoDash, cuerpo.position + Vector3.up * 0.8f, Quaternion.identity);
        humoActivo.transform.SetParent(transform, true);
        Destroy(humoActivo.gameObject, duracionDash + 0.8f);
    }

    private void TerminarDash()
    {
        if (!EstaEnDash) return;

        EstaEnDash = false;
        cuerpo.collisionDetectionMode = deteccionAnterior;
        if (!cuerpo.isKinematic) cuerpo.linearVelocity = Vector3.up * cuerpo.linearVelocity.y;

        if (renderersDash != null)
        {
            for (int i = 0; i < renderersDash.Length; i++)
            {
                Renderer renderer = renderersDash[i];
                if (renderer != null) renderer.forceRenderingOff = visibilidadAnterior[i];
            }
        }

        if (humoActivo != null)
        {
            humoActivo.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            humoActivo = null;
        }
    }

    private bool IntentarObtenerDireccionApuntado(out Vector3 direccion)
    {
        direccion = Vector3.zero;

        if (camaraComponente == null || Mouse.current == null)
            return false;

        Ray rayo = camaraComponente.ScreenPointToRay(
            Mouse.current.position.ReadValue()
        );

        if (capsulaJugador.Raycast(rayo, out _, camaraComponente.farClipPlane))
            return false;

        Plane planoSuelo = new Plane(Vector3.up, cuerpo.position);

        if (!planoSuelo.Raycast(rayo, out float distancia))
            return false;

        direccion = rayo.GetPoint(distancia) - cuerpo.position;
        direccion.y = 0f;
        const float distanciaMinimaApuntado = 0.25f;
        return direccion.sqrMagnitude > distanciaMinimaApuntado * distanciaMinimaApuntado;
    }

    private void Disparar()
    {
        if (Time.time < proximoDisparo || puntoDisparo == null ||
            !IntentarObtenerDireccionApuntado(out Vector3 direccion))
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
        ResolverImpactoDisparo(rayoDisparo);
    }

    private void ResolverImpactoDisparo(Ray rayoDisparo)
    {
        Vector3 finalDisparo = rayoDisparo.GetPoint(alcanceDisparo);

        EsqueletoEnemigo enemigoImpactado = null;
        JefeRedBoar jefeImpactado = null;

        if (Physics.Raycast(rayoDisparo, out RaycastHit impacto, alcanceDisparo, capasDisparo, QueryTriggerInteraction.Ignore))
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

        if (impactoEnemigo)
            SonidoCombate.ReproducirEvento("ImpactoBala", finalDisparo, 0.55f);

        if (prefabBalaSangre != null)
            StartCoroutine(MostrarBalaSangre(rayoDisparo.origin, finalDisparo, rayoDisparo.direction));
    }

    private IEnumerator MostrarBalaSangre(Vector3 inicio, Vector3 final, Vector3 direccion)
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

        if (bala != null)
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

        if (prefabPoder == null)
        {
            Debug.LogWarning("Asigna el prefab del poder.", this);
            return;
        }

        Vector3 direccion = Vector3.ProjectOnPlane(cuerpo.rotation * Vector3.forward, Vector3.up);
        if (direccion.sqrMagnitude < 0.001f)
            return;

        proximoPoder = Time.time + recargaPoder;
        StartCoroutine(LanzarPoder(direccion.normalized));
    }

    private IEnumerator LanzarPoder(Vector3 direccion)
    {
        poderEnVuelo = true;

        Vector3 inicio = puntoDisparo != null
            ? puntoDisparo.position
            : transform.position + Vector3.up;

        // El proyectil avanza horizontalmente a la altura del punto de disparo.
        Vector3 finVuelo = inicio + direccion * alcancePoder;

        GameObject proyectil = Instantiate(
            prefabPoder,
            inicio,
            Quaternion.LookRotation(direccion)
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

        Vector3 posicionAnterior = inicio;
        Vector3 puntoImpacto = new Vector3(finVuelo.x, cuerpo.position.y, finVuelo.z);
        float velocidadVuelo = Mathf.Max(0.1f, velocidadVueloPoder);

        while (posicionAnterior != finVuelo)
        {
            yield return null;

            Vector3 siguientePosicion = Vector3.MoveTowards(
                posicionAnterior, finVuelo, velocidadVuelo * Time.deltaTime);

            Vector3 tramo = siguientePosicion - posicionAnterior;
            float distanciaTramo = tramo.magnitude;

            if (distanciaTramo > 0f)
            {
                RaycastHit[] impactos = Physics.RaycastAll(
                    posicionAnterior,
                    tramo / distanciaTramo,
                    distanciaTramo,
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
                    break;
                }
            }

            proyectil.transform.position = siguientePosicion;
            posicionAnterior = siguientePosicion;
        }

        Destroy(proyectil);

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




