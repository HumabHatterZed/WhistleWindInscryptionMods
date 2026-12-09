using DiskCardGame;
using InscryptionAPI.Card;
using System.Collections;
using UnityEngine;
using WhistleWind.AbnormalSigils.Core.Helpers;
using WhistleWind.Core.Helpers;

namespace WhistleWind.AbnormalSigils {
    public partial class AbnormalPlugin {
        private void Ability_Bloodfiend() {
            const string rulebookName = "Bloodfiend";
            const string rulebookDescription = "When this card kills an opposing card, it gains 1 Health.";
            const string dialogue = "Accursed fiend.";
            const string triggerText = "[creature] satiates its thirst!";
            Bloodfiend.ID = AbnormalAbilityHelper.CreateAbility<Bloodfiend>(
                "sigilBloodfiend",
                rulebookName, rulebookDescription, dialogue, triggerText, powerLevel: 2,
                modular: true, opponent: true, canStack: true)
                .Id;
        }
    }
    /// <summary>
    /// When this card kills an opposing card, it gains 1 Health.
    /// </summary>
    public class Bloodfiend : AbilityBehaviour {
        public static Ability ID { get; internal set; }
        public override Ability Ability => ID;

        public override bool RespondsToOtherCardDie(PlayableCard card, CardSlot deathSlot, bool fromCombat, PlayableCard killer) {
            return killer == base.Card;
        }
        public override IEnumerator OnOtherCardDie(PlayableCard card, CardSlot deathSlot, bool fromCombat, PlayableCard killer) {
            yield return base.PreSuccessfulTriggerSequence();
            yield return new WaitForSeconds(0.3f);
            yield return base.Card.Heal(1);
            yield return base.LearnAbility(0.3f);
        }
    }
}
