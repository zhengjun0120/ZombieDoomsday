// @trace DR-64 DR-65 DR-89 DR-91 DR-94 DR-95 DR-178 DR-180 DR-181 DR-184 FR-13-01 FR-13-02 FR-13-05 SYS-14
namespace ZombieDoomsday.Gameplay.Combat
{
    using UnityEngine;
    using UnityEngine.UI;
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Gameplay.Rounds;

    /// <summary>
    /// Combat HUD placeholder: round/phase, health, weapon/ammo (with upgrade marks), score,
    /// gold, revives, timed buffs, interaction prompt, hint and toast. Reads a readonly
    /// snapshot from CombatDirector every frame but only rebuilds strings when a displayed
    /// value actually changes (RL-04). Never writes gameplay state.
    /// </summary>
    public sealed class CombatHudView : MonoBehaviour
    {
        private enum Hint
        {
            None,
            Prepare,
            Reloading,
            EmptyNoReserve,
            Empty,
            Dead
        }

        [SerializeField] private CombatDirector director;
        [SerializeField] private Text roundText;
        [SerializeField] private Text healthText;
        [SerializeField] private Text weaponText;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text goldText;
        [SerializeField] private Text reviveText;
        [SerializeField] private Text buffText;
        [SerializeField] private Text promptText;
        [SerializeField] private Text hintText;
        [SerializeField] private Text toastText;
        [Tooltip("Optional: top-of-screen Tab prompt shown during intermission; created at runtime when empty.")]
        [SerializeField] private Text nextRoundPromptText;

        private int cachedRound = -1;
        private int cachedPhase = -1;
        private int cachedPromptVisible = -1;
        private int cachedHealth = -1;
        private int cachedMaxHealth = -1;
        private string cachedWeapon = "";
        private int cachedAmmo = -1;
        private int cachedReserve = -1;
        private int cachedReloading = -1;
        private int cachedDevice = -1;
        private int cachedMystery = -1;
        private int cachedScore = -1;
        private int cachedGold = -1;
        private int cachedRevives = -1;
        private int cachedDoubleActive = -1;
        private int cachedDoubleSecond = -1;
        private int cachedInfiniteActive = -1;
        private int cachedInfiniteSecond = -1;
        private int cachedPromptKind = -1;
        private string cachedPromptLabel = "";
        private int cachedPromptCost = -1;
        private int cachedPromptCount = -1;
        private int cachedPromptMaxCount = -1;
        private int cachedHint = -1;
        private string cachedToast = "";

        private const string NextRoundPromptMessage = "Press TAB to continue to the next round";

        private void Awake()
        {
            EnsureNextRoundPrompt();
        }

