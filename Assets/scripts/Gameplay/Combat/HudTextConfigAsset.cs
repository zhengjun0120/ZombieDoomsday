// @trace DR-64 DR-65 DR-89 DR-91 FR-13-01 FR-13-02 SYS-14 (HUD text config)
namespace ZombieDoomsday.Gameplay.Combat
{
    using UnityEngine;
    using ZombieDoomsday.Config;

    /// <summary>
    /// HUD text config asset (read-only at runtime). Every display string of the combat HUD,
    /// interaction prompts, toasts and the debug HUD lives here as a template: {0} / {1} are
    /// replaced by the live values via Fill. An empty field falls back to the built-in
    /// English default; an invalid template also falls back safely. Editing the asset in
    /// Play mode bumps Revision, and the HUD rebuilds every string immediately.
    /// </summary>
    [CreateAssetMenu(menuName = "ZombieDoomsday/HUD Text Config", fileName = "HudTextConfig")]
    public sealed class HudTextConfigAsset : RuntimeConfigAsset
    {
        // ---- Combat HUD: round / status ----------------------------------------
        public const string DefaultRoundFormat = "第{0}天";
        public const string DefaultRoundIntermissionFormat = "Round {0}  (intermission)";
        public const string DefaultHealthFormat = "HP {0}/{1}";
        public const string DefaultScoreFormat = "Score {0}";
        public const string DefaultGoldFormat = "Gold {0}";
        public const string DefaultReviveFormat = "Revives: {0}";
        public const string DefaultNextRoundPrompt = "按下TAB迎接第{0}天";

        // ---- Combat HUD: weapon / buffs -----------------------------------------
        public const string DefaultWeaponFormat = "{0}  {1}/{2}";
        public const string DefaultWeaponReloadingSuffix = "  [Reloading]";
        public const string DefaultWeaponDeviceSuffix = "  [DEV]";
        public const string DefaultWeaponMysterySuffix = "  [MYST x{0}]";
        public const string DefaultDoubleDamageFormat = "DMG x2 {0}s";
        public const string DefaultInfiniteAmmoFormat = "INF AMMO {0}s";
        public const string DefaultBuffSeparator = "  |  ";

        // ---- Combat HUD: hints --------------------------------------------------
        public const string DefaultHintDead = "You died - Ctrl+R to restart";
        public const string DefaultHintEmptyNoReserve = "No ammo";
        public const string DefaultHintPrepare = "";

        // ---- Interaction prompts -------------------------------------------------
        public const string DefaultPromptWeaponBuy = "[E] Buy {0} ({1} gold)";
        public const string DefaultPromptWeaponBuyInsufficientGold = "Need {0} gold for {1}";
        public const string DefaultPromptWeaponRefill = "[E] Refill ammo ({0} gold)";
        public const string DefaultPromptWeaponRefillInsufficientGold = "Need {0} gold to refill";
        public const string DefaultPromptWeaponAmmoFull = "Ammo full";
        public const string DefaultPromptOpenDoor = "[E] Open door - {0} ({1} gold)";
        public const string DefaultPromptDoorInsufficientGold = "Need {0} gold for {1}";
        public const string DefaultPromptBoardRepair = "[Hold E] Repair boards ({0}/{1})";
        public const string DefaultPromptBoardRepairing = "Repairing... ({0}/{1})";
        public const string DefaultPromptBoardFull = "Boards full";
        public const string DefaultPromptUpgradeAvailable = "[E] Upgrade weapon ({0} gold)";
        public const string DefaultPromptUpgradeInsufficientGold = "Need {0} gold to upgrade";
        public const string DefaultPromptUpgradeAlreadyUpgraded = "Weapon already upgraded";
        public const string DefaultPromptDrinkBuy = "[E] Buy {0} ({1} gold)";
        public const string DefaultPromptDrinkBuyInsufficientGold = "Need {0} gold for {1}";
        public const string DefaultPromptDrinkLimitReached = "Limit reached: {0}";
        public const string DefaultPromptMysteryBoxOpen = "[E] Open mystery box ({0} gold)";
        public const string DefaultPromptMysteryBoxInsufficientGold = "Need {0} gold for mystery box";
        public const string DefaultPromptMysteryBoxBusy = "Opening mystery box...";
        public const string DefaultPromptPurchaseCount = " [{0}/{1}]";

        // ---- Toasts -----------------------------------------------------------------
        public const string DefaultToastReviveGranted = "Revive granted ({0})";
        public const string DefaultToastDrinkAcquired = "{0} acquired";
        public const string DefaultToastDrinkAcquiredFallback = "Drink acquired";
        public const string DefaultToastWeaponUpgraded = "Weapon upgraded";
        public const string DefaultToastMysteryOpening = "Mystery box opening...";
        public const string DefaultToastMysteryGotWeapon = "Got {0}!";
        public const string DefaultToastMysteryUpgraded = "{0} upgraded (Myst x{1})";
        public const string DefaultToastDoubleDamageEnded = "Double damage ended";
        public const string DefaultToastInfiniteAmmoEnded = "Infinite ammo ended";
        public const string DefaultToastDoubleDamageDrop = "Double damage";
        public const string DefaultToastInfiniteAmmoDrop = "Infinite ammo";
        public const string DefaultToastAmmoRefilled = "Ammo refilled";
        public const string DefaultToastRevived = "Revived! ({0} left)";

        // ---- Debug HUD ----------------------------------------------------------------
        public const string DefaultDebugPhaseFormat = "Phase: {0}";
        public const string DefaultDebugPausedHint = "[Esc] Resume   [Ctrl+R] Restart";
        public const string DefaultDebugRunningHint = "[Esc] Pause   [Ctrl+R] Restart";

        // ---- Menus (main menu / pause menu) ----------------------------------------
        public const string DefaultMenuTitle = "Zombie Doomsday";
        public const string DefaultMenuStartButton = "开始游戏";
        public const string DefaultMenuQuitButton = "退出游戏";
        public const string DefaultPauseTitle = "已暂停";
        public const string DefaultPauseHomeButton = "回到首页";
        public const string DefaultPauseRestartButton = "重新开始";
        public const string DefaultPauseResumeHint = "按 ESC 继续";

        [Header("Round / Status")]
        [SerializeField] private string roundFormat = DefaultRoundFormat;
        [SerializeField] private string roundIntermissionFormat = DefaultRoundIntermissionFormat;
        [SerializeField] private string healthFormat = DefaultHealthFormat;
        [SerializeField] private string scoreFormat = DefaultScoreFormat;
        [SerializeField] private string goldFormat = DefaultGoldFormat;
        [SerializeField] private string reviveFormat = DefaultReviveFormat;
        [SerializeField] private string nextRoundPrompt = DefaultNextRoundPrompt;

        [Header("Weapon / Buffs")]
        [SerializeField] private string weaponFormat = DefaultWeaponFormat;
        [SerializeField] private string weaponReloadingSuffix = DefaultWeaponReloadingSuffix;
        [SerializeField] private string weaponDeviceSuffix = DefaultWeaponDeviceSuffix;
        [SerializeField] private string weaponMysterySuffix = DefaultWeaponMysterySuffix;
        [SerializeField] private string doubleDamageFormat = DefaultDoubleDamageFormat;
        [SerializeField] private string infiniteAmmoFormat = DefaultInfiniteAmmoFormat;
        [SerializeField] private string buffSeparator = DefaultBuffSeparator;

        [Header("Hints")]
        [SerializeField] private string hintDead = DefaultHintDead;
        [SerializeField] private string hintEmptyNoReserve = DefaultHintEmptyNoReserve;
        [SerializeField] private string hintPrepare = DefaultHintPrepare;

