using System;
using HarmonyLib;
using I2.Loc;

namespace ModModWebbed.API {
    internal static class ModifierLocalization {
        private static LanguageSourceData _source;
        
        private static readonly Action<LanguageSourceData> AddSource =
            AccessTools.MethodDelegate<Action<LanguageSourceData>>(
                AccessTools.Method(
                    typeof(LocalizationManager),
                    "AddSource",
                    new[] { typeof(LanguageSourceData) }
                )
            );

        private static readonly Action<LanguageSourceData> RemoveSource =
            AccessTools.MethodDelegate<Action<LanguageSourceData>>(
                AccessTools.Method(
                    typeof(LocalizationManager),
                    "RemoveSource",
                    new[] { typeof(LanguageSourceData) }
                )
            );
        
        private static LanguageSourceData GetSource() {
            if (_source != null)
                return _source;

            var source = new LanguageSourceData();

            foreach (var nativeSource in LocalizationManager.Sources) {
                foreach (var language in nativeSource.mLanguages) {
                    source.AddLanguage(
                        language.Name,
                        language.Code
                    );
                }
            }

            AddSource(source);

            _source = source;

            return _source;
        }
        
        private static string ResolveTranslation(
            ModifierLocale locale,
            string language,
            string fallback,
            Func<ModifierTranslation, string> selector
        ) {
            if (locale != null &&
                locale.TryGetValue(language, out var translation) &&
                translation != null) {

                string value = selector(translation);

                if (value != null)
                    return value;
            }

            if (locale != null && locale.TryGetValue("en", out var english) && english != null)
                return selector(english) ?? fallback ?? string.Empty;
            return fallback ?? string.Empty;
        }
        
        internal static LocalizedString Register(
            string key,
            string property,
            string fallback,
            ModifierLocale locale,
            Func<ModifierTranslation, string> selector
        ) {
            var source = GetSource();

            string termKey = $"ModModWebbed/{key}/{property}";

            var term = source.GetTermData(termKey)
                       ?? source.AddTerm(termKey, eTermType.Text);

            for (int i = 0; i < source.mLanguages.Count; i++) {
                string code = source.mLanguages[i].Code;

                string translation = ResolveTranslation(
                    locale,
                    code,
                    fallback,
                    selector
                );

                term.SetTranslation(i, translation);
            }

            return new LocalizedString {
                mTerm = termKey
            };
        }
        
        internal static void Clear() {
            if (_source == null)
                return;

            RemoveSource(_source);

            _source = null;
        }
    }
}