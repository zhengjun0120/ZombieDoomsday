// @trace DR-68 DR-73 FR-06-01 FR-06-02 FR-06-03 SYS-06 (debug tooling)
namespace ZombieDoomsday.Gameplay.Economy
{
    using UnityEngine;
    using ZombieDoomsday.Config;

    /// <summary>
    /// Debug-only economy config asset. StartingGold is granted to the wallet at the start
    /// of every run (including Ctrl+R restarts) so a tester can skip grinding; the Inspector
    /// panel also offers live set/add of the current gold while playing. Score is never
    /// affected by these debug values (score stays a pure achievement counter).
    /// </summary>
    [CreateAssetMenu(menuName = "ZombieDoomsday/Debug Config", fileName = "DebugConfig")]
    public sealed class DebugConfigAsset : RuntimeConfigAsset
    {
        [Tooltip("Debug gold granted when each run starts (0 = disabled). Applied at Play start and every Ctrl+R restart.")]
        [SerializeField] private int startingGold = 0;

        public int StartingGold => startingGold < 0 ? 0 : startingGold;

        private void OnValidate()
        {
            startingGold = Mathf.Max(0, startingGold);
        }
    }
}
