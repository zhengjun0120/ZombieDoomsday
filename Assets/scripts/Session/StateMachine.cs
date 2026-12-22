// @trace DR-01 DR-08 SYS-01
namespace ZombieDoomsday.Session
{
    using System;
    using System.Collections.Generic;
    using ZombieDoomsday.Core.Diagnostics;

    /// <summary>
    /// Generic explicit state machine: transitions are registered up front, illegal
    /// requests are refused and logged. Only one successful transition is allowed per
    /// frame unless bypassed explicitly (used by composite commands like restart).
    /// Pure C# - no scene or engine object references.
    /// </summary>
    public sealed class StateMachine<TState> where TState : struct, Enum
    {
        private readonly HashSet<(TState From, TState To)> transitions = new HashSet<(TState, TState)>();
        private readonly IEqualityComparer<TState> comparer = EqualityComparer<TState>.Default;
        private TState current;
        private bool transitionedThisFrame;

        public StateMachine(TState initial, IEnumerable<(TState From, TState To)> transitions)
        {
            current = initial;
            if (transitions != null)
            {
                foreach (var transition in transitions)
                {
                    this.transitions.Add(transition);
                }
            }
        }

        public TState Current => current;

        /// <summary>Raised after a successful transition with (from, to, reasonTag).</summary>
        public event Action<TState, TState, string> Transitioned;

        /// <summary>Starts a new frame for the same-frame duplicate guard. Call once per frame.</summary>
        public void BeginFrame()
        {
            transitionedThisFrame = false;
        }

        public bool CanTransition(TState to)
        {
            return transitions.Contains((current, to));
        }

        public bool TryTransition(TState to, string reasonTag, bool allowSameFrame = false)
        {
            if (!CanTransition(to))
            {
                GameLog.Warning(GameLog.Session, "illegal transition refused: " + current + " -> " + to + " (" + reasonTag + ")");
                return false;
            }

            if (transitionedThisFrame && !allowSameFrame)
            {
                GameLog.Warning(GameLog.Session, "duplicate transition refused in same frame: " + current + " -> " + to + " (" + reasonTag + ")");
                return false;
            }

            var from = current;
            current = to;
            transitionedThisFrame = true;
            Transitioned?.Invoke(from, to, reasonTag);
            return true;
        }
    }
}
