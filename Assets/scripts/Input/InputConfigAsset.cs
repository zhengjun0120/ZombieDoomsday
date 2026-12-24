// @trace DR-25
namespace ZombieDoomsday.Input
{
    using ZombieDoomsday.Config;
    using UnityEngine;

    [CreateAssetMenu(menuName = "ZombieDoomsday/Input Config", fileName = "InputConfig")]
    public sealed class InputConfigAsset : RuntimeConfigAsset
    {
        [SerializeField] private KeyCode moveUp = KeyCode.W;
        [SerializeField] private KeyCode moveDown = KeyCode.S;
        [SerializeField] private KeyCode moveLeft = KeyCode.A;
        [SerializeField] private KeyCode moveRight = KeyCode.D;
        [SerializeField] private KeyCode fireKey = KeyCode.Mouse0;
        [SerializeField] private KeyCode reloadKey = KeyCode.R;
        [SerializeField] private KeyCode interactKey = KeyCode.E;
        [SerializeField] private KeyCode swapKey = KeyCode.Q;
        [SerializeField] private KeyCode pauseKey = KeyCode.Escape;
        [SerializeField] private KeyCode nextRoundKey = KeyCode.Tab;

        public KeyCode MoveUp => moveUp;
        public KeyCode MoveDown => moveDown;
        public KeyCode MoveLeft => moveLeft;
        public KeyCode MoveRight => moveRight;
        public KeyCode FireKey => fireKey;
        public KeyCode ReloadKey => reloadKey;
        public KeyCode InteractKey => interactKey;
        public KeyCode SwapKey => swapKey;
        public KeyCode PauseKey => pauseKey;
        public KeyCode NextRoundKey => nextRoundKey;
    }
}
