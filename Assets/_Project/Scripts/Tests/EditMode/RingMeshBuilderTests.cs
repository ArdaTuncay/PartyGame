using System;
using Kaos.Minigames.ItisRingi;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kaos.Tests.EditMode
{
    /// <summary>Halka mesh üreticisini denetler (İtiş Ringi platformu).</summary>
    public sealed class RingMeshBuilderTests
    {
        [Test]
        public void Ring_HasHoleAndRightSize()
        {
            Mesh mesh = RingMeshBuilder.Build(4f, 6f, 0.5f, 32);
            try
            {
                Assert.That(mesh.bounds.extents.x, Is.EqualTo(6f).Within(0.01f));
                Assert.That(mesh.bounds.max.y, Is.EqualTo(0f).Within(1e-4f), "üst yüz y = 0");
                Assert.That(mesh.bounds.min.y, Is.EqualTo(-0.5f).Within(1e-4f));

                // Ortada delik var: hiçbir köşe iç yarıçaptan içeride değil.
                foreach (Vector3 v in mesh.vertices)
                {
                    Assert.That(new Vector2(v.x, v.z).magnitude, Is.GreaterThanOrEqualTo(4f - 1e-3f));
                }

                Assert.That(mesh.triangles.Length % 3, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void TopFace_PointsUp()
        {
            Mesh mesh = RingMeshBuilder.Build(0f, 3f, 0.5f, 24);
            try
            {
                int[] t = mesh.triangles;
                Vector3[] v = mesh.vertices;
                // İlk üçgen üst yüzün parçası: Unity'de önden bakış saat yönündedir → normal yukarı.
                Vector3 normal = Vector3.Cross(v[t[1]] - v[t[0]], v[t[2]] - v[t[0]]);
                Assert.That(normal.y, Is.GreaterThan(0f));
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void InvalidArguments_Throw()
        {
            Assert.Throws<ArgumentException>(() => RingMeshBuilder.Build(5f, 4f, 0.5f, 32));
            Assert.Throws<ArgumentException>(() => RingMeshBuilder.Build(1f, 4f, 0f, 32));
            Assert.Throws<ArgumentException>(() => RingMeshBuilder.Build(1f, 4f, 0.5f, 2));
        }
    }
}
