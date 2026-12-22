// @trace DR-18 DR-19 DR-21
namespace ZombieDoomsday.Core.Events
{
    using System;

    /// <summary>
    /// Typed event bus. Subscriptions return a disposable token; the whole bus can be
    /// disposed to unregister everything at once. Event payloads must be readonly structs.
    /// </summary>
    public interface IEventBus : IDisposable
    {
        EventSubscription Subscribe<TEvent>(Action<TEvent> handler);
        void Publish<TEvent>(in TEvent evt);
        int GetSubscriptionCount<TEvent>();
        int TotalSubscriptionCount { get; }
    }

    /// <summary>Internal removal contract used by EventSubscription tokens.</summary>
    internal interface IEventBusRemoval
    {
        void Remove(Type eventType, Delegate handler);
    }
}
