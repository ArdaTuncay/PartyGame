using System.Collections.Generic;
using Kaos.Minigames.NewWave;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Kaos.EditorTools
{
    /// <summary>
    /// Kaos Koşusu pistinin sabit parçalarını <see cref="RaceCourse"/> verisinden kurar (2026-12-04): zemin parçaları (aralarda uçurum),
    /// dar köprüler, bloklar ve kapı, süpürge direkleri, yan/ön/arka duvarlar. KAOS > Sahne > Kaos Koşusu Pistini Kur.
    /// Tekrar çalıştırılabilir: eski parçaları kalıp (malzeme, çarpıştırıcı, katman) olarak kullanır, sonra siler.
    /// Hareketli engeller (süpürge çubukları, iticiler) sahnede değildir; oyun sırasında kodla çizilir.
    /// </summary>
    public static class KaosKosusuCourseBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Minigames/KaosKosusu.unity";
        private const string RootName = "Course";
        private const float WallThickness = 1.5f;
        private const float WallHeight = 6f;
        private const float FloorThickness = 0.5f;

        [MenuItem("KAOS/Sahne/Kaos Koşusu Pistini Kur")]
        public static void Build()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    return;
                }

                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            var existing = new List<GameObject>();
            GameObject floor = Template(scene, existing, "Floor", RootName + "/Floor_0");
            GameObject wall = Template(scene, existing, "Walls/WallLeft", RootName + "/WallLeft");
            GameObject block = Template(scene, existing, "Walls/Block1", RootName + "/Block_0");
            GameObject pillar = Template(scene, existing, "Walls/Pillar1", RootName + "/Post_0");
            if (floor == null || wall == null || block == null || pillar == null)
            {
                Debug.LogError("Kaos Koşusu: kalıp parçalar (Floor, WallLeft, Block1, Pillar1) sahnede bulunamadı.");
                return;
            }

            var root = new GameObject(RootName + "_yeni").transform;
            SceneManager.MoveGameObjectToScene(root.gameObject, scene);

            // Zemin parçaları: üst yüzey y = 0; aralarda uçurum.
            int index = 0;
            foreach (Vector2 segment in RaceCourse.FloorSegments())
            {
                Place(floor, root, "Floor_" + index++, new Vector3(0f, -FloorThickness * 0.5f, (segment.x + segment.y) * 0.5f),
                    new Vector3(RaceCourse.HalfWidth * 2f, FloorThickness, segment.y - segment.x));
            }

            index = 0;
            foreach (RaceGap gap in RaceCourse.Gaps)
            {
                Place(floor, root, "Bridge_" + index++, new Vector3(gap.BridgeX, -FloorThickness * 0.5f, (gap.FromZ + gap.ToZ) * 0.5f),
                    new Vector3(gap.BridgeHalfWidth * 2f, FloorThickness, gap.ToZ - gap.FromZ));
            }

            index = 0;
            foreach (RaceBox box in RaceCourse.Blocks)
            {
                Place(block, root, "Block_" + index++, box.Center, box.Size);
            }

            // Süpürge direkleri (silindir; çubuk bunların etrafında döner).
            Material postMaterial = pillar.GetComponent<Renderer>().sharedMaterial;
            index = 0;
            foreach (RaceSweeper sweeper in RaceCourse.Sweepers)
            {
                GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                post.name = "Post_" + index++;
                post.transform.SetParent(root, false);
                post.transform.position = new Vector3(sweeper.Pivot.x, 0.75f, sweeper.Pivot.y);
                post.transform.localScale = new Vector3(RaceSweeper.PostRadius * 2f - 0.2f, 0.75f, RaceSweeper.PostRadius * 2f - 0.2f);
                post.GetComponent<Renderer>().sharedMaterial = postMaterial;
                post.layer = pillar.layer;
            }

            float length = RaceCourse.FrontWallZ - RaceCourse.BackWallZ;
            float middle = (RaceCourse.FrontWallZ + RaceCourse.BackWallZ) * 0.5f;
            float side = RaceCourse.HalfWidth + WallThickness * 0.5f;
            Place(wall, root, "WallLeft", new Vector3(-side, WallHeight * 0.5f, middle), new Vector3(WallThickness, WallHeight, length + 2f * WallThickness));
            Place(wall, root, "WallRight", new Vector3(side, WallHeight * 0.5f, middle), new Vector3(WallThickness, WallHeight, length + 2f * WallThickness));
            Place(wall, root, "WallFront", new Vector3(0f, WallHeight * 0.5f, RaceCourse.FrontWallZ + WallThickness * 0.5f),
                new Vector3(side * 2f + WallThickness, WallHeight, WallThickness));
            Place(wall, root, "WallBack", new Vector3(0f, WallHeight * 0.5f, RaceCourse.BackWallZ - WallThickness * 0.5f),
                new Vector3(side * 2f + WallThickness, WallHeight, WallThickness));

            foreach (GameObject old in existing)
            {
                if (old != null)
                {
                    Object.DestroyImmediate(old);
                }
            }

            root.name = RootName;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Kaos Koşusu pisti kuruldu: " + root.childCount + " parça, bitiş z = " + RaceCourse.FinishZ + ".");
        }

        /// <summary>İlk kurulumda eski sahne nesnesini, sonrakilerde önceki kurulumun parçasını kalıp alır; eskileri silinecekler listesine ekler.</summary>
        private static GameObject Template(Scene scene, List<GameObject> toDelete, string firstPath, string rebuiltPath)
        {
            GameObject found = Find(scene, firstPath) ?? Find(scene, rebuiltPath);
            foreach (GameObject top in scene.GetRootGameObjects())
            {
                if ((top.name == "Floor" || top.name == "Walls" || top.name == RootName) && !toDelete.Contains(top))
                {
                    toDelete.Add(top);
                }
            }

            return found;
        }

        private static GameObject Find(Scene scene, string path)
        {
            string[] parts = path.Split('/');
            foreach (GameObject top in scene.GetRootGameObjects())
            {
                if (top.name != parts[0])
                {
                    continue;
                }

                Transform t = top.transform;
                for (int i = 1; i < parts.Length && t != null; i++)
                {
                    t = t.Find(parts[i]);
                }

                if (t != null)
                {
                    return t.gameObject;
                }
            }

            return null;
        }

        private static void Place(GameObject template, Transform root, string name, Vector3 position, Vector3 scale)
        {
            GameObject copy = Object.Instantiate(template, root);
            copy.name = name;
            copy.transform.position = position;
            copy.transform.rotation = Quaternion.identity;
            copy.transform.localScale = scale;
        }
    }
}
