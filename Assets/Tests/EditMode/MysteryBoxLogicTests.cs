// @trace DR-159 DR-160 DR-161 DR-162 DR-163 DR-164 DR-165 DR-167 DR-168 FR-11-01 FR-11-02 FR-11-03 FR-11-04 FR-11-05 FR-11-07 FR-11-08 SYS-11
namespace ZombieDoomsday.EditModeTests
{
    using System.Collections.Generic;
    using NUnit.Framework;
    using ZombieDoomsday.Gameplay.Common;
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.MysteryBox;
    using ZombieDoomsday.Gameplay.Stats;
    using ZombieDoomsday.Gameplay.Weapons;

    public sealed class MysteryBoxLogicTests
    {
        private sealed class FixedRandom : IRandomSource
        {
            private readonly Queue<float> values = new Queue<float>();

            public FixedRandom(params float[] sequence)
            {
                for (int i = 0; i < sequence.Length; i++)
                {
                    values.Enqueue(sequence[i]);
                }
            }

            public float Next01()
            {
                return values.Count > 0 ? values.Dequeue() : 0f;
            }
        }

        private static WeaponDefinition PistolDef()
        {
            return new WeaponDefinition("Pistol", 20f, 0.2f, 1.2f, 12, 60, 20f, 1f, 0.55f, "weapon.pistol");
        }

        private static WeaponDefinition RifleDef()
        {
            return new WeaponDefinition("Rifle", 25f, 0.12f, 1.6f, 24, 120, 24f, 1.2f, 0.6f, "weapon.rifle");
        }

        private static WeaponDefinition ShotgunDef()
        {
            return new WeaponDefinition("Shotgun", 30f, 0.8f, 2f, 6, 30, 16f, 0.6f, 0.5f, "weapon.shotgun");
        }

        private static MysteryBoxDefinition Def(WeaponDefinition[] pool = null)
        {
            return new MysteryBoxDefinition(
                "Mystery Box",
                600,
                2.5f,
                0.35f,
                pool ?? new[] { PistolDef(), RifleDef() },
                new StatModifier(StatId.WeaponDamage, ModifierOp.Multiply, 1.15f));
        }

        private sealed class Fixture
        {
            public readonly EconomyWallet wallet = new EconomyWallet();
            public readonly TransactionService transactions;
            public readonly StatBlock playerStats = new StatBlock();
            public readonly WeaponInventory inventory = new WeaponInventory(2);
            public readonly WeaponStatService stats;
            public readonly WeaponUpgradeRegistry registry = new WeaponUpgradeRegistry();
            public readonly WeaponRuntime pistol;
            public readonly MysteryBoxLogic logic;

            public Fixture(MysteryBoxDefinition definition, params float[] randomSequence)
            {
                transactions = new TransactionService(wallet);
                stats = new WeaponStatService(inventory, playerStats);
                pistol = new WeaponRuntime(PistolDef());
                inventory.Add(pistol);
                stats.AttachWeapon(pistol);
                logic = new MysteryBoxLogic(definition, inventory, registry, stats, transactions, wallet, new FixedRandom(randomSequence));
            }
        }

        [Test]
        public void InsufficientGold_RefusesStart_WithNoSideEffects()
        {
            var f = new Fixture(Def(), 0.5f);
            f.wallet.Grant(599);
            Assert.AreEqual(MysteryBoxOfferState.OpenInsufficientGold, f.logic.Evaluate());

            var outcome = f.logic.TryStart("op-1");
            Assert.AreEqual(TransactionResult.RefusedInsufficientGold, outcome.Result);
            Assert.AreEqual(599, f.wallet.Gold);
            Assert.AreEqual(599, f.wallet.Score, "score untouched");
            Assert.AreEqual(MysteryBoxState.Idle, f.logic.State);
            Assert.AreEqual(1, f.inventory.Count);
        }

        [Test]
        public void Start_ChargesGoldOnly_AndAppliesFixedResultOnCompletion()
        {
            var f = new Fixture(Def(), 0.9f);
            f.wallet.Grant(1000);
            Assert.AreEqual(MysteryBoxOfferState.OpenAvailable, f.logic.Evaluate());

            var outcome = f.logic.TryStart("op-1");
            Assert.IsTrue(outcome.IsSuccess);
            Assert.AreEqual(400, f.wallet.Gold);
            Assert.AreEqual(1000, f.wallet.Score, "purchase never spends score");
            Assert.AreEqual(MysteryBoxState.Spinning, f.logic.State);
            Assert.AreEqual(MysteryBoxOfferState.Busy, f.logic.Evaluate());
            Assert.AreEqual(1, f.inventory.Count, "new weapon is only granted when the spin completes");

            Assert.IsFalse(f.logic.Tick(1f), "not finished yet");
            Assert.AreEqual(1, f.inventory.Count);
            Assert.IsTrue(f.logic.Tick(1.6f), "completion fires exactly once");
            Assert.IsFalse(f.logic.Tick(1f), "no second completion");
            Assert.AreEqual(MysteryBoxState.Idle, f.logic.State);
            Assert.AreEqual(MysteryBoxResultType.NewWeapon, f.logic.LastResult.Type);
            Assert.AreEqual("Rifle", f.logic.LastResult.WeaponName);
            Assert.AreEqual(0, f.logic.LastResult.MysteryStacks);
            Assert.AreEqual(2, f.inventory.Count);
            Assert.AreEqual("Rifle", f.inventory.Current.Definition.DisplayName);
        }

        [Test]
        public void NewWeapon_InheritsGlobalSources()
        {
            var f = new Fixture(Def(), 0.9f);
            f.wallet.Grant(1000);
            f.stats.AddGlobalSource("drink.damage", new[] { new StatModifier(StatId.WeaponDamage, ModifierOp.Multiply, 1.2f) });
            f.logic.TryStart("op-1");
            f.logic.Tick(5f);
            var rifle = f.inventory.Current;
            Assert.AreEqual("Rifle", rifle.Definition.DisplayName);
            Assert.AreEqual(25f * 1.2f, rifle.Damage, 0.0001f, "new weapon inherits drink sources");
        }

        [Test]
        public void OwnedWeapon_IsDownWeighted_ButStillPossible_DuplicateStacksUpgrade()
        {
            // Only pistol owned: weights pistol 0.35 / rifle 1.00 (total 1.35).
            // Roll 0.1 -> 0.135 < 0.35 -> owned pistol (still possible) -> duplicate upgrade.
            var f = new Fixture(Def(), 0.1f);
            f.wallet.Grant(2000);
            Assert.IsTrue(f.logic.TryStart("op-1").IsSuccess);
            f.logic.Tick(5f);
            Assert.AreEqual(MysteryBoxResultType.DuplicateUpgrade, f.logic.LastResult.Type);
            Assert.AreEqual("Pistol", f.logic.LastResult.WeaponName);
            Assert.AreEqual(1, f.logic.LastResult.MysteryStacks);
            Assert.AreEqual(1, f.inventory.Count, "duplicate never adds a weapon");
            Assert.AreEqual("Pistol", f.inventory.Current.Definition.DisplayName);
            Assert.AreEqual(20f * 1.15f, f.pistol.Damage, 0.0001f);

            // Random queue exhausted -> 0f -> first positive weight (pistol) again: second independent stack.
            Assert.IsTrue(f.logic.TryStart("op-2").IsSuccess);
            f.logic.Tick(5f);
            Assert.AreEqual(2, f.logic.LastResult.MysteryStacks);
            Assert.AreEqual(20f * 1.15f * 1.15f, f.pistol.Damage, 0.0001f);
            Assert.IsTrue(f.pistol.Stats.HasSource("upgrade:mystery:1"));
            Assert.IsTrue(f.pistol.Stats.HasSource("upgrade:mystery:2"));

            // Unowned rifle is far likelier: roll 0.5 * 1.35 = 0.675 -> -0.35 -> 0.325 < 1.0 -> rifle.
            var newWeapon = new Fixture(Def(), 0.5f);
            newWeapon.wallet.Grant(1000);
            newWeapon.logic.TryStart("op-1");
            newWeapon.logic.Tick(5f);
            Assert.AreEqual(MysteryBoxResultType.NewWeapon, newWeapon.logic.LastResult.Type);
            Assert.AreEqual("Rifle", newWeapon.logic.LastResult.WeaponName);
        }

        [Test]
        public void SpinInProgress_RejectsSecondStart_AndDuplicateOperationId()
        {
            var f = new Fixture(Def(), 0.9f);
            f.wallet.Grant(2000);
            Assert.IsTrue(f.logic.TryStart("op-1").IsSuccess);
            Assert.AreEqual(1400, f.wallet.Gold);

            var busy = f.logic.TryStart("op-2");
            Assert.AreEqual(TransactionResult.RefusedCondition, busy.Result);
            Assert.AreEqual("busy", busy.ReasonId);
            Assert.AreEqual(1400, f.wallet.Gold, "busy start never charges");
            Assert.AreEqual(MysteryBoxState.Spinning, f.logic.State);

            f.logic.Tick(5f);
            Assert.AreEqual(MysteryBoxState.Idle, f.logic.State);
            Assert.IsTrue(f.logic.TryStart("op-3").IsSuccess);
            f.logic.Tick(5f);

            int gold = f.wallet.Gold;
            var duplicateOp = f.logic.TryStart("op-3");
            Assert.AreEqual(TransactionResult.RefusedDuplicate, duplicateOp.Result);
            Assert.AreEqual(gold, f.wallet.Gold, "duplicate operation id never charges twice");
        }

        [Test]
        public void WeightRecomputed_AfterAcquiringWeapon()
        {
            // First draw: only pistol owned -> roll 0.9 hits unowned rifle.
            var f = new Fixture(Def(), 0.9f, 0.25f);
            f.wallet.Grant(2000);
            f.logic.TryStart("op-1");
            f.logic.Tick(5f);
            Assert.AreEqual("Rifle", f.logic.LastResult.WeaponName);
            Assert.AreEqual(2, f.inventory.Count);

            // Both owned now: weights 0.35 / 0.35 (total 0.70); 0.25 * 0.70 = 0.175 < 0.35 -> pistol.
            Assert.IsTrue(f.logic.TryStart("op-2").IsSuccess);
            f.logic.Tick(5f);
            Assert.AreEqual(MysteryBoxResultType.DuplicateUpgrade, f.logic.LastResult.Type);
            Assert.AreEqual("Pistol", f.logic.LastResult.WeaponName);
            Assert.AreEqual(1, f.logic.LastResult.MysteryStacks);
        }

        [Test]
        public void NewWeapon_ReplacesCurrent_WhenInventoryFull()
        {
            var f = new Fixture(Def(new[] { PistolDef(), RifleDef(), ShotgunDef() }), 0.9f);
            f.inventory.Add(new WeaponRuntime(RifleDef())); // slots: Pistol, Rifle (full); current = Pistol
            f.wallet.Grant(1000);
            // Weights: pistol 0.35 + rifle 0.35 + shotgun 1.00 = 1.70; 0.9 * 1.70 = 1.53 -> shotgun.
            Assert.IsTrue(f.logic.TryStart("op-1").IsSuccess);
            f.logic.Tick(5f);
            Assert.AreEqual(MysteryBoxResultType.NewWeapon, f.logic.LastResult.Type);
            Assert.AreEqual("Shotgun", f.logic.LastResult.WeaponName);
            Assert.AreEqual(2, f.inventory.Count, "slot count stays at the cap");
            Assert.AreEqual("Shotgun", f.inventory.Current.Definition.DisplayName, "new weapon replaces the current slot");
        }

        [Test]
        public void EmptyPool_IsUnavailable_AndRefusesWithoutCharge()
        {
            var f = new Fixture(Def(new WeaponDefinition[0]), 0.5f);
            f.wallet.Grant(1000);
            Assert.AreEqual(MysteryBoxOfferState.None, f.logic.Evaluate());
            var outcome = f.logic.TryStart("op-1");
            Assert.AreEqual(TransactionResult.RefusedCondition, outcome.Result);
            Assert.AreEqual("no_pool", outcome.ReasonId);
            Assert.AreEqual(1000, f.wallet.Gold);
            Assert.AreEqual(MysteryBoxState.Idle, f.logic.State);
        }

        [Test]
        public void Reset_ClearsPendingSpinAndResult()
        {
            var f = new Fixture(Def(), 0.9f);
            f.wallet.Grant(1000);
            f.logic.TryStart("op-1");
            Assert.AreEqual(MysteryBoxState.Spinning, f.logic.State);

            f.logic.Reset();
            Assert.AreEqual(MysteryBoxState.Idle, f.logic.State);
            Assert.AreEqual(MysteryBoxResultType.None, f.logic.LastResult.Type);
            Assert.AreEqual(0f, f.logic.SpinRemaining, 0.0001f);
            Assert.IsFalse(f.logic.Tick(5f), "a reset spin never completes");
            Assert.AreEqual(1, f.inventory.Count);
        }
    }
}