        /// <summary>
        /// Creates the top-of-screen Tab prompt at runtime when the scene HUD has none, so
        /// older scenes work without regeneration. The prompt is shown only while the
        /// intermission waits for the player to press Tab.
        /// </summary>
        private void EnsureNextRoundPrompt()
        {
            if (nextRoundPromptText == null)
            {
                var promptGo = new GameObject("NextRoundPrompt", typeof(RectTransform));
                promptGo.transform.SetParent(transform, false);
                var rect = (RectTransform)promptGo.transform;
                rect.anchorMin = new Vector2(0.5f, 1f);
                rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2(0f, -18f);
                rect.sizeDelta = new Vector2(1000f, 52f);

                nextRoundPromptText = promptGo.AddComponent<Text>();
                nextRoundPromptText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            nextRoundPromptText.fontSize = 34;
            nextRoundPromptText.color = new Color(1f, 0.92f, 0.55f, 1f);
            nextRoundPromptText.alignment = TextAnchor.MiddleCenter;
            nextRoundPromptText.raycastTarget = false;
            nextRoundPromptText.horizontalOverflow = HorizontalWrapMode.Overflow;
            nextRoundPromptText.verticalOverflow = VerticalWrapMode.Overflow;
            nextRoundPromptText.text = NextRoundPromptMessage;
            if (nextRoundPromptText.GetComponent<Outline>() == null)
            {
                var outline = nextRoundPromptText.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
                outline.effectDistance = new Vector2(2f, -2f);
            }

            nextRoundPromptText.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (director == null)
            {
                return;
            }

            int round = director.RoundNumber;
            int phase = (int)director.RoundPhaseState;
            if (round != cachedRound || phase != cachedPhase)
            {
                cachedRound = round;
                cachedPhase = phase;
                if (roundText != null)
                {
                    roundText.text = director.RoundPhaseState == RoundPhase.Combat
                        ? "Round " + round
                        : "Round " + round + "  (intermission)";
                }
            }

            int promptVisible = director.CanStartNextRound ? 1 : 0;
            if (promptVisible != cachedPromptVisible)
            {
                cachedPromptVisible = promptVisible;
                if (nextRoundPromptText != null)
                {
                    nextRoundPromptText.gameObject.SetActive(promptVisible == 1);
                }
            }

            int health = Mathf.CeilToInt(director.PlayerHealth);
            int maxHealth = Mathf.CeilToInt(director.PlayerMaxHealth);
            if (health != cachedHealth || maxHealth != cachedMaxHealth)
            {
                cachedHealth = health;
                cachedMaxHealth = maxHealth;
                if (healthText != null)
                {
                    healthText.text = "HP " + health + "/" + maxHealth;
                }
            }

            string weaponName = director.WeaponName ?? "";
            int ammo = director.AmmoInMagazine;
            int reserve = director.ReserveAmmo;
            int reloading = director.IsReloading ? 1 : 0;
            int device = director.IsCurrentWeaponDeviceUpgraded ? 1 : 0;
            int mystery = director.CurrentWeaponMysteryStacks;
            if (weaponName != cachedWeapon || ammo != cachedAmmo || reserve != cachedReserve || reloading != cachedReloading
                || device != cachedDevice || mystery != cachedMystery)
            {
                cachedWeapon = weaponName;
                cachedAmmo = ammo;
                cachedReserve = reserve;
                cachedReloading = reloading;
                cachedDevice = device;
                cachedMystery = mystery;
                if (weaponText != null)
                {
                    string text = weaponName + "  " + ammo + "/" + reserve + (reloading == 1 ? "  [Reloading]" : "");
                    if (device == 1)
                    {
                        text += "  [DEV]";
                    }

                    if (mystery > 0)
                    {
                        text += "  [MYST x" + mystery + "]";
                    }

                    weaponText.text = text;
                }
            }

            int score = director.Score;
            if (score != cachedScore)
            {
                cachedScore = score;
                if (scoreText != null)
                {
                    scoreText.text = "Score " + score;
                }
            }

            int gold = director.Gold;
            if (gold != cachedGold)
            {
                cachedGold = gold;
                if (goldText != null)
                {
                    goldText.text = "Gold " + gold;
                }
            }

            int revives = director.RevivesAvailable;
            if (revives != cachedRevives)
            {
                cachedRevives = revives;
                if (reviveText != null)
                {
                    reviveText.text = "Revives: " + revives;
                }
            }

            int doubleActive = director.IsDoubleDamageActive ? 1 : 0;
            int doubleSecond = doubleActive == 1 ? Mathf.CeilToInt(director.DoubleDamageRemaining) : 0;
            int infiniteActive = director.IsInfiniteAmmoActive ? 1 : 0;
            int infiniteSecond = infiniteActive == 1 ? Mathf.CeilToInt(director.InfiniteAmmoRemaining) : 0;
            if (doubleActive != cachedDoubleActive || doubleSecond != cachedDoubleSecond
                || infiniteActive != cachedInfiniteActive || infiniteSecond != cachedInfiniteSecond)
            {
                cachedDoubleActive = doubleActive;
                cachedDoubleSecond = doubleSecond;
                cachedInfiniteActive = infiniteActive;
                cachedInfiniteSecond = infiniteSecond;
                if (buffText != null)
                {
                    string buffs = "";
                    if (doubleActive == 1)
                    {
                        buffs = "DMG x2 " + doubleSecond + "s";
                    }

                    if (infiniteActive == 1)
                    {
                        string infinite = "INF AMMO " + infiniteSecond + "s";
                        buffs = buffs.Length > 0 ? buffs + "  |  " + infinite : infinite;
                    }

                    buffText.text = buffs;
                }
            }

            InteractionPrompt prompt = director.CurrentPrompt;
            string promptLabel = prompt.Label ?? "";
            if ((int)prompt.Kind != cachedPromptKind || promptLabel != cachedPromptLabel || prompt.Cost != cachedPromptCost
                || prompt.Count != cachedPromptCount || prompt.MaxCount != cachedPromptMaxCount)
            {
                cachedPromptKind = (int)prompt.Kind;
                cachedPromptLabel = promptLabel;
                cachedPromptCost = prompt.Cost;
                cachedPromptCount = prompt.Count;
                cachedPromptMaxCount = prompt.MaxCount;
                if (promptText != null)
                {
                    promptText.text = InteractionPromptFormatter.Format(prompt);
                }
            }

            int hint = (int)ComputeHint(director);
            if (hint != cachedHint)
            {
                cachedHint = hint;
                if (hintText != null)
                {
                    hintText.text = HintMessage((Hint)hint);
                }
            }

            string toast = director.ToastText ?? "";
            if (toast != cachedToast)
            {
                cachedToast = toast;
                if (toastText != null)
                {
                    toastText.text = toast;
                }
            }
        }

        private static Hint ComputeHint(CombatDirector d)
        {
            if (d.IsPlayerDead)
            {
                return Hint.Dead;
            }

            if (d.IsReloading)
            {
                return Hint.Reloading;
            }

            if (!d.IsInfiniteAmmoActive)
            {
                if (d.AmmoInMagazine <= 0 && d.ReserveAmmo <= 0)
                {
                    return Hint.EmptyNoReserve;
                }

                if (d.AmmoInMagazine <= 0)
                {
                    return Hint.Empty;
                }
            }

            if (d.RoundPhaseState == RoundPhase.Intermission)
            {
                return Hint.Prepare;
            }

            return Hint.None;
        }

        private static string HintMessage(Hint hint)
        {
            switch (hint)
            {
                case Hint.Dead:
                    return "You died - Ctrl+R to restart";
                case Hint.Reloading:
                    return "Reloading...";
                case Hint.EmptyNoReserve:
                    return "No ammo";
                case Hint.Empty:
                    return "Press R to reload";
                case Hint.Prepare:
                    return string.Empty;
                default:
                    return "";
            }
        }
    }
}
