using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MenuInicio : MonoBehaviour
{
    [SerializeField] private RectTransform principal;
    [SerializeField] private RectTransform opciones;
    [SerializeField] private TMP_FontAsset fuente;
    [SerializeField] private Button jugar;
    [SerializeField] private Button abrirOpciones;
    [SerializeField] private Button salir;
    [SerializeField] private Button probarEfectos;
    [SerializeField] private Button volver;
    [SerializeField] private AudioClip pistaMenu;
    [SerializeField] private AudioClip sonidoPrueba;
    [SerializeField, Range(0f, 1f)] private float volumenMenu = 0.24f;

    private static readonly Color Marfil = new Color(0.98f, 0.89f, 0.76f);
    private static readonly Color Cobre = new Color(0.64f, 0.37f, 0.27f);
    [SerializeField] private Slider musica;
    [SerializeField] private Slider efectos;
    [SerializeField] private TMP_Text porcentajeMusica;
    [SerializeField] private TMP_Text porcentajeEfectos;
    private AudioSource reproductor;
    private bool cargando;

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        reproductor = gameObject.AddComponent<AudioSource>();
        reproductor.clip = pistaMenu;
        reproductor.loop = true;
        reproductor.volume = volumenMenu * PreferenciasAudio.Musica;
        if (pistaMenu != null) reproductor.Play();

        CrearTexto(principal, "CRIPTA DE\nSANGRE", 78f, 0f, 220f, 485f, 184f, Marfil);
        CrearImagen(principal, "Separador", 0f, 15f, 278f, 2f, Cobre);
        jugar.onClick.AddListener(IniciarPartida);
        abrirOpciones.onClick.AddListener(AbrirOpciones);
        salir.onClick.AddListener(Salir);

        ConectarVolumen(musica, porcentajeMusica, PreferenciasAudio.Musica, valor =>
        {
            PreferenciasAudio.Musica = valor;
            reproductor.volume = volumenMenu * valor;
        });
        ConectarVolumen(efectos, porcentajeEfectos, PreferenciasAudio.Efectos,
            valor => PreferenciasAudio.Efectos = valor);
        probarEfectos.onClick.AddListener(
            () => SonidoCombate.Reproducir(sonidoPrueba, Camera.main.transform.position, 0.55f));
        volver.onClick.AddListener(CerrarOpciones);
        opciones.gameObject.SetActive(false);
        principal.gameObject.SetActive(true);
        Seleccionar(jugar.gameObject);
    }

    private void Update()
    {
        if (opciones != null && opciones.gameObject.activeSelf &&
            Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            CerrarOpciones();
    }

    private void AbrirOpciones()
    {
        principal.gameObject.SetActive(false);
        opciones.gameObject.SetActive(true);
        Seleccionar(musica.gameObject);
    }

    private void CerrarOpciones()
    {
        PlayerPrefs.Save();
        opciones.gameObject.SetActive(false);
        principal.gameObject.SetActive(true);
        Seleccionar(jugar.gameObject);
    }

    private void IniciarPartida()
    {
        if (cargando) return;

        cargando = true;
        jugar.interactable = false;
        PlayerPrefs.Save();
        SceneManager.LoadSceneAsync("MainScene");
    }

    private static void Salir()
    {
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static void Seleccionar(GameObject objeto)
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(objeto);
    }

    private static void ConectarVolumen(Slider slider, TMP_Text porcentaje, float valor,
        UnityEngine.Events.UnityAction<float> cambiar)
    {
        slider.SetValueWithoutNotify(valor);
        porcentaje.SetText("{0:0}%", valor * 100f);
        slider.onValueChanged.AddListener(nuevoValor =>
        {
            cambiar(nuevoValor);
            porcentaje.SetText("{0:0}%", nuevoValor * 100f);
        });
    }

    private TextMeshProUGUI CrearTexto(Transform padre, string texto, float letra, float x, float y,
        float ancho, float alto, Color color)
    {
        var etiqueta = CrearRect(padre, texto, x, y, ancho, alto).gameObject.AddComponent<TextMeshProUGUI>();
        etiqueta.font = fuente;
        etiqueta.text = texto;
        etiqueta.fontSize = letra;
        etiqueta.enableAutoSizing = true;
        etiqueta.fontSizeMin = letra * 0.7f;
        etiqueta.fontSizeMax = letra;
        etiqueta.alignment = TextAlignmentOptions.Center;
        etiqueta.color = color;
        etiqueta.raycastTarget = false;
        return etiqueta;
    }

    private static Image CrearImagen(Transform padre, string nombre, float x, float y, float ancho,
        float alto, Color color)
    {
        Image imagen = CrearRect(padre, nombre, x, y, ancho, alto).gameObject.AddComponent<Image>();
        imagen.color = color;
        return imagen;
    }

    private static RectTransform CrearRect(Transform padre, string nombre, float x, float y, float ancho, float alto)
    {
        var rect = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(padre, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(ancho, alto);
        return rect;
    }
}