        [Header("Interaction Prompts")]
        [SerializeField] private string promptWeaponBuy = DefaultPromptWeaponBuy;
        [SerializeField] private string promptWeaponBuyInsufficientGold = DefaultPromptWeaponBuyInsufficientGold;
        [SerializeField] private string promptWeaponRefill = DefaultPromptWeaponRefill;
        [SerializeField] private string promptWeaponRefillInsufficientGold = DefaultPromptWeaponRefillInsufficientGold;
        [SerializeField] private string promptWeaponAmmoFull = DefaultPromptWeaponAmmoFull;
        [SerializeField] private string promptOpenDoor = DefaultPromptOpenDoor;
        [SerializeField] private string promptDoorInsufficientGold = DefaultPromptDoorInsufficientGold;
        [SerializeField] private string promptBoardRepair = DefaultPromptBoardRepair;
        [SerializeField] private string promptBoardRepairing = DefaultPromptBoardRepairing;
        [SerializeField] private string promptBoardFull = DefaultPromptBoardFull;
        [SerializeField] private string promptUpgradeAvailable = DefaultPromptUpgradeAvailable;
        [SerializeField] private string promptUpgradeInsufficientGold = DefaultPromptUpgradeInsufficientGold;
        [SerializeField] private string promptUpgradeAlreadyUpgraded = DefaultPromptUpgradeAlreadyUpgraded;
        [SerializeField] private string promptDrinkBuy = DefaultPromptDrinkBuy;
        [SerializeField] private string promptDrinkBuyInsufficientGold = DefaultPromptDrinkBuyInsufficientGold;
        [SerializeField] private string promptDrinkLimitReached = DefaultPromptDrinkLimitReached;
        [SerializeField] private string promptMysteryBoxOpen = DefaultPromptMysteryBoxOpen;
        [SerializeField] private string promptMysteryBoxInsufficientGold = DefaultPromptMysteryBoxInsufficientGold;
        [SerializeField] private string promptMysteryBoxBusy = DefaultPromptMysteryBoxBusy;
        [SerializeField] private string promptPurchaseCount = DefaultPromptPurchaseCount;

        [Header("Toasts")]
        [SerializeField] private string toastReviveGranted = DefaultToastReviveGranted;
        [SerializeField] private string toastDrinkAcquired = DefaultToastDrinkAcquired;
        [SerializeField] private string toastDrinkAcquiredFallback = DefaultToastDrinkAcquiredFallback;
        [SerializeField] private string toastWeaponUpgraded = DefaultToastWeaponUpgraded;
        [SerializeField] private string toastMysteryOpening = DefaultToastMysteryOpening;
        [SerializeField] private string toastMysteryGotWeapon = DefaultToastMysteryGotWeapon;
        [SerializeField] private string toastMysteryUpgraded = DefaultToastMysteryUpgraded;
        [SerializeField] private string toastDoubleDamageEnded = DefaultToastDoubleDamageEnded;
        [SerializeField] private string toastInfiniteAmmoEnded = DefaultToastInfiniteAmmoEnded;
        [SerializeField] private string toastDoubleDamageDrop = DefaultToastDoubleDamageDrop;
        [SerializeField] private string toastInfiniteAmmoDrop = DefaultToastInfiniteAmmoDrop;
        [SerializeField] private string toastAmmoRefilled = DefaultToastAmmoRefilled;
        [SerializeField] private string toastRevived = DefaultToastRevived;

        [Header("Debug HUD")]
        [SerializeField] private string debugPhaseFormat = DefaultDebugPhaseFormat;
        [SerializeField] private string debugPausedHint = DefaultDebugPausedHint;
        [SerializeField] private string debugRunningHint = DefaultDebugRunningHint;

        [Header("Menus")]
        [SerializeField] private string menuTitle = DefaultMenuTitle;
        [SerializeField] private string menuStartButton = DefaultMenuStartButton;
        [SerializeField] private string menuQuitButton = DefaultMenuQuitButton;
        [SerializeField] private string pauseTitle = DefaultPauseTitle;
        [SerializeField] private string pauseHomeButton = DefaultPauseHomeButton;
        [SerializeField] private string pauseRestartButton = DefaultPauseRestartButton;
        [SerializeField] private string pauseResumeHint = DefaultPauseResumeHint;

        private static HudTextConfigAsset runtimeDefault;
        private int revision;

        /// <summary>Change counter: bumped on Inspector edits and resets so the HUD rebuilds its strings.</summary>
        public int Revision => revision;

        /// <summary>Non-null built-in defaults used when no HudTextConfig asset is assigned.</summary>
        public static HudTextConfigAsset Default
        {
            get
            {
                if (runtimeDefault == null)
                {
                    runtimeDefault = CreateInstance<HudTextConfigAsset>();
                }

                return runtimeDefault;
            }
        }

