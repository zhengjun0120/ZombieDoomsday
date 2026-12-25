// @trace DR-64 DR-65 DR-89 DR-91 FR-13-01 FR-13-02 SYS-14
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using UnityEditor;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Interaction;

    public sealed class HudTextConfigTests
    {
        private HudTextConfigAsset MakeAsset()
        {
            return ScriptableObject.CreateInstance<HudTextConfigAsset>();
        }

        private static void SetString(HudTextConfigAsset asset, string field, string value)
        {
            var serialized = new SerializedObject(asset);
            serialized.FindProperty(field).stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [Test]
        public void FreshAsset_DefaultsMatchBuiltInTexts()
        {
            HudTextConfigAsset config = MakeAsset();
            try
            {
                Assert.AreEqual("第{0}天", config.RoundFormat);
                Assert.AreEqual("Round {0}  (intermission)", config.RoundIntermissionFormat);
                Assert.AreEqual("HP {0}/{1}", config.HealthFormat);
                Assert.AreEqual("{0}  {1}/{2}", config.WeaponFormat);
                Assert.AreEqual("Score {0}", config.ScoreFormat);
                Assert.AreEqual("Gold {0}", config.GoldFormat);
                Assert.AreEqual("Revives: {0}", config.ReviveFormat);
                Assert.AreEqual("按下TAB迎接第{0}天", config.NextRoundPrompt);
                Assert.AreEqual("[E] Buy {0} ({1} gold)", config.PromptWeaponBuy);
                Assert.AreEqual(" [{0}/{1}]", config.PromptPurchaseCount);
                Assert.AreEqual("Got {0}!", config.ToastMysteryGotWeapon);
                Assert.AreEqual("Revived! ({0} left)", config.ToastRevived);
                Assert.AreEqual("Phase: {0}", config.DebugPhaseFormat);
                Assert.AreEqual("Zombie Doomsday", config.MenuTitle);
                Assert.AreEqual("开始游戏", config.MenuStartButton);
                Assert.AreEqual("退出游戏", config.MenuQuitButton);
                Assert.AreEqual("已暂停", config.PauseTitle);
                Assert.AreEqual("回到首页", config.PauseHomeButton);
                Assert.AreEqual("重新开始", config.PauseRestartButton);
                Assert.AreEqual("按 ESC 继续", config.PauseResumeHint);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void EmptyField_FallsBackToDefault_AndCustomTemplateFormats()
        {
            HudTextConfigAsset config = MakeAsset();
            try
            {
                SetString(config, "goldFormat", "");
                Assert.AreEqual("Gold {0}", config.GoldFormat, "empty field uses the built-in default");

                SetString(config, "goldFormat", "GOLD {0}");
                Assert.AreEqual("GOLD 250", HudTextConfigAsset.Fill(config.GoldFormat, HudTextConfigAsset.DefaultGoldFormat, 250));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void Fill_InvalidTemplate_FallsBackToDefaultInsteadOfThrowing()
        {
            Assert.AreEqual(
                "Gold 7",
                HudTextConfigAsset.Fill("Gold {", HudTextConfigAsset.DefaultGoldFormat, 7),
                "malformed template falls back to the built-in default");

            Assert.AreEqual(
                "Gold 7",
                HudTextConfigAsset.Fill("", HudTextConfigAsset.DefaultGoldFormat, 7),
                "empty template uses the fallback");

            Assert.AreEqual(
                string.Empty,
                HudTextConfigAsset.Fill("", "", 7),
                "empty fallback with empty template yields empty text");
        }

        [Test]
        public void ResetToDefaults_RestoresEditedFields()
        {
            HudTextConfigAsset config = MakeAsset();
            try
            {
                SetString(config, "roundFormat", "Wave {0}");
                SetString(config, "promptWeaponBuy", "Buy {0} for {1}");
                Assert.AreEqual("Wave {0}", config.RoundFormat);

                int before = config.Revision;
                config.ResetToDefaults();
                Assert.AreEqual(HudTextConfigAsset.DefaultRoundFormat, config.RoundFormat);
                Assert.AreEqual(HudTextConfigAsset.DefaultPromptWeaponBuy, config.PromptWeaponBuy);
                Assert.Greater(config.Revision, before, "resetting bumps the revision so live HUDs rebuild");
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void InteractionPromptFormatter_UsesCustomTemplates_AndPurchaseCount()
        {
            HudTextConfigAsset config = MakeAsset();
            try
            {
                SetString(config, "promptWeaponBuy", "购买 {0} 需要 {1} 金币");
                SetString(config, "promptDrinkBuy", "买 {0} 花 {1} 金币");
                SetString(config, "promptPurchaseCount", " ({0}/{1})");

                var weaponPrompt = new InteractionPrompt(InteractionPromptKind.WeaponBuy, "Rifle", 250);
                Assert.AreEqual("购买 Rifle 需要 250 金币", InteractionPromptFormatter.Format(weaponPrompt, config));

                var drinkPrompt = new InteractionPrompt(InteractionPromptKind.DrinkBuy, "Health Drink", 300, 1, 3);
                Assert.AreEqual("买 Health Drink 花 300 金币 (1/3)", InteractionPromptFormatter.Format(drinkPrompt, config));

                var limitPrompt = new InteractionPrompt(InteractionPromptKind.DrinkLimitReached, "Health Drink", 300, 3, 3);
                Assert.AreEqual("Limit reached: Health Drink (3/3)", InteractionPromptFormatter.Format(limitPrompt, config),
                    "untouched fields still use the built-in defaults");
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }
    }
}
