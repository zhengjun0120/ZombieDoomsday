// @trace DR-15
namespace ZombieDoomsday.Input
{
    using UnityEngine;
    using ZombieDoomsday.Session;

    /// <summary>
    /// Pure phase gating: outside Running everything is zeroed except the pause key.
    /// Separated from LegacyInputSource so gating is unit-testable without engine input.
    /// </summary>
    public static class InputSnapshotGate
    {
        public static InputSnapshot Apply(in InputSnapshot raw, SessionPhase phase)
        {
            if (phase == SessionPhase.Running)
            {
                return raw;
            }

            return new InputSnapshot(
                Vector2.zero,
                raw.AimWorld,
                false,
                false,
                false,
                false,
                false,
                false,
                raw.PausePressed,
                false);
        }
    }
}
