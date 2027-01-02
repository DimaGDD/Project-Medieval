using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Features.MagicSystem.Surfaces
{
    public sealed class SurfaceView : MonoBehaviour
    {
        private readonly Renderer[] _layers = new Renderer[8];
        private MaterialPropertyBlock _properties;
        private ParticleSystem[] _particles;

        internal void Build(Material material)
        {
            _properties = new MaterialPropertyBlock();
            for (int i = 0; i < _layers.Length; i++)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.GetComponent<Collider>().enabled = false;
                quad.transform.SetParent(transform, false);
                quad.transform.localRotation = Quaternion.Euler(90, 0, 0);
                var r = _layers[i] = quad.GetComponent<Renderer>();
                r.sharedMaterial = material;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        internal void Show(SurfaceInstance z)
        {
            var def = z.Definition;
            transform.position = z.Position + Vector3.up * .025f;
            transform.localScale = new Vector3(2 * z.Radius, 1, 2 * z.Radius);
            gameObject.SetActive(true);
            if (_properties == null) return;
            int layers = def.Kind switch { SurfaceKind.Steam => 8, SurfaceKind.Fire => 5, _ => 1 };
            for (int i = 0; i < _layers.Length; i++)
            {
                var r = _layers[i];
                r.enabled = i < layers;
                if (!r.enabled) continue;
                float level = (float)i / layers;
                r.transform.localPosition = Vector3.up * (level * def.Height);
                _properties.SetColor("_Tint", def.Tint);
                _properties.SetFloat("_Kind", (int)def.Kind);
                _properties.SetFloat("_Level", level);
                r.SetPropertyBlock(_properties);
            }
        }

        internal void Hide()
        {
            if (_properties == null)
            {
                _particles ??= GetComponentsInChildren<ParticleSystem>(true);
                foreach (var particle in _particles) particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            gameObject.SetActive(false);
        }
    }
}
