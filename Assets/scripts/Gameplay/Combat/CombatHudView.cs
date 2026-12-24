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
    /// value (or the HUD text config / its revision) actually changes (RL-04). All wording
    /// comes from CombatDirector.HudText (HudTextConfigAsset, built-in defaults when unset).
    /// Never writes gameplay state.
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
        private HudTextConfigAsset cachedTexts;
        private int cachedTextRevision = -1;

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
            nextRoundPromptText.text = ResolveTexts().NextRoundPrompt;
            if (nextRoundPromptText.GetComponent<Outline>() == null)
            {
                var outline = nextRoundPromptText.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
                outline.effectDistance = new Vector2(2f, -2f);
            }

            nextRoundPromptText.gameObject.SetActive(false);
        }

        private HudTextConfigAsset ResolveTexts()
        {
            return director != null ? director.HudText : HudTextConfigAsset.Default;
        }

        private void Update()
        {
            if (director == null)
            {
                return;
            }

            HudTextConfigAsset texts = director.HudText;
            int textRevision = texts.Revision;
            if (texts != cachedTexts || textRevision != cachedTextRevision)
            {
                cachedTexts = texts;
                cachedTextRevision = textRevision;
                InvalidateTextCaches();
                if (nextRoundPromptText != null)
                {
                    nextRoundPromptText.text = texts.NextRoundPrompt;
                }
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
                        ? HudTextConfigAsset.Fill(texts.RoundFormat, HudTextConfigAsset.DefaultRoundFormat, round)
                        : HudTextConfigAsset.Fill(texts.RoundIntermissionFormat, HudTextConfigAsset.DefaultRoundIntermissionFormat, round);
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
                    healthText.text = HudTextConfigAsset.Fill(texts.HealthFormat, HudTextConfigAsset.DefaultHealthFormat, health, maxHealth);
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
                    string text = HudTextConfigAsset.Fill(texts.WeaponFormat, HudTextConfigAsset.DefaultWeaponFormat, weaponName, ammo, reserve);
                    if (reloading == 1)
                    {
                        text += texts.WeaponReloadingSuffix;
                    }

                    if (device == 1)
                    {
                        text += texts.WeaponDeviceSuffix;
                    }

                    if (mystery > 0)
                    {
                        text += HudTextConfigAsset.Fill(texts.WeaponMysterySuffix, HudTextConfigAsset.DefaultWeaponMysterySuffix, mystery);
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
                    scoreText.text = HudTextConfigAsset.Fill(texts.ScoreFormat, HudTextConfigAsset.DefaultScoreFormat, score);
                }
            }

            int gold = director.Gold;
            if (gold != cachedGold)
            {
                cachedGold = gold;
                if (goldText != null)
                {
                    goldText.text = HudTextConfigAsset.Fill(texts.GoldFormat, HudTextConfigAsset.DefaultGoldFormat, gold);
                }
            }

            int revives = director.RevivesAvailable;
            if (revives != cachedRevives)
            {
                cachedRevives = revives;
                if (reviveText != null)
                {
                    reviveText.text = HudTextConfigAsset.Fill(texts.ReviveFormat, HudTextConfigAsset.DefaultReviveFormat, revives);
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
                        buffs = HudTextConfigAsset.Fill(texts.DoubleDamageFormat, HudTextConfigAsset.DefaultDoubleDamageFormat, doubleSecond);
                    }

                    if (infiniteActive == 1)
                    {
                        string infinite = HudTextConfigAsset.Fill(texts.InfiniteAmmoFormat, HudTextConfigAsset.DefaultInfiniteAmmoFormat, infiniteSecond);
                        buffs = buffs.Length > 0 ? buffs + texts.BuffSeparator + infinite : infinite;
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
                    promptText.text = InteractionPromptFormatter.Format(prompt, texts);
                }
            }

            int hint = (int)ComputeHint(director);
            if (hint != cachedHint)
            {
                cachedHint = hint;
                if (hintText != null)
                {
                    hintText.text = HintMessage((Hint)hint, texts);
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

        /// <summary>Forces every branch above to rebuild its text on the next Update.</summary>
        private void InvalidateTextCaches()
        {
            cachedRound = -1;
            cachedPhase = -1;
            cachedPromptVisible = -1;
            cachedHealth = -1;
            cachedMaxHealth = -1;
            cachedWeapon = "\u0001";
            cachedAmmo = -1;
            cachedReserve = -1;
            cachedReloading = -1;
            cachedDevice = -1;
            cachedMystery = -1;
            cachedScore = -1;
            cachedGold = -1;
            cachedRevives = -1;
            cachedDoubleActive = -1;
            cachedDoubleSecond = -1;
            cachedInfiniteActive = -1;
            cachedInfiniteSecond = -1;
            cachedPromptKind = -1;
            cachedPromptLabel = "\u0001";
            cachedPromptCost = -1;
            cachedPromptCount = -1;
            cachedPromptMaxCount = -1;
            cachedHint = -1;
            cachedToast = "\u0001";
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

        private static string HintMessage(Hint hint, HudTextConfigAsset texts)
        {
            switch (hint)
            {
                case Hint.Dead:
                    return texts.HintDead;
                case Hint.Reloading:
                    return texts.HintReloading;
                case Hint.EmptyNoReserve:
                    return texts.HintEmptyNoReserve;
                case Hint.Empty:
                    return texts.HintEmpty;
                case Hint.Prepare:
                    return texts.HintPrepare;
                default:
                    return "";
            }
        }
    }
}
