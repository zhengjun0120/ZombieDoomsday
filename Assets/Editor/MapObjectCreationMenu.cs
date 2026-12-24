// @trace DR-98 DR-100 DR-107 SYS-05 SYS-07
namespace ZombieDoomsday.EditorTools
{
    using System.Collections.Generic;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Gameplay.Map;

    /// <summary>
    /// Scene menu helpers for the object-based map: creates a standalone door object
    /// (DoorView + BoxCollider2D blocking volume + sprite) or spawn hatch object
    /// (SpawnHatchView + blocker + planks) at the scene view pivot cell. Everything can
    /// then be moved/duplicated/resized in the scene like any other object; the runtime
    /// MapObjectSystem discovers them at Play.
    /// </summary>
    public static class MapObjectCreationMenu
    {
        private const string PropsRoot = "Assets/Art/P0/Props";

        [MenuItem("ZombieDoomsday/Combat/Create Door Object")]
        public static void CreateDoorObject()
        {
            Vector3 pivot = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
            int cellX = Mathf.FloorToInt(pivot.x);
            int cellY = Mathf.FloorToInt(pivot.y);
            // Default 1-wide, 2-tall doorway covering (cellX, cellY) and (cellX, cellY+1).
            var center = new Vector2(cellX + 0.5f, cellY + 1f);
            var size = new Vector2(1f, 2f);

            string id = NextId("door_new", CollectIds<DoorView>(v => v.DoorId));
            Sprite closed = LoadSingleSprite(PropsRoot + "/door_a_b_closed.png");
            Sprite open = LoadSingleSprite(PropsRoot + "/door_a_b_open.png");

            DoorView view = CombatSceneBuilder.CreateDoorObject(id, "New Door", 2, center, size, closed, open);
            Undo.RegisterCreatedObjectUndo(view.gameObject, "Create door object");
            EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
            Selection.activeGameObject = view.gameObject;
            Debug.Log("[Map] door object created: " + id + " at (" + center.x + "," + center.y + "). Drag/resize its BoxCollider2D to the opening; set Open Round in the Door panel (default 2); linked hatches pick it up through Linked Door.");
        }

        [MenuItem("ZombieDoomsday/Combat/Create Spawn Hatch Object")]
        public static void CreateSpawnHatchObject()
        {
            Vector3 pivot = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
            var exitCell = new Vector2Int(Mathf.FloorToInt(pivot.x), Mathf.FloorToInt(pivot.y));

            string id = NextId("hatch_new", CollectIds<SpawnHatchView>(v => v.HatchId));
            Sprite closed = LoadSingleSprite(PropsRoot + "/spawn_hatch_closed.png");
            Sprite open = LoadSingleSprite(PropsRoot + "/spawn_hatch_open.png");
            Sprite plank = LoadSingleSprite(PropsRoot + "/spawn_board_plank.png");

            SpawnHatchView view = CombatSceneBuilder.CreateHatchObject(
                id, null, 6, 2.5f, 1.5f, 10, 1.7f, exitCell, closed, open, plank);
            Undo.RegisterCreatedObjectUndo(view.gameObject, "Create spawn hatch object");
            EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
            Selection.activeGameObject = view.gameObject;
            Debug.Log("[Map] spawn hatch object created: " + id + " at exit cell (" + exitCell.x + "," + exitCell.y + "). Move its SpawnPoint child to choose where zombies spawn; set Linked Door in the Inspector to require a door (empty = available from round 1).");
        }

        /// <summary>
        /// Adds a "SpawnPoint" child to every SpawnHatchView in the scene that has none yet
        /// (at the default outward anchor) and wires the SpawnPoint field. Existing hatch
        /// objects then keep working without the implicit fallback position.
        /// </summary>
        [MenuItem("ZombieDoomsday/Combat/Add SpawnPoint Child To Hatches")]
        public static void AddSpawnPointsToHatches()
        {
            SpawnHatchView[] hatches = Object.FindObjectsOfType<SpawnHatchView>();
            int added = 0;
            for (int i = 0; i < hatches.Length; i++)
            {
                SpawnHatchView view = hatches[i];
                if (view == null || view.SpawnPoint != null)
                {
                    continue;
                }

                Transform existing = view.transform.Find("SpawnPoint");
                if (existing == null)
                {
                    var exitCell = new Vector2Int(Mathf.FloorToInt(view.transform.position.x), Mathf.FloorToInt(view.transform.position.y));
                    Vector2Int outward = CombatSceneBuilder.ResolveHatchOutwardForEditing(exitCell);
                    Vector2 spawn = MapLayout.DefaultHatchSpawn(exitCell, outward);
                    var spawnGo = new GameObject("SpawnPoint");
                    spawnGo.transform.SetParent(view.transform, false);
                    spawnGo.transform.position = new Vector3(spawn.x, spawn.y, 0f);
                    Undo.RegisterCreatedObjectUndo(spawnGo, "Add SpawnPoint child");
                    existing = spawnGo.transform;
                }

                var serialized = new SerializedObject(view);
                serialized.FindProperty("spawnPoint").objectReferenceValue = existing;
                serialized.ApplyModifiedProperties();
                EditorUtility.SetDirty(view);
                if (view.gameObject.scene.IsValid())
                {
                    EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
                }

                added++;
            }

            Debug.Log("[Map] SpawnPoint child added/wired for " + added + " hatch object(s) (out of " + hatches.Length + "). Move each SpawnPoint to choose where zombies appear.");
        }

        private static HashSet<string> CollectIds<T>(System.Func<T, string> getId) where T : Component
        {
            var ids = new HashSet<string>();
            T[] found = Object.FindObjectsOfType<T>();
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null)
                {
                    string id = getId(found[i]);
                    if (!string.IsNullOrEmpty(id))
                    {
                        ids.Add(id);
                    }
                }
            }

            return ids;
        }

        private static string NextId(string prefix, HashSet<string> used)
        {
            int n = 1;
            while (used.Contains(prefix + "_" + n))
            {
                n++;
            }

            return prefix + "_" + n;
        }

        private static Sprite LoadSingleSprite(string path)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < assets.Length; i++)
            {
                var sprite = assets[i] as Sprite;
                if (sprite != null)
                {
                    return sprite;
                }
            }

            return null;
        }
    }
}
