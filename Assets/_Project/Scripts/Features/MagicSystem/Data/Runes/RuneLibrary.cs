using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Features.MagicSystem.Data.Runes
{
    [CreateAssetMenu(fileName = "RuneLibrary", menuName = "Game/Magic/Rune Library")]
    public class RuneLibrary : ScriptableObject
    {
        [SerializeField] private List<RuneDefinition> _runes;

        private Dictionary<string, RuneDefinition> _byId;
        private readonly List<string> _validationErrors = new List<string>();
        private bool _isValid = true;

        public IReadOnlyList<RuneDefinition> Runes => _runes;
        public bool IsValid => _isValid;
        public IReadOnlyList<string> ValidationErrors => _validationErrors;

        public RuneDefinition GetById(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                Debug.LogError("[RuneLibrary] Id is null or whitespace.", this);
                return null;
            }

            if (_byId == null)
            {
                _byId = new Dictionary<string, RuneDefinition>(StringComparer.Ordinal);
            }

            if (_byId.TryGetValue(id, out var rune))
            {
                return rune;
            }

            Debug.LogError($"[RuneLibrary] Unknown rune id '{id}'.", this);
            return null;
        }

        public IReadOnlyList<RuneDefinition> GetAll()
        {
            if (_runes == null)
            {
                return Array.Empty<RuneDefinition>();
            }
            return _runes;
        }

        public IReadOnlyList<RuneDefinition> GetByCategory(RuneCategory category)
        {
            var result = new List<RuneDefinition>();
            if (_runes != null)
            {
                for (int i = 0; i < _runes.Count; i++)
                {
                    var rune = _runes[i];
                    if (rune != null && rune.Category == category)
                    {
                        result.Add(rune);
                    }
                }
            }
            return result;
        }

        public void RebuildIndex()
        {
            if (_byId == null)
            {
                _byId = new Dictionary<string, RuneDefinition>(StringComparer.Ordinal);
            }
            else
            {
                _byId.Clear();
            }

            _validationErrors.Clear();
            _isValid = true;

            if (_runes == null)
            {
                return;
            }

            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            var seenErrors = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < _runes.Count; i++)
            {
                var rune = _runes[i];
                if (rune == null)
                {
                    Debug.LogWarning("[RuneLibrary] Null rune entry skipped.", this);
                    continue;
                }

                var id = rune.Id;
                if (string.IsNullOrWhiteSpace(id))
                {
                    _isValid = false;
                    if (seenErrors.Add(string.Empty))
                    {
                        _validationErrors.Add(string.Empty);
                    }
                    continue;
                }

                if (_byId.ContainsKey(id))
                {
                    Debug.LogError($"[RuneLibrary] Duplicate rune id '{id}'.", this);
                    _isValid = false;
                    if (seenErrors.Add(id))
                    {
                        _validationErrors.Add(id);
                    }
                    continue;
                }

                if (seenIds.Contains(id))
                {
                    // already handled as duplicate above; safety
                }
                seenIds.Add(id);
                _byId[id] = rune;
            }
        }

        private void OnEnable()
        {
            RebuildIndex();
        }

        private void OnValidate()
        {
            RebuildIndex();
        }
    }
}