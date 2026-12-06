using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public sealed class MusicaCombateJefe : MonoBehaviour
{
    [SerializeField] private AudioSource fuenteAmbiente;
    [SerializeField] private AudioSource fuenteCombate;
    private bool enCombate;

    private void Awake()
    {
        if (fuenteAmbiente != null) fuenteAmbiente.volume *= PreferenciasAudio.Musica;
        if (fuenteCombate != null && fuenteCombate != fuenteAmbiente)
            fuenteCombate.volume *= PreferenciasAudio.Musica;
    }

    public void Iniciar()
    {
        if (enCombate || fuenteAmbiente == null || fuenteCombate == null ||
            fuenteAmbiente == fuenteCombate || fuenteCombate.clip == null) return;

        fuenteAmbiente.Pause();
        enCombate = true;
        fuenteCombate.Play();
    }

    public void Terminar()
    {
        if (!enCombate) return;

        enCombate = false;
        fuenteCombate.Stop();
        fuenteAmbiente.UnPause();
    }
}
