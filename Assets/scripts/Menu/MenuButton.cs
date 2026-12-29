namespace ZombieDoomsday.Menu
{
    using UnityEngine.EventSystems;
    using UnityEngine.UI;

    // The mouse and keyboard share one cursor. Moving off a row keeps it selected.
    public sealed class MenuButton : Button
    {
        public override void OnPointerEnter(PointerEventData eventData)
        {
            if (IsInteractable())
            {
                Select();
            }
        }
    }
}
