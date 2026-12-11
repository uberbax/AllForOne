using System;
using UnityEngine;
using UnityEngine.UI;

// Attach after other image mesh modifiers so the attachment points follow the visible artwork.
[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
public sealed class BRATGUIArtworkAnchors : BaseMeshEffect
{
    [Serializable]
    public struct Attachment
    {
        public Transform target;
        [Tooltip("Normalized position on the artwork, measured from its bottom left.")]
        public Vector2 point;
    }

    [SerializeField] private Attachment[] attachments = Array.Empty<Attachment>();
    private Rect artwork;
    private bool hasBounds;

    public override void ModifyMesh(VertexHelper mesh)
    {
        hasBounds = IsActive() && mesh.currentVertCount == 4;
        if (!hasBounds) return;

        UIVertex vertex = default;
        mesh.PopulateUIVertex(ref vertex, 0);
        Vector2 min = vertex.position;
        Vector2 max = min;
        for (int i = 1; i < 4; i++)
        {
            mesh.PopulateUIVertex(ref vertex, i);
            min = Vector2.Min(min, vertex.position);
            max = Vector2.Max(max, vertex.position);
        }
        artwork = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        Align();
    }

    private void LateUpdate()
    {
        // The prop and the effects may belong to separately animated or anchored parents.
        if (hasBounds) Align();
    }

    private void Align()
    {
        foreach (var attachment in attachments)
        {
            if (!attachment.target) continue;
            Vector2 point = Rect.NormalizedToPoint(artwork, attachment.point);
            Vector3 position = transform.TransformPoint(point);
            if (attachment.target.position != position) attachment.target.position = position;
        }
    }

    protected override void OnDisable()
    {
        hasBounds = false;
        base.OnDisable();
    }
}
