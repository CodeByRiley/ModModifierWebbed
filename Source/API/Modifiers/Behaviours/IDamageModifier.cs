using ModModWebbed.API.Utilities;
using UnityEngine;

namespace ModModWebbed.API {
    public interface IDamageModifier : IModifierBehaviour {
        void ModifyDamage(HealthSystem target, DamageContext context, int level);
    }
}
