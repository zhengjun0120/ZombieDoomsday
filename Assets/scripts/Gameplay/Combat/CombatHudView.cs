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
        [SerializeField] private Sprite shotgun;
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
        private Image edge;
        private Image hitMarker;
        private float damageTime;
        private float markerTime;
        private bool revived;
        private readonly RectTransform[] aimArms = new RectTransform[4];
        private bool ownsCursor;
        private bool cursorWasVisible;
        private Color healthy;
        private Color loaded;
        private Color normalAmmo;
        private static readonly Color Warning = new Color32(255, 104, 83, 255);

        // Only format labels when their inputs change, including Inspector edits during Play.
        private (int day, bool preparing, int remaining, bool finalChallenge) wave;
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
            edge = Overlay("Damage", "fx_vignette", transform);
            edge.rectTransform.anchorMin = Vector2.zero;
            edge.rectTransform.anchorMax = Vector2.one;
            edge.rectTransform.sizeDelta = Vector2.zero;
            edge.transform.SetAsFirstSibling();
            BuildCrosshair();
            hitMarker = Overlay("Hit confirmation", "fx_marker", crosshair);
            hitMarker.rectTransform.sizeDelta = new Vector2(60, 60);
        }

        private static Image Overlay(string name, string texture, Transform parent)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.gameObject.layer = parent.gameObject.layer;
            image.transform.SetParent(parent, false);
            image.raycastTarget = false;
            image.sprite = Resources.Load<Sprite>("CombatFx/" + texture);
            image.enabled = false;
            return image;
        }

        // Only a few labels can be visible at once. Keep their anchor in world
        // space until projection so camera motion and zoom don't displace them.
        private sealed class ScorePopup
        {
            public Text Label;
            public Vector3 World;
            public float Remaining;
            public bool Kill;
        }

        private readonly ScorePopup[] popups = new ScorePopup[8];
        private Camera worldCamera;
        private int popupIndex;
        private const float PopupLifetime = 0.72f;

        internal void ShowScore(Vector2 position, int amount, bool kill)
        {
            if (amount <= 0) return;
            if (!worldCamera) worldCamera = Camera.main;
            if (!worldCamera) return;
            if (popups[popupIndex] == null)
            {
                var label = new GameObject("Score popup", typeof(RectTransform), typeof(Text), typeof(Shadow)).GetComponent<Text>();
                label.gameObject.layer = gameObject.layer;
                label.transform.SetParent(transform, false);
                label.rectTransform.sizeDelta = new Vector2(260, 54);
                label.alignment = TextAnchor.MiddleCenter;
                label.font = scoreText.font;
                label.raycastTarget = false;
                label.GetComponent<Shadow>().effectDistance = new Vector2(2, -3);
                popups[popupIndex] = new ScorePopup { Label = label };
            }
            var popup = popups[popupIndex];
            popupIndex = (popupIndex + 1) % popups.Length;
            popup.Kill = kill;
            popup.Label.fontSize = kill ? 36 : 24;
            // Keep rapid hits clear of each other and of the larger kill total.
            float offset = kill ? 0f : (popupIndex % 2 == 0 ? -0.45f : 0.45f);
            popup.World = position + new Vector2(offset, kill ? 1.05f : 0.65f);
            popup.Remaining = PopupLifetime;
            popup.Label.text = "+" + amount;
            popup.Label.enabled = true;
        }

        private void UpdateScores()
        {
            foreach (var popup in popups)
            {
                if (popup == null || popup.Remaining <= 0f) continue;
                popup.Remaining -= Time.deltaTime;
                if (popup.Remaining <= 0f || !worldCamera)
                {
                    popup.Label.enabled = false;
                    continue;
                }
                Vector3 screen = worldCamera.WorldToScreenPoint(popup.World);
                screen.y += (1f - popup.Remaining / PopupLifetime) * 64f * hudCanvas.scaleFactor;
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screen,
                    hudCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : hudCanvas.worldCamera, out Vector2 local);
                popup.Label.rectTransform.anchoredPosition = local;
                float alpha = Mathf.Clamp01(popup.Remaining * 4f);
                popup.Label.color = popup.Kill ? new Color(1f, 0.84f, 0.33f, alpha) : new Color(0.8f, 1f, 1f, alpha);
            }
        }

        internal void ConfirmHit(bool killed)
        {
            markerTime = killed ? 0.2f : 0.13f;
            hitMarker.color = killed ? Warning : Color.white;
        }

        internal void ShowDamage(bool gotRevive)
        {
            damageTime = 0.38f;
            revived = gotRevive;
        }

        internal void ClearFeedback()
        {
            damageTime = markerTime = 0;
            foreach (var popup in popups)
            {
                if (popup == null) continue;
                popup.Remaining = 0;
                if (popup.Label != null) popup.Label.enabled = false;
            }
            if (edge != null) edge.enabled = false;
            if (hitMarker != null) hitMarker.enabled = false;
        }

        private void UpdateFeedback()
        {
            hitMarker.enabled = markerTime > 0f;
            markerTime = Mathf.Max(0, markerTime - Time.deltaTime);
            bool critical = health.max > 0 && health.hp <= health.max * 0.25f;
            edge.enabled = damageTime > 0 || critical;
            if (!edge.enabled) return;

            float pulse = critical ? 0.24f + 0.09f * Mathf.Sin(Time.time * 5f) : 0f;
            float alpha = Mathf.Max(pulse, 0.78f * damageTime / 0.38f);
            edge.color = damageTime > 0 && revived
                ? new Color(0.16f, 1f, 0.86f, alpha) : new Color(0.94f, 0.04f, 0.07f, alpha);
            damageTime = Mathf.Max(0, damageTime - Time.deltaTime);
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
            UpdateFeedback();
            UpdateScores();
            UpdateWeapon(refresh);
            UpdateInteraction(refresh);
        }

        private void UpdateRound(bool refresh)
        {
            var current = (director.RoundNumber, director.CanStartNextRound, director.RemainingEnemies, director.IsFinalChallengePending);
            if (refresh || wave != current)
            {
                wave = current;
                roundText.text = wave.preparing
                    ? HudTextConfigAsset.Fill(texts.RoundIntermissionFormat, HudTextConfigAsset.DefaultRoundIntermissionFormat, wave.day)
                    : HudTextConfigAsset.Fill(texts.RoundFormat, HudTextConfigAsset.DefaultRoundFormat, wave.day);
                phaseText.text = wave.preparing ? "整备中" : $"剩余 {wave.remaining}";
                nextRoundPanel.SetActive(wave.preparing);
                nextRoundPromptText.text = wave.finalChallenge ? texts.NextRoundPromptFinal : texts.NextRoundPrompt;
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
                weaponIcon.sprite = weapon.id == "weapon.rifle" ? rifle
                    : weapon.id == "weapon.pistol" ? pistol
                    : weapon.id == "weapon.shotgun" ? shotgun : null;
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
                ammoText.text = ammo.infinite ? "无限" : HudTextConfigAsset.Fill(texts.WeaponFormat,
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

        // ui_crosshair is a standalone 40x40 pixel texture. Reuse its top arm
        // four times so movement opens the gap without scaling the two-pixel line.
        private void BuildCrosshair()
        {
            var source = crosshair.GetComponent<Image>();
            var texture = source.sprite.texture;
            source.enabled = false;
            RectTransform Part(string name, Rect pixels)
            {
                var image = new GameObject(name, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                image.gameObject.layer = crosshair.gameObject.layer;
                image.transform.SetParent(crosshair, false);
                image.raycastTarget = false;
                image.texture = texture;
                image.uvRect = new Rect(pixels.position / 40f, pixels.size / 40f);
                image.rectTransform.sizeDelta = pixels.size;
                return image.rectTransform;
            }

            Part("Center", new Rect(18, 18, 4, 4));
            for (int i = 0; i < aimArms.Length; i++)
            {
                aimArms[i] = Part("Arm", new Rect(18, 26, 4, 12));
                aimArms[i].localRotation = Quaternion.Euler(0f, 0f, i * 90f);
            }
            SetAimGap(0);
        }

        private void SetAimGap(float movement)
        {
            float distance = 12 + Mathf.RoundToInt(12 * movement);
            for (int i = 0; i < aimArms.Length; i++)
                aimArms[i].anchoredPosition = aimArms[i].localRotation * (Vector3.up * distance);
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
            SetAimGap(director.MovementSpread01);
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
