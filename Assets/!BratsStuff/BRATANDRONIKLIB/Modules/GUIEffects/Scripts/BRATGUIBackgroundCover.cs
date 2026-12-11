using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
public sealed class BRATGUIBackgroundCover : BaseMeshEffect
{
    private readonly Vector3[] corners = new Vector3[4];

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive() || mesh.currentVertCount != 4)
            return;

        var imageRect = graphic.rectTransform;
        var viewport = imageRect.parent as RectTransform;
        if (!viewport)
            return;

        // Preserve the authored framing wherever it already covers the mask.
        var vertex = new UIVertex();
        mesh.PopulateUIVertex(ref vertex, 0);
        Vector2 min = vertex.position;
        Vector2 max = min;
        for (int i = 1; i < 4; i++)
        {
            mesh.PopulateUIVertex(ref vertex, i);
            min = Vector2.Min(min, vertex.position);
            max = Vector2.Max(max, vertex.position);
        }

        Vector2 size = max - min;
        if (size.x <= 0f || size.y <= 0f)
            return;

        viewport.GetWorldCorners(corners);
        Vector2 viewMin = imageRect.InverseTransformPoint(corners[0]);
        Vector2 viewMax = viewMin;
        for (int i = 1; i < corners.Length; i++)
        {
            Vector2 corner = imageRect.InverseTransformPoint(corners[i]);
            viewMin = Vector2.Min(viewMin, corner);
            viewMax = Vector2.Max(viewMax, corner);
        }

        Vector2 viewSize = viewMax - viewMin;
        float scale = Mathf.Max(1f, Mathf.Max(viewSize.x / size.x, viewSize.y / size.y));
        Vector2 center = (min + max) * 0.5f;
        Vector2 halfSize = size * (scale * 0.5f);
        Vector2 offset = new Vector2(
            Mathf.Clamp(0f, viewMax.x - (center.x + halfSize.x), viewMin.x - (center.x - halfSize.x)),
            Mathf.Clamp(0f, viewMax.y - (center.y + halfSize.y), viewMin.y - (center.y - halfSize.y)));

        if (scale == 1f && offset == Vector2.zero)
            return;

        // Move only the image vertices. Children keep their own layout and animation.
        for (int i = 0; i < 4; i++)
        {
            mesh.PopulateUIVertex(ref vertex, i);
            Vector2 point = center + ((Vector2)vertex.position - center) * scale + offset;
            vertex.position = new Vector3(point.x, point.y, vertex.position.z);
            mesh.SetUIVertex(vertex, i);
        }
    }
}
