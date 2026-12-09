using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionAPI.Triggers;
using System.Collections;
using WhistleWind.AbnormalSigils.Core.Helpers;

namespace WhistleWind.AbnormalSigils {
    public partial class AbnormalPlugin {
        private void Ability_ThickSkin() {
            const string rulebookName = "Thick Skin";
            const string rulebookDescription = "Damage dealt to this card is reduced to 1.";
            const string dialogue = "Your creature's hide absorbs the blow.";
            const string triggerText = "[creature] absorbs the blow.";
            ThickSkin.ID = AbnormalAbilityHelper.CreateAbility<ThickSkin>(
                "sigilThickSkin",
                rulebookName, rulebookDescription, dialogue, triggerText, powerLevel: 3,
                modular: false, opponent: false, canStack: false)
                .Id;
        }
    }
    /// <summary>
    /// Damage dealt to this card is reduced to 1.
    /// </summary>
    public class ThickSkin : AbilityBehaviour, IModifyDamageTaken {
        public static Ability ID { get; internal set; }
        public override Ability Ability => ID;
        
        public override bool RespondsToTakeDamage(PlayableCard source) => ShouldReduceDamage(source?.Attack ?? 0, source);
        public override IEnumerator OnTakeDamage(PlayableCard source) {
            yield return base.PreSuccessfulTriggerSequence();
            yield return base.LearnAbility(0.4f);
        }

        public virtual bool RespondsToModifyDamageTaken(PlayableCard target, int damage, PlayableCard attacker, int originalDamage) {
            if (base.Card == target)
                return ShouldReduceDamage(damage, attacker);

            return false;
        }

        public int OnModifyDamageTaken(PlayableCard target, int damage, PlayableCard attacker, int originalDamage) {
            return 1;
        }
        public int TriggerPriority(PlayableCard target, int damage, PlayableCard attacker) => 0;

        private bool ShouldReduceDamage(int damage, PlayableCard attacker) {
            return damage > 1 && (attacker == null || attacker.LacksAbility(Piercing.ID));
        }
    }
}
