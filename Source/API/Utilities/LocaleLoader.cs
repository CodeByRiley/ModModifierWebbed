using System;
using System.IO;
using System.Reflection;
using Newtonsoft.Json;

namespace ModModWebbed.API {
    public static class LocaleLoader {
        public static ModifierLocale Load(string path) {
            if (!File.Exists(path))
                throw new FileNotFoundException(
                    "Localisation file not found.", path
                );

            return Deserialize(File.ReadAllText(path));
        }

        public static ModifierLocale LoadEmbedded(
            Assembly assembly, string resource
        ) {
            if (assembly == null)
                throw new ArgumentNullException(nameof(assembly));

            using (var stream = assembly.GetManifestResourceStream(resource)) {
                if (stream == null)
                    throw new FileNotFoundException(
                        "Embedded Localisation resource not found.",
                        resource
                    );

                using (var reader = new StreamReader(stream))
                    return Deserialize(reader.ReadToEnd());
            }
        }

        public static ModifierLocale Deserialize(string json) {
            var locale = JsonConvert.DeserializeObject<ModifierLocale>(json);

            if (locale == null)
                throw new InvalidDataException(
                    "Invalid Localisation data."
                );

            return locale;
        }
    }
}