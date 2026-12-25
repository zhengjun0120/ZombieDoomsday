// @trace DR-64 DR-65 DR-89 DR-91 FR-13-01 FR-13-02 SYS-14 (editor tooling)
namespace ZombieDoomsday.EditorTools
{
    using UnityEditor;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Combat;

    /// <summary>
    /// HUD Text Panel inspector for HudTextConfigAsset (Assets/Configs/HudTextConfig.asset):
    /// edits every display string of the combat HUD, interaction prompts, toasts and the
    /// debug HUD. {0}/{1}... are live value placeholders; leaving a field empty falls back
    /// to the built-in English default. During Play a change bumps Revision, so the HUD
    /// rebuilds all texts immediately. "Reset All To Defaults" restores every string.
    /// </summary>
    [CustomEditor(typeof(HudTextConfigAsset))]
    public sealed class HudTextConfigAssetInspector : Editor
    {
        private struct Field
        {
            public readonly string Name;
            public readonly string Label;
            public readonly string Tip;

            public Field(string name, string label, string tip)
            {
                Name = name;
                Label = label;
                Tip = tip;
            }
        }

        private static readonly Field[] RoundFields =
        {
            new Field("roundFormat", "Day (Combat)", "Top-centre day label during combat. {0} = current day number."),
            new Field("roundIntermissionFormat", "Round (Intermission, legacy)", "Legacy template kept for compatibility; the HUD uses Top Tab Prompt during intermission."),
            new Field("nextRoundPrompt", "Top Tab Prompt", "Top-centre prompt during intermission. {0} = day number about to start (current day + 1)."),
            new Field("healthFormat", "Health", "{0} = current HP, {1} = max HP."),
            new Field("scoreFormat", "Score", "{0} = score."),
            new Field("goldFormat", "Gold", "{0} = gold."),
            new Field("reviveFormat", "Revives", "{0} = revives available.")
        };

        private static readonly Field[] WeaponFields =
        {
            new Field("weaponFormat", "Weapon", "{0} = weapon name, {1} = ammo in magazine, {2} = reserve ammo."),
            new Field("weaponReloadingSuffix", "Reloading Suffix", "Appended while reloading."),
            new Field("weaponDeviceSuffix", "Device Upgrade Suffix", "Appended when the weapon has the device upgrade."),
            new Field("weaponMysterySuffix", "Mystery Stack Suffix", "{0} = mystery stack count."),
            new Field("doubleDamageFormat", "Double Damage Buff", "{0} = remaining seconds."),
            new Field("infiniteAmmoFormat", "Infinite Ammo Buff", "{0} = remaining seconds."),
            new Field("buffSeparator", "Buff Separator", "Placed between two active buffs.")
        };

        private static readonly Field[] HintFields =
        {
            new Field("hintDead", "Hint: Dead", "Player is dead (no placeholders)."),
            new Field("hintEmptyNoReserve", "Hint: No Ammo", "Magazine and reserve are both empty (no placeholders)."),
            new Field("hintPrepare", "Hint: Intermission", "Hint during intermission (default empty).")
        };

        private static readonly Field[] PromptFields =
        {
            new Field("promptWeaponBuy", "Weapon Buy", "{0} = weapon name, {1} = cost."),
            new Field("promptWeaponBuyInsufficientGold", "Weapon Buy (No Gold)", "{0} = cost, {1} = weapon name."),
            new Field("promptWeaponRefill", "Weapon Refill", "{0} = cost."),
            new Field("promptWeaponRefillInsufficientGold", "Weapon Refill (No Gold)", "{0} = cost."),
            new Field("promptWeaponAmmoFull", "Ammo Full", "No placeholders."),
            new Field("promptOpenDoor", "Open Door", "{0} = door label, {1} = cost."),
            new Field("promptDoorInsufficientGold", "Door (No Gold)", "{0} = cost, {1} = door label."),
            new Field("promptBoardRepair", "Repair Boards", "{0} = current boards, {1} = max boards."),
            new Field("promptBoardRepairing", "Repairing Boards", "{0} = current boards, {1} = max boards."),
            new Field("promptBoardFull", "Boards Full", "No placeholders."),
            new Field("promptUpgradeAvailable", "Upgrade Available", "{0} = cost."),
            new Field("promptUpgradeInsufficientGold", "Upgrade (No Gold)", "{0} = cost."),
            new Field("promptUpgradeAlreadyUpgraded", "Already Upgraded", "No placeholders."),
            new Field("promptDrinkBuy", "Drink Buy", "{0} = drink name, {1} = cost; purchase count is appended."),
            new Field("promptDrinkBuyInsufficientGold", "Drink Buy (No Gold)", "{0} = cost, {1} = drink name; purchase count is appended."),
            new Field("promptDrinkLimitReached", "Drink Limit Reached", "{0} = drink name; purchase count is appended."),
            new Field("promptMysteryBoxOpen", "Mystery Box Open", "{0} = cost."),
            new Field("promptMysteryBoxInsufficientGold", "Mystery Box (No Gold)", "{0} = cost."),
            new Field("promptMysteryBoxBusy", "Mystery Box Busy", "No placeholders."),
            new Field("promptPurchaseCount", "Purchase Count Suffix", "{0} = bought count, {1} = max purchases.")
        };

        private static readonly Field[] ToastFields =
        {
            new Field("toastReviveGranted", "Revive Granted", "{0} = revives available."),
            new Field("toastDrinkAcquired", "Drink Acquired", "{0} = drink name."),
            new Field("toastDrinkAcquiredFallback", "Drink Acquired (No Name)", "Used when the drink has no name."),
            new Field("toastWeaponUpgraded", "Weapon Upgraded", "No placeholders."),
            new Field("toastMysteryOpening", "Mystery Box Opening", "No placeholders."),
            new Field("toastMysteryGotWeapon", "Mystery Got Weapon", "{0} = weapon name."),
            new Field("toastMysteryUpgraded", "Mystery Upgraded Duplicate", "{0} = weapon name, {1} = mystery stacks."),
            new Field("toastDoubleDamageEnded", "Double Damage Ended", "No placeholders."),
            new Field("toastInfiniteAmmoEnded", "Infinite Ammo Ended", "No placeholders."),
            new Field("toastDoubleDamageDrop", "Double Damage Pickup", "No placeholders."),
            new Field("toastInfiniteAmmoDrop", "Infinite Ammo Pickup", "No placeholders."),
            new Field("toastAmmoRefilled", "Ammo Refilled", "No placeholders."),
            new Field("toastRevived", "Revived", "{0} = revives left.")
        };

        private static readonly Field[] MenuFields =
        {
            new Field("menuTitle", "Main Menu Title", "Title shown on the main menu."),
            new Field("menuStartButton", "Start Button", "Main menu button: load the Combat scene."),
            new Field("menuQuitButton", "Quit Button", "Main menu button: quit the game."),
            new Field("pauseTitle", "Pause Title", "Title of the in-game Esc pause menu."),
            new Field("pauseHomeButton", "Back To Home Button", "Pause menu button: load the MainMenu scene."),
            new Field("pauseRestartButton", "Restart Button", "Pause menu button: restart the session."),
            new Field("pauseResumeHint", "Resume Hint", "Small hint under the pause buttons.")
        };

        private static readonly Field[] DebugFields =
        {
            new Field("debugPhaseFormat", "Phase Label", "{0} = session phase."),
            new Field("debugPausedHint", "Paused Hint", "Shown top-left while paused."),
            new Field("debugRunningHint", "Running Hint", "Shown top-left while running.")
        };

        private bool roundOpen = true;
        private bool weaponOpen = true;
        private bool hintOpen = true;
        private bool promptOpen = true;
        private bool toastOpen = false;
        private bool debugOpen = false;
        private bool menuOpen = true;

        private SerializedProperty configId;

        private void OnEnable()
        {
            configId = serializedObject.FindProperty("configId");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            var config = (HudTextConfigAsset)target;
            EditorGUILayout.LabelField("HUD Text Panel — " + config.ConfigId, EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Every HUD / prompt / toast / menu string. {0}, {1}... are live value placeholders shown in each tooltip. An empty field uses the built-in default. Edits apply immediately during Play (HUD / menu strings are rebuilt on change).",
                MessageType.Info);

            if (configId != null)
            {
                using (new EditorGUI.DisabledScope(true))
                {
                    EditorGUILayout.PropertyField(configId, new GUIContent("Config Id"));
                }
            }

            DrawSection("Round / Status", ref roundOpen, RoundFields);
            DrawSection("Weapon / Buffs", ref weaponOpen, WeaponFields);
            DrawSection("Hints", ref hintOpen, HintFields);
            DrawSection("Interaction Prompts", ref promptOpen, PromptFields);
            DrawSection("Toasts", ref toastOpen, ToastFields);
            DrawSection("Menus", ref menuOpen, MenuFields);
            DrawSection("Debug HUD", ref debugOpen, DebugFields);

            EditorGUILayout.Space();
            if (GUILayout.Button("Reset All To Defaults", GUILayout.Height(26f)))
            {
                Undo.RecordObject(config, "Reset HUD Text Defaults");
                config.ResetToDefaults();
                EditorUtility.SetDirty(config);
                serializedObject.Update();
                config.NotifyChanged();
            }

            bool changed = serializedObject.ApplyModifiedProperties();
            if (changed)
            {
                EditorUtility.SetDirty(target);
                config.NotifyChanged();
            }

            if (Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Play mode: changes apply to the running HUD immediately.", MessageType.None);
            }
        }

        private void DrawSection(string title, ref bool open, Field[] fields)
        {
            EditorGUILayout.Space();
            open = EditorGUILayout.Foldout(open, title, true);
            if (!open)
            {
                return;
            }

            EditorGUI.indentLevel++;
            for (int i = 0; i < fields.Length; i++)
            {
                Field field = fields[i];
                SerializedProperty property = serializedObject.FindProperty(field.Name);
                if (property == null)
                {
                    continue;
                }

                EditorGUILayout.PropertyField(property, new GUIContent(field.Label, field.Tip));
            }

            EditorGUI.indentLevel--;
        }
    }
}
