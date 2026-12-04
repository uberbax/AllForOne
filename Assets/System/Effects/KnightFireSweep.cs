using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(MeshRenderer))]
public sealed class KnightFireSweep : MonoBehaviour
{
    [SerializeField] private ParticleSystemRenderer sortingSource;
    [SerializeField, Min(.01f)] private float sweepDuration = .23f;
    [SerializeField, Min(.01f)] private float fadeDuration = .21f;

    private static readonly int Sweep = Shader.PropertyToID("_Sweep");
    private MeshRenderer meshRenderer;
    private MaterialPropertyBlock properties;
    private float started;
    private bool sortingReady;

    private void Awake()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        properties = new MaterialPropertyBlock();
    }

    private void OnEnable()
    {
        started = Time.unscaledTime;
        sortingReady = false;
        meshRenderer.enabled = true;
        SetSweep(0f, 0f, 0f);
    }

    private void LateUpdate()
    {
        float age = Time.unscaledTime - started;
        if (age >= sweepDuration + fadeDuration)
        {
            meshRenderer.enabled = false;
            enabled = false;
            return;
        }

        if (!sortingReady && sortingSource != null)
        {
            meshRenderer.sortingLayerID = sortingSource.sortingLayerID;
            meshRenderer.sortingOrder = sortingSource.sortingOrder;
            sortingReady = true;
        }

        var camera = Camera.main;
        if (camera != null) transform.rotation = camera.transform.rotation;

        float progress = Mathf.Pow(Mathf.Clamp01(age / sweepDuration), 1.3f);
        float fade = Mathf.Clamp01((age - sweepDuration) / fadeDuration);
        SetSweep(progress, fade, age);
    }

    private void SetSweep(float progress, float fade, float age)
    {
        properties.SetVector(Sweep, new Vector4(progress, fade, age, 0f));
        meshRenderer.SetPropertyBlock(properties);
    }
}
