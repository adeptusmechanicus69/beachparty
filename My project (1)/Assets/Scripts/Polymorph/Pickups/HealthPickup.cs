using UnityEngine;

namespace Polymorph
{
    public class HealthPickup : Pickup
    {
        protected override Color PickupColor => Aff.Hex("#7dd3fc");
        protected override string ArtName => "pickup_health";
        protected override string AnimName => "floating_white_heart_pickup";

        public override void Apply(Player p, GameManager g)
        {
            p.Heal(30f);
            g.AddEffect(g.Create<FloatText>("Heal").Init(p.Pos + Vector2.up * U.P(22f), "+30 HP", PickupColor, 14));
        }
    }
}
