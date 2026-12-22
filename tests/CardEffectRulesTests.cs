using System;
using HDT.Plugins.Graveyard;

public static class CardEffectRulesTests
{
    private static int _count;
    private static void Check(string name, bool actual)
    {
        if (!actual) throw new Exception(name);
        _count++;
    }
    private static CardEffectProfile Minion(string text) { return CardEffectRules.Analyze(text, true); }
    private static CardEffectProfile Spell(string text) { return CardEffectRules.Analyze(text, false); }
    public static int Run()
    {
        _count = 0;
        Check("generic self copy", Minion("Battlecry: Summon a copy of this minion.").Combo == ComboPart.Copy);
        Check("multiple self copies", Minion("Battlecry: Summon 2 copies of this minion.").Combo == ComboPart.Copy);
        Check("module self copy", Minion("<b>Battlecry:</b> Summon a copy of this.").Combo == ComboPart.Copy);
        Check("another minion not self copy", Minion("Battlecry: Summon a copy of a friendly minion.").Combo == ComboPart.None);
        Check("deathrattle not recorded copy", Minion("Deathrattle: Summon a copy of this minion.").Combo == ComboPart.None);
        Check("freeze", Minion("Battlecry: Freeze all other minions.").Combo == ComboPart.Freeze);
        Check("friendly-only freeze is not enemy freeze", Minion("Battlecry: Freeze a friendly minion.").Combo == ComboPart.None);
        Check("freeze both sides", Minion("Battlecry: Freeze a friendly minion and an enemy minion.").Combo == ComboPart.Freeze);
        Check("bounce", Minion("Battlecry: Return your other minions to your hand. They cost (1).").Combo == ComboPart.Bounce);
        Check("friendly bounce", Minion("Battlecry: Return a friendly minion to your hand.").Combo == ComboPart.Bounce);
        Check("shuffle is not bounce", Minion("Battlecry: Shuffle a copy of a friendly minion into your deck.").Combo == ComboPart.None);
        Check("multiple combo roles", Minion("Battlecry: Freeze all minions. Summon a copy of this.").Combo == (ComboPart.Copy | ComboPart.Freeze));
        Check("digits gift count", Minion("Battlecry: Give your opponent 2 Bananas.").Gifts == 2);
        Check("words gift count", Minion("Battlecry: Add two 3/3 Bots to your opponent's hand. Deathrattle: Summon them.").Gifts == 2);
        Check("new token gift", Minion("Battlecry: Give your opponent a 2-Cost Sabotage.").Gifts == 1);
        Check("generic unknown gift", Minion("Battlecry: Give your opponent three Future Tokens.").Gifts == 3);
        Check("coin gift", Minion("Battlecry: Give your opponent a Coin.").Gifts == 1);
        Check("curse spell", Spell("Deal 4 damage. Give your opponent an Abyssal Curse.").Gifts == 1);
        Check("random minion added to hand", Spell("Destroy a minion. Add a random minion to your opponent's hand.").Gifts == 1);
        Check("copy gift", Spell("Discover a card. Give your opponent a plain copy.").Gifts == 1);
        Check("mana crystal not card", Minion("Charge. Battlecry: Give your opponent a Mana Crystal.").Gifts == 0);
        Check("enemy buff not hand gift", Minion("Battlecry: Give all enemy minions -2 Attack.").Gifts == 0);
        Check("minion transfer not gift", Spell("Choose a friendly minion and give it to your opponent.").Gifts == 0);
        Check("explicit control transfer not gift", Spell("Give control of a friendly minion to your opponent.").Gifts == 0);
        Check("reversed mana crystal not gift", Spell("Give two Mana Crystals to your opponent.").Gifts == 0);
        Check("summoned minions not hand cards", Minion("Battlecry: Summon 3 random 1-Cost minions for your opponent.").Gifts == 0);
        Check("copy from opponent hand not gift", Spell("Put a copy of a random card in your opponent's hand into your hand.").Gifts == 0);
        Check("shuffle not hand gift", Minion("Battlecry: Shuffle 3 Bombs into your opponent's deck.").Gifts == 0);
        Check("passive not immediate", Minion("Whenever this minion attacks, give your opponent a Coin.").Gifts == 0);
        Check("deathrattle not immediate", Minion("Deathrattle: Give your opponent two Coins.").Gifts == 0);
        Check("only battlecry section", Minion("Battlecry: Add a Coin to your hand. Deathrattle: Give your opponent one.").Gifts == 0);
        Check("shared battlecry deathrattle", Minion("Battlecry and Deathrattle: Each player draws a card.").Draws == 1);
        Check("each player draw", Spell("Each player draws 2 cards.").Draws == 2);
        Check("both players draw", Spell("Both players draw three cards.").Draws == 3);
        Check("opponent draws", Spell("Your opponent draws 2 cards. You get copies of them.").Draws == 2);
        Check("draw until limit", Minion("Battlecry: Both players draw until they have 5 cards.").DrawUntil == 5);
        Check("draw until without cards suffix", Spell("Both players draw until they have 5.").DrawUntil == 5);
        Check("reactive draw not giver", Minion("Battlecry: Whenever your opponent draws a card next turn, they take 2 damage.").Draws == 0);
        Check("secret not immediate", Spell("Secret: After your opponent casts a spell, draw 2 cards.").Draws == 0);
        Check("discover opponent deck", Minion("Battlecry: Discover a card in your opponent's deck. They draw theirs as well.").Draws == 1);
        Check("plagues are not immediate draws", Minion("Battlecry: Shuffle all three Plagues into your opponent's deck. Plagues they draw this game are unending.").Draws == 0);
        Check("random spells gift potential", Minion("Battlecry: Draw 5 cards. Give any spells drawn to your opponent.").OwnDeckGifts == 5);
        Check("chosen drawn card gift", Spell("Draw 3 cards. Pick one to give to your opponent.").OwnDeckGifts == 1);
        Check("opponent draws your cards", Minion("Battlecry: You draw your 2 highest Cost cards. Your opponent draws your 2 lowest Cost cards.").OwnDeckGifts == 2);
        Check("outcast only self", Spell("Both players draw 3 cards. Outcast: Only you do.").OutcastOnlyYou);
        Check("repeat all semantic", Minion("Battlecry: Repeat all other Battlecries from cards you played this game.").RepeatAll);
        Check("repeat last semantic", Minion("Battlecry: Repeat the last Battlecry you played.").RepeatLast);
        Check("draw capped by deck", Spell("Your opponent draws 2 cards.").PotentialGain(8, 1, 10) == 1);
        Check("own deck capped", Minion("Battlecry: Draw 5 cards. Give any spells drawn to your opponent.").PotentialGain(8, 10, 1) == 1);
        Check("draw until already exceeded", Minion("Battlecry: Both players draw until they have 5 cards.").PotentialGain(9, 10, 10) == 0);
        return _count;
    }
}
