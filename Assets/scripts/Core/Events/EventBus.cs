// @trace DR-18 DR-19 DR-20 DR-21
namespace ZombieDoomsday.Core.Events
{
    using System;
    using System.Collections.Generic;

    public sealed class EventBus : IEventBus, IEventBusRemoval
    {
        private sealed class Channel
        {
            public readonly List<Delegate> Handlers = new List<Delegate>();
            public readonly List<Delegate> PendingAdd = new List<Delegate>();
            public readonly List<Delegate> PendingRemove = new List<Delegate>();
            public bool Publishing;

            public int Count
            {
                get
                {
                    int count = Handlers.Count;
                    if (Publishing)
                    {
                        count += PendingAdd.Count - PendingRemove.Count;
                    }

                    return count;
                }
            }
        }

        private readonly Dictionary<Type, Channel> channels = new Dictionary<Type, Channel>();
        private bool disposed;

        public int TotalSubscriptionCount
        {
            get
            {
                int total = 0;
                foreach (var channel in channels.Values)
                {
                    total += channel.Count;
                }

                return total;
            }
        }

        public EventSubscription Subscribe<TEvent>(Action<TEvent> handler)
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            if (disposed)
            {
                Diagnostics.GameLog.Warning(Diagnostics.GameLog.Event, "subscribe rejected: bus already disposed");
                return new EventSubscription(null, null, null);
            }

            var channel = GetOrCreateChannel(typeof(TEvent));
            if (channel.Publishing)
            {
                channel.PendingAdd.Add(handler);
            }
            else
            {
                channel.Handlers.Add(handler);
            }

            return new EventSubscription(this, typeof(TEvent), handler);
        }

        public void Publish<TEvent>(in TEvent evt)
        {
            if (disposed)
            {
                return;
            }

            if (!channels.TryGetValue(typeof(TEvent), out var channel) || channel.Handlers.Count == 0)
            {
                return;
            }

            channel.Publishing = true;
            try
            {
                for (int i = 0; i < channel.Handlers.Count; i++)
                {
                    var handler = channel.Handlers[i];
                    if (channel.PendingRemove.Contains(handler))
                    {
                        continue;
                    }

                    ((Action<TEvent>)handler)(evt);
                }
            }
            finally
            {
                channel.Publishing = false;
                ApplyPending(channel);
            }
        }

        public int GetSubscriptionCount<TEvent>()
        {
            return channels.TryGetValue(typeof(TEvent), out var channel) ? channel.Count : 0;
        }

        void IEventBusRemoval.Remove(Type eventType, Delegate handler)
        {
            if (disposed || !channels.TryGetValue(eventType, out var channel))
            {
                return;
            }

            if (channel.Publishing)
            {
                channel.PendingRemove.Add(handler);
            }
            else
            {
                channel.Handlers.Remove(handler);
            }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            channels.Clear();
            Diagnostics.GameLog.Info(Diagnostics.GameLog.Event, "event bus disposed, all subscriptions released");
        }

        private Channel GetOrCreateChannel(Type eventType)
        {
            if (!channels.TryGetValue(eventType, out var channel))
            {
                channel = new Channel();
                channels[eventType] = channel;
            }

            return channel;
        }

        private static void ApplyPending(Channel channel)
        {
            for (int i = 0; i < channel.PendingRemove.Count; i++)
            {
                channel.Handlers.Remove(channel.PendingRemove[i]);
            }

            channel.PendingRemove.Clear();

            for (int i = 0; i < channel.PendingAdd.Count; i++)
            {
                channel.Handlers.Add(channel.PendingAdd[i]);
            }

            channel.PendingAdd.Clear();
        }
    }
}
