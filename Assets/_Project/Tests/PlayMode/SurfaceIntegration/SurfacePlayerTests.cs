#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.LevelingSystem;
using Game.Features.LevelingSystem.Combat;
using Game.Features.MagicSystem.Reactions;
using Game.Features.MagicSystem.Execution;
using Game.Features.MagicSystem.Graph;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Surfaces;
using Game.Features.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.SurfaceIntegration.Tests
{
    public sealed class SurfacePlayerTests
    {
        private GameObject _root, _player;
        private SurfaceManager _world;
        private PlayerMovement _movement;
        private PlayerHealth _health;
        private SO_MovementSettings _settings;
        private SO_CharacterClass _class;
        private Vector3 _ground;
        private sealed class Owner : IDamageSource
        {
            public GameObject SourceObject { get; set; }
            public Faction Faction { get; set; }
            public MagicTag Tags => MagicTag.None;
        }

        private static void Set(object obj, string field, object value) =>
            obj.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(obj, value);

        [SetUp]
        public void Setup()
        {
            _ground = new Vector3(100, 100, 100);
            _root = new GameObject("Surface integration");
            var floor = new GameObject("Floor");
            floor.transform.SetParent(_root.transform);
            floor.transform.position = _ground - Vector3.up * .5f;
            floor.AddComponent<BoxCollider>().size = new Vector3(30, 1, 30);
            if (!Camera.main)
            {
                var camera = new GameObject("Test camera");
                camera.transform.SetParent(_root.transform);
                camera.tag = "MainCamera";
                camera.AddComponent<Camera>();
            }
            _world = _root.AddComponent<SurfaceManager>();
            var lib = AssetDatabase.LoadAssetAtPath<SurfaceLibrary>("Assets/_Project/Data/Magic/Surfaces/SurfaceLibrary.asset");
            Assert.True(_world.Initialize(lib));
            _player = new GameObject("Player");
            _player.SetActive(false);
            _player.transform.SetParent(_root.transform);
            _player.transform.position = _ground + Vector3.up;
            _player.layer = 6;
            _class = ScriptableObject.CreateInstance<SO_CharacterClass>();
            var entries = new List<SO_CharacterClass.StatEntry> { new() { _type = StatType.MaxHealth, _value = 500 } };
            for (int i = 0; i < 9; i++)
                entries.Add(new SO_CharacterClass.StatEntry { _type = ((DamageType)i).ToReductionStat(), _value = 40 });
            Set(_class, "_baseStats", entries);
            Set(_player.AddComponent<CharacterStats>(), "_characterClass", _class);
            _health = _player.AddComponent<PlayerHealth>();
            _player.AddComponent<PlayerInputHandler>();
            _movement = _player.AddComponent<PlayerMovement>();
            _settings = ScriptableObject.CreateInstance<SO_MovementSettings>();
            Set(_movement, "_movementData", _settings);
            _player.SetActive(true);
            Physics.SyncTransforms();
        }

        [TearDown]
        public void Cleanup()
        {
            _world.ResetWorld();
            Object.Destroy(_root);
            Object.Destroy(_settings);
            Object.Destroy(_class);
        }

        private SurfaceHandle Add(string id, Faction team = Faction.Enemy)
        {
            var owner = new Owner { SourceObject = _root, Faction = team };
            Assert.True(_world.TryCreate(new SurfaceRequest(id, _ground, _root, owner), out var handle));
            return handle;
        }

        [Test]
        public void ShieldAbsorbsAfterBlockBeforeHealth()
        {
            var executor = _player.AddComponent<SpellExecutor>();
            executor.World = _world.GetComponent<MagicTickManager>();
            var shield = new EffectGraph(new DeliveryNode(DeliveryType.Shield, 0, 0, 0, 10, 1, 0, 50),
                null, null, null, MagicTag.Shield);
            var handle = executor.StartCast(shield, new CastContext(new Owner { SourceObject = _player },
                _player.transform.position, Vector3.zero));
            var hit = new DamageContext { BaseAmount = 100, Type = DamageType.Fire, Target = _player,
                IsDodged = true, IsBlocked = true };
            float hp = _health.CurrentHealth;
            Assert.Zero(_health.TakeDamage(hit).FinalDamage);
            var receiver = _player.GetComponent<ShieldReceiver>();
            Assert.AreEqual(50, receiver.RemainingAbsorb);
            hit.IsDodged = false;
            Assert.Zero(_health.TakeDamage(hit).FinalDamage);
            Assert.AreEqual(hp, _health.CurrentHealth);
            float left = receiver.RemainingAbsorb;
            Assert.That(left, Is.InRange(.01f, 49.99f));
            hit.IsBlocked = false;
            float expected = (50 - left) * 2 - left;
            Assert.AreEqual(expected, _health.TakeDamage(hit).FinalDamage, .001f);
            Assert.AreEqual(hp - expected, _health.CurrentHealth, .001f);
            Assert.False(handle.Active);
        }

        [Test]
        public void MovementUsesOneMultiplierPerKindAndRestoresGrip()
        {
            var water = Add("Water");
            var second = Add("Water");
            var ice = Add("Ice");
            Assert.AreEqual(.52f, _movement.TerrainSpeed, .0001f);
            Assert.AreEqual(.3f, _movement.Grip, .0001f);
            var speed = Vector3.right * 5;
            Assert.Greater(_movement.TerrainVelocity(speed, Vector3.zero, .1f).x, 0);
            _world.Remove(ice);
            _world.Remove(second);
            Assert.AreEqual(.8f, _movement.TerrainSpeed, .0001f);
            Assert.AreEqual(4f, _movement.TerrainVelocity(Vector3.zero, speed, .1f).x);
            _world.Remove(water);
            Assert.AreEqual(1, _movement.TerrainSpeed);
            Add("Oil");
            Assert.AreEqual(.6f, _movement.Grip, .0001f);
            _world.ResetWorld();
            Assert.AreEqual(1, _movement.Grip);
        }

        [Test]
        public void DarkReducesAllNineAndLightChecksUndeadFirst()
        {
            var dark = Add("Dark");
            for (int i = 0; i < 9; i++)
            {
                var hit = new DamageContext { Type = (DamageType)i, BaseAmount = 10, Target = _player };
                Assert.AreEqual(7.5f, _health.TakeDamage(hit).FinalDamage, .001f);
            }
            _world.Remove(dark);
            Assert.Zero(_health.ResistancePenalty);
            Add("Light", Faction.Player);
            float hp = _health.CurrentHealth;
            for (int i = 0; i < 10; i++) _world.Tick();
            Assert.AreEqual(hp + 5, _health.CurrentHealth, .001f);
            Set(_health, "_traits", (ulong)MagicTag.Undead);
            for (int i = 0; i < 10; i++) _world.Tick();
            Assert.AreEqual(hp + 2, _health.CurrentHealth, .001f);
        }
    }
}
#endif
