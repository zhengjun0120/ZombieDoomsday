// @trace DR-100 DR-101 DR-102 FR-07-02 SYS-07 (editor tooling)
namespace ZombieDoomsday.EditorTools
{
    using UnityEditor;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Interaction;

    /// <summary>
    /// Door Panel inspector for scene DoorView objects: edits the door id, label and the
    /// round at which the door opens automatically, plus its scene references. Doors no
    /// longer charge gold; the Open Round filled in here is re-read at every round start,
    /// so Play-mode edits apply from the next round (doors already open stay open).
    /// </summary>
    [CustomEditor(typeof(DoorView))]
    public sealed class DoorViewInspector : Editor
    {
        private SerializedProperty doorId;
        private SerializedProperty label;
        private SerializedProperty openRound;
        private SerializedProperty spriteRenderer;
        private SerializedProperty blockingCollider;
        private SerializedProperty closedSprite;
        private SerializedProperty openSprite;
        private SerializedProperty closedPlaceholderColor;
        private SerializedProperty openPlaceholderColor;

        private void OnEnable()
        {
            doorId = serializedObject.FindProperty("doorId");
            label = serializedObject.FindProperty("label");
            openRound = serializedObject.FindProperty("openRound");
            spriteRenderer = serializedObject.FindProperty("spriteRenderer");
            blockingCollider = serializedObject.FindProperty("blockingCollider");
            closedSprite = serializedObject.FindProperty("closedSprite");
            openSprite = serializedObject.FindProperty("openSprite");
            closedPlaceholderColor = serializedObject.FindProperty("closedPlaceholderColor");
            openPlaceholderColor = serializedObject.FindProperty("openPlaceholderColor");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.LabelField("Door Panel", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Doors open automatically when their configured round starts (no gold, no interaction). Linked spawn hatches unlock in time for that same round; set the round below.",
                MessageType.Info);

            EditorGUILayout.PropertyField(doorId, new GUIContent("Door Id"));
            EditorGUILayout.PropertyField(label, new GUIContent("Label"));

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Open Schedule", EditorStyles.boldLabel);
            if (openRound != null)
            {
                EditorGUI.BeginChangeCheck();
                int value = EditorGUILayout.IntField(
                    new GUIContent("Open Round", "Round number at which this door opens automatically (minimum 1). 1 = opens as soon as round 1 starts."),
                    openRound.intValue);
                if (EditorGUI.EndChangeCheck())
                {
                    openRound.intValue = Mathf.Max(1, value);
                }
            }

            if (Application.isPlaying)
            {
                EditorGUILayout.HelpBox(
                    "Play mode: Open Round is re-read each time a new round starts; doors already open stay open. Restart (Ctrl+R) to re-test from round 1.",
                    MessageType.None);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Scene References", EditorStyles.boldLabel);
            DrawProperty(spriteRenderer, "Sprite Renderer");
            DrawProperty(blockingCollider, "Blocking Collider");
            DrawProperty(closedSprite, "Closed Sprite");
            DrawProperty(openSprite, "Open Sprite");
            DrawProperty(closedPlaceholderColor, "Closed Placeholder Color");
            DrawProperty(openPlaceholderColor, "Open Placeholder Color");

            serializedObject.ApplyModifiedProperties();
        }

        private static void DrawProperty(SerializedProperty property, string label)
        {
            if (property != null)
            {
                EditorGUILayout.PropertyField(property, new GUIContent(label));
            }
        }
    }
}
