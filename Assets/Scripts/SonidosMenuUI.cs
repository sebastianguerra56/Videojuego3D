using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(-50)]
public sealed class SonidosMenuUI : MonoBehaviour
{
    [SerializeField] private AudioClip sonidoHover;
    [SerializeField] private AudioClip sonidoClic;

    private void Awake()
    {
        foreach (Button boton in GetComponentsInChildren<Button>(true))
        {
            if (!boton.TryGetComponent(out SonidoBotonUI sonido))
                sonido = boton.gameObject.AddComponent<SonidoBotonUI>();

            sonido.Configurar(boton, sonidoHover, sonidoClic);
        }
    }
}
