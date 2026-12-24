// @trace DR-68 DR-73 FR-06-01 FR-06-02 FR-06-03 SYS-06 (editor tooling)
namespace ZombieDoomsday.EditorTools
{
    using UnityEditor;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Economy;

    /// <summary>
    /// Debug Panel inspector for DebugConfigAsset (Assets/Configs/DebugConfig.asset):
    /// Starting Gold is applied to the wallet at every run start (Play and Ctrl+R restart);
    /// during Play the panel shows the live gold/score and lets the tester overwrite or add
    /// to the current gold immediately (score is never touched by debug edits).
    /// </summary>
    [CustomEditor(typeof(DebugConfigAsset))]
    public sealed class DebugConfigAssetInspector : Editor
    {
        private const int DebugGoldMax = 9999999;

        private SerializedProperty configId;
        private SerializedProperty startingGold;
        private int liveGold = -1;
        private int lastSeenGold = -1;
        private int lastSeenScore = -1;

        private void OnEnable()
        {
            configId = serializedObject.FindProperty("configId");
            startingGold = serializedObject.FindProperty("startingGold");
            liveGold = -1;
            lastSeenGold = -1;
            lastSeenScore = -1;
            EditorApplication.update += OnEditorUpdate;
        }

        private void OnDisable()
        {
            EditorApplication.update -= OnEditorUpdate;
        }

        private void OnEditorUpdate()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            CombatDirector director = CombatDirector.Instance;
            if (director != null && (director.Gold != lastSeenGold || director.Score != lastSeenScore))
            {
                Repaint();
            }
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            var config = (DebugConfigAsset)target;
            EditorGUILayout.LabelField("Debug Panel — " + config.ConfigId, EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Debug only. Starting Gold is added to the wallet each time a run starts (Play and Ctrl+R restart). During Play you can also change the current gold below; debug edits never change score.",
                MessageType.Info);

            if (configId != null)
            {
                using (new EditorGUI.DisabledScope(true))
                {
                    EditorGUILayout.PropertyField(configId, new GUIContent("Config Id"));
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Run Start", EditorStyles.boldLabel);
            if (startingGold != null)
            {
                EditorGUI.BeginChangeCheck();
                int value = EditorGUILayout.IntField(
                    new GUIContent("Starting Gold", "Gold granted when a run starts (0 = none). Applied at Play and every Ctrl+R restart."),
                    startingGold.intValue);
                if (EditorGUI.EndChangeCheck())
                {
                    startingGold.intValue = Mathf.Clamp(value, 0, DebugGoldMax);
                }
            }

            if (Application.isPlaying)
            {
                EditorGUILayout.HelpBox(
                    "Play mode: Starting Gold edits apply from the next run (click Restart or re-enter Play). Current gold below applies immediately.",
                    MessageType.None);
            }

            bool changed = serializedObject.ApplyModifiedProperties();
            if (changed)
            {
                EditorUtility.SetDirty(target);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Live Gold (Play mode)", EditorStyles.boldLabel);
            CombatDirector director = ResolveRunningDirector();
            if (!Application.isPlaying)
            {
                liveGold = -1;
                EditorGUILayout.HelpBox("Enter Play mode to change in-game gold here.", MessageType.None);
                return;
            }

            if (director == null)
            {
                EditorGUILayout.HelpBox("No CombatDirector found in the running scene.", MessageType.Warning);
                return;
            }

            lastSeenGold = director.Gold;
            lastSeenScore = director.Score;
            if (liveGold < 0)
            {
                liveGold = director.Gold;
            }

            EditorGUILayout.LabelField("Live in game: Gold " + director.Gold + " | Score " + director.Score, EditorStyles.miniBoldLabel);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Current Gold", GUILayout.Width(92f));
            liveGold = Mathf.Clamp(EditorGUILayout.IntField(liveGold, GUILayout.MinWidth(80f)), 0, DebugGoldMax);
            if (GUILayout.Button("Apply", GUILayout.Width(64f)))
            {
                if (director.DebugSetGold(liveGold))
                {
                    liveGold = director.Gold;
                }

                Repaint();
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            DrawAddButton(director, "+100", 100);
            DrawAddButton(director, "+500", 500);
            DrawAddButton(director, "+1000", 1000);
            DrawAddButton(director, "+5000", 5000);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Set To Starting Gold"))
            {
                if (director.DebugSetGold(director.DebugStartingGold))
                {
                    liveGold = director.Gold;
                }

                Repaint();
            }

            if (GUILayout.Button("Set To 0"))
            {
                if (director.DebugSetGold(0))
                {
                    liveGold = director.Gold;
                }

                Repaint();
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawAddButton(CombatDirector director, string label, int delta)
        {
            if (GUILayout.Button(label) && director.DebugAddGold(delta))
            {
                liveGold = director.Gold;
                Repaint();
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
