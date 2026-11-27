using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ActivadorEntradaJefe : MonoBehaviour
{
    [SerializeField] private JefeRedBoar jefe;
    [SerializeField] private MusicaCombateJefe musicaCombate;
    [SerializeField] private bool desactivarTrasActivar = true;
    [Tooltip("Collider sólido que cierra la entrada mientras el jefe está vivo. Déjalo desactivado en la escena.")]
    [SerializeField] private Collider barreraEntrada;
    [SerializeField, Min(0f)] private float demoraCierreEntrada = 0.35f;

    private bool activado;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
        if (barreraEntrada != null)
        {
            barreraEntrada.isTrigger = false;
            barreraEntrada.enabled = false;
        }
    }

    private void OnEnable()
    {
        if (jefe != null)
        {
            jefe.AlMorir += DesbloquearEntrada;
            jefe.AlTerminarAnimacionMuerte += TerminarMusicaCombate;
        }
    }

    private void OnDisable()
    {
        if (jefe != null)
        {
            jefe.AlMorir -= DesbloquearEntrada;
            jefe.AlTerminarAnimacionMuerte -= TerminarMusicaCombate;
        }
    }

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (activado || jefe == null || other.GetComponentInParent<VidaJugador>() == null)
            return;

        activado = true;
        if (barreraEntrada != null)
            StartCoroutine(CerrarEntradaDespuesDePausa());

        jefe.ActivarJefe();
        if (musicaCombate != null && jefe.EstaActivado && !jefe.EstaMuerto)
            musicaCombate.Iniciar();

        if (desactivarTrasActivar)
            GetComponent<Collider>().enabled = false;
    }

    private IEnumerator CerrarEntradaDespuesDePausa()
    {
        if (demoraCierreEntrada > 0f)
            yield return new WaitForSeconds(demoraCierreEntrada);
        if (jefe != null && !jefe.EstaMuerto && barreraEntrada != null)
            barreraEntrada.enabled = true;
    }

    private void DesbloquearEntrada()
    {
        if (barreraEntrada != null)
            barreraEntrada.enabled = false;
    }

    private void TerminarMusicaCombate()
    {
        if (musicaCombate != null)
            musicaCombate.Terminar();
    }
}
