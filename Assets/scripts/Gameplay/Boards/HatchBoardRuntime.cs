// @trace DR-106 DR-109 DR-110 DR-111 DR-112 DR-113 FR-14-01 FR-14-02 FR-14-03 FR-14-04 FR-14-05 FR-14-06 FR-14-07 SYS-05
namespace ZombieDoomsday.Gameplay.Boards
{
    using System;
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.Map;

    /// <summary>
    /// Independent board state of one spawn hatch (pure C#). Every tearing zombie calls
    /// AddTear separately so multiple zombies accelerate tearing naturally. Repair progress
    /// is driven by the holding player; each completed plank increases boards by one and
    /// grants one score+gold reward through the shared RewardService with a unique key.
    /// </summary>
    public sealed class HatchBoardRuntime
    {
        private readonly HatchDefinition definition;
        private readonly RewardService rewards;
        private readonly Action<int, int> onBoardsChanged;
        private float tearProgress;
        private float repairProgress;
        private int repairSequence;

        public HatchBoardRuntime(HatchDefinition definition, RewardService rewards, Action<int, int> onBoardsChanged)
        {
            this.definition = definition;
            this.rewards = rewards;
            this.onBoardsChanged = onBoardsChanged;
            MaxBoards = definition.MaxBoards < 0 ? 0 : definition.MaxBoards;
            Boards = MaxBoards;
            tearProgress = 0f;
            repairProgress = 0f;
            repairSequence = 0;
        }

        public HatchDefinition Definition => definition;
        public string HatchId => definition.Id;
        public int MaxBoards { get; }
        public int Boards { get; private set; }
        public bool IsOpen => Boards <= 0;
        public bool IsFull => Boards >= MaxBoards;

        /// <summary>0..1 progress towards the next repaired plank (for prompt display).</summary>
        public float RepairProgress01
        {
            get
            {
                if (definition.RepairSecondsPerPlank <= 0f)
                {
                    return 0f;
                }

                float value = repairProgress / definition.RepairSecondsPerPlank;
                return value < 0f ? 0f : (value > 1f ? 1f : value);
            }
        }

        /// <summary>
        /// One tearing zombie advances tearing by deltaTime using the hatch-level fallback
        /// tear time (legacy callers/tests). Returns true when a plank fell off.
        /// </summary>
        public bool AddTear(float deltaTime)
        {
            return AddTear(deltaTime, definition.TearSecondsPerPlank);
        }

        /// <summary>
        /// One tearing zombie advances tearing by deltaTime using its own configured
        /// seconds-per-plank (ZombieConfigAsset.Tear Plank). Progress is accumulated as a
        /// fraction of one plank, so zombies with different tear times stack correctly and
        /// several zombies still accelerate tearing naturally. Returns true when a plank fell.
        /// </summary>
        public bool AddTear(float deltaTime, float secondsPerPlank)
        {
            if (deltaTime <= 0f || Boards <= 0 || secondsPerPlank <= 0f)
            {
                return false;
            }

            tearProgress += deltaTime / secondsPerPlank;
            if (tearProgress < 1f)
            {
                return false;
            }

            tearProgress = 0f;
            Boards--;
            onBoardsChanged?.Invoke(Boards, MaxBoards);
            return true;
        }

        /// <summary>The holding player advances repair by deltaTime. Returns true when a plank completed.</summary>
        public bool RepairTick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return false;
            }

            if (IsFull)
            {
                repairProgress = 0f;
                return false;
            }

            if (definition.RepairSecondsPerPlank <= 0f)
            {
                repairProgress = 0f;
                return CompleteRepair();
            }

            repairProgress += deltaTime;
            if (repairProgress < definition.RepairSecondsPerPlank)
            {
                return false;
            }

            repairProgress = 0f;
            return CompleteRepair();
        }

        /// <summary>Interrupts repair (movement, key release, damage, pause, leaving range).</summary>
        public void CancelRepair()
        {
            repairProgress = 0f;
        }

        /// <summary>New session: boards back to max, progress cleared, reward sequence restarted.</summary>
        public void Reset()
        {
            Boards = MaxBoards;
            tearProgress = 0f;
            repairProgress = 0f;
            repairSequence = 0;
            onBoardsChanged?.Invoke(Boards, MaxBoards);
        }

        private bool CompleteRepair()
        {
            if (IsFull)
            {
                return false;
            }

            Boards++;
            repairSequence++;
            if (rewards != null)
            {
                rewards.TryGrant("board:" + definition.Id + ":" + repairSequence, definition.RepairScore);
            }

            onBoardsChanged?.Invoke(Boards, MaxBoards);
            return true;
        }
    }
}
