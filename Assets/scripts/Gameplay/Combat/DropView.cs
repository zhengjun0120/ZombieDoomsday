// @trace DR-171 DR-172 DR-173 FR-12-01 FR-12-02 SYS-12 SYS-14
namespace ZombieDoomsday.Gameplay.Combat
{
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Drops;
    using ZombieDoomsday.Gameplay.Interaction;

    /// <summary>
    /// Pooled world drop (no collider, never blocks movement or bullets). Director owns
    /// lifetime and pickup logic; this view only shows the right sprite/placeholder.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DropView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite doubleDamageSprite;
        [SerializeField] private Sprite infiniteAmmoSprite;
        [SerializeField] private Sprite ammoRefillSprite;
        [SerializeField] private Color doubleDamageColor = new Color(1f, 0.45f, 0.2f, 1f);
        [SerializeField] private Color infiniteAmmoColor = new Color(0.25f, 0.8f, 0.95f, 1f);
        [SerializeField] private Color ammoRefillColor = new Color(0.85f, 0.95f, 0.35f, 1f);
        [SerializeField] private Vector2 placeholderSize = new Vector2(0.6f, 0.6f);

        private DropKind kind = DropKind.None;
        private bool active;

        public bool IsActive => active;
        public DropKind Kind => kind;
        public Vector2 Position => transform.position;

        public void Activate(DropKind dropKind, Vector2 position)
        {
            kind = dropKind;
            active = true;
            transform.position = new Vector3(position.x, position.y, 0f);
            ApplyVisual();
            gameObject.SetActive(true);
        }

        public void Deactivate()
        {
            active = false;
            kind = DropKind.None;
            gameObject.SetActive(false);
        }

        private void ApplyVisual()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            Sprite sprite = SpriteFor(kind);
            if (sprite != null)
            {
                spriteRenderer.sprite = sprite;
                spriteRenderer.color = Color.white;
                spriteRenderer.transform.localScale = Vector3.one;
            }
            else
            {
                spriteRenderer.sprite = RuntimePlaceholderSprite.GetSquare();
                spriteRenderer.color = ColorFor(kind);
                spriteRenderer.transform.localScale = new Vector3(placeholderSize.x, placeholderSize.y, 1f);
            }
        }

        private Sprite SpriteFor(DropKind dropKind)
        {
            switch (dropKind)
            {
                case DropKind.DoubleDamage:
                    return doubleDamageSprite;
                case DropKind.InfiniteAmmo:
                    return infiniteAmmoSprite;
                case DropKind.AmmoRefill:
                    return ammoRefillSprite;
                default:
                    return null;
            }
        }

        private Color ColorFor(DropKind dropKind)
        {
            switch (dropKind)
            {
                case DropKind.DoubleDamage:
                    return doubleDamageColor;
                case DropKind.InfiniteAmmo:
                    return infiniteAmmoColor;
                default:
                    return ammoRefillColor;
            }
        }
    }
}
