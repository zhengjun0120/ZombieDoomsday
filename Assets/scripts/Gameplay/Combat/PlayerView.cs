// @trace DR-38 DR-39 DR-66 SYS-02 SYS-14
namespace ZombieDoomsday.Gameplay.Combat
{
    using UnityEngine;
    using ZombieDoomsday.Input;

    /// <summary>
    /// Player presentation + physics body. Input is sampled in Tick (Update) into a desired
    /// velocity that FixedUpdate applies to the Rigidbody2D, so motion runs on the fixed
    /// physics step; facing/animation never touches the interpolated body transform.
    /// The preferred art path uses directional sheets: legs follow movement, torso follows
    /// aim and the weapon is a separate rotating layer. Legacy single-sheet data still works
    /// through the old visual-root rotation path.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerView : MonoBehaviour
    {
        private const int DirectionCount = CharacterVisualMath.UniqueDirectionCount;
        private const int WalkFramesPerDirection = 6;
        private const float WeaponDepthThreshold = 0.35f;

        [SerializeField] private Rigidbody2D body;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite[] walkSprites;
        [SerializeField] private float walkFrameSeconds = 0.12f;

        [Header("Directional character layers")]
        [SerializeField] private SpriteRenderer legsRenderer;
        [SerializeField] private SpriteRenderer weaponRenderer;
        [SerializeField] private Sprite[] legWalkSprites;
        [SerializeField] private Sprite[] torsoWalkSprites;
        [SerializeField] private Sprite weaponPistol;
        [SerializeField] private Sprite weaponRifle;
        [SerializeField] private Sprite weaponRifleFront;
        [SerializeField] private Sprite weaponShotgun;

        private float animTimer;
        private int animFrame;
        private bool visible = true;
        private Vector2 desiredVelocity;
        private Vector2 aimDirection = Vector2.up;
        private float recoil;
        private string currentWeaponId = string.Empty;

        private bool DirectionalReady =>
            legsRenderer != null
            && spriteRenderer != null
            && legWalkSprites != null
            && torsoWalkSprites != null
            && legWalkSprites.Length >= DirectionCount * WalkFramesPerDirection
            && torsoWalkSprites.Length >= DirectionCount * WalkFramesPerDirection;

        public Vector2 Position => body != null ? body.position : (Vector2)transform.position;
        public bool IsVisible => visible;
        public Vector2 AimDirection => aimDirection;

        public void Kick(string weaponId)
        {
            recoil = weaponId == "weapon.shotgun" ? 0.24f : weaponId == "weapon.rifle" ? 0.125f : 0.16f;
            PositionWeapon();
        }

        private void PositionWeapon()
        {
            if (weaponRenderer == null) return;
            weaponRenderer.transform.localPosition = (Vector3)(aimDirection * -recoil);
        }

        public void ResetAt(Vector2 position)
        {
            recoil = 0;
            PositionWeapon();
            animTimer = 0f;
            animFrame = 0;
            desiredVelocity = Vector2.zero;
            if (body != null)
            {
                body.position = position;
                body.velocity = Vector2.zero;
            }

            transform.position = new Vector3(position.x, position.y, 0f);
            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.identity;
            }

            if (DirectionalReady)
            {
                SetDirectionalFrame(Vector2.zero, false);
            }
            else if (spriteRenderer != null && idleSprite != null)
            {
                spriteRenderer.sprite = idleSprite;
            }

            SetVisible(true);
        }

        /// <summary>Selects the weapon overlay by the weapon config id (weapon.pistol etc.).</summary>
        public void SetWeaponVisual(string weaponId)
        {
            if (weaponRenderer == null)
            {
                return;
            }

            string id = weaponId ?? string.Empty;
            if (id == currentWeaponId && weaponRenderer.sprite != null)
            {
                return;
            }

            currentWeaponId = id;
            RefreshWeaponSprite();
        }

