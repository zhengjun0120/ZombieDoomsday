// @trace DR-143 DR-144 DR-146 FR-10-01 FR-10-04 SYS-10 (editor tooling)
namespace ZombieDoomsday.EditorTools
{
    using UnityEditor;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Drinks;

    /// <summary>
    /// Drink Machine Panel inspector for DrinkConfigAsset: edits the drink identity, kind,
    /// machine price and Max Purchases (how many times the machine can be bought per run;
    /// each purchase stacks the effect), plus the stat modifier. During Play a change
    /// rebinds the machine logics immediately for subsequent purchases.
    /// </summary>
    [CustomEditor(typeof(DrinkConfigAsset))]
    public sealed class DrinkConfigAssetInspector : Editor
    {
        private SerializedProperty configId;
        private SerializedProperty displayName;
        private SerializedProperty kind;
        private SerializedProperty price;
        private SerializedProperty maxPurchases;
        private SerializedProperty stat;
        private SerializedProperty op;
        private SerializedProperty value;

        private void OnEnable()
        {
            configId = serializedObject.FindProperty("configId");
            displayName = serializedObject.FindProperty("displayName");
            kind = serializedObject.FindProperty("kind");
            price = serializedObject.FindProperty("price");
            maxPurchases = serializedObject.FindProperty("maxPurchases");
            stat = serializedObject.FindProperty("stat");
            op = serializedObject.FindProperty("op");
            value = serializedObject.FindProperty("value");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var config = (DrinkConfigAsset)target;

            EditorGUILayout.LabelField("Drink Machine Panel — " + config.ConfigId, EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "The drink machine sells this drink up to Max Purchases times per run. Each purchase costs Price gold (score is never spent) and stacks the effect as a separate source; after the limit the machine refuses further purchases.",
                MessageType.Info);

            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.PropertyField(configId, new GUIContent("Config Id"));
            }

            EditorGUILayout.PropertyField(displayName, new GUIContent("Display Name"));
            EditorGUILayout.PropertyField(kind, new GUIContent("Drink Kind"));

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Machine", EditorStyles.boldLabel);
            DrawIntSlider(price, "Price (gold)", 0, 2000);
            DrawIntSlider(maxPurchases, "Max Purchases", 1, 20);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Effect", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(stat, new GUIContent("Stat"));
            EditorGUILayout.PropertyField(op, new GUIContent("Operation"));
            if (value != null)
            {
                EditorGUILayout.Slider(value, 0.1f, 5f, "Value");
                float rounded = Mathf.Round(value.floatValue * 100f) / 100f;
                if (Mathf.Abs(rounded - value.floatValue) > 0.0001f)
                {
                    value.floatValue = Mathf.Clamp(rounded, 0.1f, 5f);
                }
            }

            if (price != null)
            {
                price.intValue = Mathf.Max(0, price.intValue);
            }

            if (maxPurchases != null)
            {
                maxPurchases.intValue = Mathf.Max(1, maxPurchases.intValue);
            }

            bool changed = serializedObject.ApplyModifiedProperties();
            if (changed)
            {
                EditorUtility.SetDirty(target);
                if (Application.isPlaying && CombatDirector.Instance != null)
                {
                    CombatDirector.Instance.ReloadDrinkConfigs();
                }
            }

            if (Application.isPlaying)
            {
                EditorGUILayout.HelpBox(
                    "Play mode: edited price / Max Purchases / effect apply to purchases from now on (already bought stacks stay).",
                    MessageType.None);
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
