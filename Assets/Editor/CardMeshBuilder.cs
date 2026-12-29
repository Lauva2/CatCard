using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CatCard.EditorTools
{
    public static class CardMeshBuilder
    {
        public const string AssetPath = "Assets/Art/Cards/CardBody.asset";
        private const int Steps = 6, Across = 8, Along = 12;
        private const float X = .42f, Y = .6283333f, Radius = .08f, Inset = .009f, HalfDepth = .0165f;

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

            void Vertex(Vector3 v, Vector3 normal, int surface, float u = 0)
            {
                positions.Add(v);
                normals.Add(normal);
                uv.Add(surface == 2 ? new Vector2(u, v.z / (2 * HalfDepth) + .5f) :
                    new Vector2(.5f + (surface == 1 ? -v.x : v.x), .5f + v.y * 12f / 17f));
                region.Add(new Vector2(surface, 0));
            }

            Vector3 Corner(int side, float depth) =>
                new Vector3(side == 0 || side == 3 ? X : -X, side < 2 ? Y : -Y, depth);

            // The perimeter and the face have exactly the same subdivisions.
            // A flexing card stays closed along its entire rolled edge.
            int Ring(float depth, float inset, float angle)
            {
                int first = positions.Count;
                int count = 4 * Steps + 2 * (Across + Along);
                void Edge(Vector3 center, Vector3 radial)
                {
                    Vertex(center + radial * (Radius - inset),
                        radial * Mathf.Sin(angle) + Vector3.back * Mathf.Cos(angle), 2,
                        (positions.Count - first) / (float)count);
                }
                for (int side = 0; side < 4; side++)
                {
                    var center = Corner(side, depth);
                    var next = Corner((side + 1) % 4, depth);
                    Vector3 radial = default;
                    for (int j = 0; j <= Steps; j++)
                    {
                        float a = (side + j / (float)Steps) * Mathf.PI * .5f;
                        radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                        Edge(center, radial);
                    }
                    int spans = side % 2 == 0 ? Across : Along;
                    for (int j = 1; j < spans; j++)
                        Edge(Vector3.Lerp(center, next, j / (float)spans), radial);
                }
                return first;
            }

            void Face(bool back)
            {
                int surface = back ? 1 : 0;
                float depth = back ? HalfDepth : -HalfDepth;
                var normal = back ? Vector3.forward : Vector3.back;
                void Triangle(int a, int b, int c)
                {
                    indices.Add(a);
                    indices.Add(back ? b : c);
                    indices.Add(back ? c : b);
                }

                // Interior grid plus four narrow margins and quarter-circle corners.
                float Coordinate(int i, int n, float half) => i == 0 ? -half - Radius + Inset :
                    i == n + 2 ? half + Radius - Inset : Mathf.Lerp(-half, half, (i - 1) / (float)n);
                int first = positions.Count;
                int columns = Across + 3;
                for (int y = 0; y <= Along + 2; y++)
                for (int x = 0; x <= Across + 2; x++)
                {
                    int i = positions.Count;
                    Vertex(new Vector3(Coordinate(x, Across, X), Coordinate(y, Along, Y), depth), normal, surface);
                    if (x == 0 || y == 0) continue;
                    if ((x == 1 || x == Across + 2) && (y == 1 || y == Along + 2)) continue;
                    Triangle(i - columns - 1, i - columns, i);
                    Triangle(i - columns - 1, i, i - 1);
                }
                for (int side = 0; side < 4; side++)
                {
                    var center = Corner(side, depth);
                    int origin = first + (center.x > 0 ? Across + 1 : 1) + (center.y > 0 ? Along + 1 : 1) * columns;
                    for (int j = 0; j <= Steps; j++)
                    {
                        float a = (side + j / (float)Steps) * Mathf.PI * .5f;
                        var radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                        Vertex(center + radial * (Radius - Inset), normal, surface);
                        if (j > 0) Triangle(origin, positions.Count - 2, positions.Count - 1);
                    }
                }
            }

            Face(false);
            Face(true);
            int[] bands = {
                Ring(-HalfDepth,Inset,.2f), Ring(-.014f,.0025f,.77f), Ring(-.008f,0,1.57f),
                Ring(.008f,0,1.57f), Ring(.014f,.0025f,2.37f), Ring(HalfDepth,Inset,2.94f)
            };
            int perimeter = bands[1] - bands[0];
            for (int j = 1; j < bands.Length; j++)
            for (int i = 0; i < perimeter; i++)
            {
                int a = bands[j - 1], b = bands[j], k = (i + 1) % perimeter;
                indices.AddRange(new[] { a+i, a+k, b+k, a+i, b+k, b+i });
            }

            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, region);
            mesh.SetTriangles(indices, 0);
            var bounds = mesh.bounds;
            bounds.Expand(new Vector3(0, 0, .28f));
            mesh.bounds = bounds;
            if (fresh) AssetDatabase.CreateAsset(mesh, AssetPath);
            else EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssets();
        }
    }
}
