using System;
using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// "-chargecheck folder": tries the burning cut on one man of the band at the overturned cart, who is led by the hand: pulled back, let go too early, into an open man, into his guard, struck while it is held back, held too long, and as the end of him.
    /// FAILED must be 0 in charge.txt. "-asplayed" measures the frames. Without a folder three men wait for him, to be played.
    /// </summary>
    [DefaultExecutionOrder(400)] // after the bodies and the camera
    public sealed class ChargeWatch : Watching
    {
        [SerializeField] private Ambush ambush;

        private RoadTrap _trap;
        private SwordCharge _charge;
        private SwordThirst _thirst;
        private Combatant _man;
        private StrikeOutcome? _last;
        private bool _burning;
        private Fighter Ren => Self.Fighter;

        protected override string Called => "-chargecheck";
        protected override string Report => "charge.txt";

        protected override void Begins(bool played)
        {
            (Vector3 from, Quaternion way) = RoadTrap.Before(48f);
            from.y += 40f;
            player.transform.SetPositionAndRotation(from, way);
            FindFirstObjectByType<GameSession>().WakeAt(from, way);
        }

        protected override void Played() => StartCoroutine(Waits());

        private IEnumerator Waits()
        {
            var trap = FindFirstObjectByType<RoadTrap>();
            while (!trap.Ready) yield return null;
            Self_().Motor.Teleport(RoadTrap.Feet(RoadTrap.Before(15f).At) + Vector3.up * .04f, RoadTrap.Before(15f).Way);
            trap.StandReady();
        }

        private Combatant Self_() => player.GetComponent<Combatant>();

        protected override IEnumerator Watch()
        {
            _trap = FindFirstObjectByType<RoadTrap>();
            for (float t = 0f; !_trap.Ready && t < 40f; t += Step) yield return null;
            if (!Check(_trap.Ready, "they are there")) yield break;
            (_charge, _thirst) = (FindFirstObjectByType<SwordCharge>(), player.GetComponent<SwordThirst>());
            Put(RoadTrap.Feet(RoadTrap.Before(20f).At), _trap.Cast.Place);
            _trap.StandReady();
            Combatant.BladeContact += OnContact;
            // Only one of them, and he does what he is told.
            foreach (Bandit one in ambush.Men) { one.StandDown(); one.enabled = false; }
            ambush.enabled = false;
            _man = ambush.Men[1].Self;
            _man.enabled = true;
            for (int i = 0; i < ambush.Men.Length; i++) if (ambush.Men[i].Self != _man) ambush.Men[i].gameObject.SetActive(false);
            yield return Stands();
            Check(Self.Target == _man && Self.BladeReady && _man.BladeReady, "they stand before each other with drawn swords");

            yield return Asleep();
            yield return PulledBack();
            yield return TooEarly();
            yield return Common();
            yield return FromEverySide();
            yield return Opens();
            yield return IntoTheGuard();
            yield return LosesIt();
            yield return TooLong();
            yield return Swept();
            yield return Ends();
            Combatant.BladeContact -= OnContact;
        }

        private float _nearest;
        private void LateUpdate()
        {
            if (_man == null || !Ren.BladeIsLive) return;
            Vector3 chest = _man.transform.position + Vector3.up * 1.2f;
            _nearest = Mathf.Min(_nearest, BladeGeometry.SegmentDistance(Body.BladeBase, Body.BladeTip, chest, chest + Vector3.down * .3f, out _));
        }

        private void OnContact(Combatant from, Combatant to, StrikeOutcome outcome, Vector3 point) { if (from == Self) { _last = outcome; _burning = from.Fighter.Burns; } }

        /// <summary>Both are whole again and stand as far from each other as a cut reaches.</summary>
        private IEnumerator Stands(BladeLine? guard = null)
        {
            Next = default;
            while (_thirst.Drinks) yield return null;
            Vector3 at = RoadTrap.Feet(RoadTrap.Before(20f).At), way = RoadTrap.Before(20f).Way * Vector3.forward;
            Ren.Revive();
            _man.Fighter.Revive();
            Put(at, at + way * 5f);
            _man.Motor.Teleport(RoadTrap.Feet(at + way * 1.45f) + Vector3.up * .04f, Quaternion.LookRotation(-way));
            (_man.Target, _man.SwordDrawn, Self.SwordDrawn) = (Self, true, true);
            _last = null;
            yield return Lasts(2.2f, guard);
        }

        private IEnumerator Lasts(float seconds, BladeLine? guard = null)
        {
            for (float t = 0f; t < seconds; t += AsPlayed ? Time.deltaTime : Step)
            {
                if (guard.HasValue) _man.Fighter.RaiseGuard(guard.Value);
                yield return null;
            }
        }

        private IEnumerator Holds(float seconds, BladeLine? guard = null)
        {
            Next = new PlayerIntent { Feint = true, HoldsBack = true };
            yield return null;
            Next = new PlayerIntent { HoldsBack = true };
            yield return Lasts(Charging.Holds + seconds, guard);
        }

        private IEnumerator Until(Func<bool> there, float most, BladeLine? guard = null)
        {
            for (float t = 0f; !there() && t < most; t += AsPlayed ? Time.deltaTime : Step) { if (guard.HasValue) _man.Fighter.RaiseGuard(guard.Value); yield return null; }
        }

        private void Near(string name)
        {
            Vector3 mid = Vector3.Lerp(Body.BladeBase, Body.BladeTip, .45f), side = Self.transform.right, back = Self.transform.forward;
            Snap(name, mid + side * .75f + back * .35f + Vector3.up * .12f, mid, 48f);
        }

        private void Both(string name, float side = 2.6f)
        {
            Vector3 mid = (Self.transform.position + _man.transform.position) * .5f + Vector3.up * 1.15f;
            Snap(name, mid + Self.transform.right * side + Vector3.up * .25f - Self.transform.forward * .5f, mid, 50f);
        }

        // ------------------------------------------------ one after the other
        private IEnumerator Asleep()
        {
            float grown = _thirst.Mark.Grown;
            _thirst.Mark.Grown = 0f;
            yield return null;
            yield return Holds(.6f);
            Check(Ren.State != CombatState.Load && _charge.Heat <= 0f, $"before the sword has woken nothing happens ({Ren.State})");
            _thirst.Mark.Grown = grown;
            Next = default;
            yield return Pass(.3f);
        }

        private IEnumerator PulledBack()
        {
            Ren.TryStrike(BladeLine.At(-40f));
            yield return Pass(.12f);
            yield return Press(new PlayerIntent { Feint = true, HoldsBack = true });
            Check(Ren.State == CombatState.Guard, $"pressed shortly it only pulls the cut back ({Ren.State})");
            yield return Pass(.6f);
            Check(_last == null && _charge.Heat <= 0f, "and nothing burns");
        }

        private IEnumerator TooEarly()
        {
            yield return Holds(.05f);
            Next = default;
            yield return Pass(.7f);
            Check(_last == null && Ren.State == CombatState.Guard && _charge.Heat <= .01f, $"let go at once nothing comes of it ({Ren.State}, {_charge.Heat:0.00})");
            yield return Stands();
            yield return Holds(.25f);
            Check(Ren.State == CombatState.Load && _charge.Heat > .1f && _charge.Heat < .8f, $"kept down it grows hot ({_charge.Heat:0.00})");
            Near("half_hot");
            Next = default;
            yield return Until(() => _last.HasValue, 1.6f);
            Check(_last == StrikeOutcome.Hit && _burning, $"let go half way it goes off by itself when it is hot: {_last}");
            yield return FromAfar(1.75f);
            yield return FromAfar(2.1f);
            yield return FromAfar(2.5f);
            yield return FromAfar(2.8f);
        }

        private IEnumerator Common()
        {
            yield return Stands();
            _nearest = 9f;
            Next = default;
            Ren.TryStrike(BladeLine.At(-40f));
            yield return Until(() => _last.HasValue, 1.5f);
            Check(_last == StrikeOutcome.Hit && !_burning, $"a common cut reaches him: {_last}, {Self.DistanceTo(_man):0.00} m, blade {_nearest:0.00} from the middle of him");
        }

        private IEnumerator FromAfar(float metres)
        {
            yield return Stands();
            Vector3 at = Self.transform.position, way = Self.transform.forward;
            _man.Motor.Teleport(RoadTrap.Feet(at + way * metres) + Vector3.up * .04f, Quaternion.LookRotation(-way));
            yield return Pass(.3f);
            _nearest = 9f;
            yield return Holds(.7f);
            float stood = Self.DistanceTo(_man);
            Next = default;
            yield return Until(() => _last.HasValue, 1.5f);
            Check(_last == StrikeOutcome.Hit && _burning, $"it reaches a man {stood:0.00} m away: {_last}, {Self.DistanceTo(_man):0.00} m at the end, blade {_nearest:0.00}");
        }

        /// <summary>The movement itself: both hands from every side, one only straight from below.</summary>
        private IEnumerator FromEverySide()
        {
            foreach (float angle in new[] { -130f, 130f, 180f, 20f })
            {
                yield return Stands();
                Vector3 began = Self.transform.position;
                _man.Motor.Teleport(RoadTrap.Feet(began + Self.transform.forward * 2.2f) + Vector3.up * .04f, Quaternion.LookRotation(-Self.transform.forward));
                yield return Holds(.1f);
                for (float t = 0f; t < .9f; t += AsPlayed ? Time.deltaTime : Step) { Ren.Aim(BladeLine.At(angle)); yield return null; }
                string side = $"side_{angle:0}";
                bool one = Body.LeftFree > .5f;
                Both(side + "_a", 2.9f);
                Next = default;
                yield return Until(() => Ren.State == CombatState.Strike, 1f);
                yield return Pass(.05f);
                Both(side + "_b", 2.9f);
                yield return Until(() => Ren.State != CombatState.Strike, 1f);
                Both(side + "_c", 2.9f);
                float went = Vector3.Distance(began, Self.transform.position);
                Check(one == (angle == 180f) && (Body.LeftFree > .5f) == one, $"from {angle:0} degrees with {(one ? "one hand" : "both hands")}, a step of {went:0.00} m, {_last}");
            }
        }

        private IEnumerator Opens()
        {
            yield return Stands();
            float whole = _man.Fighter.Health.Current;
            _nearest = 9f;
            yield return Holds(.3f);
            Both("holds_back");
            yield return Lasts(.65f);
            Check(Ren.IsLoaded && _charge.Heat > .98f, "the steel is hot");
            Check(_charge.Smoking > 15 && _charge.Spitting > 3, $"smoke and lava: {_charge.Smoking}, {_charge.Spitting}");
            Check(_thirst.Mark.Heat > 1.5f, $"light in the cracks {_thirst.Mark.Heat:0.0}");
            Shoot("hot");
            yield return null;
            Near("hot_near");
            Both("hot_side");
            Next = default;
            yield return Until(() => Ren.State == CombatState.Strike, 1f);
            Check(Ren.Burns, "let go, it burns");
            yield return Pass(.05f);
            Both("cuts");
            yield return Until(() => _last.HasValue, 1f);
            float took = whole - _man.Fighter.Health.Current, plain = Self.Definition.weapon.ToSpec().Damage;
            Check(_last == StrikeOutcome.Hit && _burning, $"it opens him: {_last}, {Self.DistanceTo(_man):0.00} m, line {Ren.Line.Angle:0}, blade {_nearest:0.00} from the middle of him, {Ren.State}");
            Check(took > plain * 1.5f && !_man.Fighter.IsOut, $"it takes {took:0} of {whole:0}, a common cut {plain:0}, and he lives");
            Check(_thirst.Drinks, "and the sword drinks from him at once");
            bool woven = false;
            for (int i = 0; i < 7; i++)
            {
                yield return Until(() => false, .22f);
                if (i == 1 || i == 4) Shoot("drinks");
                else Both("drinks_side", 2.0f);
                woven |= _thirst.Drinks && Ren.CanAct;
            }
            Check(woven, "while he can fight on");
            yield return Until(() => !_thirst.Drinks, 3f);
            Check(!_thirst.Drinks && !player.KeepsSword && _thirst.Drunk == 0, "it is over soon, and counts for no dead man");
            Check(Saved.Burns, "the scroll knows it now");
        }

        private IEnumerator IntoTheGuard()
        {
            BladeLine guard = BladeLines.GuardAgainst(BladeLine.At(-45f));
            yield return Stands(guard);
            Ren.RaiseGuard(BladeLine.At(-45f));
            float whole = _man.Fighter.Health.Current, stood = _man.Fighter.Balance.Fraction;
            yield return Holds(1.3f, guard);
            guard = BladeLines.GuardAgainst(Ren.Line);
            yield return Lasts(.5f, guard);
            Next = default;
            yield return Until(() => _last.HasValue, 1.5f, guard);
            Both("into_the_guard");
            Check(_last == StrikeOutcome.Blocked || _last == StrikeOutcome.GuardBroken, $"he stops it: {_last}");
            Check(_man.Fighter.State == CombatState.Stagger && _man.Fighter.Health.Current >= whole && _man.Fighter.Balance.Fraction < stood - .15f, $"it throws him off his feet and does not wound him ({_man.Fighter.State}, balance {stood:0.00} to {_man.Fighter.Balance.Fraction:0.00})");
            yield return Pass(1f);
        }

        private IEnumerator LosesIt()
        {
            yield return Stands();
            yield return Holds(.4f);
            Ren.Receive(new StrikeContact(BladeLine.Right, 8f, 12f, BodyZone.Torso, true));
            yield return null;
            Check(Ren.State == CombatState.Stagger, $"struck while he holds it back he loses it ({Ren.State})");
            yield return Lasts(1.6f);
            Check(_last == null && Ren.State != CombatState.Load && _charge.Heat <= .01f, $"and it does not begin again before the button is let go ({Ren.State})");
            Next = default;
            yield return null;
        }

        private IEnumerator TooLong()
        {
            yield return Stands();
            yield return Holds(.2f);
            yield return Until(() => Ren.State != CombatState.Load, 24f);
            Check(Ren.State != CombatState.Load && _last == null, $"held too long his breath goes and so does the cut ({Ren.State}, breath {Ren.Stamina.Fraction:0.00})");
            Next = default;
            yield return null;
        }

        private IEnumerator Swept()
        {
            yield return Stands();
            yield return Holds(1.3f);
            for (int i = 0; i < 12 && Ren.State == CombatState.Load; i++) { Next = new PlayerIntent { HoldsBack = true, Grip = true, Look = new Vector2(-.9f, 0f) }; yield return null; }
            Check(Ren.State == CombatState.Windup && Ren.Burns, $"a sweep sends it off as well ({Ren.State})");
            Next = default;
            yield return Until(() => _last.HasValue, 1.2f);
            Check(_burning && _last == StrikeOutcome.Hit, $"and it burns: {_last}");
        }

        private IEnumerator Ends()
        {
            yield return Stands();
            Fighter his = _man.Fighter;
            his.Health.Drain(his.Health.Max * .6f);
            yield return Holds(1.3f);
            Next = default;
            yield return Until(() => _last.HasValue, 1.5f);
            yield return Pass(.1f);
            Check(his.IsOut, $"near his end already it is his end ({his.State}, {his.Health.Current:0} left)");
            Both("his_end");
            yield return Until(() => !_thirst.Drinks, 6f);
            yield return Pass(1f);
        }
    }
}
