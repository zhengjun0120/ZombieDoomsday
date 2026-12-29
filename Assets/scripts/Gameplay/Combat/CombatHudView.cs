// @trace FR-13-01..05 FR-14-09 SYS-14
namespace ZombieDoomsday.Gameplay.Combat
{
    using System;
    using UnityEngine;
    using UnityEngine.UI;
    using ZombieDoomsday.Gameplay.Drinks;
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Session;

    /// <summary>Read-only view of the current run. The prefab owns layout, graphics and colors.</summary>
    [RequireComponent(typeof(Canvas))]
    public sealed class CombatHudView : MonoBehaviour
    {
        [Serializable]
        private sealed class DrinkSlot
        {
            public DrinkConfigAsset config;
            public RectTransform panel;
            public Text stacks;
            private int previous = -1;

            public bool Refresh(CombatDirector source, int index)
            {
                int count = source.DrinkPurchaseCount(config.ConfigId);
                if (count != previous)
                {
                    previous = count;
                    panel.gameObject.SetActive(count > 0);
                    stacks.text = "×" + count;
                }

                if (count <= 0) return false;
                var position = new Vector2(index * 84, 0);
                if (panel.anchoredPosition != position) panel.anchoredPosition = position;
                return true;
            }
        }

        [Header("Day and rewards")]
        [SerializeField] private Text roundText;
        [SerializeField] private Text phaseText;
        [SerializeField] private GameObject nextRoundPanel;
        [SerializeField] private Text nextRoundPromptText;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text goldText;

        [Header("Survivor")]
        [SerializeField] private Text healthText;
        [SerializeField] private Image healthFill;
        [SerializeField] private Text reviveText;
        [SerializeField] private DrinkSlot[] drinks;
        [SerializeField] private Text doubleDamageText;
        [SerializeField] private Text infiniteAmmoText;

        [Header("Weapon")]
        [SerializeField] private Image weaponIcon;
        [SerializeField] private Sprite pistol;
        [SerializeField] private Sprite rifle;
        [SerializeField] private Text weaponText;
        [SerializeField] private Text ammoText;
        [SerializeField] private Image ammoFill;
        [SerializeField] private GameObject swapKey;
        [SerializeField] private Text hintText;
        [SerializeField] private Image reloadFill;

        [Header("Interaction")]
        [SerializeField] private Text promptText;
        [SerializeField] private Image repairFill;
        [SerializeField] private Text toastText;
        [SerializeField] private RectTransform crosshair;

        private CombatDirector director;
        private Canvas hudCanvas;
        private HudTextConfigAsset texts;
        private int revision = -1;
        private bool ownsCursor;
        private bool cursorWasVisible;
        private Color healthy;
        private Color loaded;
        private Color normalAmmo;
        private static readonly Color Warning = new Color32(255, 104, 83, 255);

        // Only format labels when their inputs change, including Inspector edits during Play.
        private (int day, bool preparing, int remaining) wave;
        private (int hp, int max) health;
        private (int score, int gold, int revives) rewards;
        private (int damage, int ammo) timers;
        private (string id, string name, bool upgraded, int stacks) weapon;
        private (int magazine, int reserve, int capacity, bool infinite, bool reloading) ammo;
        private InteractionPrompt prompt;

        private void Awake()
        {
            hudCanvas = GetComponent<Canvas>();
            healthy = healthFill.color;
            loaded = ammoFill.color;
            normalAmmo = ammoText.color;
        }

        public void Bind(CombatDirector source)
        {
            director = source;
            texts = null;
        }

        private void LateUpdate()
        {
            bool playing = director != null && director.IsRunActive && director.Phase == SessionPhase.Running;
            if (hudCanvas.enabled != playing) hudCanvas.enabled = playing;
            UpdateAim(playing);
            if (!playing) return;

            var config = director.HudText;
            bool refresh = config != texts || config.Revision != revision;
            texts = config;
            revision = config.Revision;
            UpdateRound(refresh);
            UpdateSurvivor(refresh);
            UpdateWeapon(refresh);
            UpdateInteraction(refresh);
        }

        private void UpdateRound(bool refresh)
        {
            var current = (director.RoundNumber, director.CanStartNextRound, director.RemainingEnemies);
            if (refresh || wave != current)
            {
                wave = current;
                roundText.text = wave.preparing
                    ? HudTextConfigAsset.Fill(texts.RoundIntermissionFormat, HudTextConfigAsset.DefaultRoundIntermissionFormat, wave.day)
                    : HudTextConfigAsset.Fill(texts.RoundFormat, HudTextConfigAsset.DefaultRoundFormat, wave.day);
                phaseText.text = wave.preparing ? "整备中" : $"剩余 {wave.remaining}";
                nextRoundPanel.SetActive(wave.preparing);
                nextRoundPromptText.text = texts.NextRoundPrompt;
            }

            var balances = (director.Score, director.Gold, director.RevivesAvailable);
            if (refresh || rewards != balances)
            {
                rewards = balances;
                scoreText.text = HudTextConfigAsset.Fill(texts.ScoreFormat, HudTextConfigAsset.DefaultScoreFormat, rewards.score);
                goldText.text = HudTextConfigAsset.Fill(texts.GoldFormat, HudTextConfigAsset.DefaultGoldFormat, rewards.gold);
                reviveText.text = HudTextConfigAsset.Fill(texts.ReviveFormat, HudTextConfigAsset.DefaultReviveFormat, rewards.revives);
            }
        }

