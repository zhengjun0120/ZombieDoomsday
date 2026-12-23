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
    /// Door business logic (pure C#): opening costs gold through the unified transaction
    /// service and never touches score. Already open doors offer nothing and refuse charges.
    /// </summary>
    public sealed class DoorLogic
    {
        private readonly DoorDefinition definition;
        private readonly TransactionService transactions;
        private readonly EconomyWallet wallet;
        private readonly Action onOpened;

        public DoorLogic(DoorDefinition definition, TransactionService transactions, EconomyWallet wallet, Action onOpened)
        {
            this.definition = definition;
            this.transactions = transactions;
            this.wallet = wallet;
            this.onOpened = onOpened;
        }

        public DoorDefinition Definition => definition;
        public string DoorId => definition.Id;
        public string Label => definition.Label ?? string.Empty;
        public int Price => definition.Price;
        public string UnlocksAreaId => definition.UnlocksAreaId;
        public bool IsOpen { get; private set; }

        public DoorOfferState Evaluate()
        {
            if (IsOpen)
            {
                return DoorOfferState.None;
            }

            return wallet.CanAfford(definition.Price)
                ? DoorOfferState.OpenAvailable
                : DoorOfferState.OpenInsufficientGold;
        }

        public TransactionOutcome TryOpen(string operationId)
        {
            return transactions.TryExecute(operationId, definition.Price, Validate, Commit);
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
