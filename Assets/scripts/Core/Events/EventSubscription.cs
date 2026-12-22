// @trace DR-18 DR-19
namespace ZombieDoomsday.Core.Events
{
    using System;

    /// <summary>
    /// Subscription token. Dispose to unsubscribe. Tokens from a disposed bus are inert.
    /// </summary>
    public sealed class EventSubscription : IDisposable
    {
        private IEventBusRemoval owner;
        private Type eventType;
        private Delegate handler;

        internal EventSubscription(IEventBusRemoval owner, Type eventType, Delegate handler)
        {
            this.owner = owner;
            this.eventType = eventType;
            this.handler = handler;
        }

        public void Dispose()
        {
            if (owner == null || handler == null)
            {
                return;
            }

            owner.Remove(eventType, handler);
            owner = null;
            eventType = null;
            handler = null;
        }
    }
}
