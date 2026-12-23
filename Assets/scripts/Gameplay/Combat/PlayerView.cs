// @trace DR-38 DR-39 DR-66 SYS-02 SYS-14
namespace ZombieDoomsday.Gameplay.Combat
{
    using UnityEngine;
    using ZombieDoomsday.Input;

    /// <summary>
    /// Player presentation + physics body: moves with Rigidbody2D velocity (walls stop it),
    /// rotates transform.up toward the aim point and plays placeholder frame animation.
    /// Rules (health/regen/death) live in PlayerSurvival and are driven by CombatDirector.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerView : MonoBehaviour
    {
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite[] walkSprites;
        [SerializeField] private float walkFrameSeconds = 0.12f;

        private float animTimer;
        private int animFrame;
        private bool visible = true;

        public Vector2 Position => body != null ? body.position : (Vector2)transform.position;
        public bool IsVisible => visible;

        public void ResetAt(Vector2 position)
        {
            animTimer = 0f;
            animFrame = 0;
            if (body != null)
            {
                body.position = position;
                body.velocity = Vector2.zero;
            }

            transform.position = new Vector3(position.x, position.y, 0f);
            if (spriteRenderer != null && idleSprite != null)
            {
                spriteRenderer.sprite = idleSprite;
            }

            SetVisible(true);
        }

        public void SetVisible(bool value)
        {
            visible = value;
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = value;
            }

            if (!value && body != null)
            {
                body.velocity = Vector2.zero;
            }
        }

        public void Tick(float deltaTime, in InputSnapshot input, Vector2 aimWorld, float moveSpeed, bool alive)
        {
            if (!visible)
            {
                return;
            }

            Vector2 pos = Position;
            Vector2 aimDir = aimWorld - pos;
            if (aimDir.sqrMagnitude > 0.0001f)
            {
                aimDir.Normalize();
                transform.up = new Vector3(aimDir.x, aimDir.y, 0f);
            }

            if (body == null)
            {
                return;
            }

            if (!alive)
            {
                body.velocity = Vector2.zero;
                return;
            }

            Vector2 move = input.Move;
            bool moving = move.sqrMagnitude > 0.0001f;
            body.velocity = moving ? move * moveSpeed : Vector2.zero;
            UpdateAnimation(deltaTime, moving);
        }

        private void UpdateAnimation(float deltaTime, bool moving)
        {
            if (spriteRenderer == null)
            {
                return;
            }

            if (!moving || walkSprites == null || walkSprites.Length == 0)
            {
                if (idleSprite != null)
                {
                    spriteRenderer.sprite = idleSprite;
                }

                animFrame = 0;
                animTimer = 0f;
                return;
            }

            animTimer += deltaTime;
            if (animTimer >= walkFrameSeconds)
            {
                animTimer -= walkFrameSeconds;
                animFrame = (animFrame + 1) % walkSprites.Length;
            }

            spriteRenderer.sprite = walkSprites[animFrame % walkSprites.Length];
        }
    }
}
