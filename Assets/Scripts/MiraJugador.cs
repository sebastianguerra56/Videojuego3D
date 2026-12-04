using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas))]
public sealed class MiraJugador : MonoBehaviour
{
    [SerializeField] private Jugador jugador;

    [Header("Dimensiones de la mira")]
    [SerializeField, Min(1f)] private float largoBrazo = 7f;
    [SerializeField, Min(1f)] private float grosorTrazo = 2f;
    [SerializeField, Min(0f)] private float separacionCentro = 3.5f;
    [SerializeField, Min(0f)] private float grosorContorno = 1f;

    private Canvas canvas;
    private RectTransform raizCanvas;
    private RectTransform mira;
    private bool cursorOculto;

    private void Awake()
    {
        canvas = GetComponent<Canvas>();
        raizCanvas = (RectTransform)transform;
        CrearMira();
    }

    private void LateUpdate()
    {
        Mouse mouse = Mouse.current;
        bool apuntando = Application.isFocused && jugador != null && jugador.isActiveAndEnabled && mouse != null;
        ActualizarMira(apuntando, mouse != null ? mouse.position.ReadValue() : Vector2.zero);
    }

    private void ActualizarMira(bool apuntando, Vector2 posicion)
    {
        if (mira == null) return;

        Camera camaraUI = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        bool mostrar = apuntando && canvas.isActiveAndEnabled && canvas.pixelRect.Contains(posicion) &&
            RectTransformUtility.RectangleContainsScreenPoint(raizCanvas, posicion, camaraUI);
        if (mostrar && RectTransformUtility.ScreenPointToLocalPointInRectangle(raizCanvas, posicion, camaraUI,
                out Vector2 local))
        {
            mira.localPosition = local;
        }
        else
        {
            mostrar = false;
        }

        if (mira.gameObject.activeSelf != mostrar)
            mira.gameObject.SetActive(mostrar);

        if (cursorOculto == mostrar) return;
        cursorOculto = mostrar;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = !mostrar;
    }

    private void OnApplicationFocus(bool foco)
    {
        if (!foco) ActualizarMira(false, Vector2.zero);
    }

    private void OnDisable()
    {
        ActualizarMira(false, Vector2.zero);
    }

    private void CrearMira()
    {
        mira = (RectTransform)new GameObject("Mira del jugador", typeof(RectTransform)).transform;
        mira.gameObject.layer = gameObject.layer;
        mira.SetParent(raizCanvas, false);
        mira.sizeDelta = Vector2.zero;

        if (grosorContorno > 0f)
        {
            DibujarCruz(new Color(0.035f, 0.025f, 0.03f, 0.95f), grosorContorno);
        }
        DibujarCruz(new Color(1f, 0.93f, 0.86f), 0f);
        mira.gameObject.SetActive(false);
    }

    private void DibujarCruz(Color color, float contorno)
    {
        float largo = Mathf.Max(1f, largoBrazo);
        float grosor = Mathf.Max(1f, grosorTrazo) + contorno * 2f;
        float distancia = Mathf.Max(0f, separacionCentro) + largo * 0.5f;
        Vector2 horizontal = new(largo + contorno * 2f, grosor);
        Vector2 vertical = new(grosor, horizontal.x);

        DibujarTrazo(Vector2.left * distancia, horizontal, color);
        DibujarTrazo(Vector2.right * distancia, horizontal, color);
        DibujarTrazo(Vector2.up * distancia, vertical, color);
        DibujarTrazo(Vector2.down * distancia, vertical, color);
        DibujarTrazo(Vector2.zero, Vector2.one * grosor, color);
    }

    private void DibujarTrazo(Vector2 posicion, Vector2 tamano, Color color)
    {
        var objeto = new GameObject("Trazo", typeof(RectTransform), typeof(Image));
        objeto.layer = gameObject.layer;
        var imagen = objeto.GetComponent<Image>();
        imagen.color = color;
        imagen.raycastTarget = false;
        objeto.transform.SetParent(mira, false);
        imagen.rectTransform.anchoredPosition = posicion;
        imagen.rectTransform.sizeDelta = tamano;
    }
}
