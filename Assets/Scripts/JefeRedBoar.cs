using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CapsuleCollider))]
[RequireComponent(typeof(Rigidbody))]
public class JefeRedBoar : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform jugador;
    [SerializeField] private VidaJugador vidaJugador;
    [SerializeField] private Animator animator;
    [SerializeField] private Transform puntoAtaque;
    [SerializeField] private Transform puntoDisparo;
    [SerializeField] private GameObject prefabProyectil;
    [SerializeField] private EsqueletoEnemigo prefabEsqueleto;
    [SerializeField] private EsqueletoEnemigo prefabMago;
    [SerializeField] private Transform[] puntosSpawn;
    [SerializeField] private bool activarAlIniciar = false;

    [Header("Vida y fases")]
    [SerializeField] private float vidaMaxima = 500f;
    [SerializeField, Range(0.1f, 0.9f)] private float umbralFaseDos = 0.5f;
    [SerializeField] private float destruirTrasMorir = 8f;

    [Header("Movimiento")]
    [SerializeField] private float velocidadFaseUno = 2.5f;
    [SerializeField] private float velocidadFaseDos = 2f;
    [SerializeField] private float velocidadGiro = 6f;
    [SerializeField] private float distanciaAtaqueCercano = 3f;
    [SerializeField] private float margenContactoAtaque = 0.8f;
    [SerializeField] private float distanciaPreferidaFaseDos = 9f;
    [SerializeField] private float toleranciaDistancia = 1.5f;

    [Header("Ataque cercano - fase 1")]
    [SerializeField] private float danioCercano = 20f;
    [SerializeField] private float radioAtaqueCercano = 2.2f;
    [SerializeField] private float demoraImpactoCercano = 0.65f;
    [SerializeField] private float recargaAtaqueCercano = 2.2f;

    [Header("Pisotón")]
    [SerializeField, Min(0.1f)] private float radioPisoton = 4.5f;
    [SerializeField, Min(0.1f)] private float avisoPisoton = 0.7f;
    [SerializeField, Min(0.1f)] private float recargaPisoton = 6f;
    [SerializeField, Min(0f)] private float danioPisoton = 15f;
    [SerializeField, Min(0f)] private float fuerzaPisoton = 7f;
    [SerializeField, Min(0f)] private float duracionEmpujePisoton = 0.45f;

    [Header("Embestida")]
    [SerializeField, Min(0f)] private float distanciaMinimaEmbestida = 5f;
    [SerializeField, Min(0f)] private float alcanceEmbestida = 13f;
    [SerializeField, Min(0.1f)] private float velocidadEmbestida = 13f;
    [SerializeField, Min(0.1f)] private float avisoEmbestida = 0.85f;
    [SerializeField, Min(0.1f)] private float recargaEmbestida = 7f;
    [SerializeField, Min(0.1f)] private float duracionAturdimiento = 2f;
    [SerializeField, Min(0f)] private float danioEmbestida = 30f;

    [SerializeField] private Material materialAvisoEmbestida;
    [SerializeField, Min(0.05f)] private float anchoAvisoEmbestida = 0.36f;

    [Header("Ataque a distancia - fase 2")]
    [SerializeField] private float danioProyectil = 15f;
    [SerializeField] private float velocidadProyectil = 10f;
    [SerializeField] private float demoraDisparo = 0.5f;
    [SerializeField] private float recargaDisparo = 1.8f;
    [SerializeField] private AudioClip sonidoDisparo;

    [Header("Sonidos de criatura")]
    [SerializeField] private AudioClip sonidoAtaqueCercano;
    [SerializeField] private AudioClip sonidoHerida;
    [SerializeField] private AudioClip sonidoMuerte;
    [SerializeField] private AudioClip sonidoPaso;
    [SerializeField, Min(0.1f)] private float intervaloPasos = 1.1f;
    [SerializeField] private AudioClip sonidoRugido;
    [SerializeField, Min(1f)] private float intervaloRugidos = 10f;
    private float proximoSonidoHerida;
    private float proximoPaso;
    private float proximoRugido;

    [Header("Invocacion de enemigos - fase 2")]
    [SerializeField, Min(0)] private int cantidadEsqueletos = 3;
    [SerializeField, Min(0f)] private float separacionSpawnEsqueletos = 2f;
    [SerializeField, Min(0.1f)] private float intervaloInvocacionEsqueletos = 8f;

    private EfectoImpactoEnemigo efectoImpacto;
    private Rigidbody cuerpo;
    private CapsuleCollider colisionadorJefe;
    private Collider colisionadorJugador;
    private float vidaActual;
    private bool faseDos;
    private bool activado;
    private bool muerto;
    private bool atacando;
    private float proximoAtaque;
    private float proximaInvocacion;
    private float proximaEmbestida;
    private bool embistiendo;
    private Coroutine embestidaActual;
    private Coroutine pisotonActual;
    private float proximoPisoton;
    private LineRenderer lineaEmbestida;
    private readonly RaycastHit[] suelosAviso = new RaycastHit[12];
    private EsqueletoEnemigo magoInvocado;
    private bool oleadaConMago = true;
    private readonly RaycastHit[] impactosEmbestida = new RaycastHit[16];

    public event System.Action AlMorir;
    public event System.Action AlTerminarAnimacionMuerte;

    public float VidaActual => vidaActual;
    public float VidaMaxima => vidaMaxima;
    public bool EstaMuerto => muerto;
    public bool EstaActivado => activado;
    public bool FaseDos => faseDos;

    public void ActivarJefe()
    {
        if (activado || muerto) return;
        activado = true;
        if (jugador == null)
        {
            GameObject objetoJugador = GameObject.FindGameObjectWithTag("Player");
            if (objetoJugador != null) jugador = objetoJugador.transform;
            if (objetoJugador != null && vidaJugador == null) vidaJugador = objetoJugador.GetComponentInParent<VidaJugador>();
        }
        if (animator != null)
        {
            animator.enabled = true;
            ReproducirAnimacion("Scream");
            SonidoCombate.Reproducir(sonidoRugido, transform.position, 0.6f);
        }
        proximoRugido = Time.time + intervaloRugidos;
        atacando = true;
        StartCoroutine(FinTransicionFase());
    }

    private void ReproducirAnimacion(string nombreEstado)
    {
        if (animator == null) return;
        int hashCompleto = Animator.StringToHash("Base Layer." + nombreEstado);
        int hashCorto = Animator.StringToHash(nombreEstado);
        if (animator.HasState(0, hashCompleto))
            animator.Play(hashCompleto, 0, 0f);
        else if (animator.HasState(0, hashCorto))
            animator.Play(hashCorto, 0, 0f);
        else
            Debug.LogWarning("El Animator del jefe no contiene el estado: " + nombreEstado, this);
    }

    private void Awake()
    {
        if (!TryGetComponent(out efectoImpacto))
            efectoImpacto = gameObject.AddComponent<EfectoImpactoEnemigo>();

        vidaActual = vidaMaxima;
        cuerpo = GetComponent<Rigidbody>();
        colisionadorJefe = GetComponent<CapsuleCollider>();
        cuerpo.isKinematic = true;
        cuerpo.useGravity = false;
        cuerpo.interpolation = RigidbodyInterpolation.Interpolate;
        cuerpo.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (jugador == null)
        {
            GameObject objetoJugador = GameObject.FindGameObjectWithTag("Player");
            if (objetoJugador != null) jugador = objetoJugador.transform;
            if (objetoJugador != null && vidaJugador == null) vidaJugador = objetoJugador.GetComponentInParent<VidaJugador>();
        }
        BuscarColliderJugador();
        activado = activarAlIniciar;
        proximoRugido = Time.time + intervaloRugidos;
        if (animator != null)
        {
            animator.enabled = activado;
            if (activado) ReproducirAnimacion("Idle");
        }
    }

    private void Update()
    {
        if (!activado || muerto || embistiendo) return;

        if (DebeIniciarFaseDos())
        {
            IniciarFaseDos();
            return;
        }

        if (faseDos && prefabEsqueleto != null && Time.time >= proximaInvocacion)
            InvocarOleada();

        if (jugador == null) return;

        Vector3 haciaJugador = jugador.position - transform.position;
        haciaJugador.y = 0f;
        float distancia = haciaJugador.magnitude;

        if (!atacando && haciaJugador.sqrMagnitude > 0.001f)
        {
            OrientarJefe(haciaJugador, velocidadGiro * Time.deltaTime);
        }

        if (atacando) return;

        if (Time.time >= proximoAtaque && Time.time >= proximoPisoton && distancia <= radioPisoton)
        {
            pisotonActual = StartCoroutine(Pisotear());
            return;
        }

        if (Time.time >= proximoAtaque && Time.time >= proximaEmbestida &&
            distancia >= distanciaMinimaEmbestida && distancia <= alcanceEmbestida)
        {
            embestidaActual = StartCoroutine(Embestir(haciaJugador.normalized));
            return;
        }

        if (!faseDos)
        {
            if (!JugadorAlAlcanceCercano() && distancia > distanciaAtaqueCercano)
                Mover(haciaJugador.normalized, velocidadFaseUno);
            else
            {
                PararAnimacionMovimiento();
                if (!IntentarRugirEnPausa())
                    IntentarAtaqueCercano();
            }
        }
        else
        {
            if (distancia > distanciaPreferidaFaseDos + toleranciaDistancia)
            {
                Mover(haciaJugador.normalized, velocidadFaseDos);
            }
            else
            {
                // En la fase 2 se queda frente al jugador y dispara; no retrocede
                // de espaldas, lo que podía hacer que el modelo pareciera torcido.
                PararAnimacionMovimiento();
                if (!IntentarRugirEnPausa())
                    IntentarAtaqueDistancia();
            }
        }
    }

    private IEnumerator Pisotear()
    {
        atacando = true;
        MirarAlJugador();
        ReproducirAnimacion("HornAttack");
        Vector3 centro = cuerpo.position;
        MostrarAvisoPisoton(centro);
        yield return new WaitForSeconds(avisoPisoton);

        OcultarAvisoEmbestida();
        SonidoCombate.Reproducir(sonidoAtaqueCercano, centro, 0.65f);
        AplicarPisoton(centro);
        yield return new WaitForSeconds(0.45f);

        proximoPisoton = Time.time + recargaPisoton;
        proximoAtaque = Time.time + 0.5f;
        ReproducirAnimacion("Idle");
        pisotonActual = null;
        atacando = false;
    }

    private void AplicarPisoton(Vector3 centro)
    {
        var esqueletos = new HashSet<EsqueletoEnemigo>();
        var jugadores = new HashSet<VidaJugador>();
        Collider[] impactos = Physics.OverlapSphere(centro + Vector3.up * 0.65f, radioPisoton,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        foreach (Collider impacto in impactos)
        {
            var esqueleto = impacto.GetComponentInParent<EsqueletoEnemigo>();
            if (esqueleto != null && esqueletos.Add(esqueleto))
                esqueleto.RecibirEmpuje(centro, fuerzaPisoton, duracionEmpujePisoton);

            var vida = impacto.GetComponentInParent<VidaJugador>();
            if (vida == null || vida.EstaMuerto || !jugadores.Add(vida)) continue;

            vida.RecibirDanio(danioPisoton);
            if (!vida.EstaMuerto && vida.TryGetComponent(out Jugador jugadorImpactado))
            {
                Vector3 direccion = Vector3.ProjectOnPlane(vida.transform.position - centro, Vector3.up);
                if (direccion.sqrMagnitude < 0.001f) direccion = transform.forward;
                jugadorImpactado.RecibirEmpuje(direccion.normalized, fuerzaPisoton, duracionEmpujePisoton);
            }
        }
    }

    private void MostrarAvisoPisoton(Vector3 centro)
    {
        if (materialAvisoEmbestida == null) return;

        const int segmentos = 48;
        var puntos = new List<Vector3>(segmentos);
        float altura = ProyectarAvisoEnSuelo(centro, out Vector3 sueloCentro)
            ? sueloCentro.y : centro.y + 0.045f;
        for (int i = 0; i < segmentos; i++)
        {
            float angulo = i * 2f * Mathf.PI / segmentos;
            Vector3 punto = centro + new Vector3(Mathf.Cos(angulo), 0f, Mathf.Sin(angulo)) * radioPisoton;
            puntos.Add(ProyectarAvisoEnSuelo(punto, out Vector3 suelo) ? suelo : new Vector3(punto.x, altura, punto.z));
        }

        DibujarAviso(puntos, true, 0.16f);
    }

    private IEnumerator Embestir(Vector3 direccion)
    {
        embistiendo = true;
        atacando = true;
        OrientarJefe(direccion, 1f);
        ReproducirAnimacion("Scream");
        SonidoCombate.Reproducir(sonidoRugido, transform.position, 0.65f);
        proximoRugido = Time.time + intervaloRugidos;
        MostrarAvisoEmbestida(direccion);
        yield return new WaitForSeconds(avisoEmbestida);
        OcultarAvisoEmbestida();

        OrientarJefe(direccion, 1f);
        ReproducirAnimacion("Run");
        float pendiente = alcanceEmbestida;
        bool chocoConPared = false;
        bool golpeoJugador = false;
        while (pendiente > 0f)
        {
            yield return new WaitForFixedUpdate();
            float paso = Mathf.Min(pendiente, velocidadEmbestida * Time.fixedDeltaTime);
            RaycastHit[] impactos = ConsultarEmbestida(direccion, paso, out int cantidad);

            float distanciaPared = float.PositiveInfinity;
            float distanciaJugador = float.PositiveInfinity;
            VidaJugador victima = null;
            for (int i = 0; i < cantidad; i++)
            {
                RaycastHit impacto = impactos[i];
                if (EsColisionadorPropio(impacto))
                    continue;

                VidaJugador vida = impacto.collider.GetComponentInParent<VidaJugador>();
                if (vida != null)
                {
                    if (!golpeoJugador && !vida.EstaMuerto && impacto.distance < distanciaJugador)
                    {
                        distanciaJugador = impacto.distance;
                        victima = vida;
                    }
                }
                else if (EsParedEmbestida(impacto))
                {
                    distanciaPared = Mathf.Min(distanciaPared, impacto.distance);
                }
            }

            if (victima != null && distanciaJugador <= distanciaPared)
            {
                victima.RecibirDanio(danioEmbestida);
                golpeoJugador = true;
            }

            chocoConPared = distanciaPared <= paso;
            float avance = chocoConPared ? Mathf.Max(0f, distanciaPared - 0.05f) : paso;
            cuerpo.MovePosition(cuerpo.position + direccion * avance);
            pendiente -= avance;
            if (chocoConPared) break;
        }

        if (chocoConPared)
        {
            ReproducirAnimacion("Get Hit");
            SonidoCombate.Reproducir(sonidoHerida, transform.position, 0.6f);
            yield return new WaitForSeconds(duracionAturdimiento);
        }

        proximaEmbestida = Time.time + recargaEmbestida;
        proximoAtaque = Mathf.Max(proximoAtaque, Time.time + 0.5f);
        ReproducirAnimacion("Idle");
        embistiendo = false;
        atacando = false;
        embestidaActual = null;
    }

    private RaycastHit[] ConsultarEmbestida(Vector3 direccion, float distancia, out int cantidad)
    {
        ObtenerCapsulaEmbestida(out Vector3 inicio, out Vector3 fin, out float radio);
        cantidad = Physics.CapsuleCastNonAlloc(inicio, fin, radio, direccion, impactosEmbestida,
            distancia, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (cantidad < impactosEmbestida.Length) return impactosEmbestida;

        RaycastHit[] impactos = Physics.CapsuleCastAll(inicio, fin, radio, direccion, distancia,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        cantidad = impactos.Length;
        return impactos;
    }

    private bool EsColisionadorPropio(RaycastHit impacto) =>
        impacto.collider.attachedRigidbody == cuerpo || impacto.transform.IsChildOf(transform);

    private static bool EsParedEmbestida(RaycastHit impacto) =>
        Mathf.Abs(impacto.normal.y) < 0.65f && impacto.collider.GetComponentInParent<EsqueletoEnemigo>() == null;

    private void MostrarAvisoEmbestida(Vector3 direccion)
    {
        if (materialAvisoEmbestida == null) return;

        float longitud = alcanceEmbestida;
        RaycastHit[] impactos = ConsultarEmbestida(direccion, longitud, out int cantidad);
        for (int i = 0; i < cantidad; i++)
        {
            RaycastHit impacto = impactos[i];
            if (!EsColisionadorPropio(impacto) && EsParedEmbestida(impacto) &&
                impacto.collider.GetComponentInParent<VidaJugador>() == null)
                longitud = Mathf.Min(longitud, Mathf.Max(0f, impacto.distance - 0.05f));
        }

        int segmentos = Mathf.Max(1, Mathf.CeilToInt(longitud / 0.35f));
        var puntos = new List<Vector3>(segmentos + 1);
        for (int i = 0; i <= segmentos; i++)
        {
            Vector3 punto = cuerpo.position + direccion * (longitud * i / segmentos);
            if (ProyectarAvisoEnSuelo(punto, out Vector3 suelo))
                puntos.Add(suelo);
            else if (puntos.Count > 0)
                break;
        }

        if (puntos.Count < 2 || longitud <= 0.01f) return;

        DibujarAviso(puntos, false, anchoAvisoEmbestida);
    }

    private void DibujarAviso(List<Vector3> puntos, bool cerrar, float ancho)
    {
        if (lineaEmbestida == null)
        {
            var objeto = new GameObject("Aviso de embestida");
            objeto.transform.SetParent(transform, false);
            objeto.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            lineaEmbestida = objeto.AddComponent<LineRenderer>();
            lineaEmbestida.useWorldSpace = true;
            lineaEmbestida.alignment = LineAlignment.TransformZ;
            lineaEmbestida.sharedMaterial = materialAvisoEmbestida;
            lineaEmbestida.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lineaEmbestida.receiveShadows = false;
        }

        lineaEmbestida.loop = cerrar;
        lineaEmbestida.widthMultiplier = ancho;
        lineaEmbestida.positionCount = puntos.Count;
        lineaEmbestida.SetPositions(puntos.ToArray());
        lineaEmbestida.enabled = true;
    }

    private bool ProyectarAvisoEnSuelo(Vector3 punto, out Vector3 posicion)
    {
        int capas = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Jugador", "Enemy");
        int cantidad = Physics.RaycastNonAlloc(punto + Vector3.up * 1.5f, Vector3.down, suelosAviso,
            4f, capas, QueryTriggerInteraction.Ignore);
        float distancia = float.PositiveInfinity;
        posicion = default;

        for (int i = 0; i < cantidad; i++)
        {
            RaycastHit impacto = suelosAviso[i];
            if (EsColisionadorPropio(impacto) || impacto.normal.y < 0.65f || impacto.distance >= distancia)
                continue;

            distancia = impacto.distance;
            posicion = impacto.point + Vector3.up * 0.045f;
        }

        return !float.IsPositiveInfinity(distancia);
    }

    private void OcultarAvisoEmbestida()
    {
        if (lineaEmbestida != null) lineaEmbestida.enabled = false;
    }

    private void OnDisable()
    {
        OcultarAvisoEmbestida();
        if (pisotonActual != null)
        {
            StopCoroutine(pisotonActual);
            pisotonActual = null;
            atacando = false;
        }

        if (embestidaActual == null) return;

        StopCoroutine(embestidaActual);
        embestidaActual = null;
        embistiendo = false;
        atacando = false;
    }

    private void ObtenerCapsulaEmbestida(out Vector3 inicio, out Vector3 fin, out float radio)
    {
        Transform origen = colisionadorJefe.transform;
        Vector3 escala = origen.lossyScale;
        escala = new Vector3(Mathf.Abs(escala.x), Mathf.Abs(escala.y), Mathf.Abs(escala.z));
        int eje = colisionadorJefe.direction;
        Vector3 direccionLocal = Vector3.zero;
        direccionLocal[eje] = 1f;
        float escalaRadio = Mathf.Max(escala[(eje + 1) % 3], escala[(eje + 2) % 3]);
        float radioCollider = colisionadorJefe.radius * escalaRadio;
        float semieje = Mathf.Max(0f, colisionadorJefe.height * escala[eje] * 0.5f - radioCollider);
        Vector3 centro = origen.TransformPoint(colisionadorJefe.center);
        Vector3 extremo = origen.TransformDirection(direccionLocal) * semieje;
        inicio = centro - extremo;
        fin = centro + extremo;
        radio = Mathf.Max(0.01f, radioCollider - 0.04f);
    }

    private void OrientarJefe(Vector3 direccion, float factor)
    {
        direccion.y = 0f;
        if (direccion.sqrMagnitude < 0.001f) return;

        Quaternion giro = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direccion), factor);
        cuerpo.rotation = giro;
        transform.rotation = giro;
    }

    private void MirarAlJugador()
    {
        if (jugador != null)
            OrientarJefe(jugador.position - cuerpo.position, 1f);
    }

    private void BuscarColliderJugador()
    {
        if (jugador == null || colisionadorJugador != null) return;
        colisionadorJugador = jugador.GetComponent<Collider>();
        if (colisionadorJugador == null) colisionadorJugador = jugador.GetComponentInChildren<Collider>();
        if (colisionadorJugador == null) colisionadorJugador = jugador.GetComponentInParent<Collider>();
    }

    private bool JugadorAlAlcanceCercano()
    {
        if (jugador == null) return false;
        BuscarColliderJugador();
        if (colisionadorJefe != null && colisionadorJugador != null)
        {
            Vector3 puntoJefe = colisionadorJefe.ClosestPoint(jugador.position);
            Vector3 puntoJugador = colisionadorJugador.ClosestPoint(transform.position);
            return Vector3.Distance(puntoJefe, puntoJugador) <= margenContactoAtaque;
        }
        Vector3 diferencia = jugador.position - transform.position;
        diferencia.y = 0f;
        return diferencia.magnitude <= distanciaAtaqueCercano;
    }

    private void Mover(Vector3 direccion, float velocidad)
    {
        transform.position += direccion * velocidad * Time.deltaTime;
        ReproducirSiCambio("Walk");

        if (sonidoPaso != null && velocidad > 0f && Time.time >= proximoPaso)
        {
            SonidoCombate.Reproducir(sonidoPaso, transform.position, 0.52f);
            proximoPaso = Time.time + Mathf.Max(intervaloPasos, sonidoPaso.length);
        }
    }

    private void ReproducirSiCambio(string nombreEstado)
    {
        if (animator == null) return;
        int hash = Animator.StringToHash(nombreEstado);
        if (animator.GetCurrentAnimatorStateInfo(0).shortNameHash != hash)
            ReproducirAnimacion(nombreEstado);
    }

    private void PararAnimacionMovimiento()
    {
        if (!atacando) ReproducirSiCambio("Idle");
    }

    private bool IntentarRugirEnPausa()
    {
        if (sonidoRugido == null || animator == null ||
            Time.time < proximoRugido || Time.time >= proximoAtaque)
            return false;

        proximoRugido = Time.time + intervaloRugidos;
        atacando = true;
        ReproducirAnimacion("Scream");
        SonidoCombate.Reproducir(sonidoRugido, transform.position, 0.6f);
        StartCoroutine(FinTransicionFase());
        return true;
    }

    private void IntentarAtaqueCercano()
    {
        if (Time.time < proximoAtaque) return;
        proximoAtaque = Time.time + recargaAtaqueCercano;
        StartCoroutine(AtaqueCercano());
    }

    private IEnumerator AtaqueCercano()
    {
        atacando = true;
        MirarAlJugador();
        ReproducirAnimacion("Basic Attack");
        SonidoCombate.Reproducir(sonidoAtaqueCercano, transform.position, 0.62f);
        yield return new WaitForSeconds(demoraImpactoCercano);

        if (JugadorAlAlcanceCercano())
        {
            if (vidaJugador == null) vidaJugador = jugador.GetComponentInParent<VidaJugador>();
            if (vidaJugador == null) vidaJugador = jugador.GetComponentInChildren<VidaJugador>();
            if (vidaJugador != null) vidaJugador.RecibirDanio(danioCercano);
        }

        yield return new WaitForSeconds(0.35f);
        ReproducirAnimacion("Idle");
        atacando = false;
    }

    private void IntentarAtaqueDistancia()
    {
        if (Time.time < proximoAtaque || prefabProyectil == null) return;
        proximoAtaque = Time.time + recargaDisparo;
        StartCoroutine(AtaqueDistancia());
    }

    private IEnumerator AtaqueDistancia()
    {
        atacando = true;
        MirarAlJugador();
        ReproducirAnimacion("Basic Attack");
        yield return new WaitForSeconds(demoraDisparo);

        if (jugador != null && prefabProyectil != null)
        {
            MirarAlJugador();
            Vector3 origen = puntoDisparo != null ? puntoDisparo.position : transform.position + Vector3.up;
            Vector3 direccion = jugador.position + Vector3.up - origen;
            direccion.y = 0f;
            if (direccion.sqrMagnitude > 0.001f)
            {
                GameObject objetoProyectil = Instantiate(prefabProyectil, origen, Quaternion.LookRotation(direccion));
                ProyectilJefe proyectil = objetoProyectil.GetComponent<ProyectilJefe>();
                if (proyectil == null)
                    proyectil = objetoProyectil.AddComponent<ProyectilJefe>();
                proyectil.Configurar(direccion.normalized, velocidadProyectil, danioProyectil, transform);
                SonidoCombate.Reproducir(sonidoDisparo, origen, 0.48f);
            }
        }

        yield return new WaitForSeconds(0.3f);
        ReproducirAnimacion("Idle");
        atacando = false;
    }

    public void RecibirDanio(float cantidad)
    {
        cantidad *= 0.5f;
        if (!activado || muerto || cantidad <= 0f) return;
        vidaActual = Mathf.Max(0f, vidaActual - cantidad);
        efectoImpacto.MostrarFlash();
        proximoRugido = Mathf.Max(proximoRugido, Time.time + 2f);

        if (vidaActual <= 0f)
        {
            Morir();
            return;
        }

        if (sonidoHerida != null && !atacando && Time.time >= proximoSonidoHerida)
        {
            SonidoCombate.Reproducir(sonidoHerida, transform.position, 0.43f);
            proximoSonidoHerida = Time.time + Mathf.Max(0.85f, sonidoHerida.length);
        }

        if (!embistiendo && DebeIniciarFaseDos())
            IniciarFaseDos();
    }

    private bool DebeIniciarFaseDos() => !faseDos && vidaActual <= vidaMaxima * umbralFaseDos;

    private void IniciarFaseDos()
    {
        faseDos = true;
        atacando = true;
        StopAllCoroutines();
        pisotonActual = null;
        OcultarAvisoEmbestida();
        ReproducirAnimacion("Scream");
        InvocarOleada();
        StartCoroutine(FinTransicionFase());
    }

    private void InvocarOleada()
    {
        proximaInvocacion = Time.time + Mathf.Max(0.1f, intervaloInvocacionEsqueletos);
        InvocarEsqueletos();
    }

    private IEnumerator FinTransicionFase()
    {
        yield return new WaitForSeconds(1.2f);
        ReproducirAnimacion("Idle");
        atacando = false;
    }

    private void InvocarEsqueletos()
    {
        if (prefabEsqueleto == null)
        {
            Debug.LogWarning("JefeRedBoar: asigna el prefab del esqueleto para la fase 2.", this);
            return;
        }

        bool invocarMago = oleadaConMago && prefabMago != null &&
            (magoInvocado == null || magoInvocado.EstaMuerto);
        if (cantidadEsqueletos > 0) oleadaConMago = !oleadaConMago;

        List<Vector3> posicionesUsadas = new List<Vector3>();
        int puntosDisponibles = puntosSpawn != null ? puntosSpawn.Length : 0;

        for (int i = 0; i < cantidadEsqueletos; i++)
        {
            Transform punto = puntosDisponibles > 0 ? puntosSpawn[i % puntosDisponibles] : null;
            Vector3 origen = punto != null
                ? punto.position
                : transform.position + Quaternion.Euler(0f, i * (360f / Mathf.Max(1, cantidadEsqueletos)), 0f) * Vector3.forward * 4f;

            Vector3 posicion = origen;
            bool esMago = invocarMago && i == cantidadEsqueletos - 1;
            if (esMago && jugador != null && puntosSpawn != null)
            {
                foreach (Transform puntoMago in puntosSpawn)
                {
                    if (puntoMago != null && (puntoMago.position - jugador.position).sqrMagnitude >
                        (origen - jugador.position).sqrMagnitude)
                        origen = puntoMago.position;
                }
                posicion = origen;
            }

            bool necesitaSeparacion = false;
            foreach (Vector3 usada in posicionesUsadas)
            {
                if (Vector3.Distance(origen, usada) < separacionSpawnEsqueletos)
                {
                    necesitaSeparacion = true;
                    break;
                }
            }
            if (necesitaSeparacion && separacionSpawnEsqueletos > 0f)
            {
                // Si se reutiliza un punto, prueba posiciones alrededor para que no se apilen.
                for (int intento = 0; intento < 12; intento++)
                {
                    float radio = separacionSpawnEsqueletos * (1f + intento * 0.25f);
                    Vector2 desplazamiento = UnityEngine.Random.insideUnitCircle.normalized * radio;
                    Vector3 candidata = origen + new Vector3(desplazamiento.x, 0f, desplazamiento.y);
                    bool suficientementeSeparada = true;
                    foreach (Vector3 usada in posicionesUsadas)
                    {
                        if (Vector3.Distance(candidata, usada) < separacionSpawnEsqueletos)
                        {
                            suficientementeSeparada = false;
                            break;
                        }
                    }
                    if (suficientementeSeparada)
                    {
                        posicion = candidata;
                        break;
                    }
                }
            }
            if (esMago)
            {
                if (BuscarPosicionMago(origen, posicionesUsadas, out Vector3 posicionSegura))
                    posicion = posicionSegura;
                else
                    esMago = false;
            }

            posicionesUsadas.Add(posicion);

            Vector3 direccion = jugador != null
                ? Vector3.ProjectOnPlane(jugador.position - posicion, Vector3.up)
                : transform.forward;
            Quaternion rotacion = direccion.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(direccion)
                : transform.rotation;

            EsqueletoEnemigo enemigo = Instantiate(esMago ? prefabMago : prefabEsqueleto, posicion, rotacion);
            if (esMago) magoInvocado = enemigo;
            if (jugador != null) enemigo.ConfigurarObjetivo(jugador);
        }
    }

    private bool BuscarPosicionMago(Vector3 origen, List<Vector3> posicionesUsadas, out Vector3 posicion)
    {
        const float radio = 0.4f;
        const float altura = 1.45f;
        int mascaraSuelo = BolaFuego.MascaraObstaculos;

        for (int intento = 0; intento <= 16; intento++)
        {
            int anillo = intento <= 8 ? 1 : 2;
            Vector3 desplazamiento = intento == 0 ? Vector3.zero :
                Quaternion.Euler(0f, (intento - 1) * 45f, 0f) * Vector3.forward * (anillo * 1.25f);
            Vector3 candidato = origen + desplazamiento;

            if (!Physics.Raycast(candidato + Vector3.up, Vector3.down, out RaycastHit suelo,
                    2.5f, mascaraSuelo, QueryTriggerInteraction.Ignore) || suelo.normal.y < 0.65f)
                continue;

            candidato.y = suelo.point.y + 0.08f;
            bool libre = true;
            foreach (Vector3 usada in posicionesUsadas)
            {
                if ((usada - candidato).sqrMagnitude >= separacionSpawnEsqueletos * separacionSpawnEsqueletos)
                    continue;
                libre = false;
                break;
            }

            if (!libre || (jugador != null && (jugador.position - candidato).sqrMagnitude < 6.25f) ||
                Physics.CheckCapsule(candidato + Vector3.up * radio, candidato + Vector3.up * (altura - radio),
                    radio, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                Physics.Linecast(origen + Vector3.up * 0.5f, candidato + Vector3.up * 0.5f,
                    mascaraSuelo, QueryTriggerInteraction.Ignore))
                continue;

            posicion = candidato;
            return true;
        }

        posicion = origen;
        return false;
    }

    private void Morir()
    {
        muerto = true;
        OcultarAvisoEmbestida();
        embestidaActual = null;
        pisotonActual = null;
        AlMorir?.Invoke();
        StopAllCoroutines();
        DetenerEnemigosRestantes();
        Collider[] colliders = GetComponentsInChildren<Collider>();
        foreach (Collider c in colliders) c.enabled = false;
        SonidoCombate.Reproducir(sonidoMuerte, transform.position, 0.68f);
        StartCoroutine(FinalizarMuerte());
    }

    private IEnumerator FinalizarMuerte()
    {
        float inicio = Time.time;
        int muerteHash = Animator.StringToHash("Die");
        if (animator != null && animator.isActiveAndEnabled)
        {
            // La muerte debe avanzar aunque el jefe haya quedado fuera de cámara.
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            ReproducirAnimacion("Die");
            yield return null;

            AnimatorStateInfo estado = animator.GetCurrentAnimatorStateInfo(0);
            if (estado.shortNameHash == muerteHash)
            {
                while (estado.shortNameHash == muerteHash && estado.normalizedTime < 1f)
                {
                    yield return null;
                    if (!animator.isActiveAndEnabled) break;
                    estado = animator.GetCurrentAnimatorStateInfo(0);
                }
            }
            else
            {
                yield return new WaitForSeconds(Mathf.Max(0.1f, destruirTrasMorir));
            }
        }

        AlTerminarAnimacionMuerte?.Invoke();
        if (destruirTrasMorir > 0f)
            Destroy(gameObject, Mathf.Max(0f, destruirTrasMorir - (Time.time - inicio)));
    }

    private void DetenerEnemigosRestantes()
    {
        SpawnerEnemigo[] spawners = FindObjectsByType<SpawnerEnemigo>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );
        foreach (SpawnerEnemigo spawner in spawners)
            if (spawner != null) spawner.DesactivarSpawning();

        EsqueletoEnemigo[] esqueletos = FindObjectsByType<EsqueletoEnemigo>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );
        foreach (EsqueletoEnemigo esqueleto in esqueletos)
            if (esqueleto != null) esqueleto.MorirPorDerrotaJefe();
    }
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(puntoAtaque != null ? puntoAtaque.position : transform.position + transform.forward, radioAtaqueCercano);
    }
}



























