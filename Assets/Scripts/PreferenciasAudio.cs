using UnityEngine;

internal static class PreferenciasAudio
{
    private const string ClaveMusica = "VolumenMusica";
    private const string ClaveEfectos = "VolumenEfectos";

    public static float Musica
    {
        get => Mathf.Clamp01(PlayerPrefs.GetFloat(ClaveMusica, 1f));
        set => PlayerPrefs.SetFloat(ClaveMusica, Mathf.Clamp01(value));
    }

    public static float Efectos
    {
        get => Mathf.Clamp01(PlayerPrefs.GetFloat(ClaveEfectos, 1f));
        set => PlayerPrefs.SetFloat(ClaveEfectos, Mathf.Clamp01(value));
    }
}
