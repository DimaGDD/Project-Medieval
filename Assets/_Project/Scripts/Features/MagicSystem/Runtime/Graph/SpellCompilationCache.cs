using Game.Features.MagicSystem.Presets;

namespace Game.Features.MagicSystem.Graph
{
    public sealed class SpellCompilationCache
    {
        private readonly SpellAssembly _assembly;
        private bool _hasCached;
        private int _cachedVersion;
        private SpellCompilationResult _result;

        public SpellCompilationCache(SpellAssembly assembly)
        {
            if (assembly == null)
            {
                throw new System.ArgumentNullException(nameof(assembly));
            }
            _assembly = assembly;
        }

        public SpellCompilationResult GetOrCompile()
        {
            if (!_hasCached || _assembly.Version != _cachedVersion)
            {
                _result = SpellCompiler.Compile(_assembly);
                _cachedVersion = _assembly.Version;
                _hasCached = true;
            }
            return _result;
        }

        public void Invalidate()
        {
            _hasCached = false;
            _result = null;
        }
    }
}