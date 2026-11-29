namespace ModModWebbed.API {
    public class ModifierTranslation {
        public string Title { get; set; }
        public string Description { get; set; }
        public string DescriptionPlus { get; set; }
    }

    public class ModifierLocale 
        : Dictionary<string, ModifierTranslation> {
    
        public ModifierLocale()
            : base(StringComparer.OrdinalIgnoreCase) {
        }
    }
}

