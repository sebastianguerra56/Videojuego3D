using UnityEngine;

[RequireComponent(typeof(Canvas))]
public sealed class TutorialControles : MonoBehaviour
{
    [SerializeField] private Transform jugador;
    [SerializeField] private Transform pisoInicio;
    [SerializeField] private Transform pisoLobby;
    [SerializeField] private RectTransform panelInicio;
    [SerializeField] private RectTransform panelLobby;
    [SerializeField] private GameObject indicacionLlave;
    [SerializeField, Min(0f)] private float altoReservaLlave = 23f;

    private readonly RaycastHit[] suelo = new RaycastHit[16];
    private LlavesJugador llaves;
    private float proximaConsulta;
    private Vector2 tamanoLobby;

    private void Start()
    {
        tamanoLobby = panelLobby.sizeDelta;
        ActualizarPaneles();
    }

    private void Update()
    {
        if (Time.unscaledTime < proximaConsulta) return;
        proximaConsulta = Time.unscaledTime + 0.1f;
        ActualizarPaneles();
    }

    private void ActualizarPaneles()
    {
        Transform piso = jugador != null ? DetectarPiso() : null;
        panelInicio.gameObject.SetActive(piso != null && piso == pisoInicio);
        bool enLobby = piso != null && piso == pisoLobby;
        panelLobby.gameObject.SetActive(enLobby);
        if (!enLobby) return;

        if (llaves == null) llaves = jugador.GetComponent<LlavesJugador>();
        bool faltaLlave = llaves == null || !llaves.TieneLlave("LlaveLobby");
        indicacionLlave.SetActive(faltaLlave);
        panelLobby.sizeDelta = new Vector2(tamanoLobby.x, tamanoLobby.y - (faltaLlave ? 0f : altoReservaLlave));
    }

    private Transform DetectarPiso()
    {
        int cantidad = Physics.RaycastNonAlloc(jugador.position + Vector3.up, Vector3.down, suelo,
            2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float distancia = float.PositiveInfinity;
        Transform piso = null;
        for (int i = 0; i < cantidad; i++)
        {
            RaycastHit impacto = suelo[i];
            if (impacto.distance >= distancia ||
                Mathf.Abs(impacto.point.y - jugador.position.y) > 0.75f)
                continue;

            Transform superficie = impacto.collider.transform;
            Transform candidato = superficie.IsChildOf(pisoInicio) ? pisoInicio
                : superficie.IsChildOf(pisoLobby) ? pisoLobby : null;
            if (candidato == null) continue;

            distancia = impacto.distance;
            piso = candidato;
        }
        return piso;
    }
}