        // ---- value getters (empty field = built-in default) -------------------------
        public string RoundFormat => OrDefault(roundFormat, DefaultRoundFormat);
        public string RoundIntermissionFormat => OrDefault(roundIntermissionFormat, DefaultRoundIntermissionFormat);
        public string HealthFormat => OrDefault(healthFormat, DefaultHealthFormat);
        public string ScoreFormat => OrDefault(scoreFormat, DefaultScoreFormat);
        public string GoldFormat => OrDefault(goldFormat, DefaultGoldFormat);
        public string ReviveFormat => OrDefault(reviveFormat, DefaultReviveFormat);
        public string NextRoundPrompt => OrDefault(nextRoundPrompt, DefaultNextRoundPrompt);

        public string WeaponFormat => OrDefault(weaponFormat, DefaultWeaponFormat);
        public string WeaponReloadingSuffix => OrDefault(weaponReloadingSuffix, DefaultWeaponReloadingSuffix);
        public string WeaponDeviceSuffix => OrDefault(weaponDeviceSuffix, DefaultWeaponDeviceSuffix);
        public string WeaponMysterySuffix => OrDefault(weaponMysterySuffix, DefaultWeaponMysterySuffix);
        public string DoubleDamageFormat => OrDefault(doubleDamageFormat, DefaultDoubleDamageFormat);
        public string InfiniteAmmoFormat => OrDefault(infiniteAmmoFormat, DefaultInfiniteAmmoFormat);
        public string BuffSeparator => OrDefault(buffSeparator, DefaultBuffSeparator);

        public string HintDead => OrDefault(hintDead, DefaultHintDead);
        public string HintEmptyNoReserve => OrDefault(hintEmptyNoReserve, DefaultHintEmptyNoReserve);
        public string HintPrepare => OrDefault(hintPrepare, DefaultHintPrepare);

        public string PromptWeaponBuy => OrDefault(promptWeaponBuy, DefaultPromptWeaponBuy);
        public string PromptWeaponBuyInsufficientGold => OrDefault(promptWeaponBuyInsufficientGold, DefaultPromptWeaponBuyInsufficientGold);
        public string PromptWeaponRefill => OrDefault(promptWeaponRefill, DefaultPromptWeaponRefill);
        public string PromptWeaponRefillInsufficientGold => OrDefault(promptWeaponRefillInsufficientGold, DefaultPromptWeaponRefillInsufficientGold);
        public string PromptWeaponAmmoFull => OrDefault(promptWeaponAmmoFull, DefaultPromptWeaponAmmoFull);
        public string PromptOpenDoor => OrDefault(promptOpenDoor, DefaultPromptOpenDoor);
        public string PromptDoorInsufficientGold => OrDefault(promptDoorInsufficientGold, DefaultPromptDoorInsufficientGold);
        public string PromptBoardRepair => OrDefault(promptBoardRepair, DefaultPromptBoardRepair);
        public string PromptBoardRepairing => OrDefault(promptBoardRepairing, DefaultPromptBoardRepairing);
        public string PromptBoardFull => OrDefault(promptBoardFull, DefaultPromptBoardFull);
        public string PromptUpgradeAvailable => OrDefault(promptUpgradeAvailable, DefaultPromptUpgradeAvailable);
        public string PromptUpgradeInsufficientGold => OrDefault(promptUpgradeInsufficientGold, DefaultPromptUpgradeInsufficientGold);
        public string PromptUpgradeAlreadyUpgraded => OrDefault(promptUpgradeAlreadyUpgraded, DefaultPromptUpgradeAlreadyUpgraded);
        public string PromptDrinkBuy => OrDefault(promptDrinkBuy, DefaultPromptDrinkBuy);
        public string PromptDrinkBuyInsufficientGold => OrDefault(promptDrinkBuyInsufficientGold, DefaultPromptDrinkBuyInsufficientGold);
        public string PromptDrinkLimitReached => OrDefault(promptDrinkLimitReached, DefaultPromptDrinkLimitReached);
        public string PromptMysteryBoxOpen => OrDefault(promptMysteryBoxOpen, DefaultPromptMysteryBoxOpen);
        public string PromptMysteryBoxInsufficientGold => OrDefault(promptMysteryBoxInsufficientGold, DefaultPromptMysteryBoxInsufficientGold);
        public string PromptMysteryBoxBusy => OrDefault(promptMysteryBoxBusy, DefaultPromptMysteryBoxBusy);
        public string PromptPurchaseCount => OrDefault(promptPurchaseCount, DefaultPromptPurchaseCount);

