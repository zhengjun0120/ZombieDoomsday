// @trace DR-100 DR-101 DR-102 FR-07-02 FR-07-04 SYS-07
namespace ZombieDoomsday.Gameplay.Map
{
    using System;

    /// <summary>
    /// Door business logic (pure C#): a door opens automatically when its configured round
    /// starts - no gold is charged and there is no purchase interaction. The opening round
    /// can be refreshed from the door panel while playing and is re-read at the start of
    /// every round; an already open door stays open and never fires the callback twice.
    /// </summary>
    public sealed class DoorLogic
    {
        private readonly DoorDefinition definition;
        private readonly Action onOpened;
        private int openRound;

        public DoorLogic(DoorDefinition definition, Action onOpened)
        {
            this.definition = definition;
            openRound = definition.OpenRound < 1 ? 1 : definition.OpenRound;
            this.onOpened = onOpened;
        }

        public DoorDefinition Definition => definition;
        public string DoorId => definition.Id;
        public string Label => definition.Label ?? string.Empty;
        public int OpenRound => openRound;
        public bool IsOpen { get; private set; }

        /// <summary>Updates the configured opening round (door panel edits); values below 1 clamp to round 1.</summary>
        public void SetOpenRound(int roundNumber)
        {
            openRound = roundNumber < 1 ? 1 : roundNumber;
        }

        /// <summary>
        /// Opens the door when <paramref name="roundNumber"/> reaches the configured round
        /// (or any later round if earlier transitions were skipped). Returns true only on the
        /// closed -> open transition, which is when the opened callback fires.
        /// </summary>
        public bool OpenIfDue(int roundNumber)
        {
            if (IsOpen || roundNumber < openRound)
            {
                return false;
            }

            IsOpen = true;
            onOpened?.Invoke();
            return true;
        }
    }
}
