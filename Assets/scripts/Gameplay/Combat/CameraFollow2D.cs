// @trace DR-27 SYS-14
namespace ZombieDoomsday.Gameplay.Combat
{
    using UnityEngine;

    /// <summary>
    /// Orthographic 2D camera follow + zoom. Follows the player position published by
    /// CombatDirector (or an explicit target transform when assigned) with optional smooth
    /// damping, and exposes orthographic-size zoom that can be changed by the mouse wheel,
    /// from code (settings panel) or via the inspector fields. Purely presentational: it
    /// reads gameplay state and never writes to it; the Rigidbody/player is untouched.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CameraFollow2D : MonoBehaviour
    {
        [Tooltip("Optional explicit follow target. Leave empty to follow the player through CombatDirector.")]
        [SerializeField] private Transform target;
        [Tooltip("Smooth-damp time in seconds; 0 snaps the camera to the player every frame.")]
        [SerializeField] private float smoothTime = 0.12f;
        [Tooltip("Offset added to the followed position, e.g. (0, 1) looks slightly ahead.")]
        [SerializeField] private Vector2 offset = Vector2.zero;
        [Tooltip("Initial / reset orthographic size (smaller = zoomed in).")]
        [SerializeField] private float defaultOrthographicSize = 9f;
        [SerializeField] private float minOrthographicSize = 5f;
        [SerializeField] private float maxOrthographicSize = 16f;
        [Tooltip("Orthographic size change per mouse wheel notch.")]
        [SerializeField] private float mouseWheelZoomStep = 0.8f;
        [SerializeField] private bool mouseWheelZoom = true;

        private Camera cam;
        private Vector2 velocity;
        private Vector2 basePosition;
        private bool hasPosition;
        private float shakeRemaining;
        private float shakeDuration;
        private float shakeAmplitude;
        private float shakeElapsed;

        public float CurrentZoom => cam != null ? cam.orthographicSize : defaultOrthographicSize;
        public float DefaultZoom => defaultOrthographicSize;
        public float MinZoom => minOrthographicSize;
        public float MaxZoom => maxOrthographicSize;
        public Vector2 Offset
        {
            get { return offset; }
            set { offset = value; }
        }

        public bool FollowEnabled { get; set; } = true;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            if (cam != null)
            {
                cam.orthographic = true;
                SetZoom(defaultOrthographicSize);
            }
        }

        private void OnEnable()
        {
            hasPosition = false;
            velocity = Vector2.zero;
            shakeRemaining = 0f;
            shakeAmplitude = 0f;
            shakeElapsed = 0f;
        }

        /// <summary>
        /// UI feedback entry (score/gold gain): adds a short decaying positional shake on top
        /// of the followed camera position. Unscaled time; stronger of overlapping requests wins.
        /// </summary>
        public void Shake(float amplitude = 0.12f, float duration = 0.18f)
        {
            if (amplitude <= 0f || duration <= 0f)
            {
                return;
            }

            if (shakeRemaining <= 0f || amplitude >= shakeAmplitude)
            {
                shakeAmplitude = amplitude;
                shakeDuration = duration;
                shakeElapsed = 0f;
                shakeRemaining = duration;
            }
        }

        public void SetTarget(Transform value)
        {
            target = value;
            hasPosition = false;
        }

        /// <summary>Sets the orthographic size (clamped to [MinZoom, MaxZoom]).</summary>
        public void SetZoom(float orthographicSize)
        {
            if (cam == null)
            {
                cam = GetComponent<Camera>();
            }

            float clamped = Mathf.Clamp(orthographicSize, minOrthographicSize, maxOrthographicSize);
            defaultOrthographicSize = Mathf.Clamp(defaultOrthographicSize, minOrthographicSize, maxOrthographicSize);
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = clamped;
            }
        }

        public void ResetZoom()
        {
            SetZoom(defaultOrthographicSize);
        }

        /// <summary>Instantly centres on the focus point (used once when following starts).</summary>
        public void SnapToFocus()
        {
            Vector2 focus;
            if (TryGetFocus(out focus))
            {
                Vector2 desired = focus + offset;
                basePosition = desired;
                transform.position = new Vector3(desired.x, desired.y, transform.position.z);
                velocity = Vector2.zero;
                hasPosition = true;
            }
        }

        private bool TryGetFocus(out Vector2 focus)
        {
            if (target != null)
            {
                Vector3 p = target.position;
                focus = new Vector2(p.x, p.y);
                return true;
            }

            CombatDirector director = CombatDirector.Instance;
            if (director != null && director.IsRunActive)
            {
                focus = director.PlayerPosition;
                return true;
            }

            focus = Vector2.zero;
            return false;
        }

        private void LateUpdate()
        {
            if (cam == null)
            {
                return;
            }

            if (mouseWheelZoom)
            {
                float wheel = Input.mouseScrollDelta.y;
                if (Mathf.Abs(wheel) > 0.0001f)
                {
                    // Wheel up (positive) zooms in -> smaller orthographic size.
                    SetZoom(cam.orthographicSize - wheel * mouseWheelZoomStep);
                }
            }

            if (!FollowEnabled)
            {
                return;
            }

            Vector2 focus;
            if (!TryGetFocus(out focus))
            {
                return;
            }

            Vector2 desired = focus + offset;
            Vector2 current = hasPosition ? basePosition : (Vector2)transform.position;
            Vector2 next;
            if (!hasPosition || smoothTime <= 0.0001f)
            {
                next = desired;
                velocity = Vector2.zero;
                hasPosition = true;
            }
            else
            {
                float dt = Time.unscaledDeltaTime;
                next = dt > 0f
                    ? Vector2.SmoothDamp(current, desired, ref velocity, smoothTime, Mathf.Infinity, dt)
                    : current;
            }

            basePosition = next;
            Vector2 shakeOffset = Vector2.zero;
            if (shakeRemaining > 0f)
            {
                float shakeDt = Time.unscaledDeltaTime;
                shakeElapsed += shakeDt;
                shakeRemaining -= shakeDt;
                float t = shakeDuration > 0f ? Mathf.Clamp01(shakeElapsed / shakeDuration) : 1f;
                float decay = 1f - t;
                shakeOffset = new Vector2(Mathf.Sin(shakeElapsed * 82f), Mathf.Cos(shakeElapsed * 97f)) * (shakeAmplitude * decay);
                if (shakeRemaining <= 0f)
                {
                    shakeRemaining = 0f;
                    shakeAmplitude = 0f;
                    shakeElapsed = 0f;
                }
            }

            Vector2 shown = basePosition + shakeOffset;
            transform.position = new Vector3(shown.x, shown.y, transform.position.z);
        }
    }
}
