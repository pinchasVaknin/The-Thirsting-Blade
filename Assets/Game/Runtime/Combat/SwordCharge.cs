using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game
{
    /// <summary>
    /// How the burning cut looks and sounds (<see cref="Charging"/>): the cracks of the sword light up, dark smoke creeps out of them and drops of lava jump off the steel.
    /// What it opens, the sword drinks from at once, and the fight goes on (<see cref="SwordThirst.Sip"/>). Before the sword has woken there is none of it.
    /// </summary>
    [DefaultExecutionOrder(145)] // after the body and after the thirst, which has the light of the cracks while it drinks
    public sealed class SwordCharge : MonoBehaviour
    {
        private const float Long = .66f, Cools = 1.5f, Glow = 2.4f, Loud = .55f;

        [SerializeField] private PlayerController player;
        [SerializeField] private Material smoke, sparks;
        [SerializeField] private AudioClip burns, isHot;

        private Combatant _self;
        private SwordAnimator _body;
        private SwordThirst _thirst;
        private ParticleSystem _smoke, _lava;
        private AudioSource _roars;
        private Vector3 _tipWas;
        private float _heat, _smokes, _spits;
        private bool _wasHot;

        /// <summary>How hot the steel is, 0..1.</summary>
        public float Heat => _heat;
        public int Smoking => _smoke.particleCount;
        public int Spitting => _lava.particleCount;

        private void Awake()
        {
            (_self, _body) = (player.GetComponent<Combatant>(), player.GetComponent<SwordAnimator>());
            _smoke = Cloud("Smoke of the sword", smoke, 320, -.05f, false);
            _lava = Cloud("Lava of the sword", sparks, 160, .55f, true);
            _roars = new GameObject("Roar of the sword").AddComponent<AudioSource>();
            _roars.transform.SetParent(transform, false);
            (_roars.clip, _roars.loop, _roars.playOnAwake, _roars.spatialBlend, _roars.volume) = (burns, true, false, .6f, 0f);
        }

        private void OnEnable() => Combatant.BladeContact += OnContact;
        private void OnDisable() => Combatant.BladeContact -= OnContact;

        private ParticleSystem Cloud(string name, Material look, int most, float falls, bool streaks)
        {
            var system = new GameObject(name).AddComponent<ParticleSystem>();
            system.transform.SetParent(transform, false);
            ParticleSystem.MainModule main = system.main;
            (main.loop, main.playOnAwake, main.simulationSpace, main.gravityModifier, main.maxParticles) = (false, false, ParticleSystemSimulationSpace.World, falls, most);
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.SizeOverLifetimeModule grows = system.sizeOverLifetime;
            grows.enabled = true;
            grows.size = new ParticleSystem.MinMaxCurve(1f, streaks ? AnimationCurve.Linear(0f, 1f, 1f, .2f) : AnimationCurve.EaseInOut(0f, .7f, 1f, 3.2f));
            ParticleSystem.ColorOverLifetimeModule fades = system.colorOverLifetime;
            fades.enabled = true;
            var over = new Gradient();
            // Smoke is lit from below by the steel for a moment, then it is dark. Lava cools to red.
            over.SetKeys(streaks
                    ? new[] { new GradientColorKey(new Color(1f, .42f, .16f), 0f), new GradientColorKey(new Color(1f, .10f, .03f), 1f) }
                    : new[] { new GradientColorKey(new Color(1f, .20f, .06f), 0f), new GradientColorKey(new Color(.26f, .08f, .06f), .14f), new GradientColorKey(new Color(.10f, .09f, .10f), .32f), new GradientColorKey(new Color(.06f, .05f, .06f), 1f) },
                streaks
                    ? new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, .6f), new GradientAlphaKey(0f, 1f) }
                    : new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .15f), new GradientAlphaKey(.5f, .5f), new GradientAlphaKey(0f, 1f) });
            fades.color = over;
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = look;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.renderMode = streaks ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            (renderer.lengthScale, renderer.velocityScale) = (1.2f, .03f);
            return system;
        }

        private void OnContact(Combatant striker, Combatant victim, StrikeOutcome outcome, Vector3 point)
        {
            if (Combatant.ByArrow || striker != _self || !_self.Fighter.Burns) return;
            Spit(point, 26, 2.6f);
            // Whom it kills it drinks as it always does.
            if ((outcome == StrikeOutcome.Hit || outcome == StrikeOutcome.Decisive) && victim.Definition.bleeds && !victim.Fighter.IsDead) _thirst.Sip(victim);
        }

        private void LateUpdate()
        {
            if (GameTime.Paused) return;
            if (_thirst == null && !player.TryGetComponent(out _thirst)) return;
            Fighter fighter = _self.Fighter;
            fighter.MayLoad = _thirst.Mark.Grown > 0f;
            bool holds = fighter.State == CombatState.Load;
            float was = _heat;
            _heat = holds ? Mathf.Max(_heat - Cools * Time.deltaTime, Charging.Heat(fighter.StateTime)) : fighter.Burns ? 1f : Mathf.MoveTowards(_heat, 0f, Cools * Time.deltaTime);
            if (was <= 0f && _heat <= 0f) return;

            if (!_thirst.Drinks)
            {
                float boils = 1f + .16f * Mathf.Sin(Time.time * 23f) * _heat + .10f * Mathf.Sin(Time.time * 9.1f);
                _thirst.Mark.Heat = _thirst.Ember + Glow * _heat * boils;
            }
            if (fighter.IsLoaded && !_wasHot) { _roars.PlayOneShot(isHot, 1f); Spit(Along(.5f), 18, 1.6f); }
            _wasHot = fighter.IsLoaded;
            if (fighter.Burns) Saved.Burns = true;

            _roars.transform.position = _body.BladeBase;
            _roars.volume = Loud * _heat;
            _roars.pitch = .85f + .3f * _heat;
            if (_heat > 0f != _roars.isPlaying) { if (_heat > 0f) _roars.Play(); else _roars.Stop(); }

            // A blade that is swung leaves more behind on its way.
            Vector3 tip = _body.BladeTip;
            float swept = Mathf.Min(1.2f, (tip - _tipWas).magnitude);
            _tipWas = tip;
            _smokes += _heat * (150f * Time.deltaTime + (fighter.Burns ? 34f * swept : 0f));
            for (; _smokes >= 1f; _smokes--) Smoke();
            _spits += _heat * _heat * (26f * Time.deltaTime + (fighter.Burns ? 26f * swept : 0f));
            for (; _spits >= 1f; _spits--) Spit(Along(Random.value), 1, .9f);
        }

        private Vector3 Along(float part) => _body.Sword.TransformPoint(new Vector3(0f, -.006f, .04f + Long * part));

        private void Smoke()
        {
            float grey = Random.Range(.75f, 1f);
            _smoke.Emit(new ParticleSystem.EmitParams
            {
                position = Along(Random.value) + Random.insideUnitSphere * .012f, velocity = Vector3.up * Random.Range(.10f, .34f) + Random.insideUnitSphere * .09f,
                startSize = Random.Range(.05f, .13f), startLifetime = Random.Range(.6f, 1.35f), rotation = Random.Range(0f, 360f), startColor = new Color(grey, grey, grey, .5f * _heat)
            }, 1);
        }

        private void Spit(Vector3 from, int count, float speed)
        {
            for (int i = 0; i < count; i++)
                _lava.Emit(new ParticleSystem.EmitParams
                {
                    position = from, velocity = (Vector3.up * .7f + Random.insideUnitSphere) * (speed * Random.Range(.4f, 1.2f)), startSize = Random.Range(.006f, .015f), startLifetime = Random.Range(.25f, .75f), startColor = Color.white
                }, 1);
        }
    }
}
