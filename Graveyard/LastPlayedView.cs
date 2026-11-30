using HearthDb.Enums;
using Hearthstone_Deck_Tracker.API;
using AnimatedCardList = Hearthstone_Deck_Tracker.Controls.AnimatedCardList;
using Hearthstone_Deck_Tracker.Hearthstone;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using static HearthDb.CardIds.Collectible;

namespace HDT.Plugins.Graveyard
{
    public class LastPlayedView
    {
        internal static ViewConfig GreySageParrotConfig
        {
            get => _GreySageParrotConfig ?? (_GreySageParrotConfig = new LastCardView.ViewConfig(Mage.GreySageParrot)
            {
                Name = "GreySageParrot",
                UpdateOn = GameEvents.OnPlayerPlay,
                Condition = card => card.Type == "Spell" && card.Cost >= 6,
            });
        }
        private static ViewConfig _GreySageParrotConfig;

        internal static ViewConfig SunwingSquawkerConfig
        {
            get => _SunwingSquawkerConfig ?? (_SunwingSquawkerConfig = new LastCardView.ViewConfig(Paladin.SunwingSquawker)
            {
                Name = "SunwingSquawker",
                UpdateOn = GameEvents.OnPlayerPlay,
                Condition = card => card.Type == "Spell" && LadyLiadrinView.SpellList.Contains(card.Id),
            });
        }
        private static ViewConfig _SunwingSquawkerConfig;

        internal static ViewConfig BrilliantMacawConfig
        {
            get => _BrilliantMacawConfig ?? (_BrilliantMacawConfig= new LastCardView.ViewConfig(Shaman.BrilliantMacaw)
            {
                Name = "BrilliantMacaw",
                UpdateOn = GameEvents.OnPlayerPlay,
                Condition = HasBattlecry,
                CreateView = () => new BattlecryHistoryView(),
            });
        }
        private static ViewConfig _BrilliantMacawConfig;

        private sealed class BattlecryHistoryView : ViewBase
        {
            private readonly List<Card> RecentRepeaters = new List<Card>(2);
            private readonly AnimatedCardList[] Rows = new AnimatedCardList[3];
            private Card _LastOtherBattlecry;

            public BattlecryHistoryView()
            {
                InitialiseDisplay();
                for (var i = 0; i < Rows.Length; i++)
                {
                    Rows[i] = new AnimatedCardList { Visibility = Visibility.Collapsed };
                    Children.Add(Rows[i]);
                }
            }

            public override bool Update(Card card)
            {
                if (card.Id == Shaman.BrilliantMacaw || card.Id == Shaman.Shudderwock)
                {
                    if (RecentRepeaters.Count == 2)
                        RecentRepeaters.RemoveAt(1);

                    RecentRepeaters.Insert(0, (Card)card.Clone());
                }
                else
                {
                    if (!Condition(card))
                        return false;

                    RecentRepeaters.Clear();
                    _LastOtherBattlecry = (Card)card.Clone();
                }

                var visibleRepeaterCount = RecentRepeaters.Count;
                if (visibleRepeaterCount == 2 && RecentRepeaters[0].Id == RecentRepeaters[1].Id)
                    visibleRepeaterCount = 1;

                for (var i = 0; i < Rows.Length; i++)
                {
                    var row = Rows[i];
                    var historyCard = i < visibleRepeaterCount ? RecentRepeaters[i]
                        : i == visibleRepeaterCount ? _LastOtherBattlecry : null;
                    row.Visibility = historyCard == null ? Visibility.Collapsed : Visibility.Visible;
                    if (historyCard != null)
                        row.Update(new List<Card> { (Card)historyCard.Clone() }, false);
                }

                Visibility = Visibility.Visible;
                return true;
            }
        }

        private static bool HasBattlecry(Card card)
        {
            if (card.Id != Neutral.ZilliaxDeluxe3000 && !card.ZilliaxCustomizableCosmeticModule)
                return card.Mechanics?.Contains("Battlecry") == true;

            // HDT records the played entity before raising OnPlayerPlay.
            // Its live tag reflects the functional modules on this copy of Zilliax.
            var entity = Hearthstone_Deck_Tracker.Core.Game.Player.CardsPlayedThisMatch.LastOrDefault();
            return entity?.CardId == card.Id && entity.HasTag(GameTag.BATTLECRY);
        }

        internal static ViewConfig MonstrousParrotConfig
        {
            get => _MonstrousParrotConfig ?? (_MonstrousParrotConfig = new LastCardView.ViewConfig(Hunter.MonstrousParrot)
            {
                Name = "MonstrousParrot",
                UpdateOn = GameEvents.OnPlayerPlayToGraveyard,
                Condition = card => card.Mechanics.Contains("Deathrattle") && card.Id != Rogue.UnearthedRaptor,
            });
        }
        private static ViewConfig _MonstrousParrotConfig;

        internal static ViewConfig VanessaVanCleefConfig
        {
            get => _VanessaVanCleefConfig ?? (_VanessaVanCleefConfig = new LastCardView.ViewConfig(Rogue.VanessaVancleefLegacy)
            {
                Name = "VanessaVanCleef",
                UpdateOn = GameEvents.OnOpponentPlay,
                Condition = card => true,
            });
        }
        private static ViewConfig _VanessaVanCleefConfig;

        internal static ViewConfig LadyDarkveinConfig
        {
            get => _LadyDarkveinConfig ?? (_LadyDarkveinConfig = new LastCardView.ViewConfig(Warlock.LadyDarkvein)
            {
                Name = "LadyDarkvein",
                UpdateOn = GameEvents.OnPlayerPlayToGraveyard,
                Condition = card => (card.GetSchool() == School.Shadow),
            });
        }
        private static ViewConfig _LadyDarkveinConfig;

        internal static ViewConfig AsvedonConfig
        {
            get => _AsvedonConfig ?? (_AsvedonConfig = new LastCardView.ViewConfig(Warrior.AsvedonTheGrandshield)
            {
                Name = "Asvedon",
                UpdateOn = GameEvents.OnOpponentPlay,
                Condition = card => card.Type == "Spell",
            });
        }
        private static ViewConfig _AsvedonConfig;

        internal static ViewConfig LastRiffConfig
        {
            get => _LastRiffConfig ?? (_LastRiffConfig = new LastCardView.ViewConfig(Riffs.ToArray())
            {
                Name = "LastRiff",
                UpdateOn = GameEvents.OnPlayerPlay,
                Condition = card => Riffs.Contains(card.Id),
            });
        }
        private static ViewConfig _LastRiffConfig;

        internal static readonly List<string> Riffs = new List<string>
        {
            Warrior.VerseRiff,
            Warrior.BridgeRiff,
            Warrior.ChorusRiff,
        };

        internal static ViewConfig EndgameConfig
        {
            get => _EndgameConfig ?? (_EndgameConfig = new LastCardView.ViewConfig(Warlock.Endgame) 
            {
                Name = "Endgame",
                UpdateOn = GameEvents.OnPlayerPlayToGraveyard,
                Condition = card => card.Race == "Demon",
            });
        }
        private static ViewConfig _EndgameConfig;
    }
}
