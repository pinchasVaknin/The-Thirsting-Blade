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
        internal const float FirstCrack = .56f, Ember = .035f;

        [SerializeField] private PlayerController player;
        [SerializeField] private GameSession session;
        [SerializeField] private Hud hud;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private Menu menu;
        [SerializeField] private MapView map;
        [SerializeField] private Light sun;
        [SerializeField] private Material cloth, crack, wetBlood;
        [SerializeField] private Texture2D redEyes;
        [SerializeField] private AudioClip heartbeat, wakes, pluck, lockOpens, cageOpens, drip, bloodRises, steelBreaks;
        [SerializeField] private Vector3 morningSun = new Vector3(21f, 62f, 0f);
        [SerializeField] private Color morningLight = new Color(1f, .87f, .72f);

        private BlackCloth _story;
        private Combatant _self;
        private SwordAnimator _body;
        private SwordCloth _wrapped;
        private SwordMark _mark;
        private SwordBlood _blood;
        private SwordThirst _thirst;
        private EnemyController _jubei;
        private Combatant _jubeiBody;
        private AudioSource _inside;
        private StoryPlace[] _onTheWay;
        private readonly System.Collections.Generic.List<StoryPlace> _mugwort = new System.Collections.Generic.List<StoryPlace>();
        private readonly System.Collections.Generic.List<Task> _tasks = new System.Collections.Generic.List<Task>(2);
        private StoryPlace _cage, _plant;
        private CageOpening _door;
        private float _sinceLook;
        private bool _boyLeft, _caged, _opening, _fireLow;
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
            for (int i = 0; i < StoryPlace.Plants; i++) _mugwort.Add(StoryPlace.Find("Mugwort" + i));
            _cage = StoryPlace.Find("Cage");
            _door = CageOpening.On(gameObject, lockOpens, cageOpens);
            _mark = SwordMark.On(_body, crack);
            _inside = gameObject.AddComponent<AudioSource>();
            _inside.ignoreListenerVolume = true; // it is not heard with the ears
            _inside.playOnAwake = false;
            _blood = SwordBlood.On(_body, wetBlood, drip, _inside);
            _thirst = SwordThirst.On(player, _mark, _blood, _inside, new SwordThirst.Sounds { Rises = bloodRises, Heartbeat = heartbeat }, Ember);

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
            _story = new BlackCloth(first, Saved.SoFar);
            if (first == Scene.Path) Saved.Known = Saved.KnownForest = Saved.Pack = "";
            if (first != Scene.Morning || Array.IndexOf(Environment.GetCommandLineArgs(), "-scene") >= 0 && !Saved.PlaysItself) Saved.Place = "";
            _returns = Whereabouts.Read(Saved.Place, out Whereabouts was);
            player.Pack.Remember(Saved.Pack);
            player.Pack.Changed += () => { Saved.Pack = player.Pack.Kept; Keep(); };
            FindFirstObjectByType<Savings>().Open();
            FindFirstObjectByType<Chests>().Open(hoard => hoard != Hoard.Camp || _story.Scene > Scene.Clearing);
            map.Remember(Saved.Known);
            map.RememberForest(Saved.KnownForest);
            WalkedBefore(first);
            hud.Corruption = _story.Corruption;
            Saved.Story = first;
            Keep();
            _story.Began += Begin;
            _story.StandoffChanged += OnStandoff;
            _jubei.StaysDead = true;
            _jubei.Attacked += _story.Fight;
            _jubeiBody.Fighter.Died += _story.JubeiDied;
            session.WokeUp += _story.FightBrokenOff;
            session.WokeUp += CleanBlade;
            talk.Finished += OnTalked;
            talk.Said += OnSaid;
            talk.Taken += Take;
            talk.NameOfSeat = seat => _story.MayRest && StoryPlace.Find("Bed").Holds(seat.transform.position) ? "E  Rest here tonight" : null;

            StoryPlace.Find("NorthClosed").Show(first != Scene.Morning);
            player.MayDraw = !_story.ClothOn;
            if (_story.ClothOn) _wrapped = SwordCloth.On(_body, cloth);
            if (first == Scene.Path) { StartCoroutine(TellBeginning()); return; }
            Begin(first, false);
            GoOnFromBefore();
            StoryPlace start = StoryPlace.Find(first == Scene.Village || first == Scene.BoyGone ? "Village" : first <= Scene.After ? "ClearingEdge" : "Morning");
            if (first >= Scene.Freeing) { _mark.Grown = FirstCrack; _mark.Heat = Ember; _body.Lids.Wear(redEyes); }
            PutPlayer(start);
            if (_returns) StartCoroutine(GoesBack(was));
            if (first != Scene.Morning) hud.FadeIn(); // that one opens the screen itself
        }

        /// <summary>Whoever begins in the middle of the story knows the ways he must have come.</summary>
        private void WalkedBefore(Scene first)
        {
            void Way(params string[] places) { for (int i = 0; i + 1 < places.Length; i++) map.Walked(StoryPlace.Find(places[i]).transform.position, StoryPlace.Find(places[i + 1]).transform.position); }
            if (first >= Scene.Village) { map.Walked(new Vector3(0f, 0f, -68f), StoryPlace.Find("FirstTorii").transform.position); Way("FirstTorii", "Bamboo", "EmptyClearing", "Village"); }
            if (first >= Scene.BoyGone) Way("Village", "Square", "Forge", "Square", "Farmhouse", "Glade");
            if (first >= Scene.Freeing) Way("EmptyClearing", "ClearingEdge", "Camp");
        }

        private bool _returns;
        private float _sinceKept;
        private int _notes;

        /// <summary>He goes on where he was when the game was left. It stays dark until the land there is loaded and everybody stands in his place.</summary>
        private IEnumerator GoesBack(Whereabouts was)
        {
            Vector3 at = new Vector3(was.X, was.Y, was.Z);
            Quaternion way = Quaternion.Euler(0f, was.Yaw, 0f);
            player.StandsStill = true;
            bool ground = false;
            float settles = 0f;
            for (float t = 0f; t < 25f && settles < 1.5f; t += Time.unscaledDeltaTime)
            {
                if (!ground && Physics.Raycast(at + Vector3.up * .8f, Vector3.down, out RaycastHit hit, 3f, Layers.Scenery, QueryTriggerInteraction.Ignore)) (ground, at) = (true, hit.point);
                if (!ground && t > 4f && RoadTrap.Ground(at, out Vector3 land)) (ground, at) = (true, land); // the land is not as high there as it was
                if (ground) settles += Time.unscaledDeltaTime;
                _self.Motor.Teleport(at + Vector3.up * .05f, way);
                cameraRig.LookAlong(was.Yaw);
                yield return null;
            }
            if (!ground) PutPlayer(StoryPlace.Find("Morning")); // there is no such place any more
            if (_story.HorseIsSound)
            {
                Horsemanship horse = FindFirstObjectByType<Horsemanship>();
                if (ground) horse.HasHorse(RoadTrap.Feet(new Vector3(was.HorseX, was.HorseY, was.HorseZ)), was.HorseYaw);
                else BringHorse(horse, StoryPlace.Find("Morning").transform);
            }
            player.StandsStill = _returns = false;
            hud.FadeIn();
        }

        /// <summary>Where he is, while nobody fights him and nothing holds him: whoever leaves in the middle of a fight goes on just before it.</summary>
        private void NotesPlace()
        {
            if (_returns || _story.Scene != Scene.Morning || _self.Target != null || player.IsAttacked || !_self.Fighter.CanAct || hud.Film || player.StandsStill || player.Partner != null || player.Labours && !player.Rides) return;
            Steed horse = Steed.Here;
            Transform stands = horse != null ? horse.transform : player.transform;
            Vector3 here = player.Rides ? stands.position - stands.right * 1.3f : player.transform.position;
            Saved.Place = new Whereabouts(here.x, here.y, here.z, player.transform.eulerAngles.y, stands.position.x, stands.position.y, stands.position.z, stands.eulerAngles.y).Kept;
        }

        private void OnApplicationQuit() { if (_story != null) Keep(); }

        private void Keep()
        {
            Saved.SoFar = _story.SoFar;
            Saved.Keep();
        }

        /// <summary>Whoever has been talked with before the game was left has nothing more to say.</summary>
        private void GoOnFromBefore()
        {
            foreach (VillagerMind who in VillagerMind.All) if (_story.HasTalkedWith(who.Name)) who.Talk = null;
            if (_story.Errand == Errand.Carries) Person("Ume").Talk = BlackClothWords.BringsMugwort();
            for (int i = 0; i < _story.Gathered; i++) _mugwort[i].Show(false);
        }

        private IEnumerator TellBeginning()
        {
            player.StandsStill = true;
            yield return GameTime.Wait(.8f);
            hud.Tell(BlackClothWords.Opening);
            AsyncOperation loads = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(Prologue.SceneName, UnityEngine.SceneManagement.LoadSceneMode.Additive);
            yield return GameTime.Wait(4.2f);
            hud.Tell("");
            yield return GameTime.Wait(1.3f);
            while (!loads.isDone) yield return null;
            yield return TheNightAtTheGate();
            hud.Tell(BlackClothWords.TenYearsLater);
            yield return GameTime.Wait(3f);
            hud.Tell("");
            yield return GameTime.Wait(1.3f);
            player.StandsStill = false;
            hud.FadeIn();
        }

        /// <summary>What Ren saw ten years ago (<see cref="Prologue"/>). It begins and ends on a black screen.</summary>
        private IEnumerator TheNightAtTheGate()
        {
            var night = FindFirstObjectByType<Prologue>();
            night.Says = (who, words) => talk.Murmur(words, who);
            hud.Quiet = hud.Film = true;
            (talk.Offers, _enough) = ("Hold E  Skip", 0f);
            hud.FadeIn();
            yield return night.Play(cameraRig, HasSeenEnough, hud.FadeOut);
            talk.Interrupt();
            talk.Offers = "";
            while (!hud.IsDark) yield return null;
            hud.Quiet = hud.Film = false;
            hud.Skips = 0f;
            yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(Prologue.SceneName);
            cameraRig.LookAlong(player.transform.eulerAngles.y);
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
            if ((_sinceKept += LookAgain) > 1f) { _sinceKept = 0f; NotesPlace(); if (++_notes % 20 == 0) Keep(); }
            foreach (StoryPlace place in _onTheWay)
                if (_story.Scene == Scene.Path && place.Holds(here) && _story.Reaches(place.Called) && BlackClothWords.OnThePath.TryGetValue(place.Called, out string words)) talk.Murmur(words);
            if (_story.Scene == Scene.BoyGone && (StoryPlace.Find("EmptyClearing").Holds(here) || StoryPlace.Find("ClearingEdge").Holds(here)) && _story.FindsTracks()) { Keep(); talk.Murmur(BlackClothWords.TheTracks); }
            if (_story.BoyMayGo && !_boyLeft && !talk.Busy) SotaRunsOff();
            if (_story.Scene == Scene.Village && _story.Errand == Errand.Done && !_caged && MayChange()) PutIntoCage();
            if (_story.Scene == Scene.Village && _caged && !talk.Busy) _story.Walks(Distance("Ume"), Distance("Tetsuzo"));
            StoryPlace red = StoryPlace.Find("RedCloth");
            if (red.Shown != _story.RedCloth && Unseen(red.transform.position + Vector3.up * 1.5f)) red.Show(_story.RedCloth);
            if (_story.Scene == Scene.Morning && StoryPlace.Find("RoadNorth").Holds(here)) _story.GoesNorth();
            talk.Offers = WhatIsHere(here);
            hud.Corruption = _story.Corruption;
            Tasks.Of(_story, _tasks);
            hud.ToDo(_tasks);
        }

        /// <summary>He runs out through the gate to tell the man at the clearing, and once nobody sees him he is gone.</summary>
        private void SotaRunsOff()
        {
            VillagerMind boy = Person("Sota");
            _boyLeft = Unseen(boy.Head);
            boy.Runs = !_boyLeft;
            boy.Send(_boyLeft ? "away" : "leaves", _boyLeft);
        }

        /// <summary>What the key does here, before anything else.</summary>
        private string WhatIsHere(Vector3 here)
        {
            _plant = null;
            if (_story.Scene == Scene.Village && _story.Errand == Errand.Gathers && !talk.Busy && !player.PicksUp)
            {
                float nearest = float.MaxValue;
                foreach (StoryPlace plant in _mugwort)
                {
                    float far = plant.Shown ? plant.DistanceTo(here) : float.MaxValue;
                    if (far < nearest && plant.Holds(here)) (_plant, nearest) = (plant, far);
                }
                return _plant != null ? "E  Gather mugwort" : "";
            }
            if (_story.Scene == Scene.Morning) return MapIsNear(here) ? "E  Take the map" : "";
            if (_story.Scene != Scene.Freeing) return "";
            if (!_story.HasToken)
            {
                float far = Vector3.Distance(here, _token);
                _story.FromToken(far);
                if (_story.HasToken) { HideToken(); ShowFound(); }
                else if (far < 1.7f && !talk.Busy && !player.PicksUp) return "E  Take the cage key and the wooden token";
            }
            if (_opening || talk.Busy || Vector3.Distance(here, _cage.transform.position + _cage.transform.forward * 1.2f) > 1.7f) return "";
            return _story.HasToken ? "E  Open the cage" : "The cage is locked";
        }

        private void Take()
        {
            if (player.PicksUp) return;
            if (_plant != null) Gather(_plant);
            else if (_story.Scene == Scene.Morning) TakesMap();
            else if (_story.Scene != Scene.Freeing) return;
            else if (!_story.HasToken)
            {
                if (Vector3.Distance(player.transform.position, _token) >= 1.9f) return;
                Transform hand = Hand;
                player.PickUp(_token, () => { Carry(StoryPlace.Find("Token"), hand); Carry(StoryPlace.Find("Key"), hand); }, () => { _story.TakesToken(); HideToken(); ShowFound(); });
            }
            else if (!_opening) StartCoroutine(OpenCage());
        }

        /// <summary>The charcoal burner has told him of it, and he stands before it.</summary>
        private bool MapIsNear(Vector3 here)
        {
            MapSheet sheet = MapSheet.Here;
            if (sheet == null) return false;
            if (player.Pack.HasForestMap && !player.PicksUp) { sheet.gameObject.SetActive(false); return false; }
            Vector3 to = sheet.transform.position - here;
            return _story.HasTalkedWith(CedarWords.Burner) && !talk.Busy && !player.PicksUp && !player.Works && !player.Rides && _self.Target == null && Mathf.Abs(to.y) < .8f && new Vector2(to.x, to.z).magnitude < 1.5f;
        }

        private void TakesMap()
        {
            if (!MapIsNear(player.transform.position)) return;
            Transform sheet = MapSheet.Here.transform, hand = Hand;
            player.PickUp(sheet.position, () => Savings.InHand(sheet, hand, player.transform), () => { player.Pack.TakesForestMap(); sheet.gameObject.SetActive(false); hud.Found(Find.Map); });
        }

        /// <summary>What it is that he has put away.</summary>
        private void ShowFound() => hud.Found(Find.Key, Find.Token);

        // ------------------------------------------------ the mugwort
        private Transform Hand => player.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.RightHand);

        private void Gather(StoryPlace plant)
        {
            Transform hand = Hand;
            if (!player.PickUp(plant.transform.position, () => Pull(plant, hand), () => plant.Show(false))) return;
            talk.Offers = "";
        }

        /// <summary>It comes out of the ground and hangs from the fist.</summary>
        private void Pull(StoryPlace plant, Transform hand)
        {
            AudioSource.PlayClipAtPoint(pluck, plant.transform.position + Vector3.up * .3f, .8f);
            plant.Taken();
            Carry(plant, hand);
            _story.Gathers();
            Keep();
            if (_story.Errand == Errand.Carries) Person("Ume").Talk = BlackClothWords.BringsMugwort();
        }

        /// <summary>What he took goes where his hand goes, until it is put away.</summary>
        private void Carry(StoryPlace what, Transform hand) => StartCoroutine(GoWith(what.transform.GetChild(0), hand, what.Called.StartsWith("Mugwort") ? .42f : 1f));

        /// <param name="smaller">How much of it he takes: of a plant the upper part.</param>
        private IEnumerator GoWith(Transform thing, Transform hand, float smaller)
        {
            Vector3 off = thing.position - hand.position, home = thing.localPosition;
            Quaternion was = thing.rotation, turn = thing.localRotation;
            float size = thing.localScale.x;
            for (float t = 0f; thing.gameObject.activeSelf; t += Time.deltaTime)
            {
                yield return _afterBodies;
                float k = Mathf.SmoothStep(0f, 1f, t / .3f);
                Vector3 inFist = hand.position + player.transform.forward * .03f + Vector3.down * .05f;
                thing.SetPositionAndRotation(Vector3.Lerp(hand.position + off, inFist, k), Quaternion.Slerp(was, player.transform.rotation * Quaternion.Euler(28f, 0f, -20f), k));
                thing.localScale = Vector3.one * (size * Mathf.Lerp(1f, smaller, k));
            }
            thing.localPosition = home;
            thing.localRotation = turn;
            thing.localScale = Vector3.one * size;
        }

        private static readonly WaitForEndOfFrame _afterBodies = new WaitForEndOfFrame();

        // ------------------------------------------------ the cage
        /// <summary>He does it himself (<see cref="CageOpening"/>), and it is filmed. Then the two talk.</summary>
        private IEnumerator OpenCage()
        {
            if (!_door.Begin(player)) yield break;
            _opening = hud.Film = player.StandsStill = true;
            (talk.Offers, _enough) = ("", 0f);
            cameraRig.Director = _door.Film;
            while (_door.Going && !HasSeenEnough()) yield return null;
            _door.Finish();
            hud.Skips = 0f;
            cameraRig.Director = null;
            hud.Film = player.StandsStill = false;
            talk.Play(Dialogue.Of(BlackClothWords.TheCageIsOpen), Person("Sota").transform, _story.FreesTheBoy);
        }

        private float Distance(string who) => Vector3.Distance(Person(who).transform.position, player.transform.position);

        private static VillagerMind Person(string name)
        {
            foreach (VillagerMind who in VillagerMind.All) if (who.Name == name) return who;
            throw new InvalidOperationException($"{name} is not in the village");
        }

        /// <summary>Those who are somewhere else in the next scene must not vanish or appear before his eyes.</summary>
        private bool MayChange() =>
            !talk.Busy && Unseen(Person("Sota").Head) && Unseen(_cage.transform.position + Vector3.up * 1.4f) && Unseen(StoryPlace.Find("CampThings").transform.position + Vector3.up) && Unseen(_jubei.transform.position + Vector3.up);

        internal static bool Unseen(Vector3 point)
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
            Keep();
            foreach (VillagerMind who in VillagerMind.All) { who.Speak(scene); who.Wary = scene >= Scene.After && !CedarWords.Knows(who.Name); }
            switch (scene)
            {
                case Scene.BoyGone:
                    // She may be seen coming out of her house, but not appear from nowhere.
                    Person("Ume").Send("square", !begun || Unseen(Person("Ume").Head) && Unseen(StoryPlace.Find("Square").transform.position + Vector3.up));
                    Person("Ume").Calls = true;
                    Person("Sota").Runs = false;
                    if (!_caged) PutIntoCage();
                    StoryPlace edge = StoryPlace.Find("ClearingEdge");
                    session.WakeAt(edge.transform.position, edge.transform.rotation);
                    break;
                case Scene.Awakening:
                    StartCoroutine(Awakening());
                    break;
                case Scene.Freeing:
                    if (begun) break;
                    Person("Sota").Send("cage", true);
                    _door.Show(true);
                    ShowCamp(true);
                    LayJubei();
                    break;
                case Scene.After:
                    _opening = false;
                    Person("Sota").Speaks = false;
                    Person("Sota").Runs = true;
                    Person("Sota").Send("home", !begun);
                    if (!begun) { _door.Show(true, true); ShowCamp(true); LayJubei(); }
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
                    Person("Sota").Runs = false;
                    Person("Sota").Send("morning", true);
                    // His camp stays as it was left. Only the fire is out, and where he lay there is a grave: the village has buried him.
                    _door.Show(true, true);
                    ShowCamp(true);
                    FireIsOut();
                    StoryPlace.Find("Grave").Show(true);
                    StoryPlace.Find("NorthClosed").Show(false);
                    _self.Fighter.Revive(); // a night's sleep
                    Horsemanship horse = FindFirstObjectByType<Horsemanship>();
                    horse.MayHeal = !_story.HorseIsSound;
                    if (_story.HorseIsSound && !_returns) BringHorse(horse, StoryPlace.Find("Morning").transform);
                    else horse.Healed += () => { _story.HealsHorse(); Keep(); };
                    StoryPlace.Find("Stick").Show(true);
                    FindFirstObjectByType<TollGate>().Open(_thirst, _story.Toll, kept => { _story.Toll = kept; Keep(); });
                    FindFirstObjectByType<BanditCamp>().Open(_thirst, _story.Camp, kept => { _story.Camp = kept; Keep(); });
                    FindFirstObjectByType<SandalMeeting>().Open(_thirst, _story.Daikichi, kept => { _story.Daikichi = kept; Keep(); });
                    FindFirstObjectByType<Homecoming>().Open(_story.HasTalkedWith, Keep);
                    FindFirstObjectByType<ForestFolk>().Open(_story.HasTalkedWith, () => _story.Camp, () => _story.Daikichi);
                    FindFirstObjectByType<FortGuards>().Open(_thirst, _story.Fort, kept => { _story.Fort = kept; Keep(); });
                    FindFirstObjectByType<BearAttack>().Open(_story.Bear, _story.HasTalkedWith, kept => { _story.Bear = kept; Keep(); });
                    FindFirstObjectByType<WolvesOfTheRoad>().Open(_story.Wolves, kept => { _story.Wolves = kept; Keep(); });
                    FindFirstObjectByType<RoadTrap>().Open(_thirst, _story.Cart, kept => { _story.Cart = kept; Keep(); });
                    LowerFire(false);
                    sun.transform.rotation = Quaternion.Euler(morningSun);
                    sun.color = morningLight;
                    PutPlayer(StoryPlace.Find("Morning"));
                    if (!_returns) hud.FadeIn();
                    break;
            }
        }

        /// <summary>Jubei stands in his camp with the boy in his cage. Done while Ren is still far off, in the house of Ume, so that it is there when he comes in sight.</summary>
        private void PutIntoCage()
        {
            _caged = true;
            Person("Sota").Runs = false;
            Person("Sota").Send("cage", true);
            _door.Show(true);
            ShowCamp(true);
            _jubei.gameObject.SetActive(true);
            _jubei.Waits = true;
        }

        private static void ShowCamp(bool shown)
        {
            StoryPlace.Find("CampThings").Show(shown);
            StoryPlace.Find("Tracks").Show(shown);
        }

        /// <summary>Whoever goes on from another day finds him lying where he fell.</summary>
        private void LayJubei()
        {
            _jubei.gameObject.SetActive(true);
            _jubei.Waits = true;
            while (!_jubeiBody.Fighter.IsDead) _jubeiBody.Fighter.Pierce(1000f, BodyZone.Torso);
        }

        /// <summary>Whoever goes on from another day finds it before the house.</summary>
        private static void BringHorse(Horsemanship horse, Transform door)
        {
            Vector3 at = door.position + door.forward * 5f + door.right * 2.5f;
            horse.HasHorse(UnityEngine.AI.NavMesh.SamplePosition(at, out UnityEngine.AI.NavMeshHit hit, 6f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : at, door.eulerAngles.y + 80f);
        }

        /// <summary>Nobody has laid wood on it in the night.</summary>
        private static void FireIsOut()
        {
            Transform camp = StoryPlace.Find("CampThings").transform;
            foreach (ParticleSystem smoke in camp.GetComponentsInChildren<ParticleSystem>(true)) smoke.gameObject.SetActive(false);
            Dim(camp.gameObject, 0f);
        }

        private void OnTalked(string who)
        {
            Errand before = _story.Errand;
            _story.Talked(who);
            Keep();
            if (before == Errand.None && _story.Errand == Errand.Gathers && !_story.HasTalkedWith("Sota"))
            {
                // He wants to see the sword before Ren is off again: he comes running to the way that leads to the field.
                Person("Sota").Runs = true;
                Place("Sota", "farewell");
            }
            if (_story.Scene == Scene.Village && who != "Ume" && who != "Tetsuzo") Person(who).LetGo();
        }

        private void OnSaid(Line line)
        {
            if (_opening) Person("Sota").Speaks = line.Who == "Sota";
        }

        // ------------------------------------------------ the clearing
        private void OnStandoff(Standoff standoff)
        {
            switch (standoff)
            {
                case Standoff.Speaks:
                    talk.Play(Dialogue.Of(BlackClothWords.JubeiSpeaks), _jubei.transform, _story.JubeiHasSpoken, line => line == 1 ? Person("Sota").transform : null);
                    break;
                case Standoff.Waits:
                    _jubei.StandDown();
                    break;
                case Standoff.Fights:
                    talk.Interrupt();
                    player.MayDraw = true;
                    if (_wrapped != null) _wrapped.Fall();
                    _jubei.Challenge();
                    break;
            }
        }

        /// <summary>The key is kept down, as in a conversation.</summary>
        private bool HasSeenEnough()
        {
            _enough = player.HoldsTalk ? _enough + GameTime.Step : 0f;
            hud.Skips = _enough / .9f;
            return _enough > .9f;
        }

        private float _enough;

        private void CleanBlade() => _thirst.Clean();

        /// <summary>The sound goes away, the sword drinks (<see cref="SwordWakes"/>), and somebody speaks.</summary>
        private IEnumerator Awakening()
        {
            player.KeepsSword = true;
            hud.Quiet = true;
            _mark.Blood = 1f;
            _blood.Rate = 1.2f;
            yield return GameTime.Wait(1.1f);
            while (_self.Fighter.IsDead) yield return null; // both fell: he has to wake up first
            player.StandsStill = true;
            _self.SwordDrawn = true;
            for (float t = 0f; t < 1f; t += GameTime.Step / 1.3f) { Saved.Hush = 1f - t; yield return null; }
            Saved.Hush = 0f;
            while (!_self.BladeReady || _self.Fighter.State != CombatState.Idle) yield return null;

            var bones = _jubei.GetComponentInChildren<Animator>();
            var sounds = new SwordWakes.Sounds { Heartbeat = heartbeat, Breath = wakes, Rises = bloodRises, Breaks = steelBreaks };
            var film = new SwordWakes(_body, _mark, _blood, bones.GetBoneTransform(HumanBodyBones.Spine), _inside, sounds, FirstCrack, Ember);
            film.EyesChange += () => _body.Lids.Wear(redEyes);
            film.Speaks += () => talk.Murmur(BlackClothWords.Voice, "???");
            yield return film.Play(cameraRig, HasSeenEnough);
            hud.Skips = 0f;
            yield return GameTime.Wait(1.4f);
            talk.Murmur(BlackClothWords.AnswerToVoice);
            for (float t = 0f; t < 1f; t += GameTime.Step / 2.6f)
            {
                Saved.Hush = t;
                _mark.Heat = Mathf.Lerp(.15f, Ember, t);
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
            StoryPlace key = StoryPlace.Find("Key");
            Vector3 beside = _token + Vector3.Cross(up, along).normalized * .13f;
            if (Physics.Raycast(beside + Vector3.up * 1.5f, Vector3.down, out hit, 4f, Layers.Scenery, QueryTriggerInteraction.Ignore)) (beside, up) = (hit.point, hit.normal);
            key.transform.SetPositionAndRotation(beside + up * .004f, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0f, 70f, 0f));
            key.Show(true);
        }

        private void HideToken()
        {
            talk.Offers = "";
            StoryPlace.Find("Token").Show(false);
            StoryPlace.Find("Key").Show(false);
        }

        // ------------------------------------------------ the village afterwards
        /// <summary>The fire of the smithy burns low: its light on the walls, and the coals.</summary>
        private void LowerFire(bool low)
        {
            if (_fireLow == low) return;
            _fireLow = low;
            Dim(GameObject.Find("Smithy"), low ? .3f : 1f);
        }

        /// <summary>So much is left of the light of the fire in it.</summary>
        private static void Dim(GameObject where, float left)
        {
            var block = new MaterialPropertyBlock();
            foreach (Renderer part in where.GetComponentsInChildren<Renderer>(true))
            {
                Material[] looks = part.sharedMaterials;
                for (int i = 0; i < looks.Length; i++)
                {
                    if (left >= 1f) { part.SetPropertyBlock(null, i); continue; }
                    if (!looks[i].HasProperty("_FireColor")) continue;
                    block.SetColor("_FireColor", looks[i].GetColor("_FireColor") * left);
                    block.SetColor("_EmissionColor", looks[i].GetColor("_EmissionColor") * left);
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

        private void OnDestroy()
        {
            Saved.Hush = 1f;
        }
    }
}
