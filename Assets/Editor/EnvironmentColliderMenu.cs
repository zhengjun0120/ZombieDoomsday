// @trace DR-98 DR-105 SYS-05 SYS-07
namespace ZombieDoomsday.EditorTools
{
    using System.Collections.Generic;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using ZombieDoomsday.Gameplay.Combat;

    /// <summary>
    /// Scene menu helper for environment obstacles: adds a collider matching the sprite
    /// silhouette (PolygonCollider2D from the generated physics shape, BoxCollider2D
    /// fallback; TilemapCollider2D for tile layers) to every descendant of the objects
    /// named "Environment". At Play the runtime does the same automatically
    /// (MapSceneTiles.Capture) and saving a scene runs the same pass (see
    /// EnvironmentColliderAutoSave), so the menu is for baking the colliders explicitly.
    /// </summary>
    public static class EnvironmentColliderMenu
    {
        [MenuItem("ZombieDoomsday/Environment/Add Sprite Colliders")]
        public static void AddSpriteColliders()
        {
            var roots = new List<GameObject>();
            Scene scene;
            PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.prefabContentsRoot != null)
            {
                EnvironmentObstacles.CollectEnvironmentRoots(stage.prefabContentsRoot, roots);
                scene = stage.prefabContentsRoot.scene;
            }
            else
            {
                scene = SceneManager.GetActiveScene();
                if (!scene.IsValid())
                {
                    Debug.LogWarning("[Environment] no valid active scene");
                    return;
                }

                GameObject[] sceneRoots = scene.GetRootGameObjects();
                for (int i = 0; i < sceneRoots.Length; i++)
                {
                    if (sceneRoots[i] != null)
                    {
                        EnvironmentObstacles.CollectEnvironmentRoots(sceneRoots[i], roots);
                    }
                }
            }

            if (roots.Count == 0)
            {
                Debug.LogWarning("[Environment] no object named '" + EnvironmentObstacles.ObjectName + "' found; nothing to do");
                return;
            }

            int added = 0;
            for (int i = 0; i < roots.Count; i++)
            {
                added += EnvironmentObstacles.EnsureColliders(roots[i]);
                EditorUtility.SetDirty(roots[i]);
            }

            if (added > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
            }

            Debug.Log(
                "[Environment] " + roots.Count + " object(s) named '" + EnvironmentObstacles.ObjectName + "' processed, "
                + added + " collider(s) added (sprite-outline PolygonCollider2D / BoxCollider2D fallback / TilemapCollider2D). "
                + (added > 0 ? "Save (Ctrl+S) to keep them, then press Play to verify navigation and blocking." : "All descendants already had colliders."));
        }
    }

    /// <summary>
    /// Saving a scene runs the same Environment pass as Play mode (EnvironmentObstacles.
    /// EnsureColliders), so objects added under "Environment" later get the same collider
    /// as the originals and the result is persisted with the scene. Objects that already
    /// have a blocking collider are left untouched.
    /// </summary>
    [InitializeOnLoad]
    internal static class EnvironmentColliderAutoSave
    {
        static EnvironmentColliderAutoSave()
        {
            EditorSceneManager.sceneSaving += OnSceneSaving;
        }

        private static void OnSceneSaving(Scene scene, string scenePath)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                return;
            }

            var roots = new List<GameObject>();
            GameObject[] sceneRoots = scene.GetRootGameObjects();
            for (int i = 0; i < sceneRoots.Length; i++)
            {
                if (sceneRoots[i] != null)
                {
                    EnvironmentObstacles.CollectEnvironmentRoots(sceneRoots[i], roots);
                }
            }

            if (roots.Count == 0)
            {
                return;
            }

            int added = 0;
            for (int i = 0; i < roots.Count; i++)
            {
                added += EnvironmentObstacles.EnsureColliders(roots[i]);
            }

            if (added > 0)
            {
                Debug.Log(
                    "[Environment] auto-added " + added + " collider(s) below '" + EnvironmentObstacles.ObjectName
                    + "' while saving " + scenePath + " (sprite-outline PolygonCollider2D, same as Play mode).");
            }
        }
    }
}
