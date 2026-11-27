using System.Collections;
using UnityEngine;

public class PuertaProgresion : MonoBehaviour
{
    [Header("Llave (opcional)")]
    [SerializeField] private string llaveRequerida;

    [Header("Apertura")]
    [SerializeField] private Animator animator;
    [SerializeField] private string triggerAbrir = "Abrir";
    [SerializeField] private Transform hojaPuerta;
    [SerializeField] private Transform pivoteBisagra;
    [SerializeField] private Vector3 rotacionAbiertaLocal = new Vector3(0f, 90f, 0f);
    [SerializeField] private float duracionApertura = 1f;
    [SerializeField] private Collider colisionadorPuerta;
    [Tooltip("Habitación que se activa cuando esta puerta queda abierta.")]
    [SerializeField] private GameObject habitacionDestino;
    [SerializeField, Min(0f)] private float retrasoMostrarHabitacion = 1f;

    private LlavesJugador inventario;
    private Quaternion rotacionCerrada;
    private Quaternion rotacionCerradaMundo;
    private Vector3 posicionCerradaMundo;
    private bool abierta;

    private void Awake()
    {
        if (hojaPuerta == null) hojaPuerta = transform;
        if (colisionadorPuerta == null) colisionadorPuerta = GetComponent<Collider>();
        rotacionCerrada = hojaPuerta.localRotation;
        rotacionCerradaMundo = hojaPuerta.rotation;
        posicionCerradaMundo = hojaPuerta.position;
        if (animator == null) animator = GetComponent<Animator>();

        // Mantiene oculta la habitación destino mientras esta puerta siga cerrada.
        if (habitacionDestino != null)
            habitacionDestino.SetActive(false);
    }

    private void Update()
    {
        if (abierta || string.IsNullOrWhiteSpace(llaveRequerida)) return;
        if (inventario == null)
        {
            GameObject jugador = GameObject.FindGameObjectWithTag("Player");
            if (jugador != null)
            {
                inventario = jugador.GetComponentInParent<LlavesJugador>();
                if (inventario == null) inventario = jugador.GetComponentInChildren<LlavesJugador>();
            }
        }

        if (inventario != null && inventario.TieneLlave(llaveRequerida))
            Abrir();
    }

    public void Abrir()
    {
        if (abierta) return;
        abierta = true;
        SonidoCombate.ReproducirEvento("DoorSound_Apertura", hojaPuerta.position, 0.55f);
        if (colisionadorPuerta != null) colisionadorPuerta.enabled = false;

        if (habitacionDestino != null)
            StartCoroutine(MostrarHabitacionAlAbrir());

        if (TieneTriggerAbrir())
            animator.SetTrigger(triggerAbrir);
        else
            StartCoroutine(AbrirGirando());
    }

    private IEnumerator MostrarHabitacionAlAbrir()
    {
        if (retrasoMostrarHabitacion > 0f)
            yield return new WaitForSeconds(retrasoMostrarHabitacion);

        if (habitacionDestino != null)
            habitacionDestino.SetActive(true);
    }

    private bool TieneTriggerAbrir()
    {
        if (animator == null || string.IsNullOrWhiteSpace(triggerAbrir)) return false;
        foreach (AnimatorControllerParameter parametro in animator.parameters)
            if (parametro.name == triggerAbrir && parametro.type == AnimatorControllerParameterType.Trigger)
                return true;
        return false;
    }

    private IEnumerator AbrirGirando()
    {
        float tiempo = 0f;

        if (pivoteBisagra != null)
        {
            Quaternion deltaFinal = Quaternion.AngleAxis(
                rotacionAbiertaLocal.y,
                pivoteBisagra.up
            );
            Quaternion rotacionFinal = deltaFinal * rotacionCerradaMundo;
            Vector3 posicionFinal = pivoteBisagra.position +
                deltaFinal * (posicionCerradaMundo - pivoteBisagra.position);

            while (tiempo < duracionApertura)
            {
                tiempo += Time.deltaTime;
                float t = Mathf.Clamp01(tiempo / duracionApertura);
                hojaPuerta.position = Vector3.Lerp(posicionCerradaMundo, posicionFinal, t);
                hojaPuerta.rotation = Quaternion.Slerp(rotacionCerradaMundo, rotacionFinal, t);
                yield return null;
            }

            hojaPuerta.SetPositionAndRotation(posicionFinal, rotacionFinal);
            yield break;
        }

        Quaternion destino = rotacionCerrada * Quaternion.Euler(rotacionAbiertaLocal);
        while (tiempo < duracionApertura)
        {
            tiempo += Time.deltaTime;
            hojaPuerta.localRotation = Quaternion.Slerp(
                rotacionCerrada,
                destino,
                Mathf.Clamp01(tiempo / duracionApertura)
            );
            yield return null;
        }
        hojaPuerta.localRotation = destino;
    }
}







