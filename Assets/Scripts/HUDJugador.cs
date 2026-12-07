using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>Actualiza los elementos UGUI que se asignan desde el Canvas de la escena.</summary>
public class HUDJugador : MonoBehaviour
{
    [Header("Datos de juego (se buscan automáticamente si quedan vacíos)")]
    [SerializeField] private VidaJugador vidaJugador;
    [SerializeField] private Jugador jugador;
    [SerializeField] private LlavesJugador llavesJugador;
    [SerializeField] private JefeRedBoar jefe;

    [Header("Interfaz: jugador")]
    [SerializeField] private Slider barraVida;
    [SerializeField] private TMP_Text textoVida;
    [SerializeField] private Slider barraPoder;
    [SerializeField] private TMP_Text textoPoder;
    [SerializeField] private Slider barraDash;
    [SerializeField] private TMP_Text textoDash;
    [SerializeField] private TMP_Text textoLlaves;

    [Header("Interfaz: jefe (opcional)")]
    [SerializeField] private GameObject panelJefe;
    [SerializeField] private Slider barraVidaJefe;
    [SerializeField] private TMP_Text textoJefe;

    private BarraVidaAnimada animacionVida;
    private BarraVidaAnimada animacionVidaJefe;
    private int ultimaVida = -1;
    private int ultimoMaximo = -1;
    private bool jefeMostrado;

    private void Awake()
    {
        // Los sliders del HUD son solo indicadores; no deben responder al mouse/teclado.
        if (barraVida != null)
        {
            barraVida.interactable = false;
            animacionVida = new BarraVidaAnimada(barraVida);
        }
        if (barraPoder != null) barraPoder.interactable = false;
        if (barraDash != null) barraDash.interactable = false;
        if (barraVidaJefe != null)
        {
            barraVidaJefe.interactable = false;
            animacionVidaJefe = new BarraVidaAnimada(barraVidaJefe);
        }

        BuscarReferenciasJuego();
        if (panelJefe != null)
            panelJefe.SetActive(false);
    }

    private void Update()
    {
        if (vidaJugador == null || jugador == null)
            BuscarReferenciasJuego();

        ActualizarVida();
        ActualizarPoder();
        ActualizarDash();
        ActualizarLlaves();
        ActualizarJefe();
    }

    private void LateUpdate()
    {
        animacionVida?.DibujarFranja();
        animacionVidaJefe?.DibujarFranja();
    }

    private void OnDisable()
    {
        animacionVida?.Reiniciar();
        animacionVidaJefe?.Reiniciar();
        jefeMostrado = false;
    }

    private void BuscarReferenciasJuego()
    {
        if (vidaJugador == null) vidaJugador = FindFirstObjectByType<VidaJugador>();
        if (jugador == null) jugador = FindFirstObjectByType<Jugador>();
        if (llavesJugador == null && vidaJugador != null)
            llavesJugador = vidaJugador.GetComponent<LlavesJugador>();

        if (jefe == null)
        {
            JefeRedBoar[] jefes = FindObjectsByType<JefeRedBoar>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );
            if (jefes.Length > 0) jefe = jefes[0];
        }
    }

    private void ActualizarVida()
    {
        if (vidaJugador == null) return;

        float maximo = Mathf.Max(1f, vidaJugador.VidaMaxima);
        float actual = Mathf.Clamp(vidaJugador.VidaActual, 0f, maximo);
        animacionVida?.Actualizar(actual / maximo);
        int vidaTexto = Mathf.CeilToInt(actual);
        int maximoTexto = Mathf.CeilToInt(maximo);
        if (textoVida != null && (vidaTexto != ultimaVida || maximoTexto != ultimoMaximo))
        {
            ultimaVida = vidaTexto;
            ultimoMaximo = maximoTexto;
            textoVida.SetText("{0:0} / {1:0}", vidaTexto, maximoTexto);
        }
    }

    private void ActualizarPoder()
    {
        if (jugador == null) return;

        float recarga = Mathf.Max(0.01f, jugador.RecargaPoder);
        float restante = jugador.TiempoRestantePoder;
        if (barraPoder != null)
            barraPoder.SetValueWithoutNotify(1f - Mathf.Clamp01(restante / recarga));
        if (textoPoder != null)
            textoPoder.text = restante <= 0f
                ? "LISTO"
                : $"{restante:0.0} s";
    }

    private void ActualizarDash()
    {
        if (jugador == null) return;

        if (barraDash != null)
            barraDash.SetValueWithoutNotify(jugador.ProgresoDash);

        if (textoDash != null)
        {
            if (jugador.CargasDash == 0)
                textoDash.SetText("{0:0.0} s", jugador.TiempoRestanteDash);
            else
                textoDash.SetText("{0:0}/{1:0}", jugador.CargasDash, Jugador.CargasMaximasDash);
        }
    }

    private void ActualizarLlaves()
    {
        if (llavesJugador == null && vidaJugador != null)
            llavesJugador = vidaJugador.GetComponent<LlavesJugador>();
        if (textoLlaves != null)
            textoLlaves.text = $"LLAVES  { (llavesJugador != null ? llavesJugador.CantidadLlaves : 0) }";
    }

    private void ActualizarJefe()
    {
        bool enCombate = jefe != null && jefe.EstaActivado && !jefe.EstaMuerto;
        if (enCombate)
        {
            jefeMostrado = true;
            float maximo = Mathf.Max(1f, jefe.VidaMaxima);
            float actual = Mathf.Clamp(jefe.VidaActual, 0f, maximo);
            animacionVidaJefe?.Actualizar(actual / maximo);
        }
        else if (jefeMostrado && jefe != null && jefe.EstaMuerto)
        {
            animacionVidaJefe?.Actualizar(0f);
            jefeMostrado = animacionVidaJefe != null && animacionVidaJefe.EnCurso;
        }
        else
        {
            jefeMostrado = false;
        }

        if (panelJefe != null && panelJefe.activeSelf != jefeMostrado)
            panelJefe.SetActive(jefeMostrado);

        if (!jefeMostrado)
        {
            animacionVidaJefe?.Reiniciar();
            return;
        }

        if (textoJefe != null)
            textoJefe.text = jefe.FaseDos ? "RED DRAGON  |  FASE 2" : "RED DRAGON";
    }
}



