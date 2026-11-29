using UnityEngine;

namespace ModModWebbed.API.Utilities {
    public class DamageContext {
        public Vector3 Force { get; set; }
        public Vector3 Point { get; set; }
        public bool Stun { get; set; }
        public bool Cancelled { get; set; }
        public Component Source { get; internal set; }
        public bool Shielded { get; internal set; }
        public bool Immune { get; internal set; }
    }
}
