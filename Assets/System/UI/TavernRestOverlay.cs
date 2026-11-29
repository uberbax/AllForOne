using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class TavernRestOverlay : MaskableGraphic
{
    private const string RestMessage = "You feel rested and full of energy.";
    private const int LidSegments = 36;
    private CanvasGroup screen;
    private Text message;
    private FPSCounter hiddenCounter;
    private float closure;

    public static GameObject Play(Font font, Action onClosed)
    {
        var root = new GameObject("Tavern Rest", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;

        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = .5f;

        var mask = new GameObject("Eyelids", typeof(RectTransform), typeof(TavernRestOverlay));
        var overlay = mask.GetComponent<TavernRestOverlay>();
        SetAnchors(overlay.rectTransform, Vector2.zero, Vector2.one, root.transform);
        overlay.screen = root.GetComponent<CanvasGroup>();
        var counter = FindAnyObjectByType<FPSCounter>();
        if (counter != null && counter.isActiveAndEnabled)
        {
            overlay.hiddenCounter = counter;
            counter.enabled = false;
        }

        var label = new GameObject("Rest Message", typeof(RectTransform), typeof(Text));
        overlay.message = label.GetComponent<Text>();
        SetAnchors(overlay.message.rectTransform, new Vector2(.1f, .34f), new Vector2(.9f, .66f), root.transform);
        overlay.message.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        overlay.message.text = RestMessage;
        overlay.message.fontSize = 48;
        overlay.message.resizeTextForBestFit = true;
        overlay.message.resizeTextMinSize = 21;
        overlay.message.resizeTextMaxSize = 48;
        overlay.message.alignment = TextAnchor.MiddleCenter;
        overlay.message.color = new Color32(239, 217, 172, 0);
        overlay.message.raycastTarget = false;

        overlay.StartCoroutine(overlay.Animate(onClosed));
        return root;
    }

    protected override void OnDestroy()
    {
        if (hiddenCounter != null) hiddenCounter.enabled = true;
        base.OnDestroy();
    }

    private static void SetAnchors(RectTransform child, Vector2 min, Vector2 max, Transform parent)
    {
        child.SetParent(parent, false);
        child.anchorMin = min;
        child.anchorMax = max;
        child.offsetMin = child.offsetMax = Vector2.zero;
    }

    private IEnumerator Animate(Action onClosed)
    {
        yield return Tween(.32f, t => SetClosure(Mathf.Lerp(0f, .64f, t)));
        yield return Tween(.16f, t => SetClosure(Mathf.Lerp(.64f, .40f, t)));
        yield return Tween(.68f, t => SetClosure(Mathf.Lerp(.40f, 1f, t)));
        onClosed?.Invoke();

        yield return Tween(.48f, SetMessageAlpha);
        yield return new WaitForSecondsRealtime(1.65f);
        yield return Tween(.38f, t => SetMessageAlpha(1f - t));
        yield return Tween(.90f, t => screen.alpha = 1f - t);
        Destroy(screen.gameObject);
    }

    private static IEnumerator Tween(float duration, Action<float> update)
    {
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            update(Mathf.SmoothStep(0f, 1f, elapsed / duration));
            yield return null;
        }
        update(1f);
    }

    private void SetClosure(float value)
    {
        closure = value;
        SetVerticesDirty();
    }

    private void SetMessageAlpha(float alpha)
    {
        var tint = message.color;
        tint.a = alpha;
        message.color = tint;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = GetPixelAdjustedRect();
        Color32 dark = new Color32(0, 0, 0, 255);
        Color32 transparent = new Color32(0, 0, 0, 0);
        const int verticesPerColumn = 6;
        for (int column = 0; column <= LidSegments; column++)
        {
            float u = column / (float)LidSegments;
            float horizontal = 2f * u - 1f;
            float x = Mathf.Lerp(rect.xMin, rect.xMax, u);
            float center = rect.yMin + rect.height * (.49f + .018f * horizontal);
            float halfGap = Mathf.Max(0f, .76f * (1f - closure) - .20f * horizontal * horizontal) * rect.height;
            float feather = Mathf.Min(.043f * rect.height, halfGap);
            Color32 inside = halfGap > 0f ? transparent : dark;

            AddVertex(mesh, rect, x, rect.yMin, dark);
            AddVertex(mesh, rect, x, center - halfGap - feather, dark);
            AddVertex(mesh, rect, x, center - halfGap + feather, inside);
            AddVertex(mesh, rect, x, center + halfGap - feather, inside);
            AddVertex(mesh, rect, x, center + halfGap + feather, dark);
            AddVertex(mesh, rect, x, rect.yMax, dark);
            if (column == 0) continue;

            int left = (column - 1) * verticesPerColumn;
            int right = column * verticesPerColumn;
            for (int row = 0; row < verticesPerColumn - 1; row++)
            {
                mesh.AddTriangle(left + row, left + row + 1, right + row + 1);
                mesh.AddTriangle(left + row, right + row + 1, right + row);
            }
        }
    }

    private static void AddVertex(VertexHelper mesh, Rect rect, float x, float y, Color32 tint)
    {
        mesh.AddVert(new Vector3(x, Mathf.Clamp(y, rect.yMin, rect.yMax)), tint, Vector2.zero);
    }
}
