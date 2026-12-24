// @trace DR-59 DR-61 DR-62 DR-121 FR-05-01 FR-05-03 SYS-01 (editor tooling)
namespace ZombieDoomsday.EditorTools
{
    using System.Collections.Generic;
    using System.Text;
    using UnityEditor;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Gameplay.Rounds;
    using ZombieDoomsday.Gameplay.Zombies;

    /// <summary>
    /// Inspector panel for RoundConfigAsset (Assets/Configs/RoundConfig.asset): per-round
    /// panel to tune zombie count, interval pacing, first delay, alive cap, stat multipliers,
    /// default zombie kind, allowed spawn hatches and per-zombie overrides (fixed spawn time,
    /// zombie kind, hatch). Zombie kinds and hatch ids are collected from the scene's
    /// CombatDirector and SpawnHatchView objects (plus the Configs folder); the panel shows a
    /// compact schedule preview per round. Changes apply at the next Play / Ctrl+R restart.
    /// </summary>
    [CustomEditor(typeof(RoundConfigAsset))]
    public sealed class RoundConfigAssetInspector : Editor
    {
        private sealed class ZombieTypeOption
        {
            public string Id;
            public string Label;
        }

        private SerializedProperty configId;
        private SerializedProperty intermissionSeconds;
        private SerializedProperty rounds;
        private readonly List<ZombieTypeOption> zombieTypes = new List<ZombieTypeOption>();
        private readonly List<string> hatchIds = new List<string>();
        private readonly List<bool> roundFoldouts = new List<bool>();
        private bool listsDirty = true;

        private void OnEnable()
        {
            configId = serializedObject.FindProperty("configId");
            intermissionSeconds = serializedObject.FindProperty("intermissionSeconds");
            rounds = serializedObject.FindProperty("rounds");
            listsDirty = true;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            if (listsDirty)
            {
                RefreshLists();
            }

            if (configId != null)
            {
                using (new EditorGUI.DisabledScope(true))
                {
                    EditorGUILayout.PropertyField(configId, new GUIContent("Config Id"));
                }
            }

            EditorGUILayout.HelpBox(
                "Each round: zombie count, interval pacing, optional per-zombie overrides (fixed spawn time / zombie kind / hatch), alive cap, stat multipliers, default zombie kind and allowed hatches (empty = every unlocked hatch). Changes apply at the next Play or Ctrl+R.",
                MessageType.Info);

            if (intermissionSeconds != null)
            {
                EditorGUILayout.Slider(intermissionSeconds, 0f, 60f, "Intermission Seconds (event payload)");
            }

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Rounds (" + rounds.arraySize + ")", EditorStyles.boldLabel);
                if (GUILayout.Button("Refresh Lists", GUILayout.Width(96f)))
                {
                    RefreshLists();
                }

                if (GUILayout.Button("Add Round", GUILayout.Width(88f)))
                {
                    rounds.InsertArrayElementAtIndex(rounds.arraySize);
                    ResetRoundEntry(rounds.GetArrayElementAtIndex(rounds.arraySize - 1));
                    roundFoldouts.Add(true);
                }
            }

            while (roundFoldouts.Count < rounds.arraySize)
            {
                roundFoldouts.Add(true);
            }

            while (roundFoldouts.Count > rounds.arraySize)
            {
                roundFoldouts.RemoveAt(roundFoldouts.Count - 1);
            }

            int removeIndex = -1;
            int duplicateIndex = -1;
            int moveIndex = -1;
            int moveDelta = 0;
            for (int r = 0; r < rounds.arraySize; r++)
            {
                DrawRound(r, rounds.GetArrayElementAtIndex(r), ref removeIndex, ref duplicateIndex, ref moveIndex, ref moveDelta);
            }

            if (duplicateIndex >= 0)
            {
                rounds.InsertArrayElementAtIndex(duplicateIndex + 1);
                roundFoldouts.Insert(duplicateIndex + 1, true);
            }
            else if (moveIndex >= 0)
            {
                int target = moveIndex + moveDelta;
                if (target >= 0 && target < rounds.arraySize)
                {
                    rounds.MoveArrayElement(moveIndex, target);
                    bool fold = roundFoldouts[moveIndex];
                    roundFoldouts.RemoveAt(moveIndex);
                    roundFoldouts.Insert(target, fold);
                }
            }
            else if (removeIndex >= 0)
            {
                rounds.DeleteArrayElementAtIndex(removeIndex);
                if (removeIndex < roundFoldouts.Count)
                {
                    roundFoldouts.RemoveAt(removeIndex);
                }
            }

