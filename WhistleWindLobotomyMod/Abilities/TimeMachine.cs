using Core.Helpers;
using DiskCardGame;
using GBC;
using InscryptionAPI.Card;
using InscryptionAPI.Dialogue;
using InscryptionAPI.Helpers.Extensions;
using InscryptionCommunityPatch.PixelTutor;
using Pixelplacement;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using WhistleWind.Core.Helpers;
using WhistleWindLobotomyMod.Core;
using WhistleWindLobotomyMod.Core.Helpers;
using WhistleWindLobotomyMod.Opponents;

namespace WhistleWindLobotomyMod {
    public partial class Abilities {
        private static void AddTimeMachine() {
            const string rulebookName = "Time Machine";
            const string rulebookDescription = "Can be used once per run. Choose a card from your deck, then remove it and this card from your deck to end the current battle or phase.";
            const string dialogue = "Close your eyes and count to ten.";

            TimeMachine.ID = LobotomyAbilityHelper.CreateActivatedAbility<TimeMachine>(
                "sigilTimeMachine", rulebookName, rulebookDescription, dialogue, powerLevel: 5).Id;
        }
    }
    public class TimeMachine : ActivatedAbilityBehaviour {
        public static Ability ID { get; internal set; }
        public override Ability Ability => ID;

        private CardInfo chosenCardInfo = null;
        private PlayableCard chosenCard = null;

        /// <summary>
        /// Prevent Backward Clock from being activated if it has already been activated this run.
        /// </summary>
        public override bool CanActivate() {
            if (SaveManager.SaveFile.CurrentDeck.Cards.Count > 1) {
                return !(SaveManager.SaveFile.IsPart2 ? LobotomySaveManager.UsedBackwardClockGBC : LobotomySaveManager.UsedBackwardClock);
            }
            return false;
        }

        public override IEnumerator Activate() {
            if (TurnManager.Instance.Opponent is LobotomyBossOpponent opp && opp.PreventInstantWin(base.Card.Slot, IPreventInstantWin.InstantWinType.TimeMachine)) {
                base.Card.Anim.StrongNegationEffect();
                yield return opp.OnInstantWinPrevented(base.Card.Slot, IPreventInstantWin.InstantWinType.TimeMachine);
                yield break;
            }

            // prevent bell-ringing
            TurnManager.Instance.PlayerCanInitiateCombat = false;
            Singleton<ViewManager>.Instance.Controller.LockState = ViewLockState.Locked;
            if (SaveManager.SaveFile.IsPart2) {
                PixelCombatBell bell = (PixelCombatBell)Resources.FindObjectsOfTypeAll(typeof(PixelCombatBell)).FirstOrDefault();
                bell?.SetEnabled(false);
            }
            if (!base.HasLearned)
                yield return DialogueHelper.PlayAlternateDialogue(
                    Emotion.Anger,
                    DialogueEvent.Speaker.Leshy,
                    0.2f,
                    "Have I backed you into a corner? Or am I simply boring you?",
                    "I suppose it doesn't matter. I will honour your request.");

            base.SetLearned();
            AudioController.Instance.PlaySound2D("antigravity_elevator_down");
            base.Card.Anim.LightNegationEffect();
            ChangeToActivePortrait();
            yield return new WaitForSeconds(0.4f);
            ViewManager.Instance.SwitchToView(View.Default);

            yield return DialogueManager.PlayDialogueEventSafe("BackwardClockStart", advanceMode: TextDisplayer.MessageAdvanceMode.Input, speaker: DialogueHelper.GBCScrybe());
            yield return BackwardSequence();
            yield return EndBattle();
        }

        private List<CardInfo> GetCardChoices() {
            List<CardInfo> choices = new();
            List<CardInfo> cardsInDeck = new(SaveManager.SaveFile.CurrentDeck.Cards);
            cardsInDeck.RemoveAll(x => x.HasAbility(this.Ability));
            cardsInDeck.Sort((a, b) => b.PowerLevel - a.PowerLevel);

            int randomSeed = base.GetRandomSeed();
            List<int> strongestCardIdxs = new();
            for (int i = 0; i < (cardsInDeck.Count + 1) / 3; i++) {
                strongestCardIdxs.Add(i);
            }

            while (cardsInDeck.Count > 0) {
                CardInfo choice;
                if (SeededRandom.Bool(randomSeed++) && strongestCardIdxs.Count > 0) {
                    int idx = strongestCardIdxs.GetSeededRandom(randomSeed++);
                    choice = cardsInDeck[idx];
                    strongestCardIdxs.Remove(idx);
                }
                else {
                    choice = cardsInDeck.GetSeededRandom(randomSeed++);
                }
                choices.Add(choice);
                cardsInDeck.Remove(choice);

                if (choices.Count > 2)
                    break;
            }

            return choices;
        }

