namespace ZombieDoomsday.Menu
{
    using UnityEngine;
    using UnityEngine.EventSystems;
    using UnityEngine.UI;

    // The mouse and keyboard share one cursor. Moving off a row keeps it selected.
    public sealed class MenuButton : Button
    {
        private static AudioSource click;

        protected override void Awake()
        {
            base.Awake();
            onClick.AddListener(PlayClick);
        }

        private static void PlayClick()
        {
            // The camera stays active when a button hides its page or resumes the game.
            if (click == null)
            {
                Camera camera = Camera.main;
                if (camera == null) return;
                click = camera.gameObject.AddComponent<AudioSource>();
                click.playOnAwake = false;
                click.clip = Resources.Load<AudioClip>("GameplaySfx/Click");
            }
            if (click.clip != null) click.Play();
        }

        public override void OnPointerEnter(PointerEventData eventData)
        {
            if (IsInteractable())
            {
                Select();
            }
        }
    }
}
