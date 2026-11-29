using ModModWebbed.API;

namespace ModModWebbed.Examples {
    internal sealed class ElasticWebbing : ExampleModifier, IWebModifier {
        protected override string Id => "elasticWebbing";
        public override string Title => "Elastic Webbing";
        public override string Description => "Webs can reach 20% farther.";
        public override string DescriptionPlus => "Adds another 20% of launch distance.";
        public float ModifyWebValue(WebMaker web, WebProperty property, float value, int level) =>
            property == WebProperty.LaunchDistance ? value * (1f + level * 0.2f) : value;
    }
}
