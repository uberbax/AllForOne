using System.Collections;
using UnityEngine;

[RequireComponent(typeof(ParticleSystem), typeof(ParticleSystemRenderer))]
public sealed class BRATEffectCoffinMist : MonoBehaviour, IBattleEntranceEffect
{
    [Range(.5f, 2f)] public float revealSeconds = 1.2f;

    private ParticleSystem mist;
    private ParticleSystemRenderer mistRenderer;
    private Camera battleCamera;
    private Coroutine wave;
    private float revealStarted;
    private float rightSign;
    private float upSign;
    private float regionWidth;
    private float floorHeight;
    private float coffinHeight;

    private void Awake()
    {
        mist = GetComponent<ParticleSystem>();
        mistRenderer = GetComponent<ParticleSystemRenderer>();
    }

    public void Cover()
    {
        if (wave != null) StopCoroutine(wave);
        wave = null;
        var canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            mistRenderer.sortingLayerID = canvas.sortingLayerID;
            mistRenderer.sortingOrder = canvas.sortingOrder + 1;
        }
        battleCamera = canvas != null && canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
        var rect = transform.parent as RectTransform;
        coffinHeight = rect != null && rect.rect.height > 0 ? rect.rect.height : 963f;

        mist.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        SetCloudBounds();
        mist.Simulate(mist.main.duration, false, true, true);
        mist.Play(false);
    }

    private Vector3 LocalViewportPoint(float x, float y)
    {
        float depth = battleCamera.WorldToViewportPoint(transform.position).z;
        return transform.InverseTransformPoint(battleCamera.ViewportToWorldPoint(new Vector3(x, y, depth)));
    }

    private void SetCloudBounds()
    {
        var bottomLeft = battleCamera ? LocalViewportPoint(0, 0) : new Vector3(-coffinHeight, -coffinHeight);
        var topRight = battleCamera ? LocalViewportPoint(1, 1) : new Vector3(coffinHeight, coffinHeight);
        rightSign = Mathf.Sign(topRight.x - bottomLeft.x);
        upSign = Mathf.Sign(topRight.y - bottomLeft.y);
        float viewportWidth = Mathf.Abs(topRight.x - bottomLeft.x);
        // The coffin is staged before the camera reaches it. Leave coverage for the approach.
        float right = Mathf.Max(viewportWidth * .8f, rightSign * topRight.x) + coffinHeight * .22f;
        float left = -coffinHeight * .12f;
        floorHeight = -coffinHeight * .62f;
        float top = Mathf.Max(coffinHeight * .64f, upSign * topRight.y) + coffinHeight * .12f;
        regionWidth = right - left;

        var shape = mist.shape;
        shape.position = new Vector3(rightSign * (left + right) * .5f, upSign * (floorHeight + top) * .5f, 0);
        shape.scale = new Vector3(regionWidth, top - floorHeight, 2);
        var main = mist.main;
        main.startSize = new ParticleSystem.MinMaxCurve(coffinHeight * .50f, coffinHeight * .89f);
        float area = regionWidth * (top - floorHeight) / (coffinHeight * coffinHeight);
        float rate = Mathf.Clamp(area * 23f, 30f, 340f);
        main.maxParticles = Mathf.CeilToInt(rate * main.startLifetime.constantMax) + 8;
        var emission = mist.emission;
        emission.rateOverTime = rate;
    }

    public float BeginReveal()
    {
        if (!isActiveAndEnabled) return 0f;
        if (wave != null) return Mathf.Max(0, revealSeconds - (Time.unscaledTime - revealStarted));
        if (mist.particleCount == 0) Cover();
        mist.Pause(false);
        var initial = new ParticleSystem.Particle[mist.particleCount];
        int count = mist.GetParticles(initial);
        float visibleWidth = battleCamera ? LocalViewportPoint(1, .5f).x * rightSign : regionWidth;
        visibleWidth = Mathf.Clamp(visibleWidth, coffinHeight * .45f, regionWidth);
        revealStarted = Time.unscaledTime;
        wave = StartCoroutine(Sink(initial, count, visibleWidth));
        return revealSeconds;
    }

    private IEnumerator Sink(ParticleSystem.Particle[] initial, int count, float visibleWidth)
    {
        var current = new ParticleSystem.Particle[count];
        float elapsed;
        while ((elapsed = (Time.unscaledTime - revealStarted) / revealSeconds) < 1.06f)
        {
            PoseWave(initial, current, count, visibleWidth, elapsed);
            yield return null;
        }
        mist.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        wave = null;
    }

    private void PoseWave(ParticleSystem.Particle[] initial, ParticleSystem.Particle[] current,
        int count, float visibleWidth, float elapsed)
    {
        for (int i = 0; i < count; i++)
        {
            var puff = initial[i];
            Vector3 start = puff.position;
            float across = Mathf.Clamp01(start.x * rightSign / visibleWidth);
            float variation = (puff.randomSeed % 101u) / 100f;
            float delay = .34f * across + .055f * variation;
            float progress = Mathf.Clamp01((elapsed - delay) / .66f);
            float eased = progress * progress * (3f - 2f * progress);
            float bottom = floorHeight - coffinHeight * (.17f + .18f * variation);
            puff.position = new Vector3(start.x, Mathf.Lerp(start.y, upSign * bottom, eased), start.z);
            Color32 color = puff.startColor;
            color.a = (byte)Mathf.RoundToInt(color.a * (1f - Mathf.SmoothStep(0, 1, progress)));
            puff.startColor = color;
            current[i] = puff;
        }
        mist.SetParticles(current, count);
    }

    private void OnDisable()
    {
        if (wave != null) StopCoroutine(wave);
        wave = null;
        if (mist != null) mist.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}

