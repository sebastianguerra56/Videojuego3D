using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class VidaJugador : MonoBehaviour
{
    [Header("Vida")]
    [SerializeField] private float vidaMaxima = 100f;

    [Header("Muerte y reinicio")]
    [SerializeField] private Animator animator;
    [SerializeField] private string parametroMuerte = "Muerte";
    [SerializeField] private string estadoMuerte = "Death_A";
    [SerializeField] private float esperaMuerteSinAnimacion = 2.5f;

    [SerializeField] private PantallaMuerte pantallaMuerte;

    private float vidaActual;
    private bool muerteEnProceso;
    private Jugador controlJugador;

    public float VidaActual => vidaActual;
    public float VidaMaxima => vidaMaxima;
    public bool EstaMuerto => muerteEnProceso;

    private void Awake()
    {
        vidaActual = vidaMaxima;
        controlJugador = GetComponent<Jugador>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>(true);
    }

    public bool RecuperarVida(float cantidad)
    {
        if (muerteEnProceso || cantidad <= 0f || vidaActual >= vidaMaxima)
            return false;

        vidaActual = Mathf.Min(vidaMaxima, vidaActual + cantidad);
        return true;
    }

    public void RecibirDanio(float cantidad)
    {
        if (muerteEnProceso || cantidad <= 0f || (controlJugador != null && controlJugador.EstaEnDash)) return;

        vidaActual = Mathf.Max(0f, vidaActual - cantidad);
        Debug.Log($"Vida del jugador: {vidaActual}/{vidaMaxima}");

        if (vidaActual <= 0f)
            StartCoroutine(Morir());
    }

    private IEnumerator Morir()
    {
        muerteEnProceso = true;

        // Desactiva controles y movimiento, dejando activo el Animator del modelo.
        if (controlJugador != null) controlJugador.enabled = false;

        Rigidbody cuerpo = GetComponent<Rigidbody>();
        if (cuerpo != null)
        {
            cuerpo.linearVelocity = Vector3.zero;
            cuerpo.angularVelocity = Vector3.zero;
            cuerpo.isKinematic = true;
        }

        Collider[] colliders = GetComponents<Collider>();
        foreach (Collider col in colliders)
            col.enabled = false;

        bool seReprodujoAnimacion = IntentarReproducirMuerte();

        if (seReprodujoAnimacion && animator != null)
        {
            int hashEstado = Animator.StringToHash(estadoMuerte);
            float tiempoLimite = Time.time + 1.5f;
            bool entroEnEstadoMuerte = false;

            // Espera a que la transición entre realmente al estado de muerte.
            while (Time.time < tiempoLimite)
            {
                AnimatorStateInfo estado = animator.GetCurrentAnimatorStateInfo(0);
                if (estado.shortNameHash == hashEstado || estado.IsName(estadoMuerte))
                {
                    entroEnEstadoMuerte = true;
                    float duracion = Mathf.Max(0.1f, estado.length / Mathf.Max(0.01f, animator.speed));
                    float finAnimacion = Time.unscaledTime + duracion + 0.25f;
                    while (animator.isActiveAndEnabled && estado.shortNameHash == hashEstado &&
                           estado.normalizedTime < 1f && Time.unscaledTime < finAnimacion)
                    {
                        yield return null;
                        estado = animator.GetCurrentAnimatorStateInfo(0);
                    }
                    break;
                }
                yield return null;
            }

            if (!entroEnEstadoMuerte)
                yield return new WaitForSeconds(esperaMuerteSinAnimacion);
        }
        else
        {
            yield return new WaitForSeconds(esperaMuerteSinAnimacion);
        }

        if (pantallaMuerte != null)
        {
            pantallaMuerte.Mostrar();
            yield break;
        }

        Scene escenaActual = SceneManager.GetActiveScene();
        SceneManager.LoadScene(escenaActual.buildIndex);
    }

    private bool IntentarReproducirMuerte()
    {
        if (animator == null)
        {
            Debug.LogWarning("VidaJugador: no se encontró Animator; se usará la espera configurada.", this);
            return false;
        }

        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        bool tieneParametro = false;
        foreach (AnimatorControllerParameter parametro in animator.parameters)
        {
            if (parametro.name != parametroMuerte) continue;
            tieneParametro = true;
            if (parametro.type == AnimatorControllerParameterType.Bool)
                animator.SetBool(parametroMuerte, true);
            else if (parametro.type == AnimatorControllerParameterType.Trigger)
                animator.SetTrigger(parametroMuerte);
            break;
        }

        int hashEstado = Animator.StringToHash(estadoMuerte);
        bool tieneEstado = animator.HasState(0, hashEstado)
            || animator.HasState(0, Animator.StringToHash("Base Layer." + estadoMuerte));

        if (!tieneParametro && tieneEstado)
            animator.Play(hashEstado, 0, 0f);
        else if (!tieneParametro && !tieneEstado)
            Debug.LogWarning($"VidaJugador: no se encontró el parámetro '{parametroMuerte}' ni el estado '{estadoMuerte}'.", this);

        return tieneParametro || tieneEstado;
    }
}

