using System;
using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Plays the first chapter in the world: puts people where a scene needs them, gives them their words, and shows what the rules of <see cref="BlackCloth"/> decide.
    /// The tools that measure and photograph run without it, unless "-story" is asked for. "-scene After" begins at a later scene.
    /// </summary>
    public sealed class StoryDirector : MonoBehaviour
    {
        private const float LookAgain = .2f;
        /// <summary>How far the crack has come after the first man, a part of the blade.</summary>
        private const float FirstCrack = .56f, Ember = .035f;

        [SerializeField] private PlayerController player;
        [SerializeField] private GameSession session;
        [SerializeField] private Hud hud;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private Menu menu;
        [SerializeField] private Light sun;
        [SerializeField] private Material cloth, crack;
        [SerializeField] private Texture2D redEyes;
        [SerializeField] private AudioClip heartbeat, wakes;
        [SerializeField] private Vector3 morningSun = new Vector3(21f, 62f, 0f);
        [SerializeField] private Color morningLight = new Color(1f, .87f, .72f);

        private BlackCloth _story;
        private Combatant _self;
        private SwordAnimator _body;
        private SwordCloth _wrapped;
        private SwordMark _mark;
        private EnemyController _jubei;
        private Combatant _jubeiBody;
        private AudioSource _inside;
        private StoryPlace[] _onTheWay;
        private float _sinceLook, _boyWaits;
        private bool _boyRan, _fireLow;
        private Vector3 _token;

        public BlackCloth Story => _story;

        private void Awake()
        {
            if (Saved.ToolRuns && Array.IndexOf(Environment.GetCommandLineArgs(), "-story") < 0) { enabled = false; return; }
            session.Opens = Open;
        }

        // ------------------------------------------------ the beginning
        private bool Open()
        {
            Prepare();
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-scene");
            bool asked = at >= 0 && at + 1 < args.Length && Enum.TryParse(args[at + 1], true, out _first);
            if (asked || Array.IndexOf(args, "-chapter") >= 0 || Saved.ToolRuns) Begin();
            else StartCoroutine(ShowTitle());
            return true;
        }

        private Scene _first = Scene.Path;

        /// <summary>The village as it lives, with the name of the game over it, until the player begins.</summary>
        private IEnumerator ShowTitle()
        {
            player.StandsStill = true;
            hud.Quiet = true;
            cameraRig.Overlook(StoryPlace.Find("Title").transform);
            yield return GameTime.Wait(.6f);
            hud.FadeIn();
            menu.OpenTitle();
            bool begins = false;
            menu.Begins += scene => { _first = scene; begins = true; };
            while (!begins) yield return null;
            hud.FadeOut();
            while (!hud.IsDark) yield return null;
            cameraRig.Overlook(null);
            hud.Quiet = false;
            player.StandsStill = false;
            Begin();
        }

        /// <summary>Everything that does not depend on where the story begins.</summary>
        private void Prepare()
        {
            _self = player.GetComponent<Combatant>();
            _body = player.GetComponent<SwordAnimator>();
            _jubei = FindFirstObjectByType<EnemyController>();
            _jubeiBody = _jubei.GetComponent<Combatant>();
            _onTheWay = Array.ConvertAll(new[] { "FirstTorii", "Bamboo", "EmptyClearing", "Village" }, StoryPlace.Find);
            _mark = SwordMark.On(_body, crack);
            _inside = gameObject.AddComponent<AudioSource>();
            _inside.ignoreListenerVolume = true; // it is not heard with the ears
            _inside.playOnAwake = false;

            _jubei.gameObject.SetActive(false);
            foreach (VillagerMind who in VillagerMind.All) who.Speak(Scene.Village);
            Place("Ume", "hearth", true);
            Place("Tetsuzo", "anvil", true);
            Place("Gohei", "furrow", true);
            Place("Oyuki", "well", true);
        }

        private void Begin()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            menu.MayPause = true;
            Scene first = BlackCloth.Again(_first);
            Saved.Story = first;
            Saved.Keep();
            _story = new BlackCloth(first);
            _story.Began += Begin;
            _story.StandoffChanged += OnStandoff;
            _jubei.StaysDead = true;
            _jubei.Attacked += _story.Fight;
            _jubeiBody.Fighter.Died += _story.JubeiDied;
            session.WokeUp += _story.FightBrokenOff;
            talk.Finished += OnTalked;
            talk.Said += OnSaid;
            talk.Taken += TakeToken;
            talk.NameOfSeat = seat => _story.MayRest && StoryPlace.Find("Bed").Holds(seat.transform.position) ? "E  Rest here tonight" : null;

            player.MayDraw = !_story.ClothOn;
            if (_story.ClothOn) _wrapped = SwordCloth.On(_body, cloth);
            if (first == Scene.Path) { StartCoroutine(TellBeginning()); return; }
            Begin(first, false);
            StoryPlace start = StoryPlace.Find(first == Scene.Village || first == Scene.BoyGone ? "Village" : first == Scene.After ? "ClearingEdge" : "Morning");
            if (first >= Scene.After) { _mark.Grown = FirstCrack; _mark.Heat = Ember; _body.Lids.Wear(redEyes); }
            PutPlayer(start);
            if (first != Scene.Morning) hud.FadeIn(); // that one opens the screen itself
        }

        private IEnumerator TellBeginning()
        {
            player.StandsStill = true;
            yield return GameTime.Wait(.8f);
            hud.Tell(BlackClothWords.Opening);
            yield return GameTime.Wait(4.2f);
            hud.Tell("");
            yield return GameTime.Wait(1.3f);
            player.StandsStill = false;
            hud.FadeIn();
        }

        private void PutPlayer(StoryPlace place)
        {
            _self.Motor.Teleport(place.transform.position + Vector3.up * .05f, place.transform.rotation);
            cameraRig.LookAlong(place.transform.eulerAngles.y);
        }

        // ------------------------------------------------ every moment
        private void Update()
        {
            if (_story == null || !player.isActiveAndEnabled) return;
            Vector3 here = player.transform.position;
            float toJubei = _jubei.gameObject.activeInHierarchy ? _self.DistanceTo(_jubeiBody) : float.MaxValue;
            if (!_self.Fighter.IsDead && !_jubeiBody.Fighter.IsDead)
            {
                if (_story.NearJubei(toJubei)) talk.Murmur(BlackClothWords.JubeiInsists, "Jubei");
                if (_story.Standoff == Standoff.Fights && toJubei > 34f) _story.FightBrokenOff();
            }
            if (_story.MayRest && player.SeatTaken != null && StoryPlace.Find("Bed").Holds(here)) _story.LiesDown();

            if ((_sinceLook += Time.deltaTime) < LookAgain) return;
            _sinceLook = 0f;
            foreach (StoryPlace place in _onTheWay)
                if (_story.Scene == Scene.Path && place.Holds(here) && _story.Reaches(place.Called) && BlackClothWords.OnThePath.TryGetValue(place.Called, out string words)) talk.Murmur(words);
            if (_story.BoyMayGo && (_boyWaits += LookAgain) > 12f && !Person("Sota").Runs)
            {
                // He is being watched all the time: then he runs off by himself, and is gone when he is out of sight.
                Person("Sota").Runs = true;
                Person("Sota").Send("rock");
            }
            if (_story.Scene == Scene.Village && MayChange()) _story.Walks(Distance("Ume"), Distance("Tetsuzo"));
            StoryPlace red = StoryPlace.Find("RedCloth");
            if (red.Shown != _story.RedCloth && Unseen(red.transform.position + Vector3.up * 1.5f)) red.Show(_story.RedCloth);
            if (_story.Scene == Scene.After && !_story.HasToken)
            {
                float far = Vector3.Distance(here, _token);
                talk.Offers = far < 1.7f && !talk.Busy ? "E  Take the token" : "";
                _story.FromToken(far);
                if (_story.HasToken) HideToken();
            }
        }

        private float Distance(string who) => Vector3.Distance(Person(who).transform.position, player.transform.position);

        private static VillagerMind Person(string name)
        {
            foreach (VillagerMind who in VillagerMind.All) if (who.Name == name) return who;
            throw new InvalidOperationException($"{name} is not in the village");
        }

        /// <summary>Those who are somewhere else in the next scene must not vanish or appear before his eyes.</summary>
        private bool MayChange() =>
            !talk.Busy && Unseen(Person("Sota").Head) && Unseen(_jubei.transform.position + Vector3.up);

        private static bool Unseen(Vector3 point)
        {
            Transform eye = Camera.main.transform;
            Vector3 to = point - eye.position;
            return to.magnitude > 75f || Vector3.Angle(eye.forward, to) > 62f && to.magnitude > 3f || Physics.Linecast(eye.position, point, Layers.Scenery, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Sends somebody to a place; if nobody can see it they are there at once.</summary>
        private void Place(string who, string place, bool there = false)
        {
            VillagerMind person = Person(who);
            person.Send(place, there || Unseen(person.Head));
        }

        // ------------------------------------------------ scenes
        private void Begin(Scene scene) => Begin(scene, true);

        /// <param name="begun">The player is in the world already and may be looking.</param>
        private void Begin(Scene scene, bool begun)
        {
            Saved.Story = BlackCloth.Again(scene);
            Saved.Keep();
            foreach (VillagerMind who in VillagerMind.All) { who.Speak(scene); who.Wary = scene >= Scene.After; }
            switch (scene)
            {
                case Scene.BoyGone:
                    // She may be seen coming out of her house, but not appear from nowhere.
                    Person("Ume").Send("square", !begun || Unseen(Person("Ume").Head) && Unseen(StoryPlace.Find("Square").transform.position + Vector3.up));
                    Person("Ume").Calls = true;
                    Person("Sota").Runs = false;
                    Place("Sota", "rock", true);
                    _jubei.gameObject.SetActive(true);
                    _jubei.Waits = true;
                    StoryPlace edge = StoryPlace.Find("ClearingEdge");
                    session.WakeAt(edge.transform.position, edge.transform.rotation);
                    break;
                case Scene.Awakening:
                    StartCoroutine(Awakening());
                    break;
                case Scene.After:
                    Person("Sota").Runs = false;
                    Person("Sota").LetGo();
                    Place("Ume", "hearth");
                    Place("Tetsuzo", "beside");
                    LowerFire(true);
                    break;
                case Scene.Night:
                    StartCoroutine(Night());
                    break;
                case Scene.Morning:
                    _jubei.gameObject.SetActive(false);
                    Person("Ume").LetGo();
                    Person("Tetsuzo").LetGo();
                    Person("Sota").Send("morning", true);
                    StoryPlace.Find("Stick").Show(true);
                    LowerFire(false);
                    sun.transform.rotation = Quaternion.Euler(morningSun);
                    sun.color = morningLight;
                    PutPlayer(StoryPlace.Find("Morning"));
                    hud.FadeIn();
                    break;
            }
        }

        private void OnTalked(string who)
        {
            _story.Talked(who);
            if (_story.Scene == Scene.Village && who != "Ume" && who != "Tetsuzo") Person(who).LetGo();
        }

        private void OnSaid(Line line)
        {
            if (_story.Standoff == Standoff.Speaks) Person("Sota").Speaks = line.Who == "Sota";
        }

        // ------------------------------------------------ the clearing
        private void OnStandoff(Standoff standoff)
        {
            switch (standoff)
            {
                case Standoff.Speaks:
                    Func<Vector3> there = () => _jubei.transform.position;
                    talk.Play(Dialogue.Of(BlackClothWords.JubeiAndTheBoy), there, () =>
                    {
                        SendBoyHome();
                        talk.Play(Dialogue.Of(BlackClothWords.JubeiAlone), there, _story.JubeiHasSpoken);
                    });
                    break;
                case Standoff.Waits:
                    _jubei.StandDown();
                    break;
                case Standoff.Fights:
                    talk.Interrupt();
                    SendBoyHome();
                    player.MayDraw = true;
                    if (_wrapped != null) _wrapped.Fall();
                    _jubei.Challenge();
                    break;
            }
        }

        private void SendBoyHome()
        {
            if (_boyRan) return;
            _boyRan = true;
            VillagerMind boy = Person("Sota");
            boy.Speaks = false;
            boy.Runs = true;
            boy.Send("home");
        }

        /// <summary>The sound goes away, the blood runs into the blade, it beats once like a heart, and somebody speaks.</summary>
        private IEnumerator Awakening()
        {
            player.KeepsSword = true;
            hud.Quiet = true;
            _mark.Blood = 1f;
            yield return GameTime.Wait(1.1f);
            while (_self.Fighter.IsDead) yield return null; // both fell: he has to wake up first
            player.StandsStill = true;
            _self.SwordDrawn = true;
            for (float t = 0f; t < 1f; t += GameTime.Step / 1.3f) { Saved.Hush = 1f - t; yield return null; }
            Saved.Hush = 0f;
            while (!_self.BladeReady || _self.Fighter.State != CombatState.Idle) yield return null;

            Transform sword = _body.Sword;
            Vector3 side = sword.right * (Vector3.Dot(sword.right, sword.position + sword.forward * .3f - player.transform.position) < 0f ? -1f : 1f);
            Vector3 from = (side + Vector3.up * .45f).normalized * .40f;
            const float look = 8.6f;
            cameraRig.Dwell(sword, new Vector3(0f, -.012f, .21f), from, look);
            _inside.PlayOneShot(wakes, .55f * Saved.Sound);
            for (float t = 0f; t < 4f; t += GameTime.Step)
            {
                _mark.Grown = FirstCrack * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.5f, 3.4f, t));
                _mark.Blood = 1f - Mathf.InverseLerp(.9f, 3.8f, t);
                _mark.Heat = .55f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.4f, 3.9f, t));
                yield return null;
            }
            _mark.Blood = 0f;
            _inside.PlayOneShot(heartbeat, Saved.Sound);
            for (float t = 0f; t < 1.7f; t += GameTime.Step)
            {
                float beat = Mathf.Exp(-Mathf.Pow((t - .07f) / .10f, 2f)) + .75f * Mathf.Exp(-Mathf.Pow((t - .34f) / .13f, 2f));
                _mark.Heat = Mathf.Lerp(.55f, .12f, Mathf.InverseLerp(.4f, 1.6f, t)) + 2f * beat;
                yield return null;
            }
            talk.Murmur(BlackClothWords.Voice, "???");
            _body.Lids.Wear(redEyes);
            while (cameraRig.InSnapshot) yield return null;
            talk.Murmur(BlackClothWords.AnswerToVoice);
            for (float t = 0f; t < 1f; t += GameTime.Step / 2.6f)
            {
                Saved.Hush = t;
                _mark.Heat = Mathf.Lerp(.12f, Ember, t);
                yield return null;
            }
            Saved.Hush = 1f;
            player.KeepsSword = false;
            _self.SwordDrawn = false;
            player.StandsStill = false;
            hud.Quiet = false;
            LayToken();
            _story.SwordIsQuiet();
        }

        private void LayToken()
        {
            // Beside him, on the side where the player stands, clear of his clothes.
            var bones = _jubei.GetComponentInChildren<Animator>();
            Vector3 hips = bones.GetBoneTransform(HumanBodyBones.Hips).position, along = bones.GetBoneTransform(HumanBodyBones.Head).position - hips;
            Vector3 way = Vector3.Cross(Vector3.up, along).normalized;
            if (Vector3.Dot(way, player.transform.position - hips) < 0f) way = -way;
            _token = hips + along * .45f + way * .72f;
            StoryPlace thing = StoryPlace.Find("Token");
            Vector3 up = Vector3.up;
            if (Physics.Raycast(_token + Vector3.up * 1.5f, Vector3.down, out RaycastHit hit, 4f, Layers.Scenery, QueryTriggerInteraction.Ignore)) (_token, up) = (hit.point, hit.normal);
            thing.transform.SetPositionAndRotation(_token + up * .004f, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(8f, 40f, 0f));
            thing.Show(true);
        }

        private void TakeToken()
        {
            _story.TakesToken();
            HideToken();
        }

        private void HideToken()
        {
            talk.Offers = "";
            StoryPlace.Find("Token").Show(false);
        }

        // ------------------------------------------------ the village afterwards
        /// <summary>The fire of the smithy burns low: its light on the walls, and the coals.</summary>
        private void LowerFire(bool low)
        {
            if (_fireLow == low) return;
            _fireLow = low;
            var block = new MaterialPropertyBlock();
            foreach (Renderer part in GameObject.Find("Smithy").GetComponentsInChildren<Renderer>(true))
            {
                Material[] looks = part.sharedMaterials;
                for (int i = 0; i < looks.Length; i++)
                {
                    if (!low) { part.SetPropertyBlock(null, i); continue; }
                    if (!looks[i].HasProperty("_FireColor")) continue;
                    block.SetColor("_FireColor", looks[i].GetColor("_FireColor") * .3f);
                    block.SetColor("_EmissionColor", looks[i].GetColor("_EmissionColor") * .3f);
                    part.SetPropertyBlock(block, i);
                }
            }
        }

        private IEnumerator Night()
        {
            player.StandsStill = true;
            yield return GameTime.Wait(1.6f);
            hud.FadeOut();
            for (float t = 1f; t > .12f; t -= GameTime.Step / 1.6f) { Saved.Hush = t; yield return null; }
            yield return GameTime.Wait(1f);
            player.GetUp();
            hud.Tell(BlackClothWords.Dream);
            yield return GameTime.Wait(6.5f);
            hud.Tell("");
            yield return GameTime.Wait(1.8f);
            hud.Tell(BlackClothWords.Title, BlackClothWords.TitleBelow, true);
            yield return GameTime.Wait(5f);
            hud.Tell("");
            yield return GameTime.Wait(1.6f);
            Saved.Hush = 1f;
            player.StandsStill = false;
            _story.WakesUp();
        }

        private void OnDestroy() => Saved.Hush = 1f;
    }
}
