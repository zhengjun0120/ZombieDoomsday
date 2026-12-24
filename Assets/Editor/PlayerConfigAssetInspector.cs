// @trace DR-40 DR-43 DR-51 SYS-02 (editor tooling)
namespace ZombieDoomsday.EditorTools
{
    using UnityEditor;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Player;

    /// <summary>
    /// Inspector panel for PlayerConfigAsset (Assets/Configs/PlayerConfig.asset): slider-based
    /// tuning of the player's base attributes (max health, move speed, regen delay, regen per
    /// second) with a reset-to-defaults button. In Play mode every change is pushed into the
    /// running CombatDirector immediately; outside Play mode the values are picked up at the
    /// next Play / Ctrl+R restart.
    /// </summary>
    [CustomEditor(typeof(PlayerConfigAsset))]
    public sealed class PlayerConfigAssetInspector : Editor
    {
        private const float MaxHealthMin = 20f;
        private const float MaxHealthMax = 500f;
        private const float MoveSpeedMin = 0.5f;
        private const float MoveSpeedMax = 15f;
        private const float RegenDelayMin = 0f;
        private const float RegenDelayMax = 15f;
        private const float RegenPerSecondMin = 0f;
        private const float RegenPerSecondMax = 100f;

        private SerializedProperty configId;
        private SerializedProperty maxHealth;
        private SerializedProperty moveSpeed;
        private SerializedProperty regenDelaySeconds;
        private SerializedProperty regenPerSecond;

        private void OnEnable()
        {
            configId = serializedObject.FindProperty("configId");
            maxHealth = serializedObject.FindProperty("maxHealth");
            moveSpeed = serializedObject.FindProperty("moveSpeed");
            regenDelaySeconds = serializedObject.FindProperty("regenDelaySeconds");
            regenPerSecond = serializedObject.FindProperty("regenPerSecond");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            if (configId != null)
            {
                using (new EditorGUI.DisabledScope(true))
                {
                    EditorGUILayout.PropertyField(configId, new GUIContent("Config Id"));
                }
            }

            EditorGUILayout.LabelField("Player Attributes", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                Application.isPlaying
                    ? "Play mode: slider changes are applied to the running player immediately (current health is clamped only when Max Health is lowered)."
                    : "Base attributes used when a session starts. Values are picked up at Play and at Ctrl+R restart; during Play changes apply immediately.",
                MessageType.Info);

            EditorGUILayout.Space();
            EditorGUILayout.Slider(maxHealth, MaxHealthMin, MaxHealthMax, "Max Health");
            Snap(maxHealth, 1f);

            EditorGUILayout.Slider(moveSpeed, MoveSpeedMin, MoveSpeedMax, "Move Speed");
            Snap(moveSpeed, 10f);

            EditorGUILayout.Slider(regenDelaySeconds, RegenDelayMin, RegenDelayMax, "Regen Delay (s)");
            Snap(regenDelaySeconds, 2f);

            EditorGUILayout.Slider(regenPerSecond, RegenPerSecondMin, RegenPerSecondMax, "Regen / second");
            Snap(regenPerSecond, 1f);

            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset To Defaults", GUILayout.Height(26f)))
            {
                maxHealth.floatValue = PlayerConfigAsset.DefaultMaxHealth;
                moveSpeed.floatValue = PlayerConfigAsset.DefaultMoveSpeed;
                regenDelaySeconds.floatValue = PlayerConfigAsset.DefaultRegenDelay;
                regenPerSecond.floatValue = PlayerConfigAsset.DefaultRegenPerSecond;
            }

            EditorGUILayout.EndHorizontal();

            bool changed = serializedObject.ApplyModifiedProperties();
            if (changed)
            {
                EditorUtility.SetDirty(target);
                if (Application.isPlaying)
                {
                    ApplyToRunningGame();
                }
            }

            if (Application.isPlaying)
            {
                CombatDirector director = ResolveRunningDirector();
                if (director != null)
                {
                    var live = director.PlayerBaseDefinition;
                    EditorGUILayout.HelpBox(
                        "Live in game: Max Health " + live.MaxHealth.ToString("0") + " | Move Speed " + live.MoveSpeed.ToString("0.0")
                        + " | Regen Delay " + live.RegenDelay.ToString("0.0") + "s | Regen/s " + live.RegenPerSecond.ToString("0"),
                        MessageType.None);
                }
            }
        }

        private static void Snap(SerializedProperty property, float stepsPerUnit)
        {
            float value = property.floatValue;
            float rounded = Mathf.Round(value * stepsPerUnit) / stepsPerUnit;
            if (Mathf.Abs(rounded - value) > 0.0001f)
            {
                property.floatValue = rounded;
            }
        }

        private static void ApplyToRunningGame()
        {
            CombatDirector director = ResolveRunningDirector();
            if (director != null)
            {
                director.ReloadPlayerConfig();
            }
        }

        private static CombatDirector ResolveRunningDirector()
        {
            if (CombatDirector.Instance != null)
            {
                return CombatDirector.Instance;
            }

            return Object.FindObjectOfType<CombatDirector>();
        }
    }
}
