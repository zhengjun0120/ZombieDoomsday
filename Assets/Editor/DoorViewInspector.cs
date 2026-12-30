// @trace DR-100 DR-101 DR-102 FR-07-02 SYS-07 (editor tooling)
namespace ZombieDoomsday.EditorTools
{
    using UnityEditor;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Gameplay.Map;

    [CustomEditor(typeof(DoorView))]
    public sealed class DoorViewInspector : Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(serializedObject.FindProperty("doorId"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("label"));

            SerializedProperty mode = serializedObject.FindProperty("openingMode");
            EditorGUILayout.PropertyField(mode);

            if ((DoorOpeningMode)mode.enumValueIndex == DoorOpeningMode.FixedRound)
            {
                EditorGUILayout.HelpBox(
                    "特殊门（固定回合）：到达 Open Round 回合开始时自动开门，不显示交互提示、不扣金币；开门后立即通行并解锁关联出怪口。回合从 1 开始计数。",
                    MessageType.Info);
                EditorGUILayout.PropertyField(serializedObject.FindProperty("openRound"), new GUIContent("Open Round"));
            }
            else
            {
                EditorGUILayout.HelpBox(
                    "付费门：靠近后按 E 支付金币开门。开门后立即通行，关联出怪口从下一回合开始参与刷怪。修改价格后重开本局生效。",
                    MessageType.Info);
                EditorGUILayout.PropertyField(serializedObject.FindProperty("price"));
            }

            DrawPropertiesExcluding(serializedObject, "m_Script", "doorId", "label", "openingMode", "openRound", "price");
            serializedObject.ApplyModifiedProperties();
        }
    }
}
