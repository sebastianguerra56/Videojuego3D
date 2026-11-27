using UnityEngine;

[DisallowMultipleComponent]
public sealed class VisibilidadJefeHabitacion : MonoBehaviour
{
    [SerializeField] private JefeRedBoar jefe;

    private void OnEnable()
    {
        if (jefe != null) jefe.gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        if (jefe != null) jefe.gameObject.SetActive(false);
    }
}
