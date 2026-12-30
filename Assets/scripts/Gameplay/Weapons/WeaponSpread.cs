namespace ZombieDoomsday.Gameplay.Weapons
{
    /// <summary>Movement affects the shooter, so swapping weapons cannot skip recovery.</summary>
    public sealed class WeaponSpread
    {
        public const float RecoverySeconds = 0.45f;
        public float Movement01 { get; private set; }

        public void Tick(float deltaTime, bool moving)
        {
            if (moving)
                Movement01 = 1f;
            else if (deltaTime > 0f)
                Movement01 = System.Math.Max(0f, Movement01 - deltaTime / RecoverySeconds);
        }

        public float HalfAngle(in WeaponDefinition weapon)
        {
            return weapon.StandingSpread + (weapon.MovingSpread - weapon.StandingSpread) * Movement01;
        }
    }
}
