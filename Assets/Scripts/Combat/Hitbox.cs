using UnityEngine;

namespace PubgClone
{
    /// <summary>Damageable collider on a character. Sits on the Hitbox layer so bullets skip the character controller.</summary>
    public class Hitbox : MonoBehaviour
    {
        public HitZone Zone = HitZone.Torso;
        public PlayerNet Owner;

        public void Bind(PlayerNet owner, HitZone zone)
        {
            Owner = owner;
            Zone = zone;
            gameObject.layer = GameInfo.LayerHitbox;
        }
    }
}