        private IEnumerator ChooseCardForClock() {
            List<CardInfo> choices = GetCardChoices();
            if (SaveManager.SaveFile.IsPart2) {
                PixelPlayableCard selectedCard = null;
                yield return PixelBoardManager.Instance.GetComponent<PixelPlayableCardArray>().SelectPixelCardFrom(choices, delegate (PixelPlayableCard x) {
                    selectedCard = x;
                }, forPositiveEffect: false);

                Tween.Position(selectedCard.transform, selectedCard.transform.position + Vector3.back * 4f, 0.1f, 0f, Tween.EaseIn);
                Destroy(selectedCard.gameObject, 0.1f);
                chosenCardInfo = selectedCard.Info;
            }
            else {
                SelectableCard selectedCard = null;
                Singleton<ViewManager>.Instance.SwitchToView(View.DeckSelection, immediate: false, lockAfter: true);
                yield return CombatHelpers.SelectCardFromPile(choices, CardDrawPiles3D.Instance.Pile, delegate (SelectableCard x) {
                    selectedCard = x;
                }, forPositiveEffect: false);

                Tween.Position(selectedCard.transform, selectedCard.transform.position + Vector3.back * 4f, 0.1f, 0f, Tween.EaseIn);
                Destroy(selectedCard.gameObject, 0.1f);
                chosenCardInfo = selectedCard.Info;
                Singleton<ViewManager>.Instance.SwitchToView(View.Default);
            }
        }
        private IEnumerator GetChosenCardToRemove(CardInfo deckCardToRemove) {
            PlayableCard playableCard = BoardManager.Instance.CardsOnBoard.Find(x => HelperMethods.IsCardInfoOrCopy(x.Info, deckCardToRemove));
            // if the chosen card isn't on the board, check the hoof
            if (playableCard == null) {
                playableCard = PlayerHand.Instance.CardsInHand.Find(x => HelperMethods.IsCardInfoOrCopy(x.Info, deckCardToRemove));
                // if not on the board or the hoof, get it from the draw pile directly
                if (playableCard == null) {
                    CardInfo cardToDraw = CardDrawPiles.Instance.Deck.Cards.Find(x => HelperMethods.IsCardInfoOrCopy(x, deckCardToRemove));
                    if (cardToDraw != null) {
                        if (!SaveManager.SaveFile.IsPart2)
                            CardDrawPiles3D.Instance.Pile.Draw();

                        // draw the card from the deck then select it from the hoof
                        yield return CardDrawPiles.Instance.DrawCardFromDeck(cardToDraw);
                        playableCard = PlayerHand.Instance.CardsInHand.Find(x => x.Info == deckCardToRemove);
                    }
                    else {
                        // failsafe if the card cannot be found somehow
                        yield return CardDrawPiles.Instance.DrawCardFromDeck(CardLoader.GetCardByName(Cards.trainingDummy));
                        playableCard = PlayerHand.Instance.CardsInHand.Last();

                        yield return new WaitForSeconds(0.5f);
                        yield return DialogueHelper.PlayAlternateDialogue("A malfunction has occurred. A stroke of good fortune for you.");
                    }

                    yield return new WaitForSeconds(0.5f);
                }
            }
            else {
                playableCard.UnassignFromSlot();
            }
            chosenCard = playableCard;
        }

        private IEnumerator BackwardSequence() {
            yield return DialogueManager.PlayDialogueEventSafe("BackwardClockOperate", TextDisplayer.MessageAdvanceMode.Input, speaker: DialogueHelper.GBCScrybe());
            yield return ChooseCardForClock();
            yield return new WaitForSeconds(0.4f);
            yield return GetChosenCardToRemove(chosenCardInfo);

            CardInfo machineInfo = SaveManager.SaveFile.CurrentDeck.Cards.Find(x => HelperMethods.IsCardInfoOrCopy(x, base.Card.Info));

            base.Card.UnassignFromSlot();
            PlayerHand.Instance.RemoveCardFromHand(chosenCard);

            // account for possibility of getting Backward Clock through random gift (impossible) or debug menu
            if (machineInfo != null) {
                HelperMethods.RemoveCardFromDeck(machineInfo);
            }
            // always chooses a card from the deck
            HelperMethods.RemoveCardFromDeck(chosenCardInfo);
            GlitchOutAssetEffect.GlitchModel(base.Card.transform);
            GlitchOutAssetEffect.GlitchModel(chosenCard.transform);
            yield return new WaitForSeconds(0.5f);
            yield return DialogueHelper.ShowUntilInput("The machine and your [c:bR]" + chosenCardInfo.DisplayedNameLocalized + "[c:] will remain in that abandoned time.", effectFOVOffset: -0.65f, effectEyelidIntensity: 0.4f);
        }

        private IEnumerator EndBattle() {
            if (TurnManager.Instance.Opponent is LobotomyOpponent opp) {
                yield return opp.OnInstantWinTriggered(base.Card.Slot, IPreventInstantWin.InstantWinType.TimeMachine);
            }
            else {
                int damage = Singleton<CombatPhaseManager>.Instance.DamageDealtThisPhase = Singleton<LifeManager>.Instance.DamageUntilPlayerWin;
                yield return Singleton<LifeManager>.Instance.ShowDamageSequence(damage, damage, toPlayer: false);
            }

            if (SaveManager.SaveFile.IsPart2)
                LobotomySaveManager.UsedBackwardClockGBC = true;
            else
                LobotomySaveManager.UsedBackwardClock = true;

            if (!TurnManager.Instance.GameEnding && !TurnManager.Instance.GameEnded) {
                yield return new WaitForSeconds(0.4f);
                TurnManager.Instance.PlayerCanInitiateCombat = true;
            }
            Singleton<ViewManager>.Instance.Controller.LockState = ViewLockState.Unlocked;
        }

        private void ChangeToActivePortrait() {
            int rand = new System.Random().Next(4);
            CardInfo clone = base.Card.Info.Clone() as CardInfo;

            if (SaveManager.SaveFile.IsPart2)
                clone.SetPixelPortrait(TextureLoader.LoadSpriteFromFile($"backwardClock_pixel_{rand}.png"));
            else {
                clone.SetEmissivePortrait(TextureLoader.LoadTextureFromFile($"backwardClock_emission_{rand}.png"));
                base.Card.RenderInfo.forceEmissivePortrait = true;
            }

            base.Card.SetInfo(clone);
        }
    }
}
