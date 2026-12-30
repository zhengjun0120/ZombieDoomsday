// @trace DR-100 DR-101 DR-102 FR-07-02 FR-07-04 SYS-07
namespace ZombieDoomsday.Gameplay.Map
{
    using System;
    using ZombieDoomsday.Gameplay.Economy;

    public enum DoorOfferState
    {
        None,
        OpenAvailable,
        OpenInsufficientGold
    }

    /// <summary>
    /// Door business logic (pure C#). Two opening modes share the same open state and opened
    /// callback:
    /// - Paid: opening costs gold through the unified transaction service and never touches score.
    /// - FixedRound (special door): no purchase interaction at all; the door opens automatically
    ///   when the configured round starts (OpenIfDue) and never charges gold.
    /// Already open doors offer nothing, refuse charges and never fire the callback twice.
    /// </summary>
    public sealed class DoorLogic
    {
        private readonly DoorDefinition definition;
        private readonly TransactionService transactions;
        private readonly EconomyWallet wallet;
        private readonly Action onOpened;
        private readonly int openRound;

        public DoorLogic(DoorDefinition definition, TransactionService transactions, EconomyWallet wallet, Action onOpened)
        {
            this.definition = definition;
            this.transactions = transactions;
            this.wallet = wallet;
            this.onOpened = onOpened;
            openRound = definition.OpenRound < 1 ? 1 : definition.OpenRound;
        }

        public DoorDefinition Definition => definition;
        public string DoorId => definition.Id;
        public string Label => definition.Label ?? string.Empty;
        public int Price => definition.Price;
        public DoorOpeningMode OpeningMode => definition.Mode;
        public int OpenRound => openRound;

        /// <summary>True for paid doors (the only kind the player can buy open through interaction).</summary>
        public bool IsPaid => definition.Mode == DoorOpeningMode.Paid;

        public bool IsOpen { get; private set; }

        public DoorOfferState Evaluate()
        {
            if (IsOpen || !IsPaid)
            {
                return DoorOfferState.None;
            }

            return wallet.CanAfford(definition.Price)
                ? DoorOfferState.OpenAvailable
                : DoorOfferState.OpenInsufficientGold;
        }

        public TransactionOutcome TryOpen(string operationId)
        {
            if (!IsPaid)
            {
                return new TransactionOutcome(TransactionResult.RefusedCondition, "fixed_round_door", 0);
            }

            return transactions.TryExecute(operationId, definition.Price, Validate, Commit);
        }

        /// <summary>
        /// Opens a FixedRound door when <paramref name="roundNumber"/> reaches its configured
        /// round (or is already past it if a transition was skipped). Paid doors ignore round
        /// transitions. Returns true only on the closed -> open transition, which is when the
        /// opened callback fires.
        /// </summary>
        public bool OpenIfDue(int roundNumber)
        {
            if (IsOpen || IsPaid || roundNumber < openRound)
            {
                return false;
            }

            IsOpen = true;
            onOpened?.Invoke();
            return true;
        }

        private string Validate()
        {
            return IsOpen ? "already_open" : null;
        }

        private void Commit()
        {
            IsOpen = true;
            onOpened?.Invoke();
        }
    }
}
