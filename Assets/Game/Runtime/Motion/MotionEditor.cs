using System;
using System.Collections;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game
{
    /// <summary>
    /// Started with "-editor". Every movement of the game can be opened alone and corrected: every joint, down to the fingers, is pulled or turned about
    /// the axes it really has and goes no further than a human one, frames are deleted and added. What is changed here is what happens in the game. This half does the work;
    /// the other half, in MotionEditorView, is what one sees and clicks.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed partial class MotionEditor : MonoBehaviour
    {
        private const int MostUndo = 100;

        private MovementStage _stage;
        private SwordAnimator _body;
        private BodyEdit _pose;
        private Camera _view;
        private bool _readOnly;

        private Movement _movement;
        private MovementFilm _film, _live;
        private MotionEdit _edit;
        private bool _busy, _playing, _original;
        private float _played;
        private int _speed = 3;
        private readonly float[] _now = new float[Movements.Channels], _tried = new float[Movements.Channels];
        private readonly Quaternion[] _copied = new Quaternion[Movements.AllParts];
        private Vector3 _copiedHips;
        private bool _hasCopy;
        /// <summary>The other end of the chosen frames; the same as the frame shown when only one is chosen.</summary>
        private int _chosenFrom = -1;
        private Vector2 _holding;
        private readonly List<string> _undo = new List<string>(), _redo = new List<string>();

        private BodyPart _part = BodyPart.RightHand;
        private int _spread = MotionEdit.UsualSpread;
        /// <summary>The last change was stopped by a joint, by the length of a limb or by the body.</summary>
        private bool _stopped;

        private bool Loops => Movements.Loops(_movement);
        private int Frames => _live != null ? _live.Count : _edit.PlayedFrames;
        private int Frame => Mathf.Clamp((int)_played, 0, Frames - 1);
        private float Source => _edit.SourceOf(Frame);

        public void Open(Combatant body, Combatant other, Camera view, string checkFolder)
        {
            _view = view;
            _readOnly = checkFolder != null && MotionLibrary.Exists; // a check never touches real work
            _stage = new MovementStage(body, other);
            _body = body.GetComponent<SwordAnimator>();
            _pose = _body.Edit;
            foreach (Renderer skin in other.GetComponentsInChildren<Renderer>()) skin.enabled = false;
            if (!_readOnly) MotionLibrary.KeepBackup();
            StartCoroutine(checkFolder != null ? Check(checkFolder) : Choose(Movement.Walk));
        }

        private IEnumerator Choose(Movement movement)
        {
            _busy = true;
            _live = null;
            MovementFilm film = null;
            yield return _stage.Film(movement, false, f => film = f);
            _movement = movement;
            _group = Array.FindIndex(Groups, g => movement >= g.first && movement <= g.last);
            _film = film;
            _edit = MotionLibrary.Find(movement) ?? new MotionEdit { movement = movement.ToString(), length = film.Length };
            _undo.Clear();
            _redo.Clear();
            _played = 0f;
            _stopped = _original = false;
            _chosenFrom = -1;
            FindRoughFrames();
            _busy = false;
        }

        /// <summary>Films the movement in the game itself, corrections and all: the proof that it looks there as it does here.</summary>
        private IEnumerator TryInGame()
        {
            _busy = true;
            yield return _stage.Film(_movement, true, f => _live = f);
            _played = 0f;
            _playing = true;
            _busy = false;
        }

        private void Update()
        {
            if (_busy || _film == null) return;
            ReadKeys();
            ReadMouse();
            if (_playing) _played = (_played + Time.unscaledDeltaTime * MovementTracker.Rate * Speeds[_speed]) % Frames;
        }

        private void LateUpdate()
        {
            if (_busy || _film == null) return;
            // While it plays, the moments between the frames are shown too: the screen never keeps exactly their pace.
            float between = _playing ? Mathf.Clamp01(_played - Frame) : 0f;
            if (_live != null) _live.ShowSample(Frame, between); else ShowFrame(Frame, _original, between);
            PlaceCamera();
        }

        private void ShowFrame(int played, bool original, float between = 0f)
        {
            float source = _edit.SourceOf(played);
            if (between > 0f) source = _edit.Advance(source, between, Loops);
            Array.Clear(_now, 0, _now.Length);
            if (!original) _edit.AddTo(_now, source, 1f, Loops);
            _holding = _film.Show(original ? Mathf.Min(played + between, _film.Length - (Loops ? .001f : 1f)) : source);
            _body.Lay(_now, _holding);
        }

        // ---- changing the pose

        /// <summary>Pulls a joint toward a point: hands and feet bend their limb, elbows and knees swing out, the trunk leans.</summary>
        private void Drag(BodyPart part, Vector3 target)
        {
            Start();
            Transform bone = _pose.Bone(part);
            if (part >= BodyPart.RightThumb1) PullFinger(part, target);
            else if (part == BodyPart.Hips)
            {
                Vector3 step = Quaternion.Inverse(_body.transform.rotation) * (target - bone.position);
                for (int i = 0; i < 3; i++) _tried[Movements.HipsPlace + i] += step[i];
            }
            else if (IsEnd(part)) { _pose.Reach(part - 2, target, bone.rotation, Vector3.zero); ReadLimb(part - 2); _stopped |= Vector3.Distance(bone.position, target) > .015f; }
            else if (IsMiddle(part))
            {
                Transform end = _pose.Bone(part + 1);
                Vector3 held = end.position;
                _pose.Reach(part - 1, held, end.rotation, target - _pose.Bone(part - 1).position);
                ReadLimb(part - 1);
                _stopped |= Vector3.Distance(end.position, held) > .015f;
            }
            else if (LeansWith(part) is BodyPart below)
            {
                Transform lower = _pose.Bone(below);
                lower.rotation = Quaternion.FromToRotation(bone.position - lower.position, target - lower.position) * lower.rotation;
                _pose.Limit(below);
                _pose.Read(below, _tried);
            }
            Finish();
        }

        /// <summary>A finger bends and spreads only as a finger does; it comes as near to the mouse as that allows.</summary>
        private void PullFinger(BodyPart part, Vector3 target)
        {
            HumanBodyBones bone = BodyEdit.BoneOf(part);
            Vector3 angles = _body.Joints.Angles(bone);
            float best = Vector3.Distance(Place(part), target);
            for (float step = 12f; step > .2f; step *= .5f)
                foreach (JointControl control in JointControl.Of(part))
                {
                    if (control.Axis == 0) continue;
                    for (int way = -1; way <= 1; way += 2)
                    {
                        Vector3 tried = angles;
                        tried[control.Axis] += step * way;
                        _body.Joints.Turn(bone, tried);
                        float gap = Vector3.Distance(Place(part), target);
                        if (gap < best - 1e-5f) { best = gap; angles = tried; break; }
                    }
                }
            _body.Joints.Turn(bone, angles);
            _pose.Read(part, _tried);
        }

        /// <summary>Where a part is taken hold of: at its joint, but a finger in the middle of the piece that moves.</summary>
        private Vector3 Place(BodyPart part)
        {
            Transform bone = _pose.Bone(part);
            if (part < BodyPart.RightThumb1) return bone.position;
            bool tip = (part - BodyPart.RightThumb1) % 3 == 2;
            if (!tip) return (bone.position + _pose.Bone(part + 1).position) * .5f;
            Transform before = _pose.Bone(part - 1);
            return bone.position + bone.rotation * (Quaternion.Inverse(before.rotation) * (bone.position - before.position)) * .6f;
        }

        // ---- a joint as numbers

        private float Value(JointControl control)
        {
            if (control.Part == BodyPart.Hips) return control.Sign * _now[control.Axis];
            return control.Zero + control.Sign * _body.Joints.Angles(BodyEdit.BoneOf(control.Part))[control.Axis];
        }

        private void Ends(JointControl control, out float low, out float high)
        {
            float min = -60f, max = 60f;
            if (control.Part != BodyPart.Hips) _body.Joints.Range(BodyEdit.BoneOf(control.Part), control.Axis, out min, out max);
            float a = control.Zero + control.Sign * min, b = control.Zero + control.Sign * max;
            low = Mathf.Min(a, b);
            high = Mathf.Max(a, b);
        }

        /// <summary>Turns a joint about one of its own axes. Past the end of its range it simply stays at the end.</summary>
        private void SetValue(JointControl control, float value)
        {
            Ends(control, out float low, out float high);
            float angle = (Mathf.Clamp(value, low, high) - control.Zero) * control.Sign;
            Start();
            if (control.Part == BodyPart.Hips) _tried[control.Axis] = angle;
            else
            {
                HumanBodyBones bone = BodyEdit.BoneOf(control.Part);
                Vector3 angles = _body.Joints.Angles(bone);
                angles[control.Axis] = angle;
                _body.Joints.Turn(bone, angles);
                _pose.Read(control.Part, _tried);
            }
            Finish();
        }

        private void Start()
        {
            _stopped = false;
            _body.Joints.Worst = 0f;
            Array.Copy(_now, _tried, _now.Length);
        }

        /// <summary>
        /// Accepts what was tried, or as much of it as a body can do: hands stay on the sword, feet on the ground, arms outside the trunk.
        /// </summary>
        private void Finish()
        {
            _stopped |= _body.Joints.Worst > .5f;
            float source = Source;
            Strain(_now, out float pulled, out float inside);
            float mostPulled = Mathf.Max(.012f, pulled + .001f), mostInside = Mathf.Max(.10f, inside + .01f);
            float good = 0f, bad = 1f, share = 1f;
            var step = (float[])_tried.Clone();
            for (int round = 0; round < 7; round++)
            {
                for (int i = 0; i < step.Length; i++) step[i] = Mathf.Lerp(_now[i], _tried[i], share);
                Strain(step, out pulled, out inside);
                bool fits = pulled <= mostPulled && inside <= mostInside;
                if (fits) good = share; else bad = share;
                if (fits && round == 0) break;
                share = (good + bad) * .5f;
            }
            if (good < 1f) _stopped = true;
            MotionKey key = MakeKey();
            for (int i = 0; i < step.Length; i++) key.values[i] = Mathf.Lerp(_now[i], _tried[i], good);
            ShowFrame(Frame, false);

            void Strain(float[] values, out float off, out float deep)
            {
                _film.Show(source);
                _body.Lay(values, _holding);
                off = _pose.PulledOff;
                deep = _pose.ArmsInsideTrunk;
            }
        }

        private void ReadLimb(BodyPart upper) { for (int i = 0; i < 3; i++) _pose.Read(upper + i, _tried); }

        private MotionKey MakeKey()
        {
            MotionKey key = _edit.KeyAt(Source);
            if (key != null) return key;
            key = _edit.MakeKey(Source, Loops);
            key.spread = _spread;
            return key;
        }

        private static bool IsEnd(BodyPart p) => p == BodyPart.RightHand || p == BodyPart.LeftHand || p == BodyPart.RightFoot || p == BodyPart.LeftFoot;
        private static bool IsMiddle(BodyPart p) => p == BodyPart.RightLowerArm || p == BodyPart.LeftLowerArm || p == BodyPart.RightLowerLeg || p == BodyPart.LeftLowerLeg;

        /// <summary>The joint below, which bends when this one is pulled.</summary>
        private static BodyPart? LeansWith(BodyPart p) =>
            p >= BodyPart.Chest && p <= BodyPart.Head || p == BodyPart.RightUpperArm || p == BodyPart.LeftUpperArm ? p - 1 : (BodyPart?)null;

        // ---- changing the frames

        private int FirstChosen => _chosenFrom < 0 ? Frame : Mathf.Min(_chosenFrom, Frame);
        private int LastChosen => _chosenFrom < 0 ? Frame : Mathf.Max(_chosenFrom, Frame);

        /// <summary>Deletes all chosen frames.</summary>
        private void DeleteFrame()
        {
            int first = FirstChosen, last = LastChosen;
            string before = JsonUtility.ToJson(_edit);
            bool any = false;
            for (int i = Mathf.Min(last, Frames - 1); i >= first; i--) any |= _edit.Delete(i);
            _chosenFrom = -1;
            if (!any) return;
            _undo.Add(before);
            _redo.Clear();
            _played = first;
            Changed();
        }

        private void AddFrame()
        {
            Remember();
            _edit.Insert(Frame, Loops);
            _chosenFrom = -1;
            _played = Frame + 1;
            Changed();
        }

        private void ClearFrame()
        {
            MotionKey key = _edit.KeyAt(Source);
            if (key == null) return;
            Remember();
            _edit.keys.Remove(key);
            Changed();
        }

        private void CopyPose()
        {
            ShowFrame(Frame, false);
            for (BodyPart p = 0; (int)p < Movements.AllParts; p++) if (_pose.Bone(p) != null) _copied[(int)p] = _pose.Bone(p).localRotation;
            _copiedHips = HipsPlace();
            _hasCopy = true;
        }

        /// <summary>Makes the body stand on this frame as it stood where it was copied.</summary>
        private void PastePose()
        {
            if (!_hasCopy) return;
            Remember();
            MotionKey key = MakeKey();
            ShowFrame(Frame, true);
            Vector3 hips = _copiedHips - HipsPlace();
            for (int i = 0; i < 3; i++) key.values[Movements.HipsPlace + i] = hips[i];
            for (BodyPart p = 0; (int)p < Movements.AllParts; p++)
            {
                if (_pose.Bone(p) == null) continue;
                _pose.Bone(p).localRotation = _copied[(int)p];
                _pose.Read(p, key.values);
            }
            Changed();
        }

        private Vector3 HipsPlace() => Quaternion.Inverse(_body.transform.rotation) * (_pose.Bone(BodyPart.Hips).position - _body.transform.position);

        private void SetSpread(int frames)
        {
            _spread = Mathf.Clamp(frames, 0, MotionEdit.Everywhere);
            MotionKey key = _edit.KeyAt(Source);
            if (key == null) return;
            Remember();
            key.spread = _spread;
            Changed();
        }

        private void ResetMovement()
        {
            Remember();
            _edit = new MotionEdit { movement = _movement.ToString(), length = _film.Length };
            Changed();
        }

        // ---- memory

        private void Remember()
        {
            _undo.Add(JsonUtility.ToJson(_edit));
            if (_undo.Count > MostUndo) _undo.RemoveAt(0);
            _redo.Clear();
        }

        private void GoBack(List<string> from, List<string> to)
        {
            if (from.Count == 0) return;
            to.Add(JsonUtility.ToJson(_edit));
            _edit = JsonUtility.FromJson<MotionEdit>(from[from.Count - 1]);
            from.RemoveAt(from.Count - 1);
            Changed();
        }

        /// <summary>Every finished change is saved at once; undo is the way back.</summary>
        private void Changed()
        {
            _live = null;
            _played = Mathf.Clamp(_played, 0f, Frames - 1);
            MotionLibrary.Replace(_movement, _edit);
            if (!_readOnly) MotionLibrary.Save();
            FindRoughFrames();
        }
    }
}
