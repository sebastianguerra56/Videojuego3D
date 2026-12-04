using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

internal sealed class BarraVidaAnimada
{
    private static readonly Color Ambar = new(1f, 0.53f, 0.13f, 0.92f);
    private static readonly Color Verde = new(0.37f, 1f, 0.48f, 0.75f);

    private readonly Slider barra;
    private readonly Image franja;
    private readonly bool vertical;
    private readonly bool invertida;

    private Tween animacionBarra;
    private Tween animacionEstela;
    private Tween animacionColor;
    private bool inicializada;
    private bool curando;
    private float objetivo;
    private float estela;
    private float inicioCuracion;

    public bool EnCurso => animacionBarra.isAlive || animacionEstela.isAlive;

    public BarraVidaAnimada(Slider barra)
    {
        this.barra = barra;
        vertical = barra.direction is Slider.Direction.BottomToTop or Slider.Direction.TopToBottom;
        invertida = barra.direction is Slider.Direction.RightToLeft or Slider.Direction.TopToBottom;

        if (barra.fillRect == null || !barra.fillRect.TryGetComponent(out Image relleno) ||
            relleno.type != Image.Type.Filled)
            return;

        var objeto = new GameObject("Franja de cambio de vida", typeof(RectTransform), typeof(Image));
        objeto.layer = barra.gameObject.layer;
        objeto.transform.SetParent(barra.fillRect, false);
        franja = objeto.GetComponent<Image>();
        franja.raycastTarget = false;
        franja.enabled = false;
    }

    public void Actualizar(float valor)
    {
        if (!inicializada)
        {
            inicializada = true;
            objetivo = estela = valor;
            barra.SetValueWithoutNotify(Mathf.Lerp(barra.minValue, barra.maxValue, valor));
            return;
        }

        if (Mathf.Approximately(objetivo, valor)) return;

        float anterior = objetivo;
        float visible = barra.normalizedValue;
        bool continuarEstela = !curando && animacionEstela.isAlive;
        DetenerTweens();
        objetivo = valor;
        curando = valor > anterior;
        float duracion = curando ? 0.35f : 0.18f;
        animacionBarra = Tween.Custom(barra, visible, valor, duracion, static (slider, progreso) =>
            slider.SetValueWithoutNotify(Mathf.Lerp(slider.minValue, slider.maxValue, progreso)),
            Ease.OutCubic, useUnscaledTime: true);

        if (franja == null) return;

        if (curando)
        {
            inicioCuracion = anterior;
            franja.color = Verde;
            Color transparente = Verde;
            transparente.a = 0f;
            animacionColor = Tween.Color(franja, transparente, 0.28f, Ease.OutQuad,
                startDelay: 0.20f, useUnscaledTime: true);
        }
        else
        {
            estela = Mathf.Max(Mathf.Max(anterior, visible), continuarEstela ? estela : 0f);
            franja.color = Ambar;
            animacionEstela = Tween.Custom(this, estela, valor, 0.38f,
                static (efecto, progreso) => efecto.estela = progreso, Ease.OutCubic,
                startDelay: 0.18f, useUnscaledTime: true);
        }
    }

    public void DibujarFranja()
    {
        if (!inicializada || franja == null) return;

        float visible = barra.normalizedValue;
        float desde = curando ? inicioCuracion : visible;
        float hasta = curando ? Mathf.Min(visible, objetivo) : estela;
        bool mostrar = hasta - desde > 0.001f && franja.color.a > 0.01f;
        if (franja.enabled != mostrar) franja.enabled = mostrar;
        if (!mostrar) return;

        if (invertida)
            (desde, hasta) = (1f - hasta, 1f - desde);

        RectTransform rect = franja.rectTransform;
        Vector2 minimo = vertical ? new Vector2(0.12f, desde) : new Vector2(desde, 0.12f);
        Vector2 maximo = vertical ? new Vector2(0.88f, hasta) : new Vector2(hasta, 0.88f);
        if (rect.anchorMin != minimo) rect.anchorMin = minimo;
        if (rect.anchorMax != maximo) rect.anchorMax = maximo;
        if (rect.sizeDelta != Vector2.zero) rect.sizeDelta = Vector2.zero;
        if (rect.anchoredPosition != Vector2.zero) rect.anchoredPosition = Vector2.zero;
    }

    public void Reiniciar()
    {
        DetenerTweens();
        inicializada = false;
        curando = false;
        if (franja != null)
        {
            franja.enabled = false;
            franja.color = Color.clear;
        }
    }

    private void DetenerTweens()
    {
        if (animacionBarra.isAlive) animacionBarra.Stop();
        if (animacionEstela.isAlive) animacionEstela.Stop();
        if (animacionColor.isAlive) animacionColor.Stop();
    }
}
