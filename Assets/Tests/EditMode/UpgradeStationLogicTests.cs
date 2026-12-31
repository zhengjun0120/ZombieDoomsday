// @trace DR-137 DR-138 DR-139 DR-140 DR-141 FR-09-01 FR-09-02 FR-09-03 FR-09-04 SYS-09 SYS-06
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.Stats;
    using ZombieDoomsday.Gameplay.Upgrades;
    using ZombieDoomsday.Gameplay.Weapons;

    public sealed class UpgradeStationLogicTests
    {
        private static WeaponRuntime Weapon(string name)
        {
            return new WeaponRuntime(new WeaponDefinition(name, 20f, 0.2f, 1.2f, 12, 60, 20f, 1f, 0.55f));
        }

        private sealed class Fixture
        {
            public readonly EconomyWallet wallet = new EconomyWallet();
            public readonly TransactionService transactions;
            public readonly WeaponInventory inventory = new WeaponInventory(2);
            public readonly WeaponUpgradeRegistry registry = new WeaponUpgradeRegistry();
            public readonly UpgradeStationLogic logic;

            public Fixture()
            {
                transactions = new TransactionService(wallet);
                logic = new UpgradeStationLogic(
                    new UpgradeDefinition("Upgrade Station", 400, StatId.WeaponDamage, ModifierOp.Multiply, 1.35f),
                    inventory,
                    registry,
                    transactions,
                    wallet);
            }
        }

        [Test]
        public void NoWeapon_EvaluatesNoWeapon_AndRefusesInteraction()
        {
            var f = new Fixture();
            f.wallet.Grant(1000);
            Assert.AreEqual(UpgradeOfferState.NoWeapon, f.logic.Evaluate());
            var outcome = f.logic.TryInteract("op-0");
            Assert.AreEqual(TransactionResult.RefusedCondition, outcome.Result);
            Assert.AreEqual(1000, f.wallet.Gold);
        }

        [Test]
        public void InsufficientGold_RefusesWithoutSideEffects()
        {
            var f = new Fixture();
            var pistol = Weapon("Pistol");
            f.inventory.Add(pistol);
            f.wallet.Grant(399);
            Assert.AreEqual(UpgradeOfferState.InsufficientGold, f.logic.Evaluate());

            var outcome = f.logic.TryInteract("op-1");
            Assert.AreEqual(TransactionResult.RefusedInsufficientGold, outcome.Result);
            Assert.AreEqual(399, f.wallet.Gold);
            Assert.AreEqual(399, f.wallet.Score, "score untouched");
            Assert.IsFalse(f.registry.HasDeviceUpgrade(pistol));
            Assert.AreEqual(20f, pistol.Damage, 0.0001f);
        }

        [Test]
        public void Upgrade_SpendsGoldOnly_AndImprovesCurrentWeapon_Once()
        {
            var f = new Fixture();
            var pistol = Weapon("Pistol");
            f.inventory.Add(pistol);
            f.wallet.Grant(500);
            Assert.AreEqual(UpgradeOfferState.Available, f.logic.Evaluate());

            var outcome = f.logic.TryInteract("op-1");
            Assert.IsTrue(outcome.IsSuccess);
            Assert.AreEqual(100, f.wallet.Gold);
            Assert.AreEqual(500, f.wallet.Score, "score is never spent");
            Assert.IsTrue(f.registry.HasDeviceUpgrade(pistol));
            Assert.AreEqual(27f, pistol.Damage, 0.0001f);
            Assert.AreEqual(UpgradeOfferState.AlreadyUpgraded, f.logic.Evaluate());

            var again = f.logic.TryInteract("op-2");
            Assert.AreEqual(TransactionResult.RefusedCondition, again.Result);
            Assert.AreEqual(100, f.wallet.Gold, "already upgraded refuses charge");
            Assert.AreEqual(27f, pistol.Damage, 0.0001f);
        }

        [Test]
        public void Upgrade_FollowsCurrentWeapon_NotOtherSlots()
        {
            var f = new Fixture();
            var pistol = Weapon("Pistol");
            var rifle = Weapon("Rifle");
            f.inventory.Add(pistol);
            f.inventory.Add(rifle);
            f.inventory.TrySwap(); // current = Rifle
            Assert.AreEqual("Rifle", f.inventory.Current.Definition.DisplayName);
            f.wallet.Grant(1000);

            Assert.IsTrue(f.logic.TryInteract("op-1").IsSuccess);
            Assert.IsTrue(f.registry.HasDeviceUpgrade(rifle));
            Assert.IsFalse(f.registry.HasDeviceUpgrade(pistol), "unheld weapon is untouched");
            Assert.AreEqual(20f, pistol.Damage, 0.0001f);
            Assert.AreEqual(UpgradeOfferState.AlreadyUpgraded, f.logic.Evaluate());

            f.inventory.TrySwap(); // current = Pistol
            Assert.AreEqual(UpgradeOfferState.Available, f.logic.Evaluate(), "unupgraded weapon can be upgraded after swap");
            Assert.IsTrue(f.logic.TryInteract("op-2").IsSuccess);
            Assert.IsTrue(f.registry.HasDeviceUpgrade(pistol));
            Assert.AreEqual(200, f.wallet.Gold);

            var replacement = Weapon("Replacement");
            Assert.IsFalse(f.registry.HasDeviceUpgrade(replacement), "a replaced/new weapon carries no upgrade");
        }

        private static WeaponRuntime WeaponWithId(string weaponId)
        {
            return new WeaponRuntime(new WeaponDefinition(
                weaponId, 20f, 0.2f, 1.2f, 12, 60, 20f, 1f, 0.55f, weaponId));
        }

        private static UpgradeDefinition MultiTierDefinition()
        {
            return new UpgradeDefinition(
                "Upgrade Station",
                new[] { new UpgradeStepDefinition(400, StatId.WeaponDamage, ModifierOp.Multiply, 1.35f) },
                new[]
                {
                    new UpgradeTrackDefinition("weapon.pistol", new[]
                    {
                        new UpgradeStepDefinition(400, StatId.WeaponDamage, ModifierOp.Multiply, 1.35f),
                        new UpgradeStepDefinition(700, new[]
                        {
                            new StatModifier(StatId.WeaponDamage, ModifierOp.Multiply, 1.25f),
                            new StatModifier(StatId.WeaponFireInterval, ModifierOp.Multiply, 0.9f)
                        }),
                        new UpgradeStepDefinition(1100, StatId.WeaponReloadTime, ModifierOp.Multiply, 0.85f)
                    }),
                    new UpgradeTrackDefinition("weapon.rifle", new[]
                    {
                        new UpgradeStepDefinition(500, StatId.WeaponDamage, ModifierOp.Multiply, 1.25f)
                    })
                });
        }

        private sealed class CustomFixture
        {
            public readonly EconomyWallet wallet = new EconomyWallet();
            public readonly TransactionService transactions;
            public readonly WeaponInventory inventory = new WeaponInventory();
            public readonly WeaponUpgradeRegistry registry = new WeaponUpgradeRegistry();
            public readonly UpgradeStationLogic logic;

            public CustomFixture(UpgradeDefinition definition)
            {
                transactions = new TransactionService(wallet);
                logic = new UpgradeStationLogic(definition, inventory, registry, transactions, wallet);
            }
        }

        [Test]
        public void MultiTierTrack_ChargesEachLevel_AppliesAllModifiers_AndStopsAtMax()
        {
            var f = new CustomFixture(MultiTierDefinition());
            var pistol = WeaponWithId("weapon.pistol");
            f.inventory.Add(pistol);
            f.wallet.Grant(5000);

            Assert.AreEqual(3, f.logic.MaxTier, "pistol configures three levels");
            Assert.AreEqual(0, f.logic.CurrentTier);
            Assert.AreEqual(400, f.logic.Price);
            Assert.AreEqual(UpgradeOfferState.Available, f.logic.Evaluate());

            Assert.IsTrue(f.logic.TryInteract("pistol-1").IsSuccess);
            Assert.AreEqual(4600, f.wallet.Gold);
            Assert.AreEqual(1, f.logic.CurrentTier);
            Assert.AreEqual(700, f.logic.Price, "second level has its own price");
            Assert.AreEqual(27f, pistol.Damage, 0.0001f, "20 * 1.35");
            Assert.AreEqual(0.2f, pistol.FireInterval, 0.0001f);
            Assert.AreEqual(1.2f, pistol.ReloadSeconds, 0.0001f);

            Assert.IsTrue(f.logic.TryInteract("pistol-2").IsSuccess);
            Assert.AreEqual(3900, f.wallet.Gold);
            Assert.AreEqual(2, f.logic.CurrentTier);
            Assert.AreEqual(1100, f.logic.Price, "third level has its own price");
            Assert.AreEqual(27f * 1.25f, pistol.Damage, 0.0001f, "level 2 stacks damage *1.25");
            Assert.AreEqual(0.2f * 0.9f, pistol.FireInterval, 0.0001f, "level 2 shortens the fire interval");
            Assert.AreEqual(1.2f, pistol.ReloadSeconds, 0.0001f);

            Assert.IsTrue(f.logic.TryInteract("pistol-3").IsSuccess);
            Assert.AreEqual(2800, f.wallet.Gold);
            Assert.AreEqual(3, f.logic.CurrentTier);
            Assert.AreEqual(0, f.logic.Price, "maxed weapon has no next price");
            Assert.AreEqual(UpgradeOfferState.AlreadyUpgraded, f.logic.Evaluate());
            Assert.AreEqual(27f * 1.25f, pistol.Damage, 0.0001f, "level 3 only changes reload time");
            Assert.AreEqual(1.2f * 0.85f, pistol.ReloadSeconds, 0.0001f);

            var refused = f.logic.TryInteract("pistol-4");
            Assert.AreEqual(TransactionResult.RefusedCondition, refused.Result);
            Assert.AreEqual(2800, f.wallet.Gold, "maxed weapon refuses without charging");
        }

        [Test]
        public void PerWeaponTracks_UseOwnPriceAndModifiers_DefaultTrackFallsBack()
        {
            var f = new CustomFixture(MultiTierDefinition());
            var pistol = WeaponWithId("weapon.pistol");
            var rifle = WeaponWithId("weapon.rifle");
            var shotgun = WeaponWithId("weapon.shotgun");
            f.inventory.Add(pistol);
            f.inventory.Add(rifle);
            f.inventory.Add(shotgun);
            f.wallet.Grant(5000);

            Assert.AreEqual(400, f.logic.Price, "pistol track price");
            f.inventory.TrySwap(); // current = rifle
            Assert.AreEqual(500, f.logic.Price, "rifle has its own first-level price");
            Assert.AreEqual(1, f.logic.MaxTier, "rifle track configures one level");
            Assert.IsTrue(f.logic.TryInteract("rifle-1").IsSuccess);
            Assert.AreEqual(20f * 1.25f, rifle.Damage, 0.0001f, "rifle uses its own modifier (base 20 from WeaponWithId * 1.25)");
            Assert.AreEqual(UpgradeOfferState.AlreadyUpgraded, f.logic.Evaluate(), "rifle is maxed after its single level");

            f.inventory.TrySwap(); // current = shotgun, no track -> default levels
            Assert.AreEqual(400, f.logic.Price, "unlisted weapon falls back to the default track price");
            Assert.AreEqual(1, f.logic.MaxTier, "default track configures one level");
            Assert.IsTrue(f.logic.TryInteract("shotgun-1").IsSuccess);
            Assert.AreEqual(20f * 1.35f, shotgun.Damage, 0.0001f, "shotgun uses the default modifier");
            Assert.AreEqual(UpgradeOfferState.AlreadyUpgraded, f.logic.Evaluate());
            Assert.AreEqual(4100, f.wallet.Gold);
        }

        [Test]
        public void SwappingWeapons_SwitchesToThatWeaponsOwnNextTier()
        {
            var f = new CustomFixture(MultiTierDefinition());
            var pistol = WeaponWithId("weapon.pistol");
            var rifle = WeaponWithId("weapon.rifle");
            f.inventory.Add(pistol);
            f.inventory.Add(rifle);
            f.wallet.Grant(3000);

            Assert.IsTrue(f.logic.TryInteract("pistol-1").IsSuccess);
            f.inventory.TrySwap(); // current = rifle
            Assert.AreEqual(0, f.logic.CurrentTier);
            Assert.AreEqual(500, f.logic.Price);
            Assert.IsTrue(f.logic.TryInteract("rifle-1").IsSuccess);

            f.inventory.TrySwap(); // back to pistol
            Assert.AreEqual(1, f.logic.CurrentTier, "pistol keeps its own upgrade progress");
            Assert.AreEqual(700, f.logic.Price, "pistol is offered its second level");
            Assert.AreEqual(2100, f.wallet.Gold);
        }

        [Test]
        public void HigherTier_InsufficientGold_RefusesWithoutCharging_AndReplacementStartsAtZero()
        {
            var f = new CustomFixture(MultiTierDefinition());
            var pistol = WeaponWithId("weapon.pistol");
            f.inventory.Add(pistol);
            f.wallet.Grant(400);

            Assert.IsTrue(f.logic.TryInteract("pistol-1").IsSuccess);
            Assert.AreEqual(0, f.wallet.Gold);
            Assert.AreEqual(UpgradeOfferState.InsufficientGold, f.logic.Evaluate(), "cannot afford level 2 (700)");
            var refused = f.logic.TryInteract("pistol-2");
            Assert.AreEqual(TransactionResult.RefusedInsufficientGold, refused.Result);
            Assert.AreEqual(1, f.logic.CurrentTier);
            Assert.AreEqual(27f, pistol.Damage, 0.0001f);

            var fresh = WeaponWithId("weapon.pistol");
            f.inventory.AddOrReplaceCurrent(fresh);
            Assert.AreEqual(0, f.logic.CurrentTier, "a new weapon starts at level 0");
            Assert.AreEqual(400, f.logic.Price);
            Assert.AreEqual(UpgradeOfferState.InsufficientGold, f.logic.Evaluate());
        }

        [Test]
        public void ConfigAsset_DefaultsToOneLevel_AndMapsTracksByWeaponId()
        {
            var asset = UnityEngine.ScriptableObject.CreateInstance<UpgradeStationConfigAsset>();
            try
            {
                UpgradeDefinition defaults = asset.ToDefinition();
                Assert.AreEqual("Upgrade Station", defaults.Label);
                Assert.AreEqual(1, defaults.MaxTier("weapon.unknown"));
                UpgradeStepDefinition defaultStep;
                Assert.IsTrue(defaults.TryGetStep("weapon.unknown", 0, out defaultStep));
                Assert.AreEqual(400, defaultStep.Price);
                Assert.AreEqual(1, defaultStep.Modifiers.Length);
                Assert.AreEqual(StatId.WeaponDamage, defaultStep.Modifiers[0].Stat);
                Assert.AreEqual(ModifierOp.Multiply, defaultStep.Modifiers[0].Op);
                Assert.AreEqual(1.35f, defaultStep.Modifiers[0].Value, 0.0001f);
                Assert.AreEqual(1, defaults.MaxTier("weapon.pistol"), "no tracks configured by default: fallback has one level");

                asset.Configure(
                    "Armory",
                    new[]
                    {
                        new UpgradeStationConfigAsset.LevelEntry(400,
                            new UpgradeStationConfigAsset.ModifierEntry(StatId.WeaponDamage, ModifierOp.Multiply, 1.35f))
                    },
                    new[]
                    {
                        new UpgradeStationConfigAsset.WeaponTrackEntry("weapon.pistol",
                            new UpgradeStationConfigAsset.LevelEntry(250,
                                new UpgradeStationConfigAsset.ModifierEntry(StatId.WeaponDamage, ModifierOp.Multiply, 1.2f)),
                            new UpgradeStationConfigAsset.LevelEntry(500,
                                new UpgradeStationConfigAsset.ModifierEntry(StatId.WeaponFireInterval, ModifierOp.Multiply, 0.9f),
                                new UpgradeStationConfigAsset.ModifierEntry(StatId.WeaponReloadTime, ModifierOp.Multiply, 0.8f)))
                    });

                UpgradeDefinition custom = asset.ToDefinition();
                Assert.AreEqual("Armory", custom.Label);
                Assert.AreEqual(2, custom.MaxTier("weapon.pistol"));
                UpgradeStepDefinition second;
                Assert.IsTrue(custom.TryGetStep("weapon.pistol", 1, out second));
                Assert.AreEqual(500, second.Price);
                Assert.AreEqual(2, second.Modifiers.Length);
                Assert.AreEqual(StatId.WeaponFireInterval, second.Modifiers[0].Stat);
                Assert.AreEqual(0.9f, second.Modifiers[0].Value, 0.0001f);
                Assert.AreEqual(StatId.WeaponReloadTime, second.Modifiers[1].Stat);
                Assert.AreEqual(0.8f, second.Modifiers[1].Value, 0.0001f);
                Assert.AreEqual(1, custom.MaxTier("weapon.rifle"), "other weapons fall back to the default levels");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(asset);
            }
        }
    }
}
