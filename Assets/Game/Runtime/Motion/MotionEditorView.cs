using System;
using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Game
{
    /// <summary>What the motion editor shows and how it is used: the body is taken hold of directly; movements are on the left, what can be done with the held part on the right, frames below.</summary>
    public sealed partial class MotionEditor
    {
        private const float Left = 250f, Right = 320f, Low = 190f;
        private const float RoughTurn = 600f; // degrees a second, gained or lost within one frame
        private static readonly float[] Speeds = { .1f, .25f, .5f, 1f };
        private static readonly Color[] AxisColors = { new Color(1f, .38f, .35f), new Color(.45f, .9f, .4f), new Color(.4f, .65f, 1f) };
        private static readonly (string title, Movement first, Movement last)[] Groups =
        {
            ("Moving", Movement.Stand, Movement.WalkArmed), ("Sword", Movement.Draw, Movement.Ready), ("Fight steps", Movement.StepForward, Movement.StepRight),
            ("Guards", Movement.GuardAbove, Movement.GuardUpperLeft), ("Cuts", Movement.CutAbove, Movement.Thrust), ("Being hit", Movement.Hit, Movement.Fall)
        };
        private static readonly string[] Names = Array.ConvertAll((Movement[])Enum.GetValues(typeof(Movement)), m => Words(m.ToString()).Replace("armed", "with sword"));
        private static readonly string[] PartNames = Array.ConvertAll((BodyPart[])Enum.GetValues(typeof(BodyPart)), PartName);

        private static readonly (string name, float yaw)[] Views = { ("Front", 180f), ("Left side", 90f), ("Right side", 270f), ("Back", 0f) };

        private enum Grip { None, Orbit, Frames, Dot, Bar }

        private Board _board;
        private Grip _grip;
        private int _group, _choosing = -1;
        /// <summary>The hand looked at from near, with its fingers; null for the whole body.</summary>
        private BodyPart? _hand;
        private int _shownAxis = -1;
        private float _value;
        private bool _allJoints;
        private int _axis;
        private Vector3 _pulled;
        private Vector2 _lastMouse;
        private float _heldFor;
        private bool _moved;
        private float _yaw = 205f, _pitch = 6f, _distance = 3.1f;
        private Vector3 _look = new Vector3(0f, .95f, 0f);
        private float[] _rough = Array.Empty<float>();
        private string[] _roughPart = Array.Empty<string>();

        private static string Words(string name) => Regex.Replace(name, "(?<=[a-z])([A-Z])", m => " " + m.Value.ToLowerInvariant());

        private static string PartName(BodyPart part)
        {
            if (part >= BodyPart.RightThumb1)
            {
                string name = part.ToString();
                string[] joints = name.Contains("Thumb") ? new[] { "base", "middle", "tip" } : new[] { "knuckle", "middle", "tip" };
                return Words(name.Substring(0, name.Length - 1)).Replace("little", "little finger") + ", " + joints[name[name.Length - 1] - '1'];
            }
            return Words(part.ToString()).Replace("Spine", "Lower back").Replace("Upper chest", "Upper back").Replace("Chest", "Middle back")
                .Replace("shoulder", "collarbone").Replace("upper arm", "shoulder").Replace("lower arm", "elbow").Replace("upper leg", "hip").Replace("lower leg", "knee");
        }

        // ---- input

        private void ReadKeys()
        {
            Keyboard keys = Keyboard.current;
            if (keys == null) return;
            bool control = keys.ctrlKey.isPressed;
            if (keys.escapeKey.wasPressedThisFrame) Application.Quit();
            if (keys.spaceKey.wasPressedThisFrame) _playing = !_playing;
            StepWith(keys.rightArrowKey, 1);
            StepWith(keys.leftArrowKey, -1);
            if (control && keys.zKey.wasPressedThisFrame) GoBack(_undo, _redo);
            if (control && keys.yKey.wasPressedThisFrame) GoBack(_redo, _undo);
            if (control && keys.cKey.wasPressedThisFrame) CopyPose();
            if (control && keys.vKey.wasPressedThisFrame) PastePose();
            if (_live != null) return;
            if (keys.deleteKey.wasPressedThisFrame) DeleteFrame();
            if (keys.insertKey.wasPressedThisFrame) AddFrame();
            if (keys.jKey.wasPressedThisFrame) NextRough();
            _original = keys.oKey.isPressed;
        }

        private void StepWith(KeyControl key, int by)
        {
            if (key.wasPressedThisFrame) _heldFor = -.35f;
            else if (!key.isPressed || (_heldFor += Time.unscaledDeltaTime) < .05f) return;
            else _heldFor = 0f;
            GoTo(Frame + by);
        }

        private void GoTo(int frame)
        {
            _playing = false;
            _chosenFrom = -1;
            _played = (frame % Frames + Frames) % Frames;
        }

        private void ReadMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            _board ??= new Board();
            _board.Take(mouse.position.ReadValue(), mouse.leftButton.wasPressedThisFrame, mouse.leftButton.isPressed, mouse.leftButton.wasReleasedThisFrame);
            Vector2 by = mouse.delta.ReadValue();
            if (_grip == Grip.Orbit && mouse.leftButton.isPressed) { _yaw += by.x * .3f; _pitch = Mathf.Clamp(_pitch - by.y * .3f, -20f, 88f); }
            if (mouse.rightButton.isPressed || mouse.middleButton.isPressed) _look -= _view.transform.rotation * new Vector3(by.x, by.y) * (_distance * .0011f);
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0f) _distance = Mathf.Clamp(_distance * (wheel > 0f ? .9f : 1.11f), .2f, 9f);
        }

        private void PlaceCamera()
        {
            // The picture lies between the panels, so nothing of the body hides behind them.
            float width = 1080f * Screen.width / Screen.height;
            _view.rect = new Rect(Left / width, Low / 1080f, (width - Left - Right) / width, 1f - Low / 1080f);
            Quaternion turn = Quaternion.Euler(_pitch, _yaw, 0f);
            _view.nearClipPlane = _hand.HasValue ? .02f : .1f;
            Vector3 look = _hand.HasValue ? _look + _pose.Bone(Finger(_hand.Value, 6)).position : _look;
            _view.transform.SetPositionAndRotation(look - turn * Vector3.forward * _distance, turn);
        }

        // ---- painting

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            _board ??= new Board();
            _board.Begin();
            if (_busy || _film == null) _board.Fill(new Rect(0f, 0f, _board.Width, 1080f), Board.Dark);
            if (_busy || _film == null) _board.Label(new Rect(_board.Width * .5f - 300f, 480f, 600f, 60f), "One moment, filming the movement...", 28, null, TextAnchor.MiddleCenter);
            else
            {
                Movement? chosen = Panels();
                if (!_playing && _live == null && !_original) Handles();
                UseGrip();
                if (chosen.HasValue) StartCoroutine(Choose(chosen.Value));
            }
            _board.End();
        }

        private Movement? Panels()
        {
            Movement? chosen = MovementList();
            Title();
            if (_live == null) JointPanel();
            Timeline();
            return chosen;
        }

        /// <summary>One group is open at a time, so there is never much to read.</summary>
        private Movement? MovementList()
        {
            Movement? chosen = null;
            _board.Panel(new Rect(0f, 0f, Left, 1080f - Low));
            float y = 10f;
            for (int g = 0; g < Groups.Length; g++)
            {
                (string title, Movement first, Movement last) = Groups[g];
                if (_board.Button(new Rect(8f, y, Left - 16f, 42f), (g == _group ? "-  " : "+  ") + title, false, 20, TextAnchor.MiddleLeft)) _group = g;
                y += 48f;
                if (g != _group) continue;
                for (Movement m = first; m <= last; m++, y += 40f)
                {
                    bool changed = m == _movement ? !_edit.IsEmpty : MotionLibrary.Find(m) != null;
                    if (_board.Button(new Rect(24f, y, Left - 32f, 36f), Names[(int)m], m == _movement, 17, TextAnchor.MiddleLeft)) chosen = m;
                    if (changed) _board.Dot(new Vector2(Left - 24f, y + 18f), 9f, m == _movement ? Color.black : Board.Accent);
                }
                y += 8f;
            }
            return chosen;
        }

        private void Title()
        {
            float x = Left + 20f, right = _board.Width - Right;
            _board.Label(new Rect(x, 8f, 460f, 42f), Names[(int)_movement], 30, null, TextAnchor.MiddleLeft, true);
            string state = _live != null ? "This is how it looks in the game" : _original ? "Before your changes" : _rough.Length > Frame && _rough[Frame] > 0f ? $"The {_roughPart[Frame]} jumps here" : "";
            _board.Label(new Rect(x, 50f, 700f, 26f), state, 18, _live == null && !_original ? Board.Alarm : Board.Quiet);
            float at = right - 8f;
            for (int i = Views.Length - 1; i >= 0; i--)
                if (Next(98f, Views[i].name, false)) { _yaw = Views[i].yaw; _pitch = 4f; WholeBody(); }
            at -= 14f;
            if (Next(108f, "Left fingers", _hand == BodyPart.LeftHand)) NearHand(BodyPart.LeftHand);
            if (Next(116f, "Right fingers", _hand == BodyPart.RightHand)) NearHand(BodyPart.RightHand);
            string hint = _live != null || _playing ? "" : _hand.HasValue ? "Take hold of a finger and bend it.  Drag beside it to look around." : "Take hold of any part of the body and pull.  Drag beside the body to look around it.";
            _board.Label(new Rect(x, 1080f - Low - 40f, right - x - 20f, 30f), hint, 19, Board.Quiet, TextAnchor.MiddleCenter);

            bool Next(float width, string text, bool on)
            {
                at -= width + 6f;
                return _board.Button(new Rect(at, 12f, width, 34f), text, on, 16);
            }
        }

        private static BodyPart Finger(BodyPart hand, int joint) => (hand == BodyPart.LeftHand ? BodyPart.LeftThumb1 : BodyPart.RightThumb1) + joint;

        private void WholeBody()
        {
            _hand = null;
            _distance = 3.1f;
            _look = new Vector3(0f, .95f, 0f);
            if (_part >= BodyPart.RightThumb1) _part = Movements.IsLeft(_part) ? BodyPart.LeftHand : BodyPart.RightHand;
        }

        private void NearHand(BodyPart hand)
        {
            if (_hand == hand) { WholeBody(); return; }
            _hand = _part = hand;
            _distance = .55f;
            _look = Vector3.zero;
        }

        private void JointPanel()
        {
            float x = _board.Width - Right, w = Right - 28f, y = 12f;
            _board.Panel(new Rect(x, 0f, Right, 1080f - Low));
            x += 14f;
            float half = w * .5f - 4f, second = x + w * .5f + 4f;
            _board.Label(new Rect(x, y, w, 36f), PartNames[(int)_part], 28, Board.Accent, TextAnchor.MiddleLeft, true);
            y += 44f;
            JointControl[] controls = JointControl.Of(_part);
            _shownAxis = -1;
            for (int i = 0; i < controls.Length; i++, y += 78f) Slider(new Rect(x, y, w, 70f), controls[i], i);
            y = 12f + 44f + 3f * 78f;
            if (_part == BodyPart.LeftHand && _holding.y >= 0f || _part == BodyPart.LeftLowerArm && _holding.y >= 0f)
                _board.Label(new Rect(x, _part == BodyPart.LeftHand ? y - 4f : y - 150f, w, 40f), _holding.y > .5f ? "It holds the sword: move the right hand." : "It holds the scabbard. Pull the elbow to move the arm.", 14, Board.Quiet, TextAnchor.UpperLeft);
            y += 22f;

            y += 14f;
            MotionKey key = _edit.KeyAt(Source);
            int spread = key != null ? key.spread : _spread;
            bool everywhere = spread >= MotionEdit.Everywhere;
            _board.Label(new Rect(x, y, w, 26f), "The change is for", 18);
            y += 30f;
            if (_board.Button(new Rect(x, y, w, 38f), "The whole movement", everywhere, 18)) SetSpread(MotionEdit.Everywhere);
            y += 43f;
            if (_board.Button(new Rect(x, y, w, 38f), "Here, blended into the rest", !everywhere && spread > 0, 18) && (everywhere || spread == 0)) SetSpread(MotionEdit.UsualSpread);
            y += 43f;
            if (_board.Button(new Rect(x, y, w, 38f), "This frame only", spread == 0, 18)) SetSpread(0);
            y += 43f;
            if (!everywhere && spread > 0)
            {
                if (_board.Button(new Rect(x, y, 44f, 34f), "-", false, 20)) SetSpread(Mathf.Max(1, spread - 1));
                _board.Label(new Rect(x + 44f, y, w - 88f, 34f), $"{spread} frames each way", 16, Board.Quiet, TextAnchor.MiddleCenter);
                if (_board.Button(new Rect(x + w - 44f, y, 44f, 34f), "+", false, 20)) SetSpread(spread + 1);
            }
            y += 56f;
            if (_board.Button(new Rect(x, y, half, 42f), "Undo", false, 18)) GoBack(_undo, _redo);
            if (_board.Button(new Rect(second, y, half, 42f), "Redo", false, 18)) GoBack(_redo, _undo);
            y += 48f;
            if (key != null && _board.Button(new Rect(x, y, w, 38f), "Remove the change on this frame", false, 17)) ClearFrame();
            y += 43f;
            if (!_edit.IsEmpty && _board.Button(new Rect(x, y, w, 38f), "Remove all changes here", false, 17)) ResetMovement();
            y += 43f;
            if (_board.Button(new Rect(x, y, w, 34f), _allJoints ? "Show fewer joints" : "Show all joints", false, 16)) _allJoints = !_allJoints;
            y += 44f;
            _board.Label(new Rect(x, y, w, 60f), "Hold O to see it before your changes.\nEverything is saved by itself.", 15, Board.Quiet, TextAnchor.UpperLeft);
        }

        /// <summary>One movement of one joint, from one end of its range to the other. The knob cannot leave the bar, and neither can the joint.</summary>
        private void Slider(Rect area, JointControl control, int index)
        {
            Ends(control, out float low, out float high);
            float value = Value(control);
            _board.Label(new Rect(area.x, area.y, area.width - 70f, 24f), control.Name, 17, AxisColors[index]);
            _board.Label(new Rect(area.xMax - 70f, area.y, 70f, 24f), $"{value:0}\u00b0", 19, null, TextAnchor.MiddleRight, true);
            var bar = new Rect(area.x + 34f, area.y + 27f, area.width - 68f, 26f);
            bool held = _grip == Grip.Bar && _axis == index, over = bar.Contains(_board.Mouse) && _grip == Grip.None;
            if (held || over) _shownAxis = index;
            _board.Remember("slider " + control.Name, bar.center);
            _board.Fill(bar, Board.Plain);
            float knob = Mathf.Lerp(bar.x + 6f, bar.xMax - 6f, Mathf.InverseLerp(low, high, value));
            _board.Fill(new Rect(bar.x, bar.yMax - 4f, knob - bar.x, 4f), AxisColors[index]);
            _board.Fill(new Rect(knob - 6f, bar.y - 3f, 12f, bar.height + 6f), held ? Board.Accent : over ? Color.white : Board.Quiet);
            if (_board.Button(new Rect(area.x, bar.y, 30f, bar.height), "-", false, 18)) Step(control, value - 1f);
            if (_board.Button(new Rect(area.xMax - 30f, bar.y, 30f, bar.height), "+", false, 18)) Step(control, value + 1f);
            _board.Label(new Rect(bar.x, bar.yMax, bar.width, 18f), $"{control.Low} {low:0}", 12, Board.Quiet);
            _board.Label(new Rect(bar.x, bar.yMax, bar.width, 18f), $"{high:0} {control.High}", 12, Board.Quiet, TextAnchor.MiddleRight);
            if (over && _board.Pressed)
            {
                _grip = Grip.Bar;
                _axis = index;
                _moved = false;
                _lastMouse = _board.Mouse;
                _value = value;
            }
            else if (held && _board.Held && _board.Mouse.x != _lastMouse.x)
            {
                if (!_moved) { Remember(); _moved = true; }
                _value = Mathf.Clamp(_value + (_board.Mouse.x - _lastMouse.x) * (high - low) / (bar.width - 12f), low, high);
                _lastMouse = _board.Mouse;
                SetValue(control, _value);
            }

            void Step(JointControl c, float to) { Remember(); SetValue(c, Mathf.Round(to)); Changed(); }
        }

        private void Timeline()
        {
            float top = 1080f - Low, x = 20f, w = _board.Width - 40f;
            _board.Panel(new Rect(0f, top, _board.Width, Low));
            float at = x;
            bool shift = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
            bool Next(float width, string text, bool on = false)
            {
                var area = new Rect(at, top + 12f, width, 40f);
                at += width + 8f;
                return _board.Button(area, text, on, 18);
            }
            if (Next(130f, _playing ? "Stop" : "Play", _playing)) _playing = !_playing;
            if (Next(54f, "<")) GoTo(Frame - 1);
            if (Next(54f, ">")) GoTo(Frame + 1);
            if (Next(120f, $"Speed {Speeds[_speed] * 100f:0}%")) _speed = (_speed + 3) % 4;
            _board.Label(new Rect(at, top + 12f, 150f, 40f), $"Frame {Frame + 1} of {Frames}", 18, Board.Quiet, TextAnchor.MiddleCenter);
            at += 170f;
            if (_live != null) { if (Next(220f, "Back to editing", true)) { _live = null; _played = 0f; } }
            else
            {
                int chosen = LastChosen - FirstChosen + 1;
                if (Next(160f, chosen > 1 ? $"Delete {chosen} frames" : "Delete frame")) DeleteFrame();
                if (Next(120f, "Add frame")) AddFrame();
                if (Next(120f, "Copy pose")) CopyPose();
                if (_hasCopy && Next(120f, "Paste pose")) PastePose();
                int jumps = 0;
                foreach (float r in _rough) if (r > 0f) jumps++;
                if (jumps > 0 && Next(190f, $"Go to a jump ({jumps})")) NextRough();
                at = x + w - 200f;
                if (Next(200f, "See it in the game")) StartCoroutine(TryInGame());
            }

            int count = Frames;
            float cell = Mathf.Min(44f, w / count);
            var bar = new Rect(x, top + 84f, cell * count, 56f);
            for (int i = 0; i < count; i++)
            {
                var area = new Rect(x + i * cell, bar.y, Mathf.Max(1f, cell - 1.5f), bar.height);
                bool rough = _live == null && i < _rough.Length && _rough[i] > 0f;
                _board.Fill(area, i == Frame ? Board.Accent : _chosenFrom >= 0 && i >= FirstChosen && i <= LastChosen ? new Color(.62f, .50f, .26f) : rough ? new Color(.62f, .24f, .22f) : Board.Plain);
                if (_live == null && _edit.KeyAt(_edit.SourceOf(i)) != null) _board.Dot(new Vector2(area.center.x, bar.y + 40f), 9f, i == Frame ? Color.black : Board.Accent);
                if (cell > 26f || i % 5 == 0) _board.Label(new Rect(area.x, bar.y - 20f, 40f, 18f), (i + 1).ToString(), 12, Board.Quiet);
            }
            _board.Label(new Rect(x, bar.yMax + 8f, w, 24f), "Yellow mark: changed by you     Red: a joint jumps     Shift + click: choose several frames", 14, Board.Quiet);
            if (_board.Pressed && new Rect(bar.x, bar.y - 20f, bar.width, bar.height + 20f).Contains(_board.Mouse))
            {
                _grip = Grip.Frames;
                _choosing = shift ? _chosenFrom >= 0 ? _chosenFrom : Frame : -1;
            }
            if (_grip == Grip.Frames) { GoTo(Mathf.Clamp((int)((_board.Mouse.x - x) / cell), 0, count - 1)); _chosenFrom = _choosing; }
        }

        // ---- the body in the middle

        /// <summary>The joints one needs most; the others are there on request.</summary>
        private bool Shown(BodyPart p) =>
            _hand.HasValue ? p == _hand || p == _hand - 1 || p >= BodyPart.RightThumb1 && Movements.IsLeft(p) == (_hand == BodyPart.LeftHand) :
            p < BodyPart.RightThumb1 && (_allJoints || IsEnd(p) || IsMiddle(p) || p == BodyPart.Hips || p == BodyPart.UpperChest || p == BodyPart.Head);

        private static BodyPart Above(BodyPart p) =>
            p == BodyPart.RightShoulder || p == BodyPart.LeftShoulder ? BodyPart.UpperChest : p == BodyPart.RightUpperLeg || p == BodyPart.LeftUpperLeg ? BodyPart.Hips :
            p >= BodyPart.RightThumb1 && (p - BodyPart.RightThumb1) % 3 == 0 ? Movements.IsLeft(p) ? BodyPart.LeftHand : BodyPart.RightHand : p - 1;

        /// <summary>What the mouse would take hold of: a joint, or else the part of the body under it, which is moved by its far end.</summary>
        private BodyPart? UnderMouse()
        {
            if (_board.Over) return null;
            BodyPart? found = null;
            float nearest = 24f;
            for (BodyPart p = BodyPart.Hips; p <= BodyPart.LeftLittle3; p++)
            {
                if (!Shown(p) || !Seen(p, out Vector2 at)) continue;
                float gap = Vector2.Distance(at, _board.Mouse);
                if (gap < nearest) { nearest = gap; found = p; }
            }
            if (found.HasValue || _hand.HasValue) return found;
            nearest = 26f;
            for (BodyPart p = BodyPart.Spine; p <= BodyPart.LeftFoot; p++)
            {
                if (!Seen(Above(p), out Vector2 a) || !Seen(p, out Vector2 b)) continue;
                float gap = Distance(_board.Mouse, a, b);
                if (gap >= nearest) continue;
                nearest = gap;
                found = Shown(p) ? p : p == BodyPart.Neck ? BodyPart.Head : p < BodyPart.UpperChest || p == BodyPart.RightShoulder || p == BodyPart.LeftShoulder || p == BodyPart.RightUpperArm || p == BodyPart.LeftUpperArm ? BodyPart.UpperChest : BodyPart.Hips;
            }
            return found;
        }

        private void Handles()
        {
            if (_shownAxis >= 0) Ring(JointControl.Of(_part)[_shownAxis], AxisColors[_shownAxis]);
            BodyPart? near = _grip == Grip.None ? UnderMouse() : null;
            Limb(_part, Board.Accent, 5f);
            if (near.HasValue && near != _part) Limb(near.Value, Color.white, 4f);
            for (BodyPart p = BodyPart.Hips; p <= BodyPart.LeftLittle3; p++)
                if (Shown(p) && Seen(p, out Vector2 at)) _board.Dot(at, p == _part ? 16f : p == near ? 14f : 9f, p == _part ? Board.Accent : p == near ? Color.white : new Color(.6f, .8f, 1f, .75f));
            if (near.HasValue && Seen(near.Value, out Vector2 named)) _board.Label(new Rect(named.x + 18f, named.y - 30f, 220f, 26f), PartNames[(int)near.Value], 19, null, TextAnchor.MiddleLeft, true);

            if (!_board.Pressed || _board.Over || _grip != Grip.None) return;
            _moved = false;
            _lastMouse = _board.Mouse;
            if (near.HasValue)
            {
                _part = near.Value;
                _grip = Grip.Dot;
                _pulled = Place(_part) - OnPlane(Place(_part));
            }

            void Limb(BodyPart p, Color color, float width)
            {
                if (p != BodyPart.Hips && Seen(Above(p), out Vector2 a) && Seen(p, out Vector2 b)) _board.Line(a, b, color, width);
            }
        }

        /// <summary>Shows on the body which way the slider under the mouse turns the joint.</summary>
        private void Ring(JointControl control, Color color)
        {
            Transform bone = _pose.Bone(control.Part);
            Vector3 axis = control.Part == BodyPart.Hips ? bone.TransformDirection(control.Axis == 0 ? Vector3.right : control.Axis == 1 ? Vector3.up : Vector3.forward) : _body.Joints.Axis(BodyEdit.BoneOf(control.Part), control.Axis);
            Quaternion turn = Quaternion.FromToRotation(Vector3.forward, axis);
            float size = _part >= BodyPart.RightThumb1 ? .03f : _part >= BodyPart.RightUpperLeg || _part < BodyPart.RightShoulder ? .2f : .13f;
            Vector2 last = default;
            for (int i = 0; i <= 40; i++)
            {
                float angle = i / 40f * Mathf.PI * 2f;
                Vector2 at = _board.ToBoard(_view.WorldToScreenPoint(bone.position + turn * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * size));
                if (i > 0) _board.Line(last, at, color, 4f);
                last = at;
            }
        }

        private void UseGrip()
        {
            if (_board.Pressed && _grip == Grip.None && !_board.Over) _grip = Grip.Orbit;
            if (_grip == Grip.Dot)
            {
                if (_board.Held && (_board.Mouse - _lastMouse).sqrMagnitude > (_moved ? .05f : 9f))
                {
                    if (!_moved) { Remember(); _moved = true; }
                    Drag(_part, OnPlane(Place(_part)) + _pulled);
                    _lastMouse = _board.Mouse;
                }
            }
            if (_board.Held && !_board.Released) return;
            if (_moved) Changed();
            _moved = false;
            _grip = Grip.None;
        }

        /// <summary>The mouse on the plane that faces the camera at this depth.</summary>
        private Vector3 OnPlane(Vector3 depth)
        {
            Ray ray = _view.ScreenPointToRay(_board.ToScreen(_board.Mouse));
            Vector3 forward = _view.transform.forward;
            return ray.origin + ray.direction * (Vector3.Dot(depth - ray.origin, forward) / Vector3.Dot(ray.direction, forward));
        }

        private bool Seen(BodyPart part, out Vector2 at)
        {
            Vector3 screen = _view.WorldToScreenPoint(Place(part));
            at = _board.ToBoard(screen);
            return screen.z > 0f;
        }

        private static float Distance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 along = b - a;
            float t = along.sqrMagnitude < .001f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, along) / along.sqrMagnitude);
            return Vector2.Distance(p, a + along * t);
        }

        // ---- finding jumps

        private void NextRough()
        {
            for (int i = 1; i <= _rough.Length; i++)
            {
                int at = (Frame + i) % _rough.Length;
                if (_rough[at] > 0f) { GoTo(at); return; }
            }
        }

        /// <summary>
        /// Marks the frames where a joint jumps: it gains or loses much speed within one frame, and far more than in the frames around it.
        /// A fast cut also gains speed quickly, but over many frames; that is no fault.
        /// </summary>
        private void FindRoughFrames()
        {
            int count = _edit.PlayedFrames, parts = Movements.Parts, lead = Loops ? 3 : 0;
            _rough = new float[count];
            _roughPart = new string[count];
            var change = new float[count + lead + 1, parts];
            var turn = new Quaternion[parts];
            var speed = new Vector3[parts];
            for (int i = 0; i <= count + lead; i++)
            {
                if (i == count + lead && !Loops) break;
                ShowFrame((i - lead + count) % count, false);
                for (int p = 0; p < parts; p++)
                {
                    Quaternion now = _pose.Bone((BodyPart)p).rotation, step = now * Quaternion.Inverse(turn[p]);
                    turn[p] = now;
                    if (i == 0) continue;
                    if (step.w < 0f) step = new Quaternion(-step.x, -step.y, -step.z, -step.w);
                    Vector3 v = new Vector3(step.x, step.y, step.z) * (2f * Mathf.Rad2Deg * MovementTracker.Rate);
                    if (i > 1) change[i, p] = (v - speed[p]).magnitude;
                    speed[p] = v;
                }
            }
            for (int i = 0; i < count; i++)
                for (int p = 0; p < parts; p++)
                {
                    int at = i + lead;
                    float here = change[at, p], around = Mathf.Max(at > 0 ? change[at - 1, p] : 0f, change[at + 1, p]);
                    if (here < RoughTurn || here < around * 1.7f || here < _rough[i]) continue;
                    _rough[i] = here;
                    _roughPart[i] = PartNames[p].ToLowerInvariant();
                }
            ShowFrame(Frame, false);
        }

        // ---- "-editorcheck <folder>": uses the editor by itself; it saves only when there is nothing yet that could be lost

        /// <summary>The same way a person does it: press, drag, let go.</summary>
        private IEnumerator WithMouse(TextWriter report)
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            mouse.MakeCurrent();
            yield return Choose(Movement.GuardLeft);
            GoTo(25);
            yield return Move(new Vector2(700f, 300f), false);
            Seen(BodyPart.RightHand, out Vector2 dot);
            Vector3 from = _pose.Bone(BodyPart.RightHand).position;
            yield return Move(dot, false);
            yield return Move(dot, true);
            for (int i = 1; i <= 10; i++) yield return Move(dot + new Vector2(0f, -6f * i), true);
            yield return Move(dot + new Vector2(0f, -60f), false);
            Seen(BodyPart.RightHand, out Vector2 now);
            report.WriteLine($"mouse: dragged the hand 60 up, dot moved {dot.y - now.y:0} up and {now.x - dot.x:0} aside, hand moved {Vector3.Distance(from, _pose.Bone(BodyPart.RightHand).position) * 100f:0.0} cm, corrected frames {_edit.keys.Count}, undo steps {_undo.Count}");
            int frames = Frames;
            yield return Click(_board.Where("Delete frame"));
            report.WriteLine($"mouse: Delete frame, {frames} -> {Frames}");
            Seen(BodyPart.LeftUpperArm, out Vector2 high);
            Seen(BodyPart.LeftLowerArm, out Vector2 low);
            yield return Move(Vector2.Lerp(high, low, .55f), false);
            report.WriteLine($"mouse: over the middle of the left upper arm it would take: {UnderMouse()}");
            _part = BodyPart.RightLowerArm;
            yield return Pull("slider Open / close", 400f);
            report.WriteLine($"mouse: elbow pulled past its end: {Value(JointControl.Of(_part)[0]):0} degrees, sliders of an elbow: {JointControl.Of(_part).Length}");
            yield return Picture("elbow");
            yield return Pull("slider Open / close", -60f);
            report.WriteLine($"mouse: elbow pulled back: {Value(JointControl.Of(_part)[0]):0} degrees");
            yield return Click(_board.Where("Right fingers"));
            yield return Picture("fingers");
            yield return Move(new Vector2(700f, 300f), false);
            BodyPart index = BodyPart.RightIndex2;
            Seen(index, out Vector2 finger);
            float bentBefore = Value(JointControl.Of(index)[0]);
            yield return Move(finger, false);
            yield return Move(finger, true);
            for (int i = 1; i <= 8; i++) yield return Move(finger + new Vector2(-9f * i, 0f), true);
            yield return Move(finger + new Vector2(-72f, 0f), false);
            report.WriteLine($"mouse: took hold of {PartNames[(int)_part]}, {PartNames[(int)index]} went from {bentBefore:0} to {Value(JointControl.Of(index)[0]):0} degrees");
            _part = index;
            yield return Pull("slider Bend", -500f);
            report.WriteLine($"mouse: finger opened past its end: {Value(JointControl.Of(index)[0]):0} degrees");
            yield return Picture("finger_open");
            GoTo(10);
            yield return null;
            yield return Click(_board.Where("Copy pose"));
            Quaternion copied = _pose.Bone(BodyPart.RightUpperArm).localRotation;
            GoTo(20);
            yield return null;
            yield return null;
            yield return Click(_board.Where("Paste pose"));
            yield return null;
            report.WriteLine($"mouse: pasted pose is {Quaternion.Angle(copied, _pose.Bone(BodyPart.RightUpperArm).localRotation):0.0} degrees from the copied one, undo steps {_undo.Count}");
            _chosenFrom = 25;
            frames = Frames;
            yield return null;
            yield return Click(_board.Where("Delete 6 frames"));
            report.WriteLine($"mouse: deleted 6 chosen frames, {frames} -> {Frames}");
            yield return Click(_board.Where("Back"));
            report.WriteLine($"mouse: Back view, looking along {_yaw:0}");
            if (!_readOnly)
            {
                string here = JsonUtility.ToJson(_edit);
                MotionLibrary.Forget();
                report.WriteLine($"saved and read again the same: {JsonUtility.ToJson(MotionLibrary.Find(_movement)) == here}");
            }
            while (_undo.Count > 0) GoBack(_undo, _redo);
            yield return Click(_board.Where("+  Moving"));
            yield return Click(_board.Where("Stand"));
            for (int i = 0; i < 400 && _busy; i++) yield return null;
            report.WriteLine($"mouse: clicked the first movement, now open: {Names[(int)_movement]}");
            InputSystem.RemoveDevice(mouse);

            IEnumerator Pull(string slider, float by)
            {
                yield return Move(new Vector2(700f, 300f), false);
                Vector2 bar = _board.Where(slider);
                yield return Move(bar, false);
                for (int i = 0; i <= 5; i++) yield return Move(bar + new Vector2(by * i / 5f, 0f), true);
                yield return Move(bar + new Vector2(by, 0f), false);
            }

            IEnumerator Click(Vector2 at) { yield return Move(at, false); yield return Move(at, true); yield return Move(at, false); }

            IEnumerator Move(Vector2 at, bool pressed)
            {
                var state = new UnityEngine.InputSystem.LowLevel.MouseState { position = _board.ToScreen(at) };
                InputSystem.QueueStateEvent(mouse, state.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, pressed));
                yield return null;
                yield return new WaitForEndOfFrame();
                yield return null;
            }
        }

        private string _folder;

        private IEnumerator Picture(string name)
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(_folder, name + ".png"), shot.EncodeToPNG());
            Destroy(shot);
        }

        private IEnumerator Check(string folder)
        {
            _folder = folder;
            Directory.CreateDirectory(folder);
            var report = new StringWriter();
            for (Movement m = 0; (int)m < Movements.Count; m++)
            {
                yield return Choose(m);
                int rough = 0;
                float worst = 0f;
                string where = "";
                for (int i = 0; i < _rough.Length; i++) { if (_rough[i] > 0f) rough++; if (_rough[i] > worst) { worst = _rough[i]; where = $"{_roughPart[i]} at {i + 1}"; } }
                report.WriteLine($"{Names[(int)m],-24} frames {_film.Count,4} length {_film.Length,6:0.0} rough {rough,3}  worst {worst,5:0} {where}");
            }

            yield return Choose(Movement.Stand);
            GoTo(0);
            yield return null;
            yield return null;
            float ground = _body.transform.position.y;
            report.WriteLine($"standing: root {ground:0.000}, soles at {Array.ConvertAll(_body.GetComponentsInChildren<SkinnedMeshRenderer>(), Lowest)[0] * 100f:0.0} cm");
            yield return Choose(Movement.GuardRight);
            GoTo(20);
            yield return Picture("open");
            Vector3 hand = At(BodyPart.RightHand);
            Try("hand 8 cm up", BodyPart.RightHand, hand + Vector3.up * .08f);
            yield return Picture("hand_up");
            Try("hand 2 m forward", BodyPart.RightHand, hand + Vector3.forward * 2f);
            yield return Picture("hand_too_far");
            Try("hand into the belly", BodyPart.RightHand, At(BodyPart.Spine));
            Try("elbow out", BodyPart.RightLowerArm, At(BodyPart.RightLowerArm) + new Vector3(.3f, .1f, 0f));
            Try("hips 20 cm down", BodyPart.Hips, At(BodyPart.Hips) + Vector3.down * .2f);
            yield return Picture("hips_down");
            Try("hips 1 m up", BodyPart.Hips, At(BodyPart.Hips) + Vector3.up);
            Try("foot 30 cm up", BodyPart.RightFoot, At(BodyPart.RightFoot) + Vector3.up * .3f);
            yield return Picture("foot_up");
            Remember();
            SetValue(JointControl.Of(BodyPart.LeftLowerLeg)[0], 400f);
            Transform knee = _pose.Bone(BodyPart.LeftLowerLeg);
            report.WriteLine($"knee opened to 400 degrees: angle at the knee {Vector3.Angle(_pose.Bone(BodyPart.LeftUpperLeg).position - knee.position, At(BodyPart.LeftFoot) - knee.position):0} (180 is straight)");
            Changed();
            int before = Frames;
            DeleteFrame(); DeleteFrame(); AddFrame();
            report.WriteLine($"frames {before} -> delete 2, add 1 -> {Frames}");
            int undos = _undo.Count;
            while (_undo.Count > 0) GoBack(_undo, _redo);
            report.WriteLine($"undo x{undos}: untouched again {_edit.IsEmpty}");

            foreach ((Movement m, int frame, BodyPart part, Vector3 by) in new[]
            {
                (Movement.GuardRight, 30, BodyPart.RightHand, new Vector3(0f, .1f, 0f)), (Movement.CutAbove, 34, BodyPart.RightHand, new Vector3(.06f, .06f, 0f)),
                (Movement.Walk, 12, BodyPart.RightFoot, new Vector3(0f, .1f, 0f)), (Movement.Draw, 50, BodyPart.Head, new Vector3(.05f, 0f, .05f))
            })
            {
                yield return Choose(m);
                GoTo(frame);
                yield return null;
                yield return null;
                Drag(part, At(part) + by);
                Changed();
                yield return null;
                yield return null;
                Vector3 here = At(part) - _body.transform.position;
                float source = Source;
                ShowFrame(Frame, true);
                Vector3 original = At(part) - _body.transform.position;
                yield return TryInGame();
                float best = float.MaxValue;
                for (int i = 0; i < _live.Count; i++) { _live.ShowSample(i); best = Mathf.Min(best, Vector3.Distance(At(part) - _body.transform.position, here)); }
                report.WriteLine($"in the game, {Names[(int)m]}, {PartNames[(int)part]}, original frame {source:0}: moved {Vector3.Distance(here, original) * 100f:0.0} cm, the game comes within {best * 100f:0.0} cm of the edited place");
                _live = null;
                MotionLibrary.Replace(m, null);
            }
            yield return WithMouse(report);
            File.WriteAllText(Path.Combine(folder, "editor.txt"), report.ToString());
            Application.Quit();

            float Lowest(SkinnedMeshRenderer skin)
            {
                var mesh = new Mesh();
                skin.BakeMesh(mesh, true);
                float low = float.MaxValue;
                foreach (Vector3 v in mesh.vertices) low = Mathf.Min(low, skin.transform.TransformPoint(v).y);
                return low;
            }

            Vector3 At(BodyPart part) => _pose.Bone(part).position;

            void Try(string what, BodyPart part, Vector3 target)
            {
                _part = part;
                Vector3 from = At(part);
                Remember();
                Drag(part, target);
                Changed();
                ShowFrame(Frame, false);
                float left = Vector3.Distance(_pose.Bone(BodyPart.LeftHand).position, _body.Sword.position - _body.Sword.forward * .205f);
                report.WriteLine($"{what,-22} asked {Vector3.Distance(from, target) * 100f,5:0} cm, went {Vector3.Distance(from, At(part)) * 100f,5:0.0} cm, stopped {_stopped}, left hand to handle {left * 100f:0.0} cm, feet at {At(BodyPart.LeftFoot).y * 100f:0.0} {At(BodyPart.RightFoot).y * 100f:0.0} cm");
            }
        }
    }
}
