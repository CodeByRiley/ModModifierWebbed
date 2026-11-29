using ModModWebbed.API;
using ModModWebbed.Examples;

namespace ModModWebbed {
    public partial class ModModWebbed {
        private static EnhancedMovement _enhancedMovement;
        partial void RegisterExamples() {
            _enhancedMovement = new EnhancedMovement();
            _enhancedMovement.Register();
            new DeepPockets().Register();
            new Overclocked().Register();
            new Superconductor().Register();
            new BulletTime().Register();
            new Ricochet().Register();
            new ElasticWebbing().Register();
            new Featherweight().Register();
            new HeavyImpact().Register();
            new GlassCannon().Register();
            new ChainReaction().Register();
            new SecondWind().Register();
        }

        partial void ReleaseExamples() {
            _enhancedMovement?.ReleaseIcon();
            _enhancedMovement = null;
            ExampleModifier.ReleaseIcon();
        }
    }
}
