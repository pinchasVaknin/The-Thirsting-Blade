using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>One place that turns every blade contact into sparks, sound, a pause and a camera kick of matching strength.</summary>
    public sealed class ContactEffects : MonoBehaviour
    {
        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private ParticleSystem blood;
        [SerializeField] private ParticleSystem flash;
        [SerializeField] private AudioClip[] clashes;
        [SerializeField] private AudioClip parry;
        [SerializeField] private AudioClip hit;
        [SerializeField] private AudioClip opened;
        [SerializeField] private AudioClip decisive;
        [SerializeField] private ParticleSystem straw;
        [SerializeField] private AudioClip thud, knock;
        [SerializeField] private CameraRig cameraRig;

        private AudioSource[] _voices;
        private int _next;
        private static ContactEffects _here;

        private void Awake()
        {
            _here = this;
            _voices = new AudioSource[4];
            for (int i = 0; i < _voices.Length; i++)
            {
                var voice = new GameObject("Voice").AddComponent<AudioSource>();
                voice.transform.SetParent(transform);
                voice.spatialBlend = .7f;
                voice.minDistance = 3f;
                voice.playOnAwake = false;
                _voices[i] = voice;
            }
        }

        private void OnEnable() => Combatant.BladeContact += OnContact;
        private void OnDisable() => Combatant.BladeContact -= OnContact;

        private void OnContact(Combatant striker, Combatant victim, StrikeOutcome outcome, Vector3 point)
        {
            Vector3 away = (striker.transform.position - victim.transform.position).normalized;
            if (!victim.Definition.bleeds || !striker.Definition.bleeds) { Practise(outcome, victim.Definition.bleeds, point, away); return; }
            switch (outcome)
            {
                case StrikeOutcome.Hit:
                    Emit(blood, point, away, 16);
                    Play(hit, point, 1f);
                    if (Combatant.ByArrow && victim.Definition.faction != Faction.Player) break; // far away: nothing shakes here
                    bool burns = striker.Fighter.Burns;
                    if (burns) { Emit(blood, point, away, 24); GameTime.SlowMotion(.4f, .55f); }
                    GameTime.HitStop(burns ? .12f : .06f);
                    cameraRig.Kick(burns ? .7f : .45f);
                    break;
                case StrikeOutcome.Decisive:
                    Emit(blood, point, away, 44);
                    Play(hit, point, 1f);
                    Play(decisive, point, 1f);
                    GameTime.HitStop(.13f);
                    GameTime.SlowMotion(.35f, .6f);
                    cameraRig.Kick(.6f);
                    cameraRig.PushIn(1f);
                    break;
                case StrikeOutcome.Clashed:
                    Emit(sparks, point, Vector3.up, 46);
                    Emit(flash, point, Vector3.up, 1);
                    Play(parry, point, .7f);
                    Play(clashes[Random.Range(0, clashes.Length)], point, 1f);
                    GameTime.HitStop(.08f);
                    cameraRig.Kick(.5f);
                    break;
                case StrikeOutcome.Parried:
                    Emit(sparks, point, away, 34);
                    Emit(flash, point, away, 1);
                    Play(parry, point, 1f);
                    GameTime.HitStop(.09f);
                    GameTime.SlowMotion(.45f, .45f);
                    cameraRig.Kick(.35f);
                    break;
                case StrikeOutcome.Blocked:
                case StrikeOutcome.GuardBroken:
                    Emit(sparks, point, away, striker.Fighter.Burns ? 52 : 18);
                    Play(clashes[Random.Range(0, clashes.Length)], point, .8f);
                    GameTime.HitStop(striker.Fighter.Burns ? .1f : .04f);
                    cameraRig.Kick(outcome == StrikeOutcome.Blocked && !striker.Fighter.Burns ? .25f : .5f);
                    break;
            }
            if (victim.Fighter.IsDead) GameTime.SlowMotion(.3f, 1.1f);
            else if (victim.Fighter.IsOpen || striker.Fighter.IsOpen)
            {
                Play(opened, point, 1f);
                GameTime.SlowMotion(.4f, .4f);
                cameraRig.PushIn(.6f);
            }
        }

        /// <summary>Wood on straw, wood on wood: nobody is hurt.</summary>
        /// <param name="shoved">It is a man who was touched.</param>
        private void Practise(StrikeOutcome outcome, bool shoved, Vector3 point, Vector3 away)
        {
            if (outcome == StrikeOutcome.Evaded) return;
            bool landed = outcome == StrikeOutcome.Hit || outcome == StrikeOutcome.Decisive;
            if (landed && !shoved) Emit(straw, point, away, 14);
            Play(landed ? thud : knock, point, shoved && landed ? .6f : 1f);
            GameTime.HitStop(landed ? .045f : .05f);
            cameraRig.Kick(shoved && landed ? .4f : .28f);
        }

        /// <summary>The iron point of an arrow on the edge of a sword.</summary>
        public static void ArrowMeets(Vector3 point, Vector3 back)
        {
            if (_here == null) return;
            // Seen from a hand's breadth: small, or they cover the picture.
            Fine(_here.sparks, point, back, 34, .0022f, 1.5f, .9f, .22f);
        }

        /// <summary>Splinters of a shaft.</summary>
        public static void Splinters(Vector3 point, Vector3 way, int count) { if (_here != null) Fine(_here.straw, point, way, count, .0035f, 1.1f, .7f, .9f); }

        /// <summary>A few drops of blood.</summary>
        public static void Drops(Vector3 point, Vector3 way, int count) { if (_here != null) Fine(_here.blood, point, way, count, .0045f, 1.4f, .35f, .6f); }

        private static void Fine(ParticleSystem system, Vector3 point, Vector3 way, int count, float size, float speed, float spread, float lives)
        {
            system.transform.SetPositionAndRotation(point, Quaternion.identity);
            bool world = system.main.simulationSpace == ParticleSystemSimulationSpace.World;
            for (int i = 0; i < count; i++)
                system.Emit(new ParticleSystem.EmitParams { position = world ? point : Vector3.zero, velocity = (way + Random.insideUnitSphere * spread) * (speed * Random.Range(.4f, 1.3f)), startSize = size * Random.Range(.6f, 1.4f), startLifetime = lives * Random.Range(.5f, 1.2f) }, 1);
        }

        private static void Emit(ParticleSystem system, Vector3 point, Vector3 direction, int count)
        {
            system.transform.SetPositionAndRotation(point, Quaternion.LookRotation(direction + Vector3.up * .5f));
            system.Emit(count);
        }

        private void Play(AudioClip clip, Vector3 point, float volume)
        {
            AudioSource voice = _voices[_next = (_next + 1) % _voices.Length];
            voice.transform.position = point;
            voice.pitch = Random.Range(.94f, 1.06f);
            voice.PlayOneShot(clip, volume);
        }
    }
}
