using ModModWebbed.API;

namespace ModModWebbed.Utilities {
    public class Mods {
        public string ModKey;

        public Mods() { }
        public Mods(string key) { ModKey = key; }

        public Modifier Mod => Resolve(ModifierManager.instance);
        public int MaxLevel => Mod?.data.maxLevel ?? 0;
        public int Level => GetLevel(GameMode.Wave);
        public bool Exists => Mod != null;
        public bool CanAdd => CanIncrease(GameMode.Wave);
        public bool CanSubtract => Level > 0;

        public int GetLevel(GameMode mode) => ModifierBindings.Level(Mod, mode);

        public bool CanIncrease(GameMode mode, bool overdrive = false) {
            var mod = Mod;
            return mod != null && ModifierBindings.Level(mod, mode) < (overdrive ? int.MaxValue : mod.data.maxLevel);
        }

        private Modifier Resolve(ModifierManager manager) {
            if (manager == null || ModKey == null || ModifierBindings.Instances(manager) == null)
                return null;
            int id = manager.GetModId(ModKey);
            return id < 0 ? null : manager.GetModById(id);
        }

        public void Add(int amount) => Add(amount, GameMode.Wave);
        public void Subtract(int amount) => Subtract(amount, GameMode.Wave);
        public void Set(int lvl, bool overdrive = false) => Set(lvl, GameMode.Wave, overdrive);

        public void Add(int amount, GameMode mode, bool overdrive = false) => Change(amount, mode, overdrive, true);
        public void Subtract(int amount, GameMode mode, bool overdrive = false) => Change(-(long)amount, mode, overdrive, true);
        public void Set(int level, GameMode mode, bool overdrive = false) => Change(level, mode, overdrive, false);

        private void Change(long value, GameMode mode, bool overdrive, bool relative) {
            var manager = ModifierManager.instance;
            var mod = Resolve(manager);
            if (mod == null)
                return;

            int current = ModifierBindings.Level(mod, mode);
            long requested = relative ? current + value : value;
            int target = (int)Math.Max(0L, Math.Min(requested, overdrive ? int.MaxValue : mod.data.maxLevel));
            if (target == current)
                return;

            if (ModifierBindings.IsListening)
                manager.SetModLevel(mod, mode, target); // Native host check and keyed RPC.
            else
                ModifierBindings.SetLocal(manager, mod, mode, target);
        }
    }
}
