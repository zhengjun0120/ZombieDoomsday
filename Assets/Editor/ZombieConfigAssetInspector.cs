// @trace DR-53 DR-57 SYS-04 (editor tooling)
namespace ZombieDoomsday.EditorTools
{
    using System;
    using UnityEditor;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Zombies;

    /// <summary>
    /// Inspector panel for zombie config assets (base + all kinds). Shows the shared stats
    /// plus only the numeric group that belongs to the asset's mechanic kind: melee zombies
    /// get damage / reach / swing interval; ranged zombies (mutants) get shot damage, shoot
    /// range, shot interval, preferred range, projectile speed and lifetime. Mechanics
    /// themselves are not configured here (they live in ZombieMechanics); unknown future
    /// subclasses fall back to drawing their remaining serialized fields. During Play the
    /// zombie kind table reloads immediately so newly spawned zombies use the new numbers.
    /// </summary>
    [CustomEditor(typeof(ZombieConfigAsset), true)]
    public sealed class ZombieConfigAssetInspector : Editor
    {
        private static readonly string[] CommonFieldNames =
        {
            "configId", "displayName", "maxHealth", "moveSpeed", "hitScore", "killScore"
        };

        private SerializedProperty configId;
        private SerializedProperty displayName;
        private SerializedProperty maxHealth;
        private SerializedProperty moveSpeed;
        private SerializedProperty hitScore;
        private SerializedProperty killScore;

        private void OnEnable()
        {
            configId = serializedObject.FindProperty("configId");
            displayName = serializedObject.FindProperty("displayName");
            maxHealth = serializedObject.FindProperty("maxHealth");
            moveSpeed = serializedObject.FindProperty("moveSpeed");
            hitScore = serializedObject.FindProperty("hitScore");
            killScore = serializedObject.FindProperty("killScore");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var config = (ZombieConfigAsset)target;

            EditorGUILayout.LabelField("Zombie Config — " + config.MechanicKind, EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Numbers only. The " + config.MechanicKind + " behaviour lives in code (ZombieMechanics); add a new kind with a ZombieConfigAsset subclass + mechanic class.",
                MessageType.Info);

            if (configId != null)
            {
                using (new EditorGUI.DisabledScope(true))
                {
                    EditorGUILayout.PropertyField(configId, new GUIContent("Config Id"));
                }
            }

            if (displayName != null)
            {
                EditorGUILayout.PropertyField(displayName, new GUIContent("Display Name"));
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Shared Stats", EditorStyles.boldLabel);
            DrawFloatSlider(maxHealth, "Max Health", 1f, 2000f, 1f);
            DrawFloatSlider(moveSpeed, "Move Speed", 0.1f, 10f, 10f);
            DrawIntSlider(hitScore, "Hit Score", 0, 100);
            DrawIntSlider(killScore, "Kill Score", 0, 500);

            if (target is MeleeZombieConfigAsset)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Melee Attack", EditorStyles.boldLabel);
                DrawFloatSlider(serializedObject.FindProperty("attackDamage"), "Attack Damage", 0f, 200f, 1f);
                DrawFloatSlider(serializedObject.FindProperty("attackRange"), "Attack Range", 0.2f, 3f, 20f);
                DrawFloatSlider(serializedObject.FindProperty("attackIntervalSeconds"), "Attack Interval (s)", 0.1f, 5f, 10f);
            }
            else if (target is RangedZombieConfigAsset)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Ranged Attack", EditorStyles.boldLabel);
                DrawFloatSlider(serializedObject.FindProperty("attackDamage"), "Shot Damage", 0f, 200f, 1f);
                DrawFloatSlider(serializedObject.FindProperty("attackRange"), "Shoot Range", 1f, 20f, 10f);
                DrawFloatSlider(serializedObject.FindProperty("attackIntervalSeconds"), "Shot Interval (s)", 0.1f, 10f, 10f);
                DrawFloatSlider(serializedObject.FindProperty("preferredRange"), "Preferred Range", 0.5f, 20f, 10f);
                DrawFloatSlider(serializedObject.FindProperty("projectileSpeed"), "Projectile Speed", 1f, 40f, 10f);
                DrawFloatSlider(serializedObject.FindProperty("projectileLifetime"), "Projectile Lifetime (s)", 0.2f, 10f, 10f);
            }
            else
            {
                // Unknown zombie kind: draw its own serialized fields generically so new kinds
                // added in code work in the Inspector without touching this editor.
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Kind-Specific Stats", EditorStyles.boldLabel);
                SerializedProperty iterator = serializedObject.GetIterator();
                bool enterChildren = true;
                while (iterator.NextVisible(enterChildren))
                {
                    enterChildren = false;
                    if (iterator.name == "m_Script" || Array.IndexOf(CommonFieldNames, iterator.name) >= 0)
                    {
                        continue;
                    }

                    EditorGUILayout.PropertyField(iterator, true);
                }
            }

            bool changed = serializedObject.ApplyModifiedProperties();
            if (changed)
            {
                EditorUtility.SetDirty(target);
                if (Application.isPlaying && CombatDirector.Instance != null)
                {
                    CombatDirector.Instance.ReloadZombieConfigs();
                }
            }

            if (Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Play mode: new numbers apply to zombies spawned from now on (existing zombies keep their stats).", MessageType.None);
            }
        }

        private static void DrawFloatSlider(SerializedProperty property, string label, float min, float max, float stepsPerUnit)
        {
            if (property == null)
            {
                return;
            }

            EditorGUILayout.Slider(property, min, max, label);
            float value = property.floatValue;
            float rounded = Mathf.Round(value * stepsPerUnit) / stepsPerUnit;
            if (Mathf.Abs(rounded - value) > 0.0001f)
            {
                property.floatValue = Mathf.Clamp(rounded, min, max);
            }
        }

        private static void DrawIntSlider(SerializedProperty property, string label, int min, int max)
        {
            if (property == null)
            {
                return;
            }

            EditorGUILayout.IntSlider(property, min, max, label);
        }
    }
}
