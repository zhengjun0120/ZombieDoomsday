namespace ZombieDoomsday.Gameplay.P0
{
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>
    /// Placeholder P0 HUD. It owns no gameplay state and only writes text when the
    /// value it displays changes, so the prototype does not allocate every frame.
    /// </summary>
    public sealed class P0HudView : MonoBehaviour
    {
        [SerializeField] private Text roundText;
        [SerializeField] private Text healthText;
        [SerializeField] private Text ammoText;
        [SerializeField] private Text weaponText;

        private int lastRound = int.MinValue;
        private int lastHealth = int.MinValue;
        private int lastMaxHealth = int.MinValue;
        private int lastAmmo = int.MinValue;
        private int lastMagazineSize = int.MinValue;
        private string lastWeapon;

        public void SetRound(int round)
        {
            if (round == lastRound)
            {
                return;
            }

            lastRound = round;
            if (roundText != null)
            {
                roundText.text = "ROUND " + round;
            }
        }

        public void SetHealth(int current, int max)
        {
            if (current == lastHealth && max == lastMaxHealth)
            {
                return;
            }

            lastHealth = current;
            lastMaxHealth = max;
            if (healthText != null)
            {
                healthText.text = "HP " + current + " / " + max;
            }
        }

        public void SetAmmo(int current, int magazineSize)
        {
            if (current == lastAmmo && magazineSize == lastMagazineSize)
            {
                return;
            }

            lastAmmo = current;
            lastMagazineSize = magazineSize;
            if (ammoText != null)
            {
                ammoText.text = "AMMO " + current + " / " + magazineSize;
            }
        }

        public void SetWeapon(string weaponName)
        {
            if (weaponName == lastWeapon)
            {
                return;
            }

            lastWeapon = weaponName;
            if (weaponText != null)
            {
                weaponText.text = weaponName;
            }
        }
    }
}
