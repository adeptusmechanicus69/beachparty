using UnityEngine;

namespace Polymorph
{
    public class OverclockPickup : Pickup
    {
        protected override Color PickupColor => Aff.Hex("#ffd166");
        protected override string ArtName => "pickup_overclock";
        protected override string AnimName => "golden_combo_star_sparkle";

        public override void Apply(Player p, GameManager g)
        {
            p.Overclock = 6f;
            g.AddEffect(g.Create<FloatText>("Overclock").Init(p.Pos + Vector2.up * U.P(22f), "OVERCLOCK", PickupColor, 14));
        }
    }
}
