// @trace DR-64 DR-65 DR-89 DR-91 DR-94 DR-95 FR-13-01 FR-13-05 SYS-14
namespace ZombieDoomsday.Gameplay.Combat
{
    using UnityEngine;
    using UnityEngine.UI;
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Gameplay.Rounds;

    /// <summary>
    /// Combat HUD placeholder: round/phase, health, weapon/ammo, score, gold, interaction
    /// prompt and hint. Reads a readonly snapshot from CombatDirector every frame but only
    /// rebuilds strings when a displayed value actually changes (RL-04). Never writes
    /// gameplay state.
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
        [SerializeField] private Text promptText;
        [SerializeField] private Text hintText;

        private int cachedRound = -1;
        private int cachedPhase = -1;
        private int cachedIntermissionSecond = -1;
        private int cachedHealth = -1;
        private int cachedMaxHealth = -1;
        private string cachedWeapon = "";
        private int cachedAmmo = -1;
        private int cachedReserve = -1;
        private int cachedReloading = -1;
        private int cachedScore = -1;
        private int cachedGold = -1;
        private int cachedPromptKind = -1;
        private string cachedPromptLabel = "";
        private int cachedPromptCost = -1;
        private int cachedPromptCount = -1;
        private int cachedPromptMaxCount = -1;
        private int cachedHint = -1;

        private void Update()
        {
            if (director == null)
            {
                return;
            }

            int round = director.RoundNumber;
            int phase = (int)director.RoundPhaseState;
            int intermissionSecond = Mathf.CeilToInt(director.IntermissionRemaining);
            if (round != cachedRound || phase != cachedPhase || intermissionSecond != cachedIntermissionSecond)
            {
                cachedRound = round;
                cachedPhase = phase;
                cachedIntermissionSecond = intermissionSecond;
                if (roundText != null)
                {
                    roundText.text = director.RoundPhaseState == RoundPhase.Combat
                        ? "Round " + round
                        : "Round " + round + "  (starts in " + intermissionSecond + "s)";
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
            if (weaponName != cachedWeapon || ammo != cachedAmmo || reserve != cachedReserve || reloading != cachedReloading)
            {
                cachedWeapon = weaponName;
                cachedAmmo = ammo;
                cachedReserve = reserve;
                cachedReloading = reloading;
                if (weaponText != null)
                {
                    weaponText.text = weaponName + "  " + ammo + "/" + reserve + (reloading == 1 ? "  [Reloading]" : "");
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

            if (d.AmmoInMagazine <= 0 && d.ReserveAmmo <= 0)
            {
                return Hint.EmptyNoReserve;
            }

            if (d.AmmoInMagazine <= 0)
            {
                return Hint.Empty;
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
                    return "Get ready...";
                default:
                    return "";
            }
        }
    }
}
