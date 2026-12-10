using UnityEngine;

namespace Polymorph
{
    /// <summary>INHERITANCE: reuses Chaser's AI, only the stats change.</summary>
    public class Mini : Chaser
    {
        protected override string ArtName => "Mini";

        public override Chaser Init(Vector2 pos, int wave, Affinity aff)
        {
            InitEnemy(pos, aff, 8f, 10f + wave * 2f, 175f, 16f, 5);
            return this;
        }
    }
}
