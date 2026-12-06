using System;
using UnityEngine;
using Game.Features.Core.Tags;
using Game.Features.Core.Combat;
using Game.Features.MagicSystem.Statuses;

namespace Game.Features.MagicSystem.Data.Runes
{
    public abstract class RuneDefinition : ScriptableObject
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private string _displayName = string.Empty;
        [SerializeField] [TextArea] private string _description = string.Empty;
        [SerializeField] private Sprite _icon;
        [SerializeField] private int _weight = 1;
        [SerializeField] private ulong _tags;

        public string Id { get => _id; set => _id = value; }
        public string DisplayName { get => _displayName; set => _displayName = value; }
        public string Description { get => _description; set => _description = value; }
        public Sprite Icon { get => _icon; set => _icon = value; }
        public int Weight { get => _weight; set => _weight = value; }
        public MagicTag Tags { get => (MagicTag)_tags; set => _tags = (ulong)value; }

        public abstract RuneCategory Category { get; }

        public virtual void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(_id))
            {
                Debug.LogWarning($"[RuneDefinition] Id is empty on '{name}'.", this);
            }
        }
    }
}