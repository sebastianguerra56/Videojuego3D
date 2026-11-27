using System.Collections;
using UnityEngine;

public class EfectoImpactoEnemigo : MonoBehaviour
{
    [SerializeField] private Color colorDestello = Color.red;
    [SerializeField] private float duracionDestello = 0.15f;

    private Renderer[] renderers;
    private Material[][] materiales;
    private Color[][] coloresOriginales;
    private int[][] propiedadesColor;
    private Coroutine rutinaDestello;

    private void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);

        materiales = new Material[renderers.Length][];
        coloresOriginales = new Color[renderers.Length][];
        propiedadesColor = new int[renderers.Length][];

        for (int i = 0; i < renderers.Length; i++)
        {
            materiales[i] = renderers[i].materials;
            coloresOriginales[i] = new Color[materiales[i].Length];
            propiedadesColor[i] = new int[materiales[i].Length];

            for (int j = 0; j < materiales[i].Length; j++)
            {
                Material material = materiales[i][j];
                int propiedad = -1;

                if (material.HasProperty("_BaseColor"))
                    propiedad = Shader.PropertyToID("_BaseColor");
                else if (material.HasProperty("_Color"))
                    propiedad = Shader.PropertyToID("_Color");

                propiedadesColor[i][j] = propiedad;

                if (propiedad != -1)
                    coloresOriginales[i][j] = material.GetColor(propiedad);
            }
        }
    }

    public void MostrarFlash()
    {
        if (rutinaDestello != null)
            StopCoroutine(rutinaDestello);

        rutinaDestello = StartCoroutine(Flash());
    }

    private IEnumerator Flash()
    {
        CambiarColor(colorDestello);
        yield return new WaitForSeconds(duracionDestello);
        RestaurarColor();

        rutinaDestello = null;
    }

    private void CambiarColor(Color color)
    {
        for (int i = 0; i < materiales.Length; i++)
        {
            for (int j = 0; j < materiales[i].Length; j++)
            {
                int propiedad = propiedadesColor[i][j];

                if (propiedad != -1)
                    materiales[i][j].SetColor(propiedad, color);
            }
        }
    }

    private void RestaurarColor()
    {
        for (int i = 0; i < materiales.Length; i++)
        {
            for (int j = 0; j < materiales[i].Length; j++)
            {
                int propiedad = propiedadesColor[i][j];

                if (propiedad != -1)
                    materiales[i][j].SetColor(propiedad, coloresOriginales[i][j]);
            }
        }
    }
}