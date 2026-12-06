using System.Collections.Generic;
using UnityEngine;

internal static class SonidoCombate
{
    private const float NivelObjetivo = 0.17f;
    private const float PicoMaximo = 0.8f;
    private static readonly Dictionary<AudioClip, float> ganancias = new();
    private static AudioSource fuentePasosEsqueletos;

    public static void ReproducirEvento(string nombre, Vector3 posicion, float volumen)
    {
        Reproducir(Resources.Load<AudioClip>("AudioEventos/" + nombre), posicion, volumen);
    }

    public static void Reproducir(AudioClip clip, Vector3 posicion, float volumen)
    {
        if (clip == null)
            return;

        AudioSource fuente = CrearFuente(clip.name);
        ReproducirEnFuente(fuente, clip, posicion, volumen);
        Object.Destroy(fuente.gameObject, clip.length + 0.1f);
    }

    public static void ReproducirPasoEsqueleto(AudioClip clip, Vector3 posicion, float volumen)
    {
        if (clip == null || volumen <= 0f)
            return;

        if (fuentePasosEsqueletos == null)
            fuentePasosEsqueletos = CrearFuente("Pasos de esqueletos");
        else if (fuentePasosEsqueletos.isPlaying)
            return;

        ReproducirEnFuente(fuentePasosEsqueletos, clip, posicion, volumen);
    }

    private static AudioSource CrearFuente(string nombre)
    {
        AudioSource fuente = new GameObject(nombre).AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0.8f;
        fuente.minDistance = 8f;
        fuente.maxDistance = 40f;
        fuente.rolloffMode = AudioRolloffMode.Linear;
        fuente.dopplerLevel = 0f;
        return fuente;
    }

    private static void ReproducirEnFuente(AudioSource fuente, AudioClip clip, Vector3 posicion, float volumen)
    {
        fuente.transform.position = posicion;
        fuente.clip = clip;
        fuente.volume = Mathf.Clamp01(volumen * ObtenerGanancia(clip) * PreferenciasAudio.Efectos);
        fuente.Play();
    }

    private static float ObtenerGanancia(AudioClip clip)
    {
        if (ganancias.TryGetValue(clip, out float ganancia))
            return ganancia;

        if (clip.loadState == AudioDataLoadState.Unloaded)
            clip.LoadAudioData();
        if (clip.loadState != AudioDataLoadState.Loaded || clip.samples <= 0)
            return 1f;

        int cuadrosPorVentana = Mathf.Max(1, clip.frequency / 20);
        float[] muestras = new float[Mathf.Min(cuadrosPorVentana, clip.samples) * clip.channels];
        float[] potencias = new float[(clip.samples - 1) / cuadrosPorVentana + 1];
        float potenciaMaxima = 0f;
        float pico = 0f;

        for (int ventana = 0; ventana < potencias.Length; ventana++)
        {
            int inicio = ventana * cuadrosPorVentana;
            int cantidad = Mathf.Min(cuadrosPorVentana, clip.samples - inicio) * clip.channels;
            if (!clip.GetData(muestras, inicio))
            {
                ganancias[clip] = 1f;
                return 1f;
            }

            float suma = 0f;
            for (int i = 0; i < cantidad; i++)
            {
                float muestra = muestras[i];
                suma += muestra * muestra;
                pico = Mathf.Max(pico, Mathf.Abs(muestra));
            }

            potencias[ventana] = suma / cantidad;
            potenciaMaxima = Mathf.Max(potenciaMaxima, potencias[ventana]);
        }

        ganancia = 1f;
        if (pico > 0.0001f)
        {
            // El silencio y las colas muy suaves no determinan el nivel del efecto.
            float umbral = potenciaMaxima * 0.01f;
            float potenciaActiva = 0f;
            int ventanasActivas = 0;
            foreach (float potencia in potencias)
            {
                if (potencia < umbral) continue;
                potenciaActiva += potencia;
                ventanasActivas++;
            }

            float nivel = Mathf.Sqrt(potenciaActiva / ventanasActivas);
            ganancia = Mathf.Min(2f, NivelObjetivo / nivel, PicoMaximo / pico);
        }

        ganancias[clip] = ganancia;
        return ganancia;
    }
}
