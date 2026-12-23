// @trace DR-38 DR-39 DR-66 SYS-02 SYS-14
namespace ZombieDoomsday.Gameplay.Combat
{
    using UnityEngine;
    using ZombieDoomsday.Input;

    /// <summary>
    /// Player presentation + physics body. Input is sampled in Tick (Update) into a desired
    /// velocity that FixedUpdate applies to the Rigidbody2D, so motion runs on the fixed
    /// physics step; the aim rotation is written only to the visual child, never to the
    /// interpolated body transform (writing the body transform breaks interpolation and
    /// caused the stutter / release jump). Walls stop the body via its collider.
    /// Rules (health/regen/death) live in PlayerSurvival and are driven by CombatDirector.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerView : MonoBehaviour
    {
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite[] walkSprites;
        [SerializeField] private float walkFrameSeconds = 0.12f;

        private float animTimer;
        private int animFrame;
        private bool visible = true;
        private Vector2 desiredVelocity;
        private Vector2 aimDirection = Vector2.up;

        public Vector2 Position => body != null ? body.position : (Vector2)transform.position;
        public bool IsVisible => visible;
        public Vector2 AimDirection => aimDirection;

        public void ResetAt(Vector2 position)
        {
            animTimer = 0f;
            animFrame = 0;
            desiredVelocity = Vector2.zero;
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
            if (!value)
            {
                desiredVelocity = Vector2.zero;
                if (body != null)
                {
                    body.velocity = Vector2.zero;
                }
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = value;
            }
        }

        /// <summary>Drops pending and active velocity immediately (pause, death, teardown).</summary>
        public void StopMotion()
        {
            desiredVelocity = Vector2.zero;
            if (body != null)
            {
                body.velocity = Vector2.zero;
            }
        }

        /// <summary>
        /// Per-frame input pass: rotates the visual toward the aim point and buffers the
        /// velocity for the next physics step. Never writes the Rigidbody2D transform.
        /// </summary>
        public void Tick(float deltaTime, in InputSnapshot input, Vector2 aimWorld, float moveSpeed, bool alive)
        {
            if (!visible)
            {
                StopMotion();
                return;
            }

            Vector2 pos = Position;
            Vector2 aimDir = aimWorld - pos;
            if (aimDir.sqrMagnitude > 0.0001f)
            {
                aimDir.Normalize();
                aimDirection = aimDir;
                ApplyAimRotation(aimDir);
            }

            if (body == null)
            {
                return;
            }

            if (!alive)
            {
                StopMotion();
                return;
            }

            Vector2 move = input.Move;
            bool moving = move.sqrMagnitude > 0.0001f;
            desiredVelocity = moving ? move * moveSpeed : Vector2.zero;
            UpdateAnimation(deltaTime, moving);
        }

        private void FixedUpdate()
        {
            if (body == null)
            {
                return;
            }

            body.velocity = visible ? desiredVelocity : Vector2.zero;
        }

        private void ApplyAimRotation(Vector2 dir)
        {
            var rotation = Quaternion.FromToRotation(Vector3.up, new Vector3(dir.x, dir.y, 0f));
            if (visualRoot != null)
            {
                visualRoot.localRotation = rotation;
            }
            else
            {
                // Legacy scene without a visual child: keep the old behaviour.
                transform.rotation = rotation;
            }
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
