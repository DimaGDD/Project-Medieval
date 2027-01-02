using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using UnityEngine;

namespace Game.Features.MagicSystem.Surfaces
{
    // Broad phase sensor. Precise area membership is reconciled across all colliders.
    public sealed class SurfaceTrigger : MonoBehaviour
    {
        private SurfaceManager _world;
        private SurfaceInstance _zone;
        // A thin convex disk stops ground-directed shots without catching shots above a puddle.
        internal static Mesh Disk()
        {
            const int n = 48;
            var vertices = new Vector3[n * 2 + 2];
            var indices = new int[n * 12];
            vertices[2*n + 1] = Vector3.up;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n;
                vertices[i] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                vertices[i+n] = vertices[i] + Vector3.up;
                int j = (i+1) % n, k = i*12;
                indices[k] = 2*n; indices[k+1] = i; indices[k+2] = j;
                indices[k+3] = 2*n+1; indices[k+4] = j+n; indices[k+5] = i+n;
                indices[k+6] = i; indices[k+7] = i+n; indices[k+8] = j;
                indices[k+9] = j; indices[k+10] = i+n; indices[k+11] = j+n;
            }
            return new Mesh { name = "Surface contact disk", vertices = vertices, triangles = indices };
        }

        internal void Init(SurfaceManager world, SurfaceInstance zone, Mesh disk)
        {
            _world = world;
            _zone = zone;
            var rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            var bounds = gameObject.AddComponent<MeshCollider>();
            bounds.convex = true;
            bounds.sharedMesh = disk;
            bounds.isTrigger = true;
        }

        internal void Resize()
        {
            transform.localScale = new Vector3(_zone.Radius, .12f, _zone.Radius);
        }

        private void OnTriggerEnter(Collider other) => _world.Dirty = true;
        private void OnTriggerExit(Collider other) => _world.Dirty = true;

        internal SurfaceHandle Handle => _zone.Handle;
        internal bool Accepts(MagicTag tags) => _zone.Active && _world.Select(_zone, tags);
        internal void Hit(MagicTag tags, float damage, Vector3 point, IDamageSource source) =>
            _world.Strike(_zone.Handle, tags, damage, point, source);
    }
}