        public string ToastReviveGranted => OrDefault(toastReviveGranted, DefaultToastReviveGranted);
        public string ToastDrinkAcquired => OrDefault(toastDrinkAcquired, DefaultToastDrinkAcquired);
        public string ToastDrinkAcquiredFallback => OrDefault(toastDrinkAcquiredFallback, DefaultToastDrinkAcquiredFallback);
        public string ToastWeaponUpgraded => OrDefault(toastWeaponUpgraded, DefaultToastWeaponUpgraded);
        public string ToastMysteryOpening => OrDefault(toastMysteryOpening, DefaultToastMysteryOpening);
        public string ToastMysteryGotWeapon => OrDefault(toastMysteryGotWeapon, DefaultToastMysteryGotWeapon);
        public string ToastMysteryUpgraded => OrDefault(toastMysteryUpgraded, DefaultToastMysteryUpgraded);
        public string ToastDoubleDamageEnded => OrDefault(toastDoubleDamageEnded, DefaultToastDoubleDamageEnded);
        public string ToastInfiniteAmmoEnded => OrDefault(toastInfiniteAmmoEnded, DefaultToastInfiniteAmmoEnded);
        public string ToastDoubleDamageDrop => OrDefault(toastDoubleDamageDrop, DefaultToastDoubleDamageDrop);
        public string ToastInfiniteAmmoDrop => OrDefault(toastInfiniteAmmoDrop, DefaultToastInfiniteAmmoDrop);
        public string ToastAmmoRefilled => OrDefault(toastAmmoRefilled, DefaultToastAmmoRefilled);
        public string ToastRevived => OrDefault(toastRevived, DefaultToastRevived);

        public string DebugPhaseFormat => OrDefault(debugPhaseFormat, DefaultDebugPhaseFormat);
        public string DebugPausedHint => OrDefault(debugPausedHint, DefaultDebugPausedHint);
        public string DebugRunningHint => OrDefault(debugRunningHint, DefaultDebugRunningHint);

        public string MenuTitle => OrDefault(menuTitle, DefaultMenuTitle);
        public string MenuStartButton => OrDefault(menuStartButton, DefaultMenuStartButton);
        public string MenuQuitButton => OrDefault(menuQuitButton, DefaultMenuQuitButton);
        public string PauseTitle => OrDefault(pauseTitle, DefaultPauseTitle);
        public string PauseHomeButton => OrDefault(pauseHomeButton, DefaultPauseHomeButton);
        public string PauseRestartButton => OrDefault(pauseRestartButton, DefaultPauseRestartButton);
        public string PauseResumeHint => OrDefault(pauseResumeHint, DefaultPauseResumeHint);

        /// <summary>Marks the strings as changed so live HUDs rebuild immediately.</summary>
        public void NotifyChanged()
        {
            revision++;
        }

        private void OnValidate()
        {
            revision++;
        }

        /// <summary>
        /// Formats a template with live values. Empty template uses the fallback; an invalid
        /// template (e.g. stray brace) also falls back to the built-in default instead of throwing.
        /// </summary>
        public static string Fill(string template, string fallback, params object[] args)
        {
            string chosen = string.IsNullOrEmpty(template) ? fallback : template;
            if (string.IsNullOrEmpty(chosen))
            {
                return string.Empty;
            }

            if (args == null || args.Length == 0)
            {
                return chosen;
            }

            try
            {
                return string.Format(chosen, args);
            }
            catch (System.FormatException)
            {
                if (string.IsNullOrEmpty(fallback) || fallback == chosen)
                {
                    return chosen;
                }

                try
                {
                    return string.Format(fallback, args);
                }
                catch (System.FormatException)
                {
                    return chosen;
                }
            }
        }

