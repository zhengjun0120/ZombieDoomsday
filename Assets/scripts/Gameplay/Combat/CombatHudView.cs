// @trace DR-64 DR-65 DR-89 DR-91 DR-94 DR-95 DR-178 DR-180 DR-181 DR-184 FR-13-01 FR-13-02 FR-13-05 SYS-14
namespace ZombieDoomsday.Gameplay.Combat
{
    using UnityEngine;
    using UnityEngine.UI;
    using ZombieDoomsday.Boot;
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Gameplay.Rounds;
    using ZombieDoomsday.UI;

    /// <summary>
    /// Combat HUD (UI system v2). Layout built at runtime on the existing HUD canvas:
    ///   top-left  : health bar with animated shrink/grow, red hit flash and green heal glow,
    ///               ammo count right below the bar;
    ///   top-centre: "第X天" during combat, "按下TAB迎接第X+1天" during intermission;
    ///   top-right : gold and score (revives / timed buffs kept compact below);
    ///   bottom    : interaction prompt, status hint, toast under the day label.
    /// Reads a readonly snapshot from CombatDirector every frame and only rebuilds strings
    /// when a displayed value or the HUD text config revision changes (RL-04). Effects are
    /// driven by deltas/events at the view boundary: health drop -> HealthBarView.PlayHitFlash,
    /// health rise -> PlayHealGlow, score/gold gain -> text shake only (no camera shake).
    /// Legacy scene text references are hidden on Awake so existing Combat.unity scenes work
    /// without regeneration. Never writes gameplay state.
    /// </summary>
    public sealed class CombatHudView : MonoBehaviour
    {
        private enum Hint
        {
            None,
            Prepare,
            EmptyNoReserve,
            Dead
        }

        [SerializeField] private CombatDirector director;

        // Legacy scene text references (hidden in Awake; the live layout is built by BuildLayout).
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
        [SerializeField] private Text nextRoundPromptText;

        private RectTransform hudRoot;
        private HealthBarView healthBar;
        private Text healthValueText;
        private Text ammoText;
        private Text dayText;
        private Text goldValueText;
        private Text scoreValueText;
        private RectTransform goldRect;
        private RectTransform scoreRect;
        private Text reviveTextLabel;
        private Text buffTextLabel;
        private Text promptTextLabel;
        private Text hintTextLabel;
        private Text toastTextLabel;
        private PauseMenuView pauseMenu;
        private Vector2 goldRestPosition;
        private Vector2 scoreRestPosition;

        private int cachedRound = -1;
        private int cachedPhase = -1;
        private int cachedHealth = -1;
        private int cachedMaxHealth = -1;
        private string cachedWeapon = "\u0001";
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
        private string cachedPromptLabel = "\u0001";
        private int cachedPromptCost = -1;
        private int cachedPromptCount = -1;
        private int cachedPromptMaxCount = -1;
        private int cachedHint = -1;
        private string cachedToast = "\u0001";
        private HudTextConfigAsset cachedTexts;
        private int cachedTextRevision = -1;

        private bool effectsInitialized;
        private float previousHealth;
        private int previousScore;
        private int previousGold;
        private float shakeScoreElapsed = -1f;
        private float shakeGoldElapsed = -1f;

        public PauseMenuView PauseMenu => pauseMenu;

        private void Awake()
        {
            HideLegacyTexts();
            EnsureCanvas();
            BuildLayout();
            BuildPauseMenu();
        }

        private void HideLegacyTexts()
        {
            Hide(roundText);
            Hide(healthText);
            Hide(weaponText);
            Hide(scoreText);
            Hide(goldText);
            Hide(reviveText);
            Hide(buffText);
            Hide(promptText);
            Hide(hintText);
            Hide(toastText);
            Hide(nextRoundPromptText);
        }

        private static void Hide(Text text)
        {
            if (text != null)
            {
                text.gameObject.SetActive(false);
            }
        }

        private void EnsureCanvas()
        {
            Canvas canvas = GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = gameObject.AddComponent<Canvas>();
            }

            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            if (GetComponent<CanvasScaler>() == null)
            {
                var scaler = gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = UiFactory.ReferenceResolution;
                scaler.matchWidthOrHeight = 0.5f;
            }

            if (GetComponent<GraphicRaycaster>() == null)
            {
                gameObject.AddComponent<GraphicRaycaster>();
            }
        }

