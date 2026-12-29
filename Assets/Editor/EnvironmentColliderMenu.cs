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
    /// bounds (BoxCollider2D; TilemapCollider2D for tile layers) to every descendant of
    /// the objects named "Environment". At Play the runtime does the same automatically
    /// (MapSceneTiles.Capture), so the menu is for baking the colliders into the scene
    /// (or into an open Environment prefab) so they are visible/editable in the editor.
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
                + added + " collider(s) added (sprite-sized BoxCollider2D / TilemapCollider2D). "
                + (added > 0 ? "Save (Ctrl+S) to keep them, then press Play to verify navigation and blocking." : "All descendants already had colliders."));
        }
    }
}
