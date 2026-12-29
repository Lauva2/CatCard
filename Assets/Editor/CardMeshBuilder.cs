using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CatCard.EditorTools
{
    public static class CardMeshBuilder
    {
        public const string AssetPath = "Assets/Art/Cards/CardBody.asset";
        private const int Steps = 8, Count = (Steps + 1) * 4;

        [MenuItem("CatCard/Rebuild Card Mesh")]
        public static void Bake()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(AssetPath);
            bool fresh = !mesh;
            if (fresh) mesh = new Mesh { name = "Rounded card stock" };
            else mesh.Clear();
            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var region = new List<Vector2>();
            var indices = new List<int>();

            // Separate perimeter rings keep the bevel normal and the printed artwork independent.
            int Ring(float depth, float inset, int surface, float angle)
            {
                int first = positions.Count;
                for (int i = 0; i < Count; i++)
                {
                    int side = i / (Steps + 1);
                    float a = (side + i % (Steps + 1) / (float)Steps) * Mathf.PI * .5f;
                    var radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                    var center = new Vector3((side == 0 || side == 3) ? .42f : -.42f,
                        side < 2 ? .628333f : -.628333f, depth);
                    var v = center + radial * (.08f - inset);
                    positions.Add(v);
                    normals.Add(radial * Mathf.Sin(angle) + Vector3.back * Mathf.Cos(angle));
                    uv.Add(surface == 2 ? new Vector2(i / (float)Count, depth / .033f + .5f) :
                        new Vector2(.5f + (surface == 1 ? -v.x : v.x), .5f + v.y * 12f / 17f));
                    region.Add(new Vector2(surface, 0));
                }
                return first;
            }

            int face = Ring(-.0165f, .009f, 0, 0);
            int back = Ring(.0165f, .009f, 1, Mathf.PI);
            for (int i = 1; i < Count - 1; i++)
            {
                indices.AddRange(new[] { face, face+i+1, face+i, back, back+i, back+i+1 });
            }
            int[] bands = {
                Ring(-.0165f,.009f,2,.2f), Ring(-.014f,.0025f,2,.77f),
                Ring(-.008f,0,2,1.57f), Ring(.008f,0,2,1.57f),
                Ring(.014f,.0025f,2,2.37f), Ring(.0165f,.009f,2,2.94f)
            };
            for (int j = 1; j < bands.Length; j++)
            for (int i = 0; i < Count; i++)
            {
                int a = bands[j-1], b = bands[j], k = (i+1) % Count;
                indices.AddRange(new[] { a+i, a+k, b+k, a+i, b+k, b+i });
            }

            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, region);
            mesh.SetTriangles(indices, 0);
            if (fresh) AssetDatabase.CreateAsset(mesh, AssetPath);
            else EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssets();
        }
    }
}
