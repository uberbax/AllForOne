using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
public sealed class BRATGUIArtworkSeam : BaseMeshEffect
{
    [Tooltip("X is the horizontal position on the source art. Y is its corresponding position on the joined wall.")]
    [SerializeField] private Vector2[] columns = { Vector2.zero, Vector2.one };
    [SerializeField, Range(0.001f, 1f)] private float bottomFeather = 0.08f;

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive() || mesh.currentVertCount != 4 || columns == null || columns.Length < 2) return;
        UIVertex lower = default, upper = default;
        mesh.PopulateUIVertex(ref lower, 0);
        mesh.PopulateUIVertex(ref upper, 2);
        mesh.Clear();
        for (int column = 0; column < columns.Length; column++)
        {
            Vector2 span = columns[column];
            AddVertex(mesh, lower, upper, span, 0f, true);
            AddVertex(mesh, lower, upper, span, bottomFeather, false);
            AddVertex(mesh, lower, upper, span, 1f, false);
            if (column == 0) continue;
            int left = (column - 1) * 3;
            for (int row = 0; row < 2; row++)
            {
                int a = left + row;
                mesh.AddTriangle(a, a + 1, a + 4);
                mesh.AddTriangle(a, a + 4, a + 3);
            }
        }
    }

    private static void AddVertex(VertexHelper mesh, UIVertex lower, UIVertex upper, Vector2 span, float y, bool transparent)
    {
        var vertex = lower;
        vertex.position.x = Mathf.Lerp(lower.position.x, upper.position.x, span.y);
        vertex.position.y = Mathf.Lerp(lower.position.y, upper.position.y, y);
        vertex.uv0.x = Mathf.Lerp(lower.uv0.x, upper.uv0.x, span.x);
        vertex.uv0.y = Mathf.Lerp(lower.uv0.y, upper.uv0.y, y);
        if (transparent) vertex.color.a = 0;
        mesh.AddVert(vertex);
    }
}
