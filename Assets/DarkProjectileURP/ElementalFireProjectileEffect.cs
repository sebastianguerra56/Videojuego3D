using UnityEngine;

[DisallowMultipleComponent]
public sealed class ElementalFireProjectileEffect : MonoBehaviour
{
    [SerializeField] private Material sparksMaterial;

    private void Awake()
    {
        var sparks = new GameObject("Sparks");
        sparks.SetActive(false);
        sparks.layer = gameObject.layer;
        sparks.transform.SetParent(transform, false);
        sparks.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        var particles = sparks.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.playOnAwake = true;
        main.loop = true;
        main.startLifetime = 1f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.075f, 0.3f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.cyan, Color.white);
        main.maxParticles = 64;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;

        var emission = particles.emission;
        emission.rateOverTime = 64f;

        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 10f;
        shape.radius = 0.2f;

        var color = particles.colorOverLifetime;
        color.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        color.color = new ParticleSystem.MinMaxGradient(fade);

        var particleRenderer = sparks.GetComponent<ParticleSystemRenderer>();
        particleRenderer.sharedMaterial = sparksMaterial;
        particleRenderer.renderMode = ParticleSystemRenderMode.Stretch;
        particleRenderer.lengthScale = 3f;
        particleRenderer.velocityScale = 0f;
        sparks.SetActive(true);

        var glow = gameObject.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = new Color(1f, 0.035f, 0.08f);
        glow.range = 3f;
        glow.intensity = 2.5f;
    }
}