        private void BuildLayout()
        {
            hudRoot = UiFactory.CreateRect("HudLayout", transform);
            UiFactory.Stretch(hudRoot);

            // ---- top-left: health bar, then ammo count below it -------------------------
            Image barBackground = UiFactory.CreateImage("HealthBar", hudRoot, new Color(0.05f, 0.06f, 0.08f, 0.82f));
            UiFactory.Place(barBackground.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(420f, 30f));

            Image fill = UiFactory.CreateImage("Fill", barBackground.transform, HealthBarView.NormalFillColor);
            UiFactory.Stretch(fill.rectTransform);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 1f;

            Image hitFlash = UiFactory.CreateImage("HitFlash", barBackground.transform, new Color(0.95f, 0.16f, 0.16f, 0f));
            UiFactory.Stretch(hitFlash.rectTransform);
            hitFlash.enabled = false;

            Image healGlow = UiFactory.CreateImage("HealGlow", barBackground.transform, new Color(0.45f, 1f, 0.55f, 0f));
            UiFactory.Stretch(healGlow.rectTransform);
            healGlow.enabled = false;

            healthBar = barBackground.gameObject.AddComponent<HealthBarView>();
            healthBar.Configure(fill, hitFlash, healGlow);

            healthValueText = UiFactory.CreateText("HealthValue", barBackground.transform, string.Empty, 20, Color.white, TextAnchor.MiddleCenter);
            UiFactory.Stretch(healthValueText.rectTransform);

            ammoText = UiFactory.CreateText("AmmoText", hudRoot, string.Empty, 26, new Color(0.95f, 0.97f, 1f, 1f), TextAnchor.UpperLeft);
            UiFactory.Place(ammoText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -62f), new Vector2(560f, 36f));

            // ---- top-centre: day label / intermission prompt ---------------------------
            dayText = UiFactory.CreateText("DayText", hudRoot, string.Empty, 42, new Color(1f, 0.92f, 0.55f, 1f), TextAnchor.MiddleCenter);
            UiFactory.Place(dayText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(1200f, 60f));
            Outline dayOutline = dayText.gameObject.AddComponent<Outline>();
            dayOutline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            dayOutline.effectDistance = new Vector2(2f, -2f);

            toastTextLabel = UiFactory.CreateText("ToastText", hudRoot, string.Empty, 28, new Color(1f, 0.92f, 0.6f, 1f), TextAnchor.MiddleCenter);
            UiFactory.Place(toastTextLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(1000f, 40f));

            // ---- top-right: gold and score (revives / buffs kept compact below) --------
            Vector2 topRight = new Vector2(1f, 1f);
            goldValueText = UiFactory.CreateText("GoldText", hudRoot, string.Empty, 32, new Color(1f, 0.84f, 0.35f, 1f), TextAnchor.UpperRight);
            UiFactory.Place(goldValueText.rectTransform, topRight, topRight, new Vector2(-28f, -22f), new Vector2(380f, 40f));
            goldRect = goldValueText.rectTransform;
            goldRestPosition = goldRect.anchoredPosition;

            scoreValueText = UiFactory.CreateText("ScoreText", hudRoot, string.Empty, 32, new Color(0.93f, 0.96f, 1f, 1f), TextAnchor.UpperRight);
            UiFactory.Place(scoreValueText.rectTransform, topRight, topRight, new Vector2(-28f, -62f), new Vector2(380f, 40f));
            scoreRect = scoreValueText.rectTransform;
            scoreRestPosition = scoreRect.anchoredPosition;

            reviveTextLabel = UiFactory.CreateText("ReviveText", hudRoot, string.Empty, 18, new Color(0.9f, 0.93f, 0.98f, 0.78f), TextAnchor.UpperRight);
            UiFactory.Place(reviveTextLabel.rectTransform, topRight, topRight, new Vector2(-28f, -106f), new Vector2(380f, 26f));

            buffTextLabel = UiFactory.CreateText("BuffText", hudRoot, string.Empty, 18, new Color(1f, 0.86f, 0.45f, 0.9f), TextAnchor.UpperRight);
            UiFactory.Place(buffTextLabel.rectTransform, topRight, topRight, new Vector2(-28f, -130f), new Vector2(460f, 26f));

