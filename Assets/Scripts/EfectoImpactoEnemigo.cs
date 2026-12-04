using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EfectoImpactoEnemigo : MonoBehaviour
{
    [SerializeField] private Color colorDestello = Color.red;
    [SerializeField] private float duracionDestello = 0.15f;

    private static readonly int ColorBase = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorAlternativo = Shader.PropertyToID("_Color");

    private sealed class Superficie
    {
        public Renderer renderer;
        public int indice;
        public int propiedad;
        public readonly MaterialPropertyBlock original = new();
    }

    private List<Superficie> superficies;
    private MaterialPropertyBlock bloqueDestello;
    private Coroutine rutinaDestello;

    public void MostrarFlash()
    {
        if (!isActiveAndEnabled) return;

        if (superficies == null) PrepararSuperficies();
        if (superficies.Count == 0) return;

        if (rutinaDestello != null)
            StopCoroutine(rutinaDestello);
        else
            AplicarDestello();

        rutinaDestello = StartCoroutine(Flash());
    }

    private void PrepararSuperficies()
    {
        superficies = new List<Superficie>();
        bloqueDestello = new MaterialPropertyBlock();

        foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is not MeshRenderer && renderer is not SkinnedMeshRenderer) continue;

            Material[] materiales = renderer.sharedMaterials;
            for (int i = 0; i < materiales.Length; i++)
            {
                Material material = materiales[i];
                if (material == null) continue;

                int propiedad = material.HasProperty(ColorBase) ? ColorBase : ColorAlternativo;
                if (!material.HasProperty(propiedad)) continue;

                superficies.Add(new Superficie { renderer = renderer, indice = i, propiedad = propiedad });
            }
        }
    }

    private void AplicarDestello()
    {
        foreach (Superficie superficie in superficies)
        {
            if (superficie.renderer == null) continue;

            superficie.renderer.GetPropertyBlock(superficie.original, superficie.indice);
            if (superficie.original.isEmpty)
                superficie.renderer.GetPropertyBlock(bloqueDestello);
            else
                superficie.renderer.GetPropertyBlock(bloqueDestello, superficie.indice);

            bloqueDestello.SetColor(superficie.propiedad, colorDestello);
            superficie.renderer.SetPropertyBlock(bloqueDestello, superficie.indice);
        }
    }

    private IEnumerator Flash()
    {
        yield return new WaitForSeconds(duracionDestello);
        RestaurarColor();
    }

    private void OnDisable()
    {
        if (rutinaDestello == null) return;
        StopCoroutine(rutinaDestello);
        RestaurarColor();
    }

    private void RestaurarColor()
    {
        foreach (Superficie superficie in superficies)
        {
            if (superficie.renderer == null) continue;

            superficie.renderer.SetPropertyBlock(
                superficie.original.isEmpty ? null : superficie.original, superficie.indice);
        }

        rutinaDestello = null;
    }
}
