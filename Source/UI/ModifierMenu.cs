using HarmonyLib;
using I2.Loc;
using ModModWebbed.API;
using ModModWebbed.Utilities;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ModModWebbed.UI {
    internal sealed class ModifierMenu : MonoBehaviour {
        private readonly List<Texture2D> _textures = new List<Texture2D>();
        private InputAction _toggleMenu;
        private bool _visible;
        private bool _overdrive;
        private Vector2 _scroll;
        private Texture2D _background;
        private GUIStyle _toggle;
        private GUIStyle _label;
        private GUIStyle _row;

        private void OnEnable() {
            _toggleMenu = new InputAction(binding: "<Keyboard>/insert");
            _toggleMenu.Enable();
        }

        private void Start() {
            foreach (var version in FindObjectsOfType<VersionNumberTextMesh>())
                MenuVersionHint.Show(version);
        }

        private void Update() {
            if (_toggleMenu.triggered)
                _visible = !_visible;
        }

        private void OnDisable() {
            _visible = false;
            _toggleMenu?.Dispose();
            _toggleMenu = null;
        }

        private void OnDestroy() {
            foreach (var texture in _textures)
                Destroy(texture);
        }

        private Texture2D LoadTexture(string name) {
            using (var stream = typeof(ModifierMenu).Assembly.GetManifestResourceStream($"ModModWebbed.UI.{name}.png"))
                using (var bytes = new MemoryStream()) {
                    if (stream == null)
                        throw new FileNotFoundException($"Missing modifier menu texture '{name}'.");
                    stream.CopyTo(bytes);
                    var texture = new Texture2D(2, 2);
                    _textures.Add(texture);
                    if (!ImageConversion.LoadImage(texture, bytes.ToArray(), true))
                        throw new InvalidDataException($"Invalid modifier menu texture '{name}'.");
                    return texture;
                }
        }

        private void CreateStyles() {
            _background = LoadTexture("uimessy");
            _toggle = new GUIStyle();
            _toggle.normal.background = LoadTexture("toggle");
            _toggle.hover.background = LoadTexture("togglehover");
            _toggle.active.background = LoadTexture("toggleactive");
            _toggle.onNormal.background = LoadTexture("toggleon");
            _toggle.onHover.background = LoadTexture("toggleonhover");
            _toggle.onActive.background = LoadTexture("toggleonactive");
            _label = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold };
            _row = new GUIStyle(GUI.skin.button) { fontSize = 16, fontStyle = FontStyle.Bold, wordWrap = true };
            _row.normal.background = Texture2D.grayTexture;
        }

        private void OnGUI() {
            if (!_visible)
                return;
            if (_background == null)
                CreateStyles();

            float height = Mathf.Min(466f, Screen.height - 10f);
            GUI.BeginGroup(new Rect(5, 5, 232, height));
            GUI.DrawTexture(new Rect(0, 0, 232, height), _background, ScaleMode.StretchToFill);
            GUI.Label(new Rect(45, 0, 180, 25), "ModifierModifier", _label);
            _overdrive = GUI.Toggle(new Rect(5, 30, 17, 17), _overdrive, GUIContent.none, _toggle);
            GUI.Label(new Rect(26, 25, 200, 26), "Bypass max level", _label);
            GUI.DrawTexture(new Rect(5, 54, 222, 2), Texture2D.grayTexture);

            var manager = ModifierManager.instance;
            var modifiers = manager == null ? null : ModifierBindings.Instances(manager);
            if (modifiers == null) {
                GUI.Label(new Rect(8, 61, 216, 48), "Waiting for modifiers…");
            }
            else {
                DrawRows(modifiers, Mathf.Max(1, height - 65));
            }

            GUI.EndGroup();
        }

        private void DrawRows(List<Modifier> modifiers, float height) {
            const int rowHeight = 77;
            const int rowWidth = 222;

            var viewport = new Rect(5, 60, rowWidth, height);
            var content = new Rect(0, 0, rowWidth, modifiers.Count * rowHeight);

            _scroll = GUI.BeginScrollView(
                viewport, _scroll, content,
                false, false, GUIStyle.none, GUIStyle.none
            );

            bool previousEnabled = GUI.enabled;

            try {
                GUI.enabled = previousEnabled && ModifierBindings.CanEditLevels;

                for (int i = 0; i < modifiers.Count; i++) {
                    var modifier = modifiers[i];
                    var data = modifier.data;

                    if (data == null)
                        continue;

                    string name = DisplayName(data);
                    var rect = new Rect(0, i * rowHeight, rowWidth, rowHeight);
                    bool rightClick = GUI.enabled &&
                                      Event.current.type == EventType.MouseDown &&
                                      Event.current.button == 1 &&
                                      rect.Contains(Event.current.mousePosition);

                    if (rightClick) {
                        EditLevel(modifier, 1, _overdrive);
                        Event.current.Use();
                    }

                    if (GUI.Button(rect, $"{name} : {modifier.levelInSurvival}", _row))
                        EditLevel(modifier, 0, _overdrive);
                }
            }
            finally {
                GUI.enabled = previousEnabled;
                GUI.EndScrollView();
            }
        }

        internal static string DisplayName(ModifierData data) {
            string title = data.title;
            if (!string.IsNullOrWhiteSpace(title))
                return title;

            string name = data.name;

            return string.IsNullOrWhiteSpace(name)
                ? data.key
                : name;
        }

        internal static void EditLevel(Modifier modifier, int button, bool overdrive) {
            var handle = new Mods(modifier.data.key);
            if (button == 0 && (overdrive || modifier.levelInSurvival < modifier.data.maxLevel))
                handle.Add(1, GameMode.Wave, overdrive);
            else if (button == 1 && modifier.levelInSurvival > 0)
                handle.Subtract(1, GameMode.Wave, true);
        }
    }

    [HarmonyPatch(typeof(VersionNumberTextMesh), "Start")]
    internal static class MenuVersionHint {
        private const string Hint = "\n<color=red>ModifierModifier " + ModInfo.Version + " by " + ModInfo.Author
                                    + " · <color=white>Insert</color> toggles the menu</color>";

        private static void Postfix(VersionNumberTextMesh __instance) => Show(__instance);

        internal static void Show(VersionNumberTextMesh version) {
            if (version.textMesh != null && !string.IsNullOrEmpty(version.textMesh.text) &&
                !version.textMesh.text.Contains(Hint))
                version.textMesh.text += Hint;
        }

        internal static void Clear() {
            foreach (var version in Resources.FindObjectsOfTypeAll<VersionNumberTextMesh>())
                if (version.textMesh != null && version.textMesh.text != null && version.textMesh.text.Contains(Hint))
                    version.textMesh.text = version.textMesh.text.Replace(Hint, "");
        }
    }
}