using System.Collections;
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

    private void Salir()
    {
        salir.interactable = false;
        StartCoroutine(SalirDespuesDelClic());
    }

    private static IEnumerator SalirDespuesDelClic()
    {
        PlayerPrefs.Save();
        if (PreferenciasAudio.Efectos > 0f)
            yield return new WaitForSecondsRealtime(0.18f);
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
}
