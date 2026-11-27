using UnityEngine;

[RequireComponent(typeof(Collider))]
public class LlaveRecogible : MonoBehaviour
{
    [SerializeField] private string idLlave = "";
    private Collider colisionador;

    private void Awake()
    {
        colisionador = GetComponent<Collider>();
        colisionador.isTrigger = true;
    }

    public void ReproducirAparicion()
    {
        SonidoCombate.ReproducirEvento("LlaveAparece", transform.position, 0.7f);
    }

    private void OnTriggerEnter(Collider other)
    {
        VidaJugador vida = other.GetComponentInParent<VidaJugador>();
        if (vida == null) return;

        LlavesJugador llaves = vida.GetComponent<LlavesJugador>();
        if (llaves == null) llaves = vida.gameObject.AddComponent<LlavesJugador>();

        llaves.AgregarLlave(idLlave);
        Destroy(gameObject);
    }
}