        /// <summary>Restores every field to the built-in English defaults (Inspector button).</summary>
        public void ResetToDefaults()
        {
            roundFormat = DefaultRoundFormat;
            roundIntermissionFormat = DefaultRoundIntermissionFormat;
            healthFormat = DefaultHealthFormat;
            scoreFormat = DefaultScoreFormat;
            goldFormat = DefaultGoldFormat;
            reviveFormat = DefaultReviveFormat;
            nextRoundPrompt = DefaultNextRoundPrompt;

            weaponFormat = DefaultWeaponFormat;
            weaponReloadingSuffix = DefaultWeaponReloadingSuffix;
            weaponDeviceSuffix = DefaultWeaponDeviceSuffix;
            weaponMysterySuffix = DefaultWeaponMysterySuffix;
            doubleDamageFormat = DefaultDoubleDamageFormat;
            infiniteAmmoFormat = DefaultInfiniteAmmoFormat;
            buffSeparator = DefaultBuffSeparator;

            hintDead = DefaultHintDead;
            hintEmptyNoReserve = DefaultHintEmptyNoReserve;
            hintPrepare = DefaultHintPrepare;

            promptWeaponBuy = DefaultPromptWeaponBuy;
            promptWeaponBuyInsufficientGold = DefaultPromptWeaponBuyInsufficientGold;
            promptWeaponRefill = DefaultPromptWeaponRefill;
            promptWeaponRefillInsufficientGold = DefaultPromptWeaponRefillInsufficientGold;
            promptWeaponAmmoFull = DefaultPromptWeaponAmmoFull;
            promptOpenDoor = DefaultPromptOpenDoor;
            promptDoorInsufficientGold = DefaultPromptDoorInsufficientGold;
            promptBoardRepair = DefaultPromptBoardRepair;
            promptBoardRepairing = DefaultPromptBoardRepairing;
            promptBoardFull = DefaultPromptBoardFull;
            promptUpgradeAvailable = DefaultPromptUpgradeAvailable;
            promptUpgradeInsufficientGold = DefaultPromptUpgradeInsufficientGold;
            promptUpgradeAlreadyUpgraded = DefaultPromptUpgradeAlreadyUpgraded;
            promptDrinkBuy = DefaultPromptDrinkBuy;
            promptDrinkBuyInsufficientGold = DefaultPromptDrinkBuyInsufficientGold;
            promptDrinkLimitReached = DefaultPromptDrinkLimitReached;
            promptMysteryBoxOpen = DefaultPromptMysteryBoxOpen;
            promptMysteryBoxInsufficientGold = DefaultPromptMysteryBoxInsufficientGold;
            promptMysteryBoxBusy = DefaultPromptMysteryBoxBusy;
            promptPurchaseCount = DefaultPromptPurchaseCount;

            toastReviveGranted = DefaultToastReviveGranted;
            toastDrinkAcquired = DefaultToastDrinkAcquired;
            toastDrinkAcquiredFallback = DefaultToastDrinkAcquiredFallback;
            toastWeaponUpgraded = DefaultToastWeaponUpgraded;
            toastMysteryOpening = DefaultToastMysteryOpening;
            toastMysteryGotWeapon = DefaultToastMysteryGotWeapon;
            toastMysteryUpgraded = DefaultToastMysteryUpgraded;
            toastDoubleDamageEnded = DefaultToastDoubleDamageEnded;
            toastInfiniteAmmoEnded = DefaultToastInfiniteAmmoEnded;
            toastDoubleDamageDrop = DefaultToastDoubleDamageDrop;
            toastInfiniteAmmoDrop = DefaultToastInfiniteAmmoDrop;
            toastAmmoRefilled = DefaultToastAmmoRefilled;
            toastRevived = DefaultToastRevived;

            debugPhaseFormat = DefaultDebugPhaseFormat;
            debugPausedHint = DefaultDebugPausedHint;
            debugRunningHint = DefaultDebugRunningHint;

            menuTitle = DefaultMenuTitle;
            menuStartButton = DefaultMenuStartButton;
            menuQuitButton = DefaultMenuQuitButton;
            pauseTitle = DefaultPauseTitle;
            pauseHomeButton = DefaultPauseHomeButton;
            pauseRestartButton = DefaultPauseRestartButton;
            pauseResumeHint = DefaultPauseResumeHint;
            revision++;
        }

        private static string OrDefault(string value, string fallback)
        {
            return string.IsNullOrEmpty(value) ? fallback : value;
        }
    }
}
