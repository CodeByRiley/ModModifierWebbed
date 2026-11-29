using ModModWebbed.UI;
using System.Reflection;
using UnityEngine;

namespace ModModWebbed.Utilities {
    public class SpriteLoader {
        public static Sprite LoadSprite(string path) {
            if (!File.Exists(path))
                throw new FileNotFoundException("Sprite not found.", path);

            var texture = new Texture2D(2, 2);

            if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(path))) {
                UnityEngine.Object.Destroy(texture);
                throw new InvalidDataException($"Invalid image: {path}");
            }

            texture.name = Path.GetFileNameWithoutExtension(path);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            var sprite = Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f
            );

            sprite.name = texture.name;

            return sprite;
        }
    
        public static Sprite LoadEmbeddedSprite(string name) {
            return LoadEmbeddedSprite(
                typeof(SpriteLoader).Assembly,
                $"ModModWebbed.UI.{name}.png"
            );
        }

        public static Sprite LoadEmbeddedSprite(Assembly assembly, string resource) {
            using (var stream = assembly.GetManifestResourceStream(resource)) {
                if (stream == null)
                    throw new FileNotFoundException(resource);

                using (var bytes = new MemoryStream()) {
                    stream.CopyTo(bytes);

                    var texture = new Texture2D(2, 2);

                    if (!ImageConversion.LoadImage(texture, bytes.ToArray(), true)) {
                        UnityEngine.Object.Destroy(texture);
                        throw new InvalidDataException(resource);
                    }

                    return Sprite.Create(
                        texture,
                        new Rect(0, 0, texture.width, texture.height),
                        new Vector2(0.5f, 0.5f),
                        100f
                    );
                }
            }
        }
    }
}

