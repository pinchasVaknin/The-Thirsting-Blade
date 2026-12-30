using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// The sword that has woken drinks everybody it kills, in the middle of a fight as well: <see cref="Drinking"/>. It takes no control and no camera.
    /// Before it has woken, the blade is only wet from its cuts and drips. The first time of all is a film: <see cref="SwordWakes"/>.
    /// </summary>
    [DefaultExecutionOrder(140)] // after the body, before the drops
    public sealed class SwordThirst : MonoBehaviour
    {
        private const int Most = 6;
        private const float High = .44f, Thick = 1.9f, Arch = .32f;

        [System.Serializable]
        public struct Sounds { public AudioClip Rises, Heartbeat; }

        private readonly Transform[] _waiting = new Transform[Most];
        private Combatant _self;
        private PlayerController _player;
        private SwordMark _mark;
        private SwordBlood _blood;
        private AudioSource _inside;
        private Sounds _sounds;
        private Transform _from;
        private Bleeding _bleeding;
        private float _time, _ember, _wet;
        private int _count;
        private bool _rises, _beats, _keeps;

        /// <summary>It is drinking now.</summary>
        public bool Drinks => _from != null;
        /// <summary>It is stuck in the man it kills, and drinks out of him through the steel.</summary>
        public bool InHim { get; set; }
        /// <summary>It has had what it wanted, or never wanted anything.</summary>
        public bool Sated => !Drinks || _time > Drinking.Beats + .45f;
        /// <summary>How many it has drunk.</summary>
        public int Drunk { get; private set; }
        public SwordMark Mark => _mark;
        /// <summary>The light that is left in the cracks at rest.</summary>
        public float Ember => _ember;
        private bool _sips;
        /// <summary>So much faster it drinks from somebody who still stands.</summary>
        private const float Sipping = 2.6f;

        /// <summary>A burning cut has opened him: for a moment his blood goes to the sword, and the fight goes on.</summary>
        public void Sip(Combatant from)
        {
            if (Drinks || !Awake_) return;
            _from = Wound(from, HumanBodyBones.Chest);
            (_time, _rises, _beats, _sips, _bleeding) = (Drinking.Rises - .15f, false, false, true, null);
            (_blood.Thick, _blood.Mouth, _blood.Arch) = (1.6f, 0f, .12f);
            _mark.Blood = _wet = 1f;
        }

        private bool Awake_ => _mark.Grown > 0f;

        /// <param name="ember">The light that is left in the cracks at rest.</param>
        public static SwordThirst On(PlayerController player, SwordMark mark, SwordBlood blood, AudioSource inside, Sounds sounds, float ember)
        {
            var thirst = player.gameObject.AddComponent<SwordThirst>();
            (thirst._player, thirst._self, thirst._mark, thirst._blood, thirst._inside, thirst._sounds, thirst._ember) = (player, player.GetComponent<Combatant>(), mark, blood, inside, sounds, ember);
            Combatant.BladeContact += thirst.OnContact;
            return thirst;
        }

        private void OnDestroy() => Combatant.BladeContact -= OnContact;

        /// <summary>Where the blood comes out of him; an animal has no such bones.</summary>
        private static Transform Wound(Combatant of, HumanBodyBones bone)
        {
            var person = of.GetComponentInChildren<Animator>();
            return person != null ? person.GetBoneTransform(bone) : of.GetComponent<ITouchable>().Nearest(of.transform.position + Vector3.up * .5f);
        }

        private void OnContact(Combatant striker, Combatant victim, StrikeOutcome outcome, Vector3 point)
        {
            if (Combatant.ByArrow || striker != _self || !victim.Definition.bleeds || outcome != StrikeOutcome.Hit && outcome != StrikeOutcome.Decisive) return;
            _mark.Blood = _wet = Mathf.Min(1f, _mark.Blood + (outcome == StrikeOutcome.Hit ? .45f : .7f));
            if (!Drinks) _blood.Rate = 1.2f * _mark.Blood;
            if (!victim.Fighter.IsDead || !Awake_ || _count >= Most) return;
            _waiting[_count++] = Wound(victim, InHim ? HumanBodyBones.Chest : HumanBodyBones.Hips);
            if (!Drinks) Next();
        }

        private void Next()
        {
            _from = _count > 0 ? _waiting[0] : null;
            for (int i = 1; i < _count; i++) _waiting[i - 1] = _waiting[i];
            if (_count > 0) _count--;
            if (_from == null) return;
            (_time, _rises, _beats) = (InHim ? Drinking.Rises - .3f : 0f, false, false); // who lies has fallen already
            (_blood.Thick, _blood.Mouth, _blood.Arch) = (Thick, InHim ? High : 0f, InHim ? Arch : .12f);
            _bleeding = _from.GetComponentInParent<Bleeding>();
            _mark.Blood = _wet = 1f;
            if (_keeps || _player.KeepsSword) return;
            _keeps = _player.KeepsSword = true;
        }

        /// <summary>The blade is clean and nothing is left on the ground.</summary>
        public void Clean()
        {
            _count = 0;
            InHim = false;
            if (Drinks) End();
            _mark.Blood = 0f;
            _blood.Clean();
        }

        private void End()
        {
            _blood.Weave(Vector3.zero, 0f, 1f);
            (_blood.Thick, _blood.Mouth, _blood.Arch) = (1f, 0f, 0f);
            (_mark.Blood, _mark.Drunk, _mark.Flow, _mark.Heat, _blood.Rate) = (0f, 0f, 0f, _ember, 0f);
            _from = null;
            _sips = false;
            if (_keeps) _keeps = _player.KeepsSword = false;
        }

        private void LateUpdate()
        {
            if (!Drinks || GameTime.Paused) return;
            _time += Time.deltaTime * (_sips ? Sipping : 1f);
            _blood.Mouth = Mathf.MoveTowards(_blood.Mouth, InHim ? High : 0f, Time.deltaTime * .8f);
            if (InHim) _blood.Rate = 0f;
            if (_time > Drinking.Rises - .2f && !_rises) { _rises = true; _inside.PlayOneShot(_sounds.Rises, .6f * Saved.Sound); }
            if (_time > Drinking.Beats && !_beats) { _beats = true; _inside.PlayOneShot(_sounds.Heartbeat, .8f * Saved.Sound); }
            if (_time > Drinking.Rises) { _blood.Rate = 0f; _mark.Flow -= 120f * Time.deltaTime; }
            _blood.Weave(_from.position, Drinking.Head(_time), Drinking.Tail(_time));
            _mark.Drunk = Drinking.Drunk(_time);
            _mark.Heat = _ember + Drinking.Glow(_time);
            if (_bleeding != null) _bleeding.Drunk = Drinking.Drained(_time);
            if (_time < Drinking.Length) return;
            if (!_sips) Drunk++;
            End();
            Next();
        }
    }
}
