// @trace DR-100 DR-101 DR-102 FR-07-02 SYS-07 (editor tooling)
namespace ZombieDoomsday.EditorTools
{
    using UnityEditor;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Interaction;

    [CustomEditor(typeof(DoorView))]
    public sealed class DoorViewInspector : Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.HelpBox("靠近后按 E 支付金币开门。开门后立即通行，关联出怪口从下一回合开始参与刷怪。修改价格后重开本局生效。", MessageType.Info);
            DrawPropertiesExcluding(serializedObject, "m_Script");
            serializedObject.ApplyModifiedProperties();
        }
    }
}
