using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class PantallaMuerte : MonoBehaviour
{
    [SerializeField] private Button botonReiniciar;
    [SerializeField] private Button botonSalir;

    private bool mostrada;
    private float escalaAnterior;

    private void Awake()
    {
        botonReiniciar.onClick.AddListener(Reiniciar);
        botonSalir.onClick.AddListener(Salir);
    }

    public void Mostrar()
    {
        if (mostrada) return;

        gameObject.SetActive(true);
        mostrada = true;
        escalaAnterior = Time.timeScale;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(botonReiniciar.gameObject);
    }

    private void OnDisable()
    {
        if (!mostrada) return;
        Time.timeScale = escalaAnterior;
        mostrada = false;
    }

    private void Reiniciar()
    {
        if (!mostrada || !botonReiniciar.interactable) return;

        botonReiniciar.interactable = false;
        botonSalir.interactable = false;
        Time.timeScale = escalaAnterior;
        SceneManager.LoadScene(gameObject.scene.buildIndex);
    }

    private void Salir()
    {
        if (!mostrada || !botonSalir.interactable) return;

        botonReiniciar.interactable = false;
        botonSalir.interactable = false;
        Time.timeScale = escalaAnterior;
        SceneManager.LoadScene("MenuInicio");
    }
}
