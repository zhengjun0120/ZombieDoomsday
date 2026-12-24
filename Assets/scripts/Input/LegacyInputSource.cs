// @trace DR-14 DR-15 DR-17
namespace ZombieDoomsday.Input
{
    using System;
    using UnityEngine;
    using ZombieDoomsday.Session;

    /// <summary>
    /// Legacy Input Manager wrapper. The composition root sets the phase gate each frame;
    /// outside Running the sample is zeroed except for the pause key. Edge detection is
    /// tracked on RAW key state so press/release edges are never missed across pauses.
    /// </summary>
    public sealed class LegacyInputSource : IInputSource
    {
        private readonly InputConfigAsset config;
        private readonly Camera camera;
        private readonly Func<bool> pointerOverUi;

        private SessionPhase phase = SessionPhase.Ready;
        private bool prevFire;
        private bool prevReload;
        private bool prevInteract;
        private bool prevSwap;
        private bool prevPause;
        private bool prevNextRound;

        public LegacyInputSource(InputConfigAsset config, Camera camera, Func<bool> pointerOverUi)
        {
            this.config = config;
            this.camera = camera;
            this.pointerOverUi = pointerOverUi;
        }

        public void SetPhaseGate(SessionPhase value)
        {
            phase = value;
        }

        public InputSnapshot Sample()
        {
            if (config == null)
            {
                return InputSnapshotGate.Apply(InputSnapshot.Empty, phase);
            }

            bool fire = Input.GetKey(config.FireKey) && !SafePointerOverUi();
            bool reload = Input.GetKey(config.ReloadKey);
            bool interact = Input.GetKey(config.InteractKey);
            bool swap = Input.GetKey(config.SwapKey);
            bool pause = Input.GetKey(config.PauseKey);
            bool nextRound = Input.GetKey(config.NextRoundKey);

            float horizontal = (Input.GetKey(config.MoveRight) ? 1f : 0f) - (Input.GetKey(config.MoveLeft) ? 1f : 0f);
            float vertical = (Input.GetKey(config.MoveUp) ? 1f : 0f) - (Input.GetKey(config.MoveDown) ? 1f : 0f);
            var move = Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);

            var aim = camera != null ? (Vector3)camera.ScreenToWorldPoint(Input.mousePosition) : Vector3.zero;

            var raw = new InputSnapshot(
                move,
                aim,
                fire,
                fire && !prevFire,
                reload && !prevReload,
                interact && !prevInteract,
                interact,
                swap && !prevSwap,
                pause && !prevPause,
                nextRound && !prevNextRound);

            prevFire = fire;
            prevReload = reload;
            prevInteract = interact;
            prevSwap = swap;
            prevPause = pause;
            prevNextRound = nextRound;

            return InputSnapshotGate.Apply(raw, phase);
        }

        private bool SafePointerOverUi()
        {
            return pointerOverUi != null && pointerOverUi();
        }
    }
}
