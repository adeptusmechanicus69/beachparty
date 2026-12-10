using UnityEngine;

namespace Polymorph
{
    /// <summary>
    /// ABSTRACTION: base of everything that lives in the arena. It can't be used directly,
    /// only through subclasses. GameManager calls Tick() on every entity in one loop.
    /// </summary>
    public abstract class Entity : MonoBehaviour
    {
        public Vector2 Vel;
        public float Radius;
        public bool Dead;

        protected Transform body;          // visual child, scaled independently
        protected SpriteRenderer sr;
        protected Color baseColor = Color.white;

        public Vector2 Pos
        {
            get => transform.position;
            set => transform.position = new Vector3(value.x, value.y, transform.position.z);
        }

        public virtual Color Color => baseColor;

        protected void SetupVisual(Sprite sprite, Color color, float diameter, int order)
        {
            if (body == null)
            {
                body = new GameObject("Body").transform;
                body.SetParent(transform, false);
                sr = body.gameObject.AddComponent<SpriteRenderer>();
                SpriteFactory.ApplyMaterial(sr);
            }
            sr.sprite = sprite;
            sr.sortingOrder = order;
            baseColor = color;
            sr.color = color;
            SetDiameter(diameter);
        }

        protected void SetDiameter(float d)
        {
            if (sr == null || sr.sprite == null) return;
            var b = sr.sprite.bounds.size;
            float m = Mathf.Max(b.x, b.y);
            if (m <= 0f) m = 1f;
            body.localScale = Vector3.one * (d / m);
        }

        public virtual void Tick(float dt, GameManager g)
        {
            Pos += Vel * dt;
        }

        public bool Collides(Entity o) => (Pos - o.Pos).magnitude < Radius + o.Radius;
    }
}
