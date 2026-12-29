using UnityEngine;
using UnityEngine.UI;

namespace GunArmy
{
    // Draw just the approved scroll silhouette from the unmodified 1086 x 1448 image.
    [RequireComponent(typeof(Image))]
    public sealed class GunArmyEquipScroll : BaseMeshEffect
    {
        // Source y, left edge, right edge. Horizontal strips retain the original UVs.
        private static readonly Vector3[] Edges =
        {
            new(12,543,545), new(36,511,566), new(54,482,595),
            new(54,62,1028), new(65,50,1038), new(110,48,1038),
            new(127,64,1024), new(127,99,988), new(1286,99,988),
            new(1286,63,1022), new(1308,47,1039), new(1349,47,1040),
            new(1368,61,1026), new(1368,528,558), new(1409,530,558),
            new(1436,543,545)
        };

        // The detail artwork has a taller tassel and wider end caps.
        private static readonly Vector3[] DetailEdges =
        {
            new(12,542,545), new(29,524,562), new(30,520,566),
            new(36,518,568), new(40,498,588), new(46,487,599), new(46,82,1004), new(56,76,1010),
            new(58,75,1011),
            new(58,60,1026), new(64,54,1032), new(79,50,1036), new(101,50,1036),
            new(116,54,1032), new(122,61,1025), new(122,76,1010),
            new(130,81,1005), new(130,99,987), new(1281,99,987),
            new(1281,79,1007), new(1291,72,1014), new(1291,57,1029),
            new(1301,49,1037), new(1320,46,1040), new(1341,50,1036),
            new(1352,56,1030), new(1352,72,1014), new(1363,81,1005),
            new(1363,531,555), new(1378,530,556), new(1410,524,562),
            new(1430,522,564), new(1435,541,545)
        };

        [SerializeField] private bool detailOutline;

        public void UseDetailOutline()
        {
            detailOutline = true;
            graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || mesh.currentVertCount!=4) return;
            var bottom=UIVertex.simpleVert;
            var top=UIVertex.simpleVert;
            mesh.PopulateUIVertex(ref bottom,0);
            mesh.PopulateUIVertex(ref top,2);
            mesh.Clear();
            var edges = detailOutline ? DetailEdges : Edges;
            for (int i=0;i<edges.Length;i++)
            {
                var edge=edges[i];
                float v=1f-edge.x/1448f;
                for (int side=0;side<2;side++)
                {
                    float u=edge[side+1]/1086f;
                    var vertex=bottom;
                    vertex.position=new Vector3(Mathf.Lerp(bottom.position.x,top.position.x,u),
                        Mathf.Lerp(bottom.position.y,top.position.y,v),0f);
                    vertex.uv0=new Vector2(Mathf.Lerp(bottom.uv0.x,top.uv0.x,u),
                        Mathf.Lerp(bottom.uv0.y,top.uv0.y,v));
                    mesh.AddVert(vertex);
                }
                if(i==0 || edges[i-1].x==edge.x) continue;
                int a=i*2-2;
                mesh.AddTriangle(a,a+1,a+2);
                mesh.AddTriangle(a+2,a+1,a+3);
            }
        }
    }
}
