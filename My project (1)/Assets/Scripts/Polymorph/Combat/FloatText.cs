using UnityEngine;

namespace Polymorph
{
    /// <summary>Damage numbers etc. Drawn by the HUD (no sprite of its own).</summary>
    public class FloatText : Entity
    {
        public string Text;
        public Color TextColor;
        public int Size;
        public float Life;
        public float Value;
        /// <summary>Live floating texts (damage-number budget).</summary>
        public static int Alive;
        public const int Budget = 40;

        public FloatText Init(Vector2 pos, string text, Color color, int size)
        {
            Pos = pos + new Vector2(U.P(Random.Range(-6f, 6f)), 0f);
            Text = text; TextColor = color; Size = size;
            Vel = new Vector2(0f, U.P(45f));
            Life = 0.65f;
            Alive++;
            return this;
        }

        /// <summary>Merge another hit into this number instead of spawning a new one.</summary>
        public void AddValue(float v)
        {
            Value += v;
            Text = Mathf.RoundToInt(Value).ToString();
            Life = 0.65f;
            Size = Mathf.Min(24, Size + 1);
        }

        public float Alpha => Mathf.Min(1f, Life / 0.3f);

        public override void Tick(float dt, GameManager g)
        {
            base.Tick(dt, g);
            Life -= dt;
            if (Life <= 0f) Dead = true;
        }
    }
}
