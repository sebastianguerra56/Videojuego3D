using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class EsqueletoEnemigo : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform objetivo;
    [SerializeField] private Animator animator;
    [SerializeField] private HitboxArmaEsqueleto hitboxArma;

    [Header("Persecución")]
    [SerializeField] private float distanciaDeteccion = 15f;
    [SerializeField] private float velocidad = 3f;
    [SerializeField] private float velocidadGiro = 10f;
    [SerializeField] private AudioClip sonidoPaso;
    [SerializeField, Min(0.1f)] private float intervaloPasos = 0.55f;
    [SerializeField, Range(0f, 1f)] private float volumenPasos = 0.14f;

    [Header("Ataque")]
    [SerializeField] private float distanciaAtaque = 1.8f;
    [SerializeField] private float tiempoEntreAtaques = 1.5f;

    [Header("Vida")]
    [SerializeField] private float vidaMaxima = 50f;
    [SerializeField] private float destruirTrasMorir = 5f;

    [Header("Objeto al morir")][SerializeField] private GameObject objetoAlMorir;
    [SerializeField] private Transform puntoSoltar;

    private Rigidbody cuerpo;
    private float vidaActual;
    private float proximoAtaque;
    private float proximoPaso;
    private bool muerto;
    private float tiempoEmpujado;
    private EfectoImpactoEnemigo efectoImpacto;

    private static readonly int VelocidadID = Animator.StringToHash("Velocidad");
    private static readonly int AtacarID = Animator.StringToHash("Atacar");
    private static readonly int MorirID = Animator.StringToHash("Morir");
    private static readonly int ImpactoID = Animator.StringToHash("Impacto");
    public bool EstaMuerto => muerto;
    public event System.Action<EsqueletoEnemigo> AlMorir;

    public void ConfigurarObjetivo(Transform nuevoObjetivo)
    {
        objetivo = nuevoObjetivo;
    }

    private void Awake()
    {
        efectoImpacto = GetComponent<EfectoImpactoEnemigo>();
        cuerpo = GetComponent<Rigidbody>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (objetivo == null)
        {
            GameObject jugador = GameObject.FindGameObjectWithTag("Player");

            if (jugador != null)
                objetivo = jugador.transform;
        }

        cuerpo.constraints |= RigidbodyConstraints.FreezeRotationX
                            | RigidbodyConstraints.FreezeRotationZ;

        vidaActual = vidaMaxima;
    }
    public void ActivarGolpeArma()
    {
        if (hitboxArma != null)
            hitboxArma.ActivarGolpe();
    }

    public void DesactivarGolpeArma()
    {
        if (hitboxArma != null)
            hitboxArma.DesactivarGolpe();
    }

    private void FixedUpdate()
    {
        if (muerto || objetivo == null)
            return;

        Vector3 haciaObjetivo = objetivo.position - cuerpo.position;
        haciaObjetivo.y = 0f;

        float distancia = haciaObjetivo.magnitude;

        if (distancia > distanciaDeteccion)
        {
            DetenerMovimiento();
            return;
        }

        if (haciaObjetivo.sqrMagnitude > 0.001f)
        {
            Quaternion giroObjetivo = Quaternion.LookRotation(haciaObjetivo);

            cuerpo.MoveRotation(Quaternion.Slerp(
                cuerpo.rotation,
                giroObjetivo,
                velocidadGiro * Time.fixedDeltaTime
            ));
        }
        if (tiempoEmpujado > 0f)
        {
            tiempoEmpujado -= Time.fixedDeltaTime;

            if (animator != null)
                animator.SetFloat(VelocidadID, 0f);

            return;
        }

        if (distancia <= distanciaAtaque)
        {
            DetenerMovimiento();
            IntentarAtacar();
        }
        else
        {
            MoverHacia(haciaObjetivo.normalized);
        }
    }

    private void MoverHacia(Vector3 direccion)
    {
        cuerpo.linearVelocity = new Vector3(
            direccion.x * velocidad,
            cuerpo.linearVelocity.y,
            direccion.z * velocidad
        );

        if (animator != null)
            animator.SetFloat(VelocidadID, velocidad);

        if (sonidoPaso != null && velocidad > 0f && Time.time >= proximoPaso)
        {
            SonidoCombate.Reproducir(sonidoPaso, cuerpo.position, volumenPasos);
            proximoPaso = Time.time + Mathf.Max(intervaloPasos, sonidoPaso.length);
        }
    }

    private void DetenerMovimiento()
    {
        cuerpo.linearVelocity = new Vector3(
            0f,
            cuerpo.linearVelocity.y,
            0f
        );

        if (animator != null)
            animator.SetFloat(VelocidadID, 0f);
    }

    private void IntentarAtacar()
    {
        if (Time.time < proximoAtaque)
            return;

        proximoAtaque = Time.time + tiempoEntreAtaques;

        if (animator != null)
            animator.SetTrigger(AtacarID);
    }

    public void RecibirDanio(float cantidad)
    {
        if (muerto)
            return;

        vidaActual -= cantidad;

        if (vidaActual <= 0f)
            Morir();
    }

    public void MorirPorDerrotaJefe()
    {
        Morir(false, false);
    }

    private void Morir()
    {
        Morir(true, true);
    }

    private void Morir(bool soltarObjeto, bool notificarMuerte)
    {
        if (muerto) return;
        muerto = true;
        if (notificarMuerte) AlMorir?.Invoke(this);
        if (soltarObjeto && objetoAlMorir != null)
        {
            Vector3 posicion = puntoSoltar != null ? puntoSoltar.position : transform.position + Vector3.up * 0.5f;
            GameObject objeto = Instantiate(objetoAlMorir, posicion, Quaternion.identity);
            if (objeto.TryGetComponent(out LlaveRecogible llave))
                llave.ReproducirAparicion();
        }
        cuerpo.linearVelocity = Vector3.zero;
        cuerpo.isKinematic = true;

        Collider colisionador = GetComponent<Collider>();
        if (colisionador != null)
            colisionador.enabled = false;

        if (animator != null)
            animator.SetTrigger(MorirID);

        if (destruirTrasMorir > 0f)
            Destroy(gameObject, destruirTrasMorir);
    }

    public void RecibirPoder(
    float cantidad,
    Vector3 centroExplosion,
    float fuerza,
    float duracionEmpuje)
    {
        if (muerto)
            return;

        RecibirDanio(cantidad);

        // Si el daño lo derrotó, no empujamos su Rigidbody ya inactivo.
        if (muerto)
            return;

        if (animator != null)
            animator.SetTrigger(ImpactoID);

        Vector3 direccion = transform.position - centroExplosion;
        direccion.y = 0f;

        if (direccion.sqrMagnitude < 0.001f)
            direccion = transform.forward;

        cuerpo.AddForce(
            direccion.normalized * fuerza,
            ForceMode.Impulse
        );

        tiempoEmpujado = Mathf.Max(tiempoEmpujado, duracionEmpuje);

        if (efectoImpacto != null)
            efectoImpacto.MostrarFlash();
    }
}


