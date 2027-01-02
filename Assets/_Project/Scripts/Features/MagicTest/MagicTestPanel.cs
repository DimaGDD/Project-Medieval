using Game.Features.MagicSystem.Data.Runes;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Features.MagicTest
{
    [RequireComponent(typeof(MagicDebugCaster))]
    public sealed class MagicTestPanel : MonoBehaviour
    {
        private MagicDebugCaster _caster;
        private GUIStyle _text;
        private float _yaw;
        private Quaternion _home;
        private static readonly Color Ink = new Color(0.035f, 0.058f, 0.078f, 0.94f);
        private static readonly Color Gold = new Color(1f, 0.76f, 0.39f);
        private static readonly Color Mist = new Color(0.76f, 0.84f, 0.86f);

        private void Start()
        {
            _caster = GetComponent<MagicDebugCaster>();
            _home = _caster.Sight.transform.rotation;
        }

        private void ResetRange()
        {
            _yaw = 0;
            _caster.ResetRange();
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (!_caster.Ready || keys == null) return;
            if (keys.xKey.wasPressedThisFrame) _caster.StopChannel();
            if (keys.spaceKey.wasPressedThisFrame) _caster.Cast();
            if (keys.wKey.wasPressedThisFrame) _caster.Targets[0].Soak(_caster);
            if (keys.qKey.wasPressedThisFrame) Cycle();
            if (keys.eKey.wasPressedThisFrame) _caster.Place();
            if (keys.lKey.wasPressedThisFrame) _caster.Bolt();
            if (keys.kKey.wasPressedThisFrame) _caster.Bolt(true);
            if (keys.uKey.wasPressedThisFrame) _caster.Targets[0].Undead ^= true;
            if (keys.fKey.wasPressedThisFrame) Team();
            if (keys.tabKey.wasPressedThisFrame) _caster.Focus = !_caster.Focus;
            if (keys.rKey.wasPressedThisFrame) ResetRange();
            int turn = (keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0);
            _yaw = Mathf.Clamp(_yaw + turn * Time.deltaTime * 34, -26, 26);
            _caster.Sight.transform.rotation = Quaternion.AngleAxis(_yaw, Vector3.up) * _home;
        }

        private void Cycle() => _caster.Selected = (Game.Features.MagicSystem.Surfaces.SurfaceKind)(((int)_caster.Selected + 1) % 8);

        private void Team()
        {
            var target = _caster.Targets[0];
            target.Team = (Game.Features.Core.Combat.Faction)((int)target.Team % 3 + 1);
        }

        private static void Box(Rect r, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private void Label(Rect r, string value, int size, Color color, bool bold = false)
        {
            _text.fontSize = size;
            _text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            _text.normal.textColor = color;
            GUI.Label(r, value, _text);
        }

        private bool Button(Rect r, string label, bool active = false)
        {
            var bg = active ? Gold : Ink;
            if (r.Contains(Event.current.mousePosition)) bg = Color.Lerp(bg, Color.white, 0.18f);
            Box(r, bg);
            Box(new Rect(r.x, r.yMax - 2, r.width, 2), active ? Color.white : Gold);
            Label(r, label, 15, active ? Ink : Mist, true);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        private static readonly string[] Forms = { "Огненные искры", "Луч", "Аура", "Зона", "Импульс", "Щит" };
        private static readonly string[] Info = { "3 × 24    /    Горение до 3 стаков    /    20 м",
            "20 урона/с    /    A и D для наведения", "20 урона/с    /    Радиус 9 м",
            "20 урона/с    /    Радиус 3 м    /    5 с", "20 урона    /    Радиус 9 м", "50 защиты    /    10 с" };

        private void OnGUI()
        {
            if (!_caster || !_caster.Ready) return;
            _text ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            var previous = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float w = Screen.width / scale, h = Screen.height / scale, x = w / 2, y = h / 2;
            Box(new Rect(x - 218, 18, 436, 84), Ink);
            Box(new Rect(x - 218, 18, 436, 2), Gold);
            Label(new Rect(x - 216, 26, 432, 40), Forms[(int)_caster.SelectedForm], 28, Gold, true);
            Label(new Rect(x - 215, 66, 430, 24), Info[(int)_caster.SelectedForm], 16, Mist);
            Box(new Rect(18, 236, 242, 310), Ink);
            for (int i = 0; i < Forms.Length; i++)
            {
                var type = (DeliveryType)i;
                int count = i == 0 ? _caster.Executor.Pool.ActiveCount : _caster.Registry.Count(type);
                if (Button(new Rect(26, 244 + i * 32, 226, 28), $"{Forms[i]}    ·    {count}",
                    type == _caster.SelectedForm)) _caster.SelectedForm = type;
            }
            if (Button(new Rect(26, 436, 226, 28), "X    Остановить канал")) _caster.StopChannel();
            if (Button(new Rect(26, 468, 110, 28), "Удар 30")) _caster.Strike(30);
            if (Button(new Rect(142, 468, 110, 28), "Смерть")) _caster.Strike(10000);
            Label(new Rect(20, 498, 238, 22), $"HP {_caster.Health:0}   Щит {_caster.Absorb:0}   {_caster.ShieldTime:0.0} с", 14, Gold);
            Label(new Rect(20, 520, 238, 22), $"Последняя зона   {_caster.ZoneTime:0.0} с", 14, Mist);

            foreach (var target in _caster.Targets)
            {
                if (!target.gameObject.activeSelf) continue;
                var p = _caster.Sight.WorldToScreenPoint(target.transform.position + Vector3.up * 1.35f);
                if (p.z <= 0) continue;
                float px = p.x / scale, py = h - p.y / scale;
                Box(new Rect(px - 72, py - 27, 144, 32), Ink);
                Label(new Rect(px - 72, py - 27, 144, 26), $"{target.name}   {target.Health:0} / 200", 14, Mist, true);
                Box(new Rect(px - 72, py, 144 * target.Health / 200f, 5), new Color(0.35f, 0.87f, 0.76f));
                if (target.View.Stacks > 0)
                    Label(new Rect(px - 75, py - 55, 150, 25), $"Горение  ×{target.View.Stacks}", 16, Gold, true);
                if (target.IsWet || target.IsBlind || target.PoisonStacks > 0 || target.ResistancePenalty > 0)
                    Label(new Rect(px - 120, py - 80, 240, 25),
                        (target.IsWet ? "Вода  " : "") + (target.IsBlind ? "Пар  " : "") +
                        (target.PoisonStacks > 0 ? $"Яд ×{target.PoisonStacks}  " : "") +
                        (target.ResistancePenalty > 0 ? $"−{target.ResistancePenalty:P0} защиты" : ""), 15, Mist, true);
            }

            Box(new Rect(x - 9, y - 1, 18, 2), Color.white);
            Box(new Rect(x - 1, y - 9, 2, 18), Color.white);
            Label(new Rect(x - 350, h - 158, 700, 28),
                $"A / D    Поворот прицела      W    Намочить A      Облаков пара создано    {_caster.SteamCount}", 15, Mist);
            if (_caster.World)
            {
                var a = _caster.Targets[0];
                Box(new Rect(18, 18, 242, 210), Ink);
                if (Button(new Rect(26, 26, 226, 32), $"Q    {_caster.Selected}    ›")) Cycle();
                if (Button(new Rect(26, 64, 226, 32), "E    Создать под прицелом")) _caster.Place();
                if (Button(new Rect(26, 102, 110, 32), "L  Молния")) _caster.Bolt();
                if (Button(new Rect(142, 102, 110, 32), "K  Огонь")) _caster.Bolt(true);
                if (Button(new Rect(26, 140, 226, 32), $"F    Команда A    {a.Team}")) Team();
                if (Button(new Rect(26, 178, 226, 32), "U    Нежить A", a.Undead)) a.Undead ^= true;
                float left = w - 260;
                Box(new Rect(left, 18, 242, 44 + 24 * _caster.World.Count), Ink);
                Label(new Rect(left, 22, 242, 30), $"Поверхности    {_caster.World.Count} / 10", 16, Gold, true);
                int row = 0;
                for (int i = 0; i < 10; i++)
                {
                    var z = _caster.World.At(i);
                    if (z == null || !z.Active) continue;
                    Label(new Rect(left, 52 + 24 * row++, 242, 24),
                        $"{z.Definition.Id}    R {z.Radius:0.0} м    {z.RemainingTime:0.0} с", 14, Mist);
                }
            }
            if (Button(new Rect(x - 392, h - 122, 318, 44),
                _caster.Focus ? "Tab    Homing → Split   /   Фокус" : "Tab    Split → Homing   /   Веер"))
                _caster.Focus = !_caster.Focus;
            if (Button(new Rect(x - 66, h - 122, 246, 44), "Пробел    Каст", true)) _caster.Cast();
            if (Button(new Rect(x + 188, h - 122, 204, 44), "R    Сброс")) ResetRange();
            if (Button(new Rect(x - 392, h - 66, 185, 36), "Движение", _caster.Moving))
            {
                _caster.Moving = !_caster.Moving;
                if (!_caster.Moving) _caster.Targets[0].Move(0);
            }
            if (Button(new Rect(x - 199, h - 66, 185, 36), "Стена", _caster.Wall.activeSelf))
                _caster.Wall.SetActive(!_caster.Wall.activeSelf);
            if (Button(new Rect(x - 6, h - 66, 208, 36), "Потеря цели A", _caster.LoseTarget))
                _caster.LoseTarget = !_caster.LoseTarget;
            if (Button(new Rect(x + 210, h - 66, 182, 36), "Только A", !_caster.Targets[1].gameObject.activeSelf))
            {
                bool show = !_caster.Targets[1].gameObject.activeSelf;
                _caster.Targets[1].gameObject.SetActive(show);
                _caster.Targets[2].gameObject.SetActive(show);
            }
            GUI.matrix = previous;
        }
    }
}
