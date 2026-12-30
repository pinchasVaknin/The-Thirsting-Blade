using System;
using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// "-bowcheck folder": Ren shoots, led by the hand: takes the bow, draws, hits a man far away, shoots quickly, lets it down, takes his arrows back out of earth and tree, is attacked with the bow in his hand, and spares the people of the village.
    /// FAILED must be 0 in bow.txt. "-asplayed" measures the frames. Without a folder he stands on the high road with bow and arrows, three men ahead, to be played.
    /// </summary>
    [DefaultExecutionOrder(400)]
    public sealed class BowWatch : Watching
    {
        [SerializeField] private Ambush ambush;
        [SerializeField] private RenArcher archer;

        private RoadTrap _trap;
        private Combatant _man, _hit;
        private bool _ended;
        private Fighter Ren => Self.Fighter;
        private int Arrows => player.Pack.Arrows;

        protected override string Called => "-bowcheck";
        protected override string Report => "bow.txt";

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
            player.Pack.TakeBow(30);
            player.GetComponent<Combatant>().Motor.Teleport(RoadTrap.Feet(RoadTrap.Before(30f).At) + Vector3.up * .04f, RoadTrap.Before(30f).Way);
            trap.StandReady();
        }

        protected override IEnumerator Watch()
        {
            _trap = FindFirstObjectByType<RoadTrap>();
            for (float t = 0f; !_trap.Ready && t < 40f; t += Step) yield return null;
            if (!Check(_trap.Ready, "they are there")) yield break;
            Put(RoadTrap.Feet(RoadTrap.Before(38f).At), _trap.Cast.Place);
            _trap.StandReady();
            foreach (Bandit one in ambush.Men) { one.StandDown(); one.enabled = false; }
            ambush.enabled = false;
            _man = ambush.Men[1].Self;
            _man.enabled = true;
            foreach (Bandit one in ambush.Men) if (one.Self != _man) one.gameObject.SetActive(false);
            Arrow.Ended += OnEnded;
            yield return Stands(18f);
            yield return Pass(1.5f);

            yield return Takes();
            yield return FarAway();
            yield return Quickly();
            yield return LetDown();
            yield return OutOfTheEarth();
            yield return OutOfATree();
            yield return Attacked();
            yield return Spares();
            Arrow.Ended -= OnEnded;
        }

        private void OnEnded(Combatant victim, bool aside) => (_hit, _ended) = (victim, true);

        private IEnumerator Stands(float metres)
        {
            (Vector3 at, Quaternion way) = RoadTrap.Before(38f);
            (Vector3 there, _) = RoadTrap.Before(38f - metres);
            Put(RoadTrap.Feet(at), there);
            _man.Fighter.Revive();
            (_man.Target, _man.SwordDrawn) = (null, false);
            _man.Motor.Teleport(RoadTrap.Feet(there) + Vector3.up * .04f, Quaternion.LookRotation(Vector3.ProjectOnPlane(at - there, Vector3.up)));
            yield return Pass(.4f);
        }

        private Vector3 Chest => _man.transform.position + Vector3.up * 1.25f;

        /// <summary>The mark in the middle of the picture is brought onto that place, as a hand would do it, while the button is as it is.</summary>
        private IEnumerator LooksAt(Vector3 place, float seconds, PlayerIntent keys)
        {
            for (float t = 0f; t < seconds; t += AsPlayed ? Time.deltaTime : Step)
            {
                Next = keys;
                Turn(place);
                yield return null;
            }
        }

        private void Turn(Vector3 place)
        {
            Vector3 to = place - Camera.main.transform.position;
            cameraRig.LookAlong(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -Mathf.Asin(to.normalized.y) * Mathf.Rad2Deg);
        }

        private IEnumerator Shoots(Vector3 place, float holds)
        {
            (_hit, _ended) = (null, false);
            yield return LooksAt(place, .5f, default);
            yield return LooksAt(place, holds, new PlayerIntent { Grip = true });
            Next = default;
            for (float t = 0f; !_ended && t < 4f; t += AsPlayed ? Time.deltaTime : Step) { Turn(place); yield return null; }
        }

        private const float Drawn = Drawing.Nocks + Drawing.Draws + .2f;

        private void Beside(string name, float right = 1.7f, float ahead = .9f)
        {
            Vector3 mid = Self.transform.position + Vector3.up * 1.25f, way = Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized;
            Snap(name, mid + Vector3.Cross(Vector3.up, way) * right + way * ahead + Vector3.up * .15f, mid + way * .15f, 52f);
        }

        // ------------------------------------------------ one after the other
        /// <summary>The bow on his shoulder from all sides, standing and at a run.</summary>
        private IEnumerator Wears()
        {
            void Round(string name)
            {
                Vector3 mid = Self.transform.position + Vector3.up * 1.25f;
                foreach ((string side, float yaw) in new[] { ("front", 25f), ("right", 80f), ("back", 150f), ("left", 250f) })
                    Snap(name + "_" + side, mid + Self.transform.rotation * Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 1.9f + Vector3.up * .2f, mid, 50f);
            }
            Round("worn");
            for (float t = 0f; t < 1.6f; t += Step) { Next = new PlayerIntent { Move = Vector2.up, Run = true }; yield return null; if (t < 1.2f && t + Step >= 1.2f || t < 1.4f && t + Step >= 1.4f) Round("runs"); }
            Next = default;
            yield return Pass(.6f);
        }

        private IEnumerator Takes()
        {
            player.Pack.TakeBow(8);
            yield return Pass(.2f);
            Check(archer.Bow != null && archer.Bow.Slung && !archer.Out, "the bow hangs on his back");
            yield return Wears();
            Self.SwordDrawn = true;
            yield return Pass(1.4f);
            yield return Press(new PlayerIntent { Bow = true });
            for (float t = 0f; archer.Bow.Slung && t < 4f; t += Step) yield return null;
            for (int i = 0; i < 5; i++) { yield return Pass(.2f); Beside("takes"); }
            yield return Pass(.3f);
            Check(archer.InHand && Body.SwordIsAway && Vector3.Distance(archer.Bow.Place, Body.LeftFist) < .02f, $"the sword goes home and the bow is in his left hand ({Vector3.Distance(archer.Bow.Place, Body.LeftFist) * 1000f:0} mm)");
            Shoot("in_hand");
        }

        private IEnumerator FarAway()
        {
            float whole = _man.Fighter.Health.Current;
            int had = Arrows;
            yield return LooksAt(Chest, .5f, default);
            var keys = new PlayerIntent { Grip = true };
            yield return LooksAt(Chest, .36f, keys);
            Beside("reaches");
            yield return LooksAt(Chest, .5f, keys);
            Beside("nocked");
            yield return LooksAt(Chest, .8f, keys);
            Check(archer.Hands.Drawn > .99f, "it is drawn fully");
            Vector3 aims = (archer.Point - archer.Bow.Place).normalized;
            Transform arrow = null;
            foreach (Transform one in archer.Bow.GetComponentsInChildren<Transform>()) if (one.name.StartsWith("Arrow")) arrow = one;
            float off = arrow != null ? Vector3.Angle(arrow.forward, aims) : 99f;
            Check(off < 9f, $"the arrow on the string points where he looks ({off:0.0} degrees)");
            Check(Vector3.Distance(archer.Point, Chest) < .6f, $"the mark lies on the man, {Vector3.Distance(Self.transform.position, _man.transform.position):0} m away");
            Beside("drawn");
            Beside("drawn_front", .9f, 1.9f);
            Beside("drawn_left", -1.8f, .5f);
            Shoot("aims");
            yield return null;
            yield return LooksAt(Chest + Vector3.up * 5f, .35f, keys);
            Beside("aims_high");
            yield return LooksAt(Self.transform.position + Self.transform.forward * .1f + (Chest - Self.transform.position).normalized * 4f + Vector3.down * 1f, .35f, keys);
            Beside("aims_low");
            yield return LooksAt(Chest, .4f, keys);
            Vector3 began = Self.transform.position;
            keys.Move = Vector2.right;
            yield return LooksAt(Chest, 1f, keys);
            float went = Vector3.Distance(began, Self.transform.position);
            Check(went > .7f && went < 1.6f, $"he goes sideways with it, slowly ({went:0.00} m in a second)");
            Beside("walks");
            keys.Move = Vector2.zero;
            yield return LooksAt(Chest, .5f, keys);
            (_hit, _ended) = (null, false);
            Next = default;
            for (float t = 0f; !_ended && t < 4f; t += AsPlayed ? Time.deltaTime : Step) { Turn(Chest); yield return null; }
            float took = whole - _man.Fighter.Health.Current;
            Check(_hit == _man, $"let go, it hits him ({(_hit != null ? _hit.name : "nobody")})");
            Check(took > 25f && !_man.Fighter.IsOut, $"it takes {took:0} of {whole:0}");
            Check(Arrows == had - 1, $"one arrow less ({Arrows})");
            Shoot("hit");
            yield return Pass(.6f);
        }

        private IEnumerator Quickly()
        {
            yield return Stands(8f);
            float whole = _man.Fighter.Health.Current;
            yield return Shoots(Chest, .06f);
            float took = whole - _man.Fighter.Health.Current;
            Check(_hit == _man && took > 5f && took < 20f, $"a click is a quick weak shot: {took:0}");
            yield return Pass(.5f);
        }

        private IEnumerator LetDown()
        {
            int had = Arrows;
            yield return LooksAt(Chest, Drawn, new PlayerIntent { Grip = true });
            yield return LooksAt(Chest, .05f, new PlayerIntent { Grip = true, Feint = true });
            yield return LooksAt(Chest, .6f, new PlayerIntent { Grip = true });
            Check(archer.Hands.Drawn <= 0f && Arrows == had, "the right button lets it down, and no arrow is lost");
            Next = default;
            yield return Pass(2.4f);
            Check(!archer.Aims, "he does not stand there with a raised bow for ever");
            Beside("lowered");
        }

        private IEnumerator OutOfTheEarth()
        {
            _man.gameObject.SetActive(false);
            (Vector3 at, _) = RoadTrap.Before(26f);
            Vector3 place = RoadTrap.Feet(at);
            yield return Shoots(place, Drawn);
            Arrow one = Last();
            Check(one != null && Vector3.Distance(one.transform.position, place) < .8f, $"an arrow into the road lands where he aimed ({(one != null ? Vector3.Distance(one.transform.position, place) : 99f):0.00} m off)");
            if (one != null) yield return Takes(one, "earth");
        }

        private Arrow Last()
        {
            Arrow last = null;
            float nearest = 99f;
            foreach (Arrow one in archer.Bow.RenArrows) if (one != null && one.Rests && Vector3.Distance(one.transform.position, archer.Point) < nearest) (last, nearest) = (one, Vector3.Distance(one.transform.position, archer.Point));
            return last;
        }

        private IEnumerator Takes(Arrow one, string name)
        {
            int had = Arrows;
            Vector3 way = Vector3.ProjectOnPlane(one.transform.forward, Vector3.up).normalized;
            yield return GoesTo(one.transform.position - way * .75f, false, null, 14f, .2f);
            yield return Pass(.3f);
            Check(talk.Aside.Contains("arrow"), $"he is offered to take it back ({talk.Aside})");
            yield return Press(new PlayerIntent { Talk = true });
            for (int i = 0; i < 7; i++) { yield return Pass(.35f); if (i > 0) Beside("takes_" + name, 1.6f, .6f); }
            for (float t = 0f; (player.Works || player.PicksUp) && t < 5f; t += AsPlayed ? Time.deltaTime : Step) yield return null;
            Check(Arrows == had + 1 && !one.gameObject.activeSelf, $"it is in the quiver again ({Arrows})");
            Check(archer.InHand, "and the bow still in his hand");
        }

        private IEnumerator OutOfATree()
        {
            Vector3 eye = Self.transform.position + Vector3.up * 1.3f;
            for (int i = 0; i < 72; i++)
            {
                Vector3 way = Quaternion.Euler(0f, i * 5f, 0f) * Vector3.forward;
                if (!Physics.Raycast(eye, way, out RaycastHit hit, 14f, Layers.Scenery, QueryTriggerInteraction.Ignore) || hit.distance < 4f || Mathf.Abs(hit.normal.y) > .2f || Mathf.Abs(Ground(hit.point - way * .6f).y - Self.transform.position.y) > .6f) continue;
                Vector3 place = Ground(hit.point - way * .6f) + Vector3.up * 1.25f + way * .6f;
                yield return Shoots(place, Drawn);
                Arrow one = Last();
                if (!Check(one != null && Vector3.Distance(one.transform.position, place) < .8f, "an arrow into a tree stays there")) yield break;
                yield return Takes(one, "tree");
                yield break;
            }
            Check(false, "no tree near");
        }

        private IEnumerator Attacked()
        {
            _man.gameObject.SetActive(true);
            yield return Stands(9f);
            (_man.Target, _man.SwordDrawn) = (Self, true);
            yield return Pass(1f);
            Check(player.IsAttacked && Self.Target == null && archer.InHand && !Self.SwordDrawn, "attacked with the bow in his hand he keeps it, and looks where he wants");
            yield return Press(new PlayerIntent { ToggleSword = true });
            float took = 0f;
            for (; !Self.BladeReady && took < 4f; took += AsPlayed ? Time.deltaTime : Step) yield return null;
            yield return Pass(.2f);
            Check(Self.BladeReady && archer.Bow.Slung && Self.Target == _man, $"R: the bow goes to his back and the sword is ready after {took:0.0} s");
            _man.Target = null;
            _man.gameObject.SetActive(false);
        }

        private IEnumerator Spares()
        {
            VillagerMind one = null;
            foreach (VillagerMind each in VillagerMind.All) if (one == null && each.isActiveAndEnabled) one = each;
            if (one == null) { Say("nobody of the village is there"); yield break; }
            Put(one.transform.position + Vector3.forward * 5f, one.transform.position);
            yield return Pass(1.5f);
            yield return Press(new PlayerIntent { Bow = true });
            yield return Pass(3.2f);
            int had = Arrows;
            for (float t = 0f; t < Drawn; t += AsPlayed ? Time.deltaTime : Step) { Next = new PlayerIntent { Grip = true }; Turn(one.transform.position + Vector3.up * 1.2f); yield return null; }
            Check(archer.InHand && archer.Hands.Drawn > .9f && !archer.MayShoot, $"he may not shoot at people of the village ({one.name}, {Vector3.Distance(one.transform.position, Self.transform.position):0.0} m, in hand {archer.InHand}, drawn {archer.Hands.Drawn:0.00}, aims {archer.Aims}, {Ren.State}, works {player.Works}, partner {player.Partner})");
            Shoot("spares");
            Next = default;
            yield return Pass(.5f);
            Check(Arrows == had, "and does not");
        }
    }
}
