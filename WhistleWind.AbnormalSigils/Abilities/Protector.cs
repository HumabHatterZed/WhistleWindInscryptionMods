using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionAPI.Helpers.Extensions;
using InscryptionAPI.Triggers;
using System.Collections;
using WhistleWind.AbnormalSigils.Core.Helpers;

namespace WhistleWind.AbnormalSigils {
    public partial class AbnormalPlugin {
        private void Ability_Protector() {
            const string rulebookName = "Protector";
            const string rulebookDescription = "Creatures adjacent to [creature] take 1 less damage when struck for 2 or more damage.";
            const string dialogue = "Your beast shields its ally against the blow.";
            const string triggerText = "[creature] shields its friend!";
            Protector.ID = AbnormalAbilityHelper.CreateAbility<Protector>(
                "sigilProtector",
                rulebookName, rulebookDescription, dialogue, triggerText, powerLevel: 3,
                modular: false, opponent: true, canStack: false)
                .Id;
        }
    }
    /// <summary>
    /// Creatures adjacent to [creature] take 1 less damage when struck for 2 or more damage.
    /// </summary>
    public class Protector : AbilityBehaviour, IModifyDamageTaken {
        public static Ability ID { get; internal set; }
        public override Ability Ability => ID;

        public override bool RespondsToOtherCardDealtDamage(PlayableCard attacker, int amount, PlayableCard target) {
            if (!target.Dead) {
                return ShouldReduceDamage(amount, attacker);
            }

            return false;
        }
        public override IEnumerator OnOtherCardDealtDamage(PlayableCard attacker, int amount, PlayableCard target) {
            yield return base.PreSuccessfulTriggerSequence();
            base.Card.Anim.StrongNegationEffect();
            yield return base.LearnAbility(0.4f);
        }

        public bool RespondsToModifyDamageTaken(PlayableCard target, int damage, PlayableCard attacker, int originalDamage) {
            if (base.Card.OnBoard && base.Card.Slot.GetAdjacentCards().Contains(target))
                return ShouldReduceDamage(damage, attacker);

            return false;
        }

        public int OnModifyDamageTaken(PlayableCard target, int damage, PlayableCard attacker, int originalDamage) {
            return --damage;
        }

        public int TriggerPriority(PlayableCard target, int damage, PlayableCard attacker) => 0;

        private bool ShouldReduceDamage(int damage, PlayableCard attacker) {
            return damage > 1 && attacker != null && attacker.LacksAbility(Piercing.ID);
        }
    }
}