            // ---- bottom-centre: interaction prompt + hint -------------------------------
            promptTextLabel = UiFactory.CreateText("PromptText", hudRoot, string.Empty, 28, new Color(1f, 0.9f, 0.55f, 1f), TextAnchor.MiddleCenter);
            UiFactory.Place(promptTextLabel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 78f), new Vector2(1000f, 42f));

            hintTextLabel = UiFactory.CreateText("HintText", hudRoot, string.Empty, 26, Color.white, TextAnchor.MiddleCenter);
            UiFactory.Place(hintTextLabel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(1000f, 38f));
        }

        private void BuildPauseMenu()
        {
            UiFactory.EnsureEventSystem();
            RectTransform pauseRoot = UiFactory.CreateRect("PauseMenu", transform);
            UiFactory.Stretch(pauseRoot);
            pauseMenu = pauseRoot.gameObject.AddComponent<PauseMenuView>();
            pauseMenu.Bind(director, CompositionRoot.Instance);
        }

        private void Update()
        {
            if (director == null || hudRoot == null)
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
            }

            float unscaledDt = Time.unscaledDeltaTime;

            // ---- day / intermission prompt --------------------------------------------
            int round = director.RoundNumber;
            int phase = (int)director.RoundPhaseState;
            if (round != cachedRound || phase != cachedPhase)
            {
                cachedRound = round;
                cachedPhase = phase;
                if (dayText != null)
                {
                    dayText.text = director.RoundPhaseState == RoundPhase.Combat
                        ? HudTextConfigAsset.Fill(texts.RoundFormat, HudTextConfigAsset.DefaultRoundFormat, round)
                        : HudTextConfigAsset.Fill(texts.NextRoundPrompt, HudTextConfigAsset.DefaultNextRoundPrompt, round);
                }
            }

            // ---- health bar + hit / heal effects ----------------------------------------
            float health = director.PlayerHealth;
            float maxHealth = director.PlayerMaxHealth;
            int healthCeil = Mathf.CeilToInt(health);
            int maxCeil = Mathf.CeilToInt(maxHealth);
            if (healthBar != null)
            {
                healthBar.SetHealth(health, maxHealth, !effectsInitialized);
            }

            if (healthCeil != cachedHealth || maxCeil != cachedMaxHealth)
            {
                cachedHealth = healthCeil;
                cachedMaxHealth = maxCeil;
                if (healthValueText != null)
                {
                    healthValueText.text = HudTextConfigAsset.Fill(texts.HealthFormat, HudTextConfigAsset.DefaultHealthFormat, healthCeil, maxCeil);
                }
            }

            if (effectsInitialized && healthBar != null)
            {
                if (health < previousHealth - 0.01f)
                {
                    healthBar.PlayHitFlash();
                }
                else if (health > previousHealth + 0.01f && !director.IsPlayerDead)
                {
                    healthBar.PlayHealGlow();
                }
            }

            previousHealth = health;

            // ---- ammo count below the bar -------------------------------------------------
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
                if (ammoText != null)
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

                    ammoText.text = text;
                }
            }

            // ---- gold + score (with gain feedback: text shake only) --------------------
            int score = director.Score;
            int gold = director.Gold;
            if (score != cachedScore)
            {
                cachedScore = score;
                if (scoreValueText != null)
                {
                    scoreValueText.text = HudTextConfigAsset.Fill(texts.ScoreFormat, HudTextConfigAsset.DefaultScoreFormat, score);
                }
            }

            if (gold != cachedGold)
            {
                cachedGold = gold;
                if (goldValueText != null)
                {
                    goldValueText.text = HudTextConfigAsset.Fill(texts.GoldFormat, HudTextConfigAsset.DefaultGoldFormat, gold);
                }
            }

            if (effectsInitialized)
            {
                bool scoreGained = score > previousScore;
                bool goldGained = gold > previousGold;
                if (scoreGained)
                {
                    shakeScoreElapsed = 0f;
                }

                if (goldGained)
                {
                    shakeGoldElapsed = 0f;
                }
            }

            previousScore = score;
            previousGold = gold;
            UpdateShake(scoreRect, scoreRestPosition, ref shakeScoreElapsed, unscaledDt);
            UpdateShake(goldRect, goldRestPosition, ref shakeGoldElapsed, unscaledDt);

            // ---- revives + timed buffs ---------------------------------------------------
            int revives = director.RevivesAvailable;
            if (revives != cachedRevives)
            {
                cachedRevives = revives;
                if (reviveTextLabel != null)
                {
                    reviveTextLabel.text = HudTextConfigAsset.Fill(texts.ReviveFormat, HudTextConfigAsset.DefaultReviveFormat, revives);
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
                if (buffTextLabel != null)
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

                    buffTextLabel.text = buffs;
                }
            }

            // ---- interaction prompt / hint / toast --------------------------------------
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
                if (promptTextLabel != null)
                {
                    promptTextLabel.text = InteractionPromptFormatter.Format(prompt, texts);
                }
            }

            int hint = (int)ComputeHint(director);
            if (hint != cachedHint)
            {
                cachedHint = hint;
                if (hintTextLabel != null)
                {
                    hintTextLabel.text = HintMessage((Hint)hint, texts);
                }
            }

            string toast = director.ToastText ?? "";
            if (toast != cachedToast)
            {
                cachedToast = toast;
                if (toastTextLabel != null)
                {
                    toastTextLabel.text = toast;
                }
            }

            if (!effectsInitialized)
            {
                effectsInitialized = true;
            }
        }

        private static void UpdateShake(RectTransform rect, Vector2 restPosition, ref float elapsed, float deltaTime)
        {
            if (rect == null)
            {
                return;
            }

            if (elapsed < 0f)
            {
                rect.anchoredPosition = restPosition;
                return;
            }

            elapsed += deltaTime;
            if (elapsed >= UiTextShake.DefaultDuration)
            {
                elapsed = -1f;
                rect.anchoredPosition = restPosition;
                return;
            }

            Vector2 offset = UiTextShake.Offset(elapsed, UiTextShake.DefaultDuration, UiTextShake.DefaultAmplitude);
            rect.anchoredPosition = restPosition + offset;
        }

        /// <summary>Forces every branch above to rebuild its text on the next Update.</summary>
        private void InvalidateTextCaches()
        {
            cachedRound = -1;
            cachedPhase = -1;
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

            if (!d.IsInfiniteAmmoActive && d.AmmoInMagazine <= 0 && d.ReserveAmmo <= 0)
            {
                return Hint.EmptyNoReserve;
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
                case Hint.EmptyNoReserve:
                    return texts.HintEmptyNoReserve;
                case Hint.Prepare:
                    return texts.HintPrepare;
                default:
                    return "";
            }
        }
    }
}
