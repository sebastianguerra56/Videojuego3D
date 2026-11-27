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

    private Rigidbody cuerpo;
    private Collider colisionadorJefe;
    private Collider colisionadorJugador;
    private float vidaActual;
    private bool faseDos;
    private bool activado;
    private bool muerto;
    private bool atacando;
    private float proximoAtaque;
    private float proximaInvocacion;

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
        vidaActual = vidaMaxima;
        cuerpo = GetComponent<Rigidbody>();
        colisionadorJefe = GetComponent<Collider>();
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
        if (!activado || muerto) return;

        if (faseDos && prefabEsqueleto != null && Time.time >= proximaInvocacion)
            InvocarOleada();

        if (jugador == null) return;

        Vector3 haciaJugador = jugador.position - transform.position;
        haciaJugador.y = 0f;
        float distancia = haciaJugador.magnitude;

        if (!atacando && haciaJugador.sqrMagnitude > 0.001f)
        {
            Transform referenciaFrontal = puntoDisparo != null ? puntoDisparo : puntoAtaque;
            Vector3 frenteModelo = referenciaFrontal != null
                ? referenciaFrontal.position - transform.position
                : transform.forward;
            frenteModelo = Vector3.ProjectOnPlane(frenteModelo, Vector3.up);
            if (frenteModelo.sqrMagnitude < 0.001f) frenteModelo = transform.forward;
            Quaternion ajuste = Quaternion.FromToRotation(frenteModelo, haciaJugador);
            Quaternion giro = ajuste * transform.rotation;
            transform.rotation = Quaternion.Slerp(transform.rotation, giro, velocidadGiro * Time.deltaTime);
        }

        if (atacando) return;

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
        ReproducirAnimacion("Basic Attack");
        yield return new WaitForSeconds(demoraDisparo);

        if (jugador != null && prefabProyectil != null)
        {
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
        if (!activado || muerto || cantidad <= 0f) return;
        vidaActual = Mathf.Max(0f, vidaActual - cantidad);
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

        if (!faseDos && vidaActual <= vidaMaxima * umbralFaseDos)
            IniciarFaseDos();
    }

    private void IniciarFaseDos()
    {
        faseDos = true;
        atacando = true;
        StopAllCoroutines();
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

        List<Vector3> posicionesUsadas = new List<Vector3>();
        int puntosDisponibles = puntosSpawn != null ? puntosSpawn.Length : 0;

        for (int i = 0; i < cantidadEsqueletos; i++)
        {
            Transform punto = puntosDisponibles > 0 ? puntosSpawn[i % puntosDisponibles] : null;
            Vector3 origen = punto != null
                ? punto.position
                : transform.position + Quaternion.Euler(0f, i * (360f / Mathf.Max(1, cantidadEsqueletos)), 0f) * Vector3.forward * 4f;

            Vector3 posicion = origen;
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
            posicionesUsadas.Add(posicion);

            Vector3 direccion = jugador != null
                ? Vector3.ProjectOnPlane(jugador.position - posicion, Vector3.up)
                : transform.forward;
            Quaternion rotacion = direccion.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(direccion)
                : transform.rotation;

            EsqueletoEnemigo enemigo = Instantiate(prefabEsqueleto, posicion, rotacion);
            if (jugador != null) enemigo.ConfigurarObjetivo(jugador);
        }
    }

    private void Morir()
    {
        muerto = true;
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



























