namespace ZombieDoomsday.Gameplay.Combat
{
    using System.Collections.Generic;
    using UnityEngine;

    // One bounded pool per combat scene. All random choices are visual only.
    internal sealed class CombatFeedback
    {
        private sealed class Particle
        {
            public SpriteRenderer Renderer;
            public Vector2 Velocity;
            public float Age, Lifetime, Spin;
            public Color Tint;
        }

        private const int Limit = 128;
        private readonly Particle[] pool = new Particle[Limit];
        private readonly System.Random rng = new System.Random();
        private readonly Transform parent;
        private readonly CombatHudView hud;
        private readonly Dictionary<string, Sprite> art = new Dictionary<string, Sprite>();
        private readonly Sprite[] stains = new Sprite[3];
        private int count;
        private static readonly Color Gold = new Color32(255, 183, 45, 255);
        private static readonly Color Teal = new Color32(95, 255, 213, 255);
        private static readonly Color Blood = new Color32(209, 24, 48, 255);
        private static readonly Color Acid = new Color32(169, 239, 52, 255);

        internal const float TracerWidth = 0.20f;
        public Sprite Tracer => art["fx_streak"];
        public Material Flash { get; }
        public int Count => count;

        public CombatFeedback(Transform parent, CombatHudView hud)
        {
            this.parent = parent;
            this.hud = hud;
            foreach (var sprite in Resources.LoadAll<Sprite>("CombatFx")) art.Add(sprite.name, sprite);
            for (int i = 0; i < stains.Length; i++) stains[i] = art["fx_stain" + i];
            Flash = new Material(Resources.Load<Shader>("CombatFx/HitFlash"));
        }

        public void AddShadow(Transform target)
        {
            var s = new GameObject("Contact shadow").AddComponent<SpriteRenderer>();
            s.transform.SetParent(target, false);
            s.transform.localPosition = new Vector3(0, -0.81f, 0);
            s.sprite = art["fx_shadow"];
            s.sortingOrder = 1;
        }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            for (int i = count - 1; i >= 0; i--)
            {
                Particle p = pool[i];
                p.Age += dt;
                var r = p.Renderer;
                if (p.Age >= p.Lifetime)
                {
                    r.enabled = false;
                    pool[i] = pool[--count];
                    pool[count] = p;
                    continue;
                }

                r.transform.position += (Vector3)(p.Velocity * dt);
                if (p.Spin != 0) r.transform.Rotate(0, 0, p.Spin * dt);
                Color color = p.Tint;
                float t = p.Age / p.Lifetime;
                color.a *= 1f - t * t;
                r.color = color;
            }
        }

        public void Clear()
        {
            while (count > 0)
            {
                var p = pool[--count];
                if (p.Renderer != null) p.Renderer.enabled = false;
            }
            if (hud != null) hud.ClearFeedback();
        }

        private void Emit(Sprite sprite, Vector2 pos, Vector2 velocity, Color tint, float duration,
            float width, float height, float angle = 0f, float spin = 0f, int order = 22)
        {
            if (count == Limit) return;
            if (pool[count] == null)
            {
                var renderer = new GameObject("Combat particle").AddComponent<SpriteRenderer>();
                renderer.transform.SetParent(parent, false);
                pool[count] = new Particle { Renderer = renderer };
            }

            var p = pool[count++];
            p.Velocity = velocity;
            p.Age = 0;
            p.Lifetime = duration;
            p.Tint = tint;
            p.Spin = spin;
            var r = p.Renderer;
            r.sprite = sprite;
            r.color = tint;
            r.sortingOrder = order;
            r.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 0, angle));
            r.transform.localScale = new Vector3(width / sprite.bounds.size.x, height / sprite.bounds.size.y, 1);
            r.enabled = true;
        }

        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)rng.NextDouble());

        private void Scatter(Vector2 origin, Color color, int number, float angle, float arc, float speed)
        {
            for (int i = 0; i < number; i++)
            {
                float a = angle + Range(-arc, arc);
                Vector2 v = Quaternion.Euler(0, 0, a) * Vector2.right;
                float size = Range(0.05f, 0.115f);
                Emit(art["fx_chip"], origin, v * Range(1f, speed), color, Range(0.13f, 0.27f),
                    size * 2f, size, a, Range(-280f, 280f));
            }
        }

        public static float Angle(Vector2 dir) => Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        public void Fire(Vector2 muzzle, Vector2 dir, string weaponId)
        {
            bool shotgun = weaponId == "weapon.shotgun";
            bool rifle = weaponId == "weapon.rifle";
            float angle = Angle(dir);
            float size = shotgun ? 1.32f : rifle ? 0.94f : 0.72f;
            float halo = shotgun ? 2.9f : 2.25f;
            var center = muzzle + dir * (size * 0.3f);
            Emit(art["fx_halo"], muzzle, Vector2.zero, Gold, 0.085f, halo, halo);
            Emit(art["fx_blast"], center, dir * 0.3f, Color.white, 0.067f, size, size * 0.73f, angle);
            Emit(art["fx_smoke"], muzzle, Vector2.up * 0.8f + dir * 0.8f,
                new Color(0.72f, 0.74f, 0.8f, 0.46f), shotgun ? 0.34f : 0.24f, shotgun ? 0.58f : 0.42f, shotgun ? 0.58f : 0.42f, angle, 80f);
            Vector2 side = new Vector2(dir.y, -dir.x);
            Emit(art["fx_chip"], muzzle - dir * 0.34f, side * 3.3f - dir, Gold, 0.26f,
                0.14f, 0.07f, angle, 670f);
            if (shotgun)
            {
                // Extra sparks and a second smoke puff sell the wider muzzle blast.
                Emit(art["fx_blast"], center + dir * 0.16f, dir * 0.42f, new Color(1f, 0.86f, 0.55f, 1f), 0.085f, size * 0.72f, size * 0.5f, angle);
                Emit(art["fx_spark"], muzzle + dir * 0.12f, dir * 0.6f, Gold, 0.1f, 0.5f, 0.5f, angle);
                Emit(art["fx_chip"], muzzle - dir * 0.28f, side * -2.8f - dir, Gold, 0.24f, 0.12f, 0.06f, angle, -540f);
            }
        }

        public void Impact(Vector2 pos, Vector2 dir, float length, bool zombie, bool mutant, bool killed)
        {
            float angle = Angle(dir);
            if (length > 0f)
                Emit(Tracer, pos - dir * (length / 2), Vector2.zero, Color.white, 0.035f, length, TracerWidth, angle);
            if (!zombie)
            {
                Emit(art["fx_spark"], pos, Vector2.zero, Gold, 0.11f, 0.6f, 0.6f, angle);
                Scatter(pos, Gold, 5, angle + 180f, 82f, 5f);
                return;
            }
            if (hud != null) hud.ConfirmHit(killed);
            Emit(art["fx_spark"], pos, Vector2.zero, Color.white, 0.055f, 0.48f, 0.48f, angle);
            Scatter(pos, mutant ? Acid : Blood, killed ? 11 : 6, angle, 95f, 5f);
        }

        public void Death(Vector2 pos, bool mutant)
        {
            Color shade = mutant ? new Color32(80, 147, 45, 195) : new Color32(117, 12, 37, 205);
            Emit(stains[rng.Next(3)], pos + Vector2.down * 0.46f, Vector2.zero, shade, 6f,
                1.65f, 1.05f, Range(-35, 35), 0, -6);
            Scatter(pos, shade, 5, 90, 180, 3f);
        }

        public void Reward(Vector2 pos, bool pickup, bool beam = false)
        {
            Color color = pickup ? Teal : Gold;
            Emit(art["fx_halo"], pos, Vector2.zero, color, 0.38f, 2.2f, 2.2f);
            if (beam)
            {
                for (int i = -2; i <= 2; i++)
                    Emit(art["fx_halo"], pos + new Vector2(i * 0.23f, 1.15f), Vector2.up * 0.8f,
                        new Color(1f, 0.68f, 0.2f, 0.65f), 1.3f, 0.65f, 3.5f);
            }
            for (int i = 0; i < 6; i++)
                Emit(art["fx_spark"], pos + new Vector2(Range(-0.65f, 0.65f), Range(-0.25f, 0.5f)),
                    Vector2.up * Range(1, 2), color, Range(0.25f, 0.55f), 0.42f, 0.42f);
        }

        public void Board(Vector2 pos, bool repaired)
        {
            Scatter(pos, new Color32(202, 130, 64, 255), 8, 90, 165, 5f);
            if (repaired) Emit(art["fx_spark"], pos, Vector2.up, Teal, 0.22f, 0.8f, 0.8f);
        }

        public void Hurt(Vector2 pos, bool revived)
        {
            if (hud != null) hud.ShowDamage(revived);
            if (revived) Reward(pos, true);
            else Scatter(pos, Blood, 6, 90, 180, 4f);
        }
    }
}
