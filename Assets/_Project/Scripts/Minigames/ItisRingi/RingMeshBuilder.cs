using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kaos.Minigames.ItisRingi
{
    /// <summary>
    /// Halka (ya da iç yarıçap 0 ise daire) biçimli, kalınlığı olan bir mesh üretir: üst yüz, alt yüz, dış ve iç duvar.
    /// Mesh'in üst yüzü y = 0'dadır, kalınlık aşağı doğrudur. Yer tutucu platform içindir (görsel tasarım sonra).
    /// </summary>
    public static class RingMeshBuilder
    {
        public static Mesh Build(float innerRadius, float outerRadius, float thickness, int segments)
        {
            if (innerRadius < 0f || outerRadius <= innerRadius)
            {
                throw new ArgumentException($"Yarıçaplar hatalı: iç {innerRadius}, dış {outerRadius}.");
            }

            if (thickness <= 0f || segments < 3)
            {
                throw new ArgumentException("Kalınlık pozitif, bölüm sayısı en az 3 olmalı.");
            }

            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            bool isDisc = innerRadius <= 0f;

            AddFace(vertices, triangles, innerRadius, outerRadius, 0f, segments, isDisc, up: true);
            AddFace(vertices, triangles, innerRadius, outerRadius, -thickness, segments, isDisc, up: false);
            AddWall(vertices, triangles, outerRadius, thickness, segments, facingOut: true);
            if (!isDisc)
            {
                AddWall(vertices, triangles, innerRadius, thickness, segments, facingOut: false);
            }

            var mesh = new Mesh { name = isDisc ? "RingDisc" : "Ring" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector3 Point(float radius, int i, int segments, float y)
        {
            float angle = i * Mathf.PI * 2f / segments;
            return new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
        }

        private static void AddFace(List<Vector3> v, List<int> t, float inner, float outer, float y, int segments,
            bool isDisc, bool up)
        {
            int start = v.Count;
            if (isDisc)
            {
                v.Add(new Vector3(0f, y, 0f));
                for (int i = 0; i < segments; i++)
                {
                    v.Add(Point(outer, i, segments, y));
                }

                for (int i = 0; i < segments; i++)
                {
                    int a = start + 1 + i;
                    int b = start + 1 + (i + 1) % segments;
                    AddTriangle(t, start, a, b, up);
                }

                return;
            }

            for (int i = 0; i < segments; i++)
            {
                v.Add(Point(inner, i, segments, y));
                v.Add(Point(outer, i, segments, y));
            }

            for (int i = 0; i < segments; i++)
            {
                int i0 = start + i * 2;
                int o0 = i0 + 1;
                int i1 = start + (i + 1) % segments * 2;
                int o1 = i1 + 1;
                AddTriangle(t, i0, o0, o1, up);
                AddTriangle(t, i0, o1, i1, up);
            }
        }

        private static void AddWall(List<Vector3> v, List<int> t, float radius, float thickness, int segments, bool facingOut)
        {
            int start = v.Count;
            for (int i = 0; i < segments; i++)
            {
                v.Add(Point(radius, i, segments, 0f));
                v.Add(Point(radius, i, segments, -thickness));
            }

            for (int i = 0; i < segments; i++)
            {
                int top0 = start + i * 2;
                int bottom0 = top0 + 1;
                int top1 = start + (i + 1) % segments * 2;
                int bottom1 = top1 + 1;
                AddTriangle(t, top0, bottom0, top1, facingOut);
                AddTriangle(t, bottom0, bottom1, top1, facingOut);
            }
        }

        // Unity'de saat yönündeki üçgen önden görünür. "up" ya da "facingOut" false ise sıra ters çevrilir.
        private static void AddTriangle(List<int> t, int a, int b, int c, bool front)
        {
            if (front)
            {
                t.Add(a);
                t.Add(c);
                t.Add(b);
            }
            else
            {
                t.Add(a);
                t.Add(b);
                t.Add(c);
            }
        }
    }
}
