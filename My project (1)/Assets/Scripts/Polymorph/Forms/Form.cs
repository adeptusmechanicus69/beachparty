using UnityEngine;

namespace Polymorph
{
    /// <summary>
    /// STRATEGY PATTERN + POLYMORPHISM: the Player HAS a Form. player.Form.Attack() is one call
    /// that behaves three different ways, and swapping forms swaps the object at runtime.
    /// </summary>
    public abstract class Form
    {
        public Affinity Key { get; }
        public float Speed { get; }
        public float Cooldown { get; }
        public float SpecialCd { get; }
        public string SpecialName { get; }
        public float SpecialTimer { get; private set; }

        public Color Color => Aff.Col(Key);
        public string Name => Aff.Name(Key);
        public float SpecialReady => 1f - SpecialTimer / SpecialCd;

        protected Form(Affinity key, float speedPx, float cooldown, float specialCd, string specialName)
        {
            Key = key;
            Speed = U.P(speedPx);
            Cooldown = cooldown;
            SpecialCd = specialCd;
            SpecialName = specialName;
        }

        public abstract void Attack(Player p, GameManager g, Vector2 dir);
        protected abstract void Special(Player p, GameManager g, Vector2 dir);

        public virtual void Tick(float dt, Player p, GameManager g)
        {
            SpecialTimer = Mathf.Max(0f, SpecialTimer - dt * p.SpecialRateFor(Key));
        }

        /// <summary>Shave time off the special's cooldown (on-hit refunds).</summary>
        public void Refund(float seconds) => SpecialTimer = Mathf.Max(0f, SpecialTimer - seconds);

        public void TrySpecial(Player p, GameManager g, Vector2 dir)
        {
            if (SpecialTimer > 0f) return;
            Special(p, g, dir);
            SpecialTimer = SpecialCd;
        }
    }
}
