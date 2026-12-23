// @trace DR-76 DR-77 DR-78 DR-79 DR-80 FR-06-04 FR-06-05 FR-06-06 SYS-06
namespace ZombieDoomsday.Gameplay.Economy
{
    using System;
    using System.Collections.Generic;

    public enum TransactionResult
    {
        None = 0,
        Success,
        RefusedCondition,
        RefusedInsufficientGold,
        RefusedDuplicate
    }

    /// <summary>Outcome of one spend attempt. Cost is the attempted cost (0 for invalid requests).</summary>
    public readonly struct TransactionOutcome
    {
        public readonly TransactionResult Result;
        public readonly string ReasonId;
        public readonly int Cost;

        public TransactionOutcome(TransactionResult result, string reasonId, int cost)
        {
            Result = result;
            ReasonId = reasonId ?? string.Empty;
            Cost = cost;
        }

        public bool IsSuccess => Result == TransactionResult.Success;
    }

    /// <summary>
    /// Single gate for all gold spending (SYS-06). Order: argument check -> dedupe ->
    /// condition validation -> gold check and spend -> infallible commit -> record operation id.
    /// Any failure leaves gold, score and business state untouched.
    /// </summary>
    public sealed class TransactionService
    {
        private readonly EconomyWallet wallet;
        private readonly HashSet<string> processedOperationIds = new HashSet<string>();

        public TransactionService(EconomyWallet wallet)
        {
            this.wallet = wallet;
        }

        public int ProcessedCount => processedOperationIds.Count;

        public bool WasProcessed(string operationId)
        {
            return !string.IsNullOrEmpty(operationId) && processedOperationIds.Contains(operationId);
        }

        /// <summary>
        /// validate returns null/empty when the business condition allows the purchase,
        /// otherwise a reason id. commit must be infallible (all failure checks happen before it).
        /// </summary>
        public TransactionOutcome TryExecute(string operationId, int cost, Func<string> validate, Action commit)
        {
            if (string.IsNullOrEmpty(operationId) || cost < 0 || validate == null || commit == null)
            {
                return new TransactionOutcome(TransactionResult.RefusedCondition, "invalid_request", 0);
            }

            if (processedOperationIds.Contains(operationId))
            {
                return new TransactionOutcome(TransactionResult.RefusedDuplicate, "duplicate_operation", cost);
            }

            string reason = validate();
            if (!string.IsNullOrEmpty(reason))
            {
                return new TransactionOutcome(TransactionResult.RefusedCondition, reason, cost);
            }

            if (!wallet.TrySpendGold(cost))
            {
                return new TransactionOutcome(TransactionResult.RefusedInsufficientGold, "insufficient_gold", cost);
            }

            commit();
            processedOperationIds.Add(operationId);
            return new TransactionOutcome(TransactionResult.Success, string.Empty, cost);
        }

        public void Reset()
        {
            processedOperationIds.Clear();
        }
    }
}
