using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas))]
public sealed class PantallaVictoria : MonoBehaviour
{
    [SerializeField] private JefeRedBoar jefe;
    [SerializeField] private Jugador jugador;
    [SerializeField] private GameObject pantalla;
    [SerializeField] private Button botonReiniciar;
    [SerializeField] private Button botonSalir;

    private bool victoriaMostrada;
    private float escalaTiempoAnterior;

    private void Awake()
    {
        pantalla.SetActive(false);
        botonReiniciar.onClick.AddListener(Reiniciar);
        botonSalir.onClick.AddListener(Salir);
    }

    private void OnEnable()
    {
        if (jefe != null) jefe.AlTerminarAnimacionMuerte += Mostrar;
    }

    private void OnDisable()
    {
        if (jefe != null) jefe.AlTerminarAnimacionMuerte -= Mostrar;
    }

    private void OnDestroy()
    {
        if (victoriaMostrada)
            Time.timeScale = escalaTiempoAnterior;
    }

    private void Mostrar()
    {
        if (victoriaMostrada || (jugador.TryGetComponent(out VidaJugador vida) && vida.EstaMuerto)) return;

        victoriaMostrada = true;
        escalaTiempoAnterior = Time.timeScale;
        Time.timeScale = 0f;
        jugador.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        pantalla.SetActive(true);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(botonReiniciar.gameObject);
    }

    private void Reiniciar()
    {
        botonReiniciar.interactable = false;
        botonSalir.interactable = false;
        SceneManager.LoadScene(gameObject.scene.buildIndex);
    }

    private void Salir()
    {
        if (!victoriaMostrada || !botonSalir.interactable) return;

        botonReiniciar.interactable = false;
        botonSalir.interactable = false;
        Time.timeScale = escalaTiempoAnterior;
        SceneManager.LoadScene("MenuInicio");
    }
}
