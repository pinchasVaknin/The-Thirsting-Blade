using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>Brings the player and the people of the village into conversation: who is near enough, who greets, what is said and when it is over.</summary>
    public sealed class TalkDirector : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Hud hud;

        private Combatant _self;
        private VillagerMind _partner;
        private float _left;

        private void Awake()
        {
            _self = player.GetComponent<Combatant>();
            player.WantsToTalk += Speak;
        }

        private void Update()
        {
            VillagerMind.Stranger = player.isActiveAndEnabled ? player.transform : null;
            float dt = Time.deltaTime;
            bool free = player.isActiveAndEnabled && _self.Target == null && !_self.Fighter.IsDead;
            VillagerMind near = free ? Nearest() : null;
            if (near != null && near.JustMet && _left <= 0f && near.Talk.Greeting.Length > 0)
            {
                near.Bow();
                Say(near, near.Talk.Greeting);
            }

            _left -= dt;
            if (_partner != null && (!free || Distance(_partner) > Conversation.Hears + 1f || !_partner.CanTalk)) End();
            else if (_partner != null && _left <= 0f && !_partner.Talk.Going) End();
            else if (_partner != null) _partner.Speaks = _left > 0f;
            hud.Offer(near != null && !(_partner == near && _left > 0f) ? near.Talk.Going ? "E  Go on" : near.Offer : "");
        }

        private void Speak()
        {
            VillagerMind near = _self.Target == null ? Nearest() : null;
            if (near == null) return;
            if (_partner != null && _partner != near) End();
            Say(near, near.Talk.Next());
        }

        private void Say(VillagerMind who, string line)
        {
            _partner = who;
            who.Held = true;
            who.Speaks = true;
            _left = Conversation.ReadingTime(line);
            hud.Say(who.Name, line);
        }

        private void End()
        {
            _partner.Talk.BreakOff();
            _partner.Held = false;
            _partner.Speaks = false;
            _partner = null;
            _left = 0f;
            hud.Say("", "");
        }

        private float Distance(VillagerMind who) => Vector3.Distance(who.transform.position, player.transform.position);

        private VillagerMind Nearest()
        {
            VillagerMind best = null;
            float nearest = Conversation.Hears;
            foreach (VillagerMind who in VillagerMind.All)
            {
                float distance = Distance(who);
                if (distance >= nearest || !who.CanTalk) continue;
                nearest = distance;
                best = who;
            }
            return best;
        }
    }
}
