using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class SonidoBotonUI : MonoBehaviour, IPointerEnterHandler
{
    private static AudioSource reproductor;

    private Button boton;
    private AudioClip hover;
    private AudioClip clic;

    public void Configurar(Button destino, AudioClip sonidoHover, AudioClip sonidoClic)
    {
        if (boton != null) boton.onClick.RemoveListener(ReproducirClic);
        boton = destino;
        hover = sonidoHover;
        clic = sonidoClic;
        boton.onClick.AddListener(ReproducirClic);
    }

    public void OnPointerEnter(PointerEventData evento)
    {
        if (boton != null && boton.isActiveAndEnabled && boton.IsInteractable())
            Reproducir(hover, 0.25f);
    }

    private void ReproducirClic()
    {
        if (boton != null && boton.isActiveAndEnabled && boton.IsInteractable())
            Reproducir(clic, 0.55f);
    }

    private static void Reproducir(AudioClip clip, float volumen)
    {
        float nivel = PreferenciasAudio.Efectos * volumen;
        if (clip == null || nivel <= 0f) return;

        if (reproductor == null)
        {
            var objeto = new GameObject("Sonidos de interfaz");
            DontDestroyOnLoad(objeto);
            reproductor = objeto.AddComponent<AudioSource>();
            reproductor.playOnAwake = false;
            reproductor.spatialBlend = 0f;
            reproductor.ignoreListenerPause = true;
        }

        reproductor.PlayOneShot(clip, nivel);
    }

    private void OnDestroy()
    {
        if (boton != null)
            boton.onClick.RemoveListener(ReproducirClic);
    }
}
