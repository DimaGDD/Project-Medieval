using System.Collections.Generic;
using UnityEngine;

namespace Game.Features.MagicSystem.Surfaces
{
    internal sealed class SurfacePool
    {
        private readonly Stack<SurfaceView> _common = new();
        private readonly Dictionary<SurfaceView, Stack<SurfaceView>> _custom = new();

        public void Prewarm(Transform root, SurfaceLibrary library)
        {
            if (library.Material)
                for (int i = 0; i < SurfaceManager.Limit; i++)
                {
                    var view = new GameObject("Surface view").AddComponent<SurfaceView>();
                    view.transform.SetParent(root, false);
                    view.Build(library.Material);
                    view.gameObject.SetActive(false);
                    _common.Push(view);
                }
            foreach (var def in library.Definitions)
            {
                if (!def.Prefab || _custom.ContainsKey(def.Prefab)) continue;
                var stack = _custom[def.Prefab] = new Stack<SurfaceView>();
                for (int i = 0; i < SurfaceManager.Limit; i++)
                {
                    var view = Object.Instantiate(def.Prefab, root);
                    view.gameObject.SetActive(false);
                    stack.Push(view);
                }
            }
        }

        private Stack<SurfaceView> Group(SurfaceInstance z) => z.Definition.Prefab ? _custom[z.Definition.Prefab] : _common;

        public SurfaceView Rent(SurfaceInstance z)
        {
            if (!Group(z).TryPop(out var view)) return null;
            view.Show(z);
            return view;
        }

        public void Return(SurfaceInstance z)
        {
            if (!z.View) return;
            z.View.Hide();
            Group(z).Push(z.View);
            z.View = null;
        }
    }
}