            if (serializedObject.ApplyModifiedProperties())
            {
                EditorUtility.SetDirty(target);
            }
        }

        // ------------------------------------------------------------ round drawing

        private void DrawRound(int index, SerializedProperty round, ref int removeIndex, ref int duplicateIndex, ref int moveIndex, ref int moveDelta)
        {
            SerializedProperty zombieCount = round.FindPropertyRelative("zombieCount");
            SerializedProperty spawnInterval = round.FindPropertyRelative("spawnInterval");
            SerializedProperty firstDelay = round.FindPropertyRelative("firstSpawnDelay");
            SerializedProperty maxAlive = round.FindPropertyRelative("maxAlive");
            SerializedProperty healthMultiplier = round.FindPropertyRelative("healthMultiplier");
            SerializedProperty speedMultiplier = round.FindPropertyRelative("speedMultiplier");
            SerializedProperty defaultType = round.FindPropertyRelative("defaultZombieTypeId");
            SerializedProperty allowedHatches = round.FindPropertyRelative("allowedHatchIds");
            SerializedProperty overrides = round.FindPropertyRelative("overrides");

            EditorGUILayout.BeginVertical("box");
            using (new EditorGUILayout.HorizontalScope())
            {
                roundFoldouts[index] = EditorGUILayout.Foldout(
                    roundFoldouts[index],
                    "Round " + (index + 1) + "  (" + zombieCount.intValue + " zombies, " + spawnInterval.floatValue.ToString("0.00")
                    + "s interval, max alive " + maxAlive.intValue + ", hatches: " + HatchSummary(allowedHatches) + ")",
                    true);
                if (GUILayout.Button("Up", GUILayout.Width(30f)))
                {
                    moveIndex = index;
                    moveDelta = -1;
                }

                if (GUILayout.Button("Down", GUILayout.Width(42f)))
                {
                    moveIndex = index;
                    moveDelta = 1;
                }

                if (GUILayout.Button("Copy", GUILayout.Width(42f)))
                {
                    duplicateIndex = index;
                }

                if (GUILayout.Button("Del", GUILayout.Width(34f)))
                {
                    removeIndex = index;
                }
            }

            if (roundFoldouts[index])
            {
                EditorGUI.indentLevel++;
                zombieCount.intValue = Mathf.Max(0, EditorGUILayout.IntSlider("Zombie Count", zombieCount.intValue, 0, 100));
                spawnInterval.floatValue = Snap(Mathf.Max(0f, EditorGUILayout.Slider("Spawn Interval (s)", spawnInterval.floatValue, 0f, 10f)), 20f);
                firstDelay.floatValue = Snap(Mathf.Max(0f, EditorGUILayout.Slider("First Spawn Delay (s)", firstDelay.floatValue, 0f, 30f)), 20f);
                maxAlive.intValue = Mathf.Max(1, EditorGUILayout.IntSlider("Max Alive", maxAlive.intValue, 1, 50));
                healthMultiplier.floatValue = Snap(Mathf.Max(0.05f, EditorGUILayout.Slider("Health Multiplier", healthMultiplier.floatValue, 0.1f, 10f)), 20f);
                speedMultiplier.floatValue = Snap(Mathf.Max(0.05f, EditorGUILayout.Slider("Speed Multiplier", speedMultiplier.floatValue, 0.1f, 10f)), 20f);

                DrawZombieTypePopup("Default Zombie Kind", defaultType, true);
                DrawHatchSelection(allowedHatches);
                DrawOverrides(overrides, zombieCount.intValue, firstDelay.floatValue, spawnInterval.floatValue);
                DrawSchedulePreview(zombieCount.intValue, firstDelay.floatValue, spawnInterval.floatValue, overrides);
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawZombieTypePopup(string label, SerializedProperty property, bool allowEmptyDefault)
        {
            var options = new List<string>();
            if (allowEmptyDefault)
            {
                options.Add("(First zombie config)");
            }

            for (int i = 0; i < zombieTypes.Count; i++)
            {
                options.Add(zombieTypes[i].Label);
            }

            int current = 0;
            if (!string.IsNullOrEmpty(property.stringValue))
            {
                for (int i = 0; i < zombieTypes.Count; i++)
                {
                    if (zombieTypes[i].Id == property.stringValue)
                    {
                        current = i + (allowEmptyDefault ? 1 : 0);
                        break;
                    }
                }
            }

            int next = EditorGUILayout.Popup(label, current, options.ToArray());
            if (next == current)
            {
                return;
            }

            if (allowEmptyDefault && next == 0)
            {
                property.stringValue = string.Empty;
            }
            else
            {
                int typeIndex = next - (allowEmptyDefault ? 1 : 0);
                if (typeIndex >= 0 && typeIndex < zombieTypes.Count)
                {
                    property.stringValue = zombieTypes[typeIndex].Id;
                }
            }
        }

        private void DrawHatchSelection(SerializedProperty allowedHatches)
        {
            EditorGUILayout.LabelField("Allowed Hatches (empty = every unlocked hatch)");
            var candidates = new List<string>(hatchIds);
            for (int i = 0; i < allowedHatches.arraySize; i++)
            {
                string id = allowedHatches.GetArrayElementAtIndex(i).stringValue;
                if (!string.IsNullOrEmpty(id) && !candidates.Contains(id))
                {
                    candidates.Add(id);
                }
            }

            if (candidates.Count == 0)
            {
                EditorGUILayout.LabelField("  (no SpawnHatchView objects found in the open scene)");
                return;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                for (int i = 0; i < candidates.Count; i++)
                {
                    string id = candidates[i];
                    bool selected = ContainsString(allowedHatches, id);
                    bool next = EditorGUILayout.ToggleLeft(id, selected, GUILayout.Width(96f));
                    if (next != selected)
                    {
                        SetStringMembership(allowedHatches, id, next);
                    }
                }

                if (GUILayout.Button("All", GUILayout.Width(34f)))
                {
                    RebuildStringArray(allowedHatches, candidates);
                }

                if (GUILayout.Button("None", GUILayout.Width(44f)))
                {
                    allowedHatches.arraySize = 0;
                }
            }
        }

        private void DrawOverrides(SerializedProperty overrides, int zombieCount, float firstDelay, float interval)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Individual Overrides (fixed spawn time / zombie kind / hatch)", EditorStyles.boldLabel);

            int removeAt = -1;
            for (int i = 0; i < overrides.arraySize; i++)
            {
                SerializedProperty entry = overrides.GetArrayElementAtIndex(i);
                SerializedProperty indexProp = entry.FindPropertyRelative("zombieIndex");
                SerializedProperty customTime = entry.FindPropertyRelative("useCustomTime");
                SerializedProperty spawnTime = entry.FindPropertyRelative("spawnTime");
                SerializedProperty typeProp = entry.FindPropertyRelative("zombieTypeId");
                SerializedProperty hatchProp = entry.FindPropertyRelative("hatchId");

                EditorGUILayout.BeginVertical("helpBox");
                using (new EditorGUILayout.HorizontalScope())
                {
                    int maxIndex = Mathf.Max(0, zombieCount - 1);
                    indexProp.intValue = Mathf.Clamp(EditorGUILayout.IntField("Zombie Index (0-based)", indexProp.intValue), 0, maxIndex);
                    if (GUILayout.Button("Remove", GUILayout.Width(62f)))
                    {
                        removeAt = i;
                    }
                }

                customTime.boolValue = EditorGUILayout.Toggle("Custom Spawn Time", customTime.boolValue);
                if (customTime.boolValue)
                {
                    spawnTime.floatValue = Snap(Mathf.Max(0f, EditorGUILayout.Slider("Spawn Time (s)", spawnTime.floatValue, 0f, 120f)), 20f);
                }
                else
                {
                    float autoTime = firstDelay + indexProp.intValue * interval;
                    EditorGUILayout.LabelField("Spawn Time", "auto: " + autoTime.ToString("0.00") + " s (interval schedule)");
                }

                DrawZombieTypePopup("Zombie Kind", typeProp, true);
                DrawHatchPopup("Hatch", hatchProp);
                EditorGUILayout.EndVertical();
            }

            if (removeAt >= 0)
            {
                overrides.DeleteArrayElementAtIndex(removeAt);
                return;
            }

            if (GUILayout.Button("Add Override"))
            {
                int candidate = 0;
                int maxIndex = Mathf.Max(0, zombieCount - 1);
                for (int probe = 0; probe <= maxIndex; probe++)
                {
                    bool used = false;
                    for (int j = 0; j < overrides.arraySize; j++)
                    {
                        if (overrides.GetArrayElementAtIndex(j).FindPropertyRelative("zombieIndex").intValue == probe)
                        {
                            used = true;
                            break;
                        }
                    }

                    candidate = probe;
                    if (!used)
                    {
                        break;
                    }
                }

                overrides.InsertArrayElementAtIndex(overrides.arraySize);
                SerializedProperty entry = overrides.GetArrayElementAtIndex(overrides.arraySize - 1);
                entry.FindPropertyRelative("zombieIndex").intValue = candidate;
                entry.FindPropertyRelative("useCustomTime").boolValue = true;
                entry.FindPropertyRelative("spawnTime").floatValue = Snap(Mathf.Max(0f, firstDelay + candidate * interval), 20f);
                entry.FindPropertyRelative("zombieTypeId").stringValue = string.Empty;
                entry.FindPropertyRelative("hatchId").stringValue = string.Empty;
            }
        }

        private void DrawHatchPopup(string label, SerializedProperty property)
        {
            var ids = new List<string>(hatchIds);
            if (!string.IsNullOrEmpty(property.stringValue) && !ids.Contains(property.stringValue))
            {
                ids.Add(property.stringValue);
            }

            var options = new List<string> { "(Auto / rotation)" };
            for (int i = 0; i < ids.Count; i++)
            {
                options.Add(ids[i]);
            }

            int current = 0;
            if (!string.IsNullOrEmpty(property.stringValue))
            {
                int found = ids.IndexOf(property.stringValue);
                if (found >= 0)
                {
                    current = found + 1;
                }
            }

            int next = EditorGUILayout.Popup(label, current, options.ToArray());
            if (next != current)
            {
                property.stringValue = next == 0 ? string.Empty : ids[next - 1];
            }
        }

        private static void DrawSchedulePreview(int zombieCount, float firstDelay, float interval, SerializedProperty overrides)
        {
            if (zombieCount <= 0)
            {
                EditorGUILayout.LabelField("Schedule", "(empty round)");
                return;
            }

            var times = new List<float>(zombieCount);
            var custom = new List<bool>(zombieCount);
            for (int i = 0; i < zombieCount; i++)
            {
                times.Add(firstDelay + i * interval);
                custom.Add(false);
            }

            for (int i = 0; i < overrides.arraySize; i++)
            {
                SerializedProperty entry = overrides.GetArrayElementAtIndex(i);
                int idx = entry.FindPropertyRelative("zombieIndex").intValue;
                if (idx < 0 || idx >= zombieCount)
                {
                    continue;
                }

                if (entry.FindPropertyRelative("useCustomTime").boolValue)
                {
                    times[idx] = Mathf.Max(0f, entry.FindPropertyRelative("spawnTime").floatValue);
                    custom[idx] = true;
                }
            }

            var order = new List<int>(zombieCount);
            for (int i = 0; i < zombieCount; i++)
            {
                order.Add(i);
            }

            order.Sort((a, b) =>
            {
                int byTime = times[a].CompareTo(times[b]);
                return byTime != 0 ? byTime : a.CompareTo(b);
            });

            var builder = new StringBuilder("Schedule: ");
            int shown = Mathf.Min(zombieCount, 10);
            for (int k = 0; k < shown; k++)
            {
                int zombie = order[k];
                if (k > 0)
                {
                    builder.Append(", ");
                }

                builder.Append('#').Append(zombie + 1).Append(" @").Append(times[zombie].ToString("0.0")).Append('s');
                if (custom[zombie])
                {
                    builder.Append(" (custom)");
                }
            }

            if (zombieCount > shown)
            {
                builder.Append(", ...");
            }

            GUILayout.Label(builder.ToString(), EditorStyles.wordWrappedMiniLabel);
        }

        private static string HatchSummary(SerializedProperty allowedHatches)
        {
            if (allowedHatches.arraySize == 0)
            {
                return "all unlocked";
            }

            var builder = new StringBuilder();
            for (int i = 0; i < allowedHatches.arraySize; i++)
            {
                if (i > 0)
                {
                    builder.Append('/');
                }

                builder.Append(allowedHatches.GetArrayElementAtIndex(i).stringValue);
            }

            return builder.ToString();
        }

        private void ResetRoundEntry(SerializedProperty element)
        {
            element.FindPropertyRelative("zombieCount").intValue = 6;
            element.FindPropertyRelative("spawnInterval").floatValue = 1f;
            element.FindPropertyRelative("firstSpawnDelay").floatValue = 0f;
            element.FindPropertyRelative("maxAlive").intValue = 4;
            element.FindPropertyRelative("healthMultiplier").floatValue = 1f;
            element.FindPropertyRelative("speedMultiplier").floatValue = 1f;
            element.FindPropertyRelative("defaultZombieTypeId").stringValue = zombieTypes.Count > 0 ? zombieTypes[0].Id : string.Empty;
            element.FindPropertyRelative("allowedHatchIds").arraySize = 0;
            element.FindPropertyRelative("overrides").arraySize = 0;
        }

        // ------------------------------------------------------------ data collection

        private void RefreshLists()
        {
            listsDirty = false;
            zombieTypes.Clear();
            var seenTypes = new HashSet<string>();

            CombatDirector director = UnityEngine.Object.FindObjectOfType<CombatDirector>();
            if (director != null)
            {
                var directorSerialized = new SerializedObject(director);
                SerializedProperty configs = directorSerialized.FindProperty("zombieConfigs");
                if (configs != null && configs.isArray)
                {
                    for (int i = 0; i < configs.arraySize; i++)
                    {
                        AddZombieType(configs.GetArrayElementAtIndex(i).objectReferenceValue as ZombieConfigAsset, seenTypes);
                    }
                }
            }

            if (AssetDatabase.IsValidFolder("Assets/Configs"))
            {
                string[] guids = AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/Configs" });
                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    AddZombieType(AssetDatabase.LoadAssetAtPath<ZombieConfigAsset>(path), seenTypes);
                }
            }

            hatchIds.Clear();
            SpawnHatchView[] hatches = UnityEngine.Object.FindObjectsOfType<SpawnHatchView>();
            for (int i = 0; i < hatches.Length; i++)
            {
                string id = hatches[i] != null ? hatches[i].HatchId : string.Empty;
                if (!string.IsNullOrEmpty(id) && !hatchIds.Contains(id))
                {
                    hatchIds.Add(id);
                }
            }

            hatchIds.Sort(System.StringComparer.Ordinal);
        }

        private void AddZombieType(ZombieConfigAsset config, HashSet<string> seen)
        {
            if (config == null || string.IsNullOrEmpty(config.ConfigId) || !seen.Add(config.ConfigId))
            {
                return;
            }

            zombieTypes.Add(new ZombieTypeOption
            {
                Id = config.ConfigId,
                Label = config.DisplayName + "  [" + config.ConfigId + ", " + config.MechanicKind + "]"
            });
        }

        // ------------------------------------------------------------ small helpers

        private static float Snap(float value, float stepsPerUnit)
        {
            return Mathf.Round(value * stepsPerUnit) / stepsPerUnit;
        }

        private static bool ContainsString(SerializedProperty array, string id)
        {
            for (int i = 0; i < array.arraySize; i++)
            {
                if (array.GetArrayElementAtIndex(i).stringValue == id)
                {
                    return true;
                }
            }

            return false;
        }

        private static void SetStringMembership(SerializedProperty array, string id, bool selected)
        {
            var values = new List<string>();
            for (int i = 0; i < array.arraySize; i++)
            {
                string existing = array.GetArrayElementAtIndex(i).stringValue;
                if (!string.IsNullOrEmpty(existing) && existing != id)
                {
                    values.Add(existing);
                }
            }

            if (selected)
            {
                values.Add(id);
            }

            RebuildStringArray(array, values);
        }

        private static void RebuildStringArray(SerializedProperty array, List<string> values)
        {
            array.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
            {
                array.GetArrayElementAtIndex(i).stringValue = values[i];
            }
        }
    }
}
