// @trace DR-22 DR-25
namespace ZombieDoomsday.Session
{
    using ZombieDoomsday.Config;
    using UnityEngine;

    [CreateAssetMenu(menuName = "ZombieDoomsday/Session Config", fileName = "SessionConfig")]
    public sealed class SessionConfigAsset : RuntimeConfigAsset
    {
        [SerializeField] private bool allowPauseDuringReady = false;
        [SerializeField] private bool logPhaseTransitions = true;

        public bool AllowPauseDuringReady => allowPauseDuringReady;
        public bool LogPhaseTransitions => logPhaseTransitions;
    }
}
