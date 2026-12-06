using Game.Features.MagicSystem.Presets;

namespace Game.Features.MagicSystem.Graph
{
    public sealed class SpellCompilationCache
    {
        private readonly SpellAssembly _assembly;
        private bool _hasCached;
        private int _cachedVersion;
        private EffectGraph _graph;

        public SpellCompilationCache(SpellAssembly assembly)
        {
            if (assembly == null)
            {
                throw new System.ArgumentNullException(nameof(assembly));
            }
            _assembly = assembly;
        }

        public EffectGraph GetOrCompile()
        {
            if (!_hasCached || _assembly.Version != _cachedVersion)
            {
                var result = SpellCompiler.Compile(_assembly);
                _graph = result.IsSuccess ? result.Graph : null;
                _cachedVersion = _assembly.Version;
                _hasCached = true;
            }
            return _graph;
        }

        public void Invalidate()
        {
            _hasCached = false;
            _graph = null;
        }
    }
}