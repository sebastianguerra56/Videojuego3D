using UnityEngine;

[DisallowMultipleComponent]
public sealed class EvilBallEffect : MonoBehaviour
{
    [SerializeField] private Renderer[] orbLayers;
    [SerializeField] private Material particleMaterial;
    [SerializeField, Min(0f)] private float appearanceDuration = 0.5f;

    private static readonly int EffectDecay = Shader.PropertyToID("_EffectDecay");
    private static readonly Color LightColor = new Color(1f, 0.372549f, 0f);
    private MaterialPropertyBlock properties;
    private ParticleSystem sparks;
    private Light orbLight;
    private float elapsed;

    private void Awake()
    {
        properties = new MaterialPropertyBlock();
        orbLight = gameObject.AddComponent<Light>();
        orbLight.type = LightType.Point;
        orbLight.color = LightColor;
        orbLight.range = 3f;
        CreateSparks();
    }

    private void OnEnable()
    {
        elapsed = 0f;
        ApplyAppearance(appearanceDuration > 0f ? 0f : 1f);
        sparks.Play();
    }

    private void Update()
    {
        if (elapsed >= appearanceDuration)
            return;

        elapsed += Time.deltaTime;
        ApplyAppearance(Mathf.Clamp01(elapsed / appearanceDuration));
    }

    private void ApplyAppearance(float amount)
    {
        foreach (Renderer layer in orbLayers)
        {
            layer.GetPropertyBlock(properties);
            properties.SetFloat(EffectDecay, 1f - amount);
            layer.SetPropertyBlock(properties);
        }

        orbLight.intensity = 4f * amount;
    }

    private void CreateSparks()
    {
        var child = new GameObject("Particles");
        child.SetActive(false);
        child.layer = gameObject.layer;
        child.transform.SetParent(transform, false);

        sparks = child.AddComponent<ParticleSystem>();
        var main = sparks.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = 0.6f;
        main.startSpeed = 0f;
        main.startSize = 0.6f;
        main.startColor = new ParticleSystem.MinMaxGradient(Color.cyan, Color.white);
        main.maxParticles = 32;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;

        var emission = sparks.emission;
        emission.rateOverTime = 32f / 0.6f;

        var shape = sparks.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 1f;
        shape.radiusThickness = 0f;

        var velocity = sparks.velocityOverLifetime;
        velocity.enabled = true;
        velocity.radial = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, -2.7f));

        var size = sparks.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0f, 1f, 1f));

        var color = sparks.colorOverLifetime;
        color.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.77f), new GradientAlphaKey(0f, 1f) });
        color.color = new ParticleSystem.MinMaxGradient(fade);

        var particleRenderer = child.GetComponent<ParticleSystemRenderer>();
        particleRenderer.sharedMaterial = particleMaterial;
        particleRenderer.renderMode = ParticleSystemRenderMode.Stretch;
        particleRenderer.lengthScale = 1.4f / 0.6f;
        particleRenderer.velocityScale = 0f;
        child.SetActive(true);
    }
}
