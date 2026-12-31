using UnityEngine;

namespace Game.Features.MagicSystem.Presentation
{
    public sealed class ProjectileView : MonoBehaviour
    {
        private TrailRenderer _trail;

        internal ProjectileView Initialize(Material core, Material trail)
        {
            var light = new GameObject("Ember");
            light.transform.SetParent(transform, false);
            light.transform.localScale = Vector3.one * 0.14f;
            light.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            light.AddComponent<MeshRenderer>().sharedMaterial = core;
            _trail = gameObject.AddComponent<TrailRenderer>();
            _trail.sharedMaterial = trail;
            _trail.time = 0.26f;
            _trail.minVertexDistance = 0.035f;
            _trail.startWidth = 0.16f;
            _trail.endWidth = 0;
            _trail.numCapVertices = 4;
            _trail.emitting = false;
            return this;
        }

        internal void Begin()
        {
            _trail.Clear();
            _trail.emitting = true;
        }

        internal void End()
        {
            _trail.emitting = false;
            _trail.Clear();
        }
    }
}
