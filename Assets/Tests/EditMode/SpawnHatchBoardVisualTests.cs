// @trace FR-14-04 FR-14-05 FR-17 SYS-05 SYS-13
namespace ZombieDoomsday.EditModeTests
{
    using System.Collections.Generic;
    using NUnit.Framework;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Boards;
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Gameplay.Map;

    public sealed class SpawnHatchBoardVisualTests
    {
        private readonly List<Object> cleanup = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = cleanup.Count - 1; i >= 0; i--)
            {
                if (cleanup[i] != null)
                {
                    Object.DestroyImmediate(cleanup[i]);
                }
            }

            cleanup.Clear();
        }

        private Sprite MakeSprite()
        {
            var texture = new Texture2D(4, 4);
            cleanup.Add(texture);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
            cleanup.Add(sprite);
            return sprite;
        }

        [Test]
        public void BoardStateSprites_FollowBoardCount_AndReachBrokenStateAtZero()
        {
            var hatchGo = new GameObject("SpawnHatch_test");
            cleanup.Add(hatchGo);
            var baseRenderer = hatchGo.AddComponent<SpriteRenderer>();
            baseRenderer.sprite = MakeSprite();

            var stateGo = new GameObject("Plank_0");
            stateGo.transform.SetParent(hatchGo.transform, false);
            var stateRenderer = stateGo.AddComponent<SpriteRenderer>();

            var blockerGo = new GameObject("BoardBlocker");
            blockerGo.transform.SetParent(hatchGo.transform, false);
            var blocker = blockerGo.AddComponent<BoxCollider2D>();

            var states = new Sprite[6];
            for (int i = 0; i < states.Length; i++)
            {
                states[i] = MakeSprite();
            }

            var view = hatchGo.AddComponent<SpawnHatchView>();
            view.Configure(
                "hatch_test", null, 6, 2f, 1f, 10,
                baseRenderer, new[] { stateRenderer }, blocker, null, null, 1.7f, null, states);

            Assert.IsFalse(baseRenderer.enabled, "wasteland board state art hides the legacy hatch base renderer");
            Assert.AreSame(states[0], stateRenderer.sprite, "6 boards shows the intact state s0");

            var definition = new HatchDefinition(
                "hatch_test", "", new Vector2Int(0, 0), Vector2.zero, Vector2.zero, 6, 2f, 1f, 10, 1.7f);
            var runtime = new HatchBoardRuntime(definition, new RewardService(new EconomyWallet()), null);
            view.Bind(runtime, true);

            int[] expected = { 0, 1, 2, 3, 4, 4, 5 };
            for (int torn = 0; torn <= 6; torn++)
            {
                Assert.AreEqual(6 - torn, runtime.Boards);
                Assert.AreSame(states[expected[torn]], stateRenderer.sprite, "board state for " + runtime.Boards + " boards");
                Assert.AreEqual(torn < 6, blocker.enabled, "blocker follows open state");
                if (torn < 6)
                {
                    runtime.AddTear(2f);
                    view.RefreshVisuals();
                }
            }
        }
    }
}