        private void RefreshWeaponSprite()
        {
            Sprite sprite = weaponPistol;
            if (currentWeaponId == "weapon.rifle")
            {
                // Foreshorten the stock toward the camera so it clears the face.
                sprite = aimDirection.y < -WeaponDepthThreshold && weaponRifleFront != null ? weaponRifleFront : weaponRifle;
            }
            else if (currentWeaponId == "weapon.shotgun")
            {
                sprite = weaponShotgun;
            }

            if (sprite == null)
            {
                sprite = weaponPistol;
            }

            weaponRenderer.sprite = sprite;
            weaponRenderer.enabled = visible && sprite != null;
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

            if (legsRenderer != null)
            {
                legsRenderer.enabled = value;
            }

            if (weaponRenderer != null)
            {
                weaponRenderer.enabled = value && weaponRenderer.sprite != null;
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
        /// Per-frame input pass: updates direction/weapon orientation and buffers the
        /// velocity for the next physics step. Never writes the Rigidbody2D transform.
        /// </summary>
        public void Tick(float deltaTime, in InputSnapshot input, Vector2 aimWorld, float moveSpeed, bool alive)
        {
            if (!visible)
            {
                StopMotion();
                return;
            }

            recoil = Mathf.MoveTowards(recoil, 0f, deltaTime * 1.8f);
            Vector2 pos = Position;
            Vector2 aimDir = aimWorld - pos;
            if (aimDir.sqrMagnitude > 0.0001f)
            {
                aimDir.Normalize();
                bool wasFacingFront = aimDirection.y < -WeaponDepthThreshold;
                aimDirection = aimDir;
                if (weaponRenderer != null && wasFacingFront != (aimDir.y < -WeaponDepthThreshold))
                    RefreshWeaponSprite();
                ApplyAimRotation(aimDir);
            }
            PositionWeapon();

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
            if (moving && move.sqrMagnitude > 1f)
            {
                move.Normalize();
            }

            desiredVelocity = moving ? move * moveSpeed : Vector2.zero;
            if (DirectionalReady)
            {
                UpdateDirectionalAnimation(deltaTime, moving, move);
            }
            else
            {
                UpdateAnimation(deltaTime, moving);
            }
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
            if (DirectionalReady)
            {
                // The body is hand-drawn per compass direction; never rotate the whole
                // character. Only the separate gun layer follows the aim continuously.
                if (visualRoot != null)
                {
                    visualRoot.localRotation = Quaternion.identity;
                }

                if (weaponRenderer != null)
                {
                    // Keep the sight above the receiver when aiming left.
                    weaponRenderer.flipX = dir.x < 0f;
                    weaponRenderer.transform.localRotation =
                        Quaternion.Euler(0f, 0f, Mathf.Atan2(-dir.x, dir.y) * Mathf.Rad2Deg);
                    // When facing away the gun is held in front of the body; drawing it
                    // behind the torso avoids covering the head. Otherwise keep it on top.
                    weaponRenderer.sortingOrder = dir.y > WeaponDepthThreshold ? 9 : 11;
                }

                return;
            }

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

        private void UpdateDirectionalAnimation(float deltaTime, bool moving, Vector2 move)
        {
            if (moving)
            {
                animTimer += deltaTime;
                while (animTimer >= walkFrameSeconds)
                {
                    animTimer -= walkFrameSeconds;
                    animFrame = (animFrame + 1) % WalkFramesPerDirection;
                }
            }
            else
            {
                animTimer = 0f;
                animFrame = 0;
            }

            SetDirectionalFrame(move, moving);
        }

        private void SetDirectionalFrame(Vector2 move, bool moving)
        {
            if (!DirectionalReady)
            {
                return;
            }

            int torsoDir = CharacterVisualMath.UniqueDirection(aimDirection, out bool torsoFlip);
            Vector2 legDir = moving ? move : aimDirection;
            int legDirIndex = CharacterVisualMath.UniqueDirection(legDir, out bool legFlip);
            int torsoIndex = torsoDir * WalkFramesPerDirection + animFrame;
            int legIndex = legDirIndex * WalkFramesPerDirection + animFrame;

            if (torsoIndex < torsoWalkSprites.Length)
            {
                spriteRenderer.sprite = torsoWalkSprites[torsoIndex];
                spriteRenderer.flipX = torsoFlip;
            }

            if (legIndex < legWalkSprites.Length)
            {
                legsRenderer.sprite = legWalkSprites[legIndex];
                legsRenderer.flipX = legFlip;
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
            while (animTimer >= walkFrameSeconds)
            {
                animTimer -= walkFrameSeconds;
                animFrame = (animFrame + 1) % walkSprites.Length;
            }

            spriteRenderer.sprite = walkSprites[animFrame % walkSprites.Length];
        }
    }
}