        private void UpdateSurvivor(bool refresh)
        {
            var hp = (Mathf.CeilToInt(director.PlayerHealth), Mathf.CeilToInt(director.PlayerMaxHealth));
            if (refresh || health != hp)
            {
                health = hp;
                healthText.text = HudTextConfigAsset.Fill(texts.HealthFormat, HudTextConfigAsset.DefaultHealthFormat, health.hp, health.max);
                healthFill.fillAmount = (float)health.hp / Mathf.Max(1, health.max);
                bool critical = healthFill.fillAmount <= 0.25f;
                healthFill.color = critical ? Warning : healthy;
                healthText.color = critical ? Warning : normalAmmo;
            }

            int visible = 0;
            foreach (var slot in drinks)
            {
                if (slot.Refresh(director, visible)) visible++;
            }

            var seconds = (Mathf.CeilToInt(director.DoubleDamageRemaining), Mathf.CeilToInt(director.InfiniteAmmoRemaining));
            if (refresh || timers != seconds)
            {
                timers = seconds;
                SetNotice(doubleDamageText, timers.damage > 0
                    ? HudTextConfigAsset.Fill(texts.DoubleDamageFormat, HudTextConfigAsset.DefaultDoubleDamageFormat, timers.damage) : "");
                SetNotice(infiniteAmmoText, timers.ammo > 0
                    ? HudTextConfigAsset.Fill(texts.InfiniteAmmoFormat, HudTextConfigAsset.DefaultInfiniteAmmoFormat, timers.ammo) : "");
            }
        }

        private void UpdateWeapon(bool refresh)
        {
            var current = (director.CurrentWeaponId, director.WeaponName, director.IsCurrentWeaponDeviceUpgraded, director.CurrentWeaponMysteryStacks);
            bool changed = refresh || weapon != current;
            if (changed)
            {
                weapon = current;
                weaponIcon.sprite = weapon.id == "weapon.rifle" ? rifle : weapon.id == "weapon.pistol" ? pistol : null;
                weaponIcon.enabled = weaponIcon.sprite != null;
                string name = weapon.name;
                if (weapon.upgraded) name += texts.WeaponDeviceSuffix;
                if (weapon.stacks > 0)
                {
                    name += HudTextConfigAsset.Fill(texts.WeaponMysterySuffix, HudTextConfigAsset.DefaultWeaponMysterySuffix, weapon.stacks);
                }
                weaponText.text = name;
            }
            if (swapKey.activeSelf != director.CanSwapWeapon) swapKey.SetActive(director.CanSwapWeapon);

            var counts = (director.AmmoInMagazine, director.ReserveAmmo, director.MagazineSize, director.IsInfiniteAmmoActive, director.IsReloading);
            if (changed || ammo != counts)
            {
                ammo = counts;
                bool empty = !ammo.infinite && ammo.magazine == 0;
                ammoText.text = ammo.infinite ? "∞" : HudTextConfigAsset.Fill(texts.WeaponFormat,
                    HudTextConfigAsset.DefaultWeaponFormat, weapon.name, ammo.magazine, ammo.reserve);
                ammoText.color = empty ? Warning : normalAmmo;
                ammoFill.fillAmount = ammo.infinite ? 1f : (float)ammo.magazine / Mathf.Max(1, ammo.capacity);
                ammoFill.color = ammo.infinite ? Color.cyan : loaded;
                string hint = ammo.reloading ? texts.HintReloading : empty
                    ? (ammo.reserve > 0 ? texts.HintEmpty : texts.HintEmptyNoReserve) : "";
                SetNotice(hintText, hint);
                reloadFill.transform.parent.gameObject.SetActive(ammo.reloading);
            }
            if (ammo.reloading) reloadFill.fillAmount = director.ReloadProgress;
        }

        private void UpdateInteraction(bool refresh)
        {
            var p = director.CurrentPrompt;
            if (refresh || p.Kind != prompt.Kind || p.Label != prompt.Label || p.Cost != prompt.Cost
                || p.Count != prompt.Count || p.MaxCount != prompt.MaxCount)
            {
                prompt = p;
                SetNotice(promptText, InteractionPromptFormatter.Format(p, texts));
            }

            float progress = director.RepairProgress;
            var track = repairFill.transform.parent.gameObject;
            if (track.activeSelf != (progress > 0f)) track.SetActive(progress > 0f);
            repairFill.fillAmount = progress;
            string message = director.ToastText;
            if (wave.preparing && string.IsNullOrEmpty(message)) message = texts.HintPrepare;
            if (refresh || toastText.text != message) SetNotice(toastText, message);
        }

        private static void SetNotice(Text label, string message)
        {
            label.text = message;
            label.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(message));
        }

        private void UpdateAim(bool playing)
        {
            Vector3 position = Input.mousePosition;
            bool show = playing && Application.isFocused && Screen.safeArea.Contains(position);
            if (crosshair.gameObject.activeSelf != show) crosshair.gameObject.SetActive(show);
            if (!show)
            {
                ReleaseCursor();
                return;
            }

            if (!ownsCursor)
            {
                cursorWasVisible = Cursor.visible;
                Cursor.visible = false;
                ownsCursor = true;
            }
            crosshair.position = position;
        }

        private void ReleaseCursor()
        {
            if (!ownsCursor) return;
            Cursor.visible = cursorWasVisible;
            ownsCursor = false;
        }

        private void OnDisable()
        {
            ReleaseCursor();
            if (hudCanvas != null) hudCanvas.enabled = false;
        }
    }
}
