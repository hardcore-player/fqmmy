using UnityEngine;
using UnityEngine.UI;

namespace GunArmy
{
    // Small clipped-corner plaque. Geometry is relative to the rect, so the trim
    // keeps its proportions when the Canvas is fitted to a different aspect ratio.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GunArmyFormBadge : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            var gold = new Color32(228, 160, 73, 255);
            void Plaque(float x, float y, float width, float height, Color32 tint)
            {
                int start = mesh.currentVertCount;
                void Vertex(float u, float v) => mesh.AddVert(
                    new Vector3(rect.x + (x + u*width) * rect.width / 96f,
                        rect.y + (y + v*height) * rect.height / 38f), tint, Vector2.zero);
                Vertex(.5f,.5f);
                Vertex(.10f,1); Vertex(.90f,1);
                Vertex(.94f,.81f); Vertex(.967f,.79f); Vertex(1,.5f);
                Vertex(.967f,.21f); Vertex(.94f,.19f);
                Vertex(.90f,0); Vertex(.10f,0);
                Vertex(.06f,.19f); Vertex(.033f,.21f); Vertex(0,.5f);
                Vertex(.033f,.79f); Vertex(.06f,.81f);
                for (int i = 0; i < 14; i++)
                    mesh.AddTriangle(start, start + 1 + i, start + 1 + (i+1)%14);
            }
            Plaque(0,0,96,38,new Color32(70,43,29,255));
            Plaque(1,1,94,36,gold);
            Plaque(2.5f,2.5f,91,33,color);
            Plaque(7,17.5f,3,3,gold);
            Plaque(86,17.5f,3,3,gold);
        }
    }
}
