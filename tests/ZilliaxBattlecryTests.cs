using System;
using System.Collections.Generic;
using HearthDb.Enums;
using Hearthstone_Deck_Tracker;
using Hearthstone_Deck_Tracker.Hearthstone;
using HDT.Plugins.Graveyard;

// Minimal doubles for HDT APIs; compile with the actual production detector.
namespace HearthDb.Enums { public enum GameTag { BATTLECRY, ATTACHED } }
namespace HearthDb.CardIds { public static class Collectible { public static class Neutral { public const string ZilliaxDeluxe3000 = "TOY_330"; } } }
namespace Hearthstone_Deck_Tracker.Utility.Logging { public static class Log { public static void Info(string message) { Console.WriteLine(message); } } }
namespace Hearthstone_Deck_Tracker.Hearthstone
{
    public class Card
    {
        public string Id;
        public string EnglishText;
        public int Cost, Count = 1;
        public object Clone() { return MemberwiseClone(); }
        public bool ZilliaxCustomizableCosmeticModule, ZilliaxCustomizableFunctionalModule;
        public string[] Mechanics;
    }
    public class Info { public string LatestCardId; public bool Created, Stolen; public int OriginalController = 1; }
    public class Entity
    {
        public int Id;
        public Card Card;
        public string CardId { get { return Card.Id; } }
        public Info Info = new Info();
        public Dictionary<GameTag,int> Tags = new Dictionary<GameTag,int>();
        public int GetTag(GameTag tag) { int value; return Tags.TryGetValue(tag, out value) ? value : 0; }
        public bool HasTag(GameTag tag) { return GetTag(tag) > 0; }
    }
    public class Player { public int Id = 1; public List<Entity> CardsPlayedThisMatch = new List<Entity>(); }
    public class Game { public Player Player = new Player(); public Dictionary<int,Entity> Entities = new Dictionary<int,Entity>(); public bool IsInMenu; }
    public class Sideboard { public string OwnerCardId = "TOY_330"; public List<Card> Cards = new List<Card>(); }
    public class Deck { public List<Sideboard> Sideboards = new List<Sideboard>(); }
}
namespace Hearthstone_Deck_Tracker
{
    public static class Core { public static Game Game = new Game(); }
    public class DeckList { public static DeckList Instance = new DeckList(); public Deck ActiveDeckVersion = new Deck(); }
}
public static class ZilliaxBattlecryTests
{
    private static Card Base = new Card { Id = "TOY_330" };
    private static Card Art = new Card { Id = "TOY_330t8", ZilliaxCustomizableCosmeticModule = true };
    private static Card Twin = new Card { Id = "TOY_330t97", Cost = 4, ZilliaxCustomizableFunctionalModule = true, EnglishText = "Battlecry: Summon a copy of this." };
    private static Card Perfect = new Card { Id = "TOY_330t99", Cost = 5, ZilliaxCustomizableFunctionalModule = true };
    private static Card Virus = new Card { Id = "TOY_330t96", ZilliaxCustomizableFunctionalModule = true };
    private static int count;
    private static void Check(string test, Card card, bool expected)
    {
        bool actual = BattlecryDetection.HasBattlecry(card);
        if (actual != expected) throw new Exception(test + ": expected " + expected + ", got " + actual);
        count++;
    }
    private static Entity Reset(Card art, params Card[] modules)
    {
        Core.Game = new Game();
        DeckList.Instance.ActiveDeckVersion = new Deck();
        var sb = new Sideboard();
        sb.Cards.AddRange(modules);
        DeckList.Instance.ActiveDeckVersion.Sideboards.Add(sb);
        var entity = new Entity { Id = 12, Card = art };
        Core.Game.Player.CardsPlayedThisMatch.Add(entity);
        return entity;
    }
    private static void Attach(Entity entity, Card module, int id)
    {
        var attachment = new Entity { Id = id, Card = module };
        attachment.Tags[GameTag.ATTACHED] = entity.Id;
        Core.Game.Entities.Add(id, attachment);
    }

    private static void Cost(string test, Card card, int expected, bool resolved)
    {
        int originalCost = card.Cost;
        var result = ZilliaxDisplayCost.Resolve(card);
        if (result.Cost != expected) throw new Exception(test + ": expected cost " + expected + ", got " + result.Cost);
        if (card.Cost != originalCost) throw new Exception(test + ": mutated source card");
        if (result.Id != card.Id || result.Count != card.Count) throw new Exception(test + ": changed artwork or count");
        if (ReferenceEquals(result, card) == resolved) throw new Exception(test + ": incorrect resolution status");
        count++;
    }
    public static int Run()
    {
        Check("normal battlecry", new Card { Id = "OTHER", Mechanics = new[]{"Battlecry"} }, true);
        Check("ordinary nonbattlecry", new Card { Id = "OTHER" }, false);
        var e = Reset(Art, Perfect, Virus);
        e.Tags[GameTag.BATTLECRY] = 1;
        Check("event base vs played cosmetic live battlecry", Base, true);
        e = Reset(Base, Twin, Perfect);
        Check("event cosmetic vs played base; Twin + Perfect from original deck", Art, true);
        e = Reset(Art, Perfect, Virus, Art);
        Check("Twin art is not Twin module", Base, false);
        e = Reset(Art, Perfect, Virus);
        e.Info.Created = true;
        Attach(e, Twin, 19);
        Check("created copy with attached Twin", Base, true);
        e = Reset(Art, Twin, Perfect);
        e.Info.Created = true;
        Attach(e, Perfect, 19);
        Attach(e, Virus, 20);
        Check("created copy with different functional modules", Base, false);
        e = Reset(Art, Twin, Perfect);
        e.Info.Stolen = true;
        Check("stolen entity must not inherit our sideboard", Base, false);
        e = Reset(Art, Twin, Perfect);
        e.Info.Created = true;
        var unrelated = new Entity { Id = 99, Card = Base };
        Attach(unrelated, Twin, 19);
        Check("unrelated entity attachment ignored", Base, false);
        e = Reset(Art, Twin, Perfect);
        Core.Game.Player.CardsPlayedThisMatch.Add(new Entity { Id = 18, Card = new Card { Id = "OTHER" } });
        Check("stale earlier Zilliax not reused", Base, false);
        e = Reset(Art, Perfect, Virus);
        e.Info.Created = true;
        e.Tags[GameTag.BATTLECRY] = 1;
        Check("generated Zilliax live battlecry", Art, true);
        e = Reset(Art, Twin, Perfect);
        if (!BattlecryDetection.GetEnglishBattlecryText(Base).Contains("copy of this")) throw new Exception("original Twin effect text");
        count++;
        e = Reset(Art, Perfect, Virus);
        e.Info.Created = true;
        Attach(e, Twin, 19);
        if (!BattlecryDetection.GetEnglishBattlecryText(Base).Contains("copy of this")) throw new Exception("generated attached Twin effect text");
        count++;
        e = Reset(Art, Twin, Perfect);
        e.Info.Created = true;
        if (BattlecryDetection.GetEnglishBattlecryText(Base).Contains("copy of this")) throw new Exception("generated card must not inherit deck copy effect");
        count++;
        var normal = new Card { Id = "NORMAL", EnglishText = "Battlecry: Freeze a minion." };
        if (BattlecryDetection.GetEnglishBattlecryText(normal) != normal.EnglishText) throw new Exception("ordinary effect text");
        count++;
        e = Reset(Art, Twin, Perfect);
        Cost("configured cosmetic card is nine mana", Art, 9, true);
        Cost("base event matches original cosmetic entity", Base, 9, true);
        e = Reset(Base, Twin, Perfect);
        Cost("cosmetic event matches original base entity", Art, 9, true);
        var otherModule = new Card { Id = "OTHER_MODULE", Cost = 2, ZilliaxCustomizableFunctionalModule = true };
        e = Reset(Art, Twin, otherModule);
        Cost("different deck modules determine cost", Art, 6, true);
        e = Reset(Art, Twin, Perfect);
        Attach(e, Twin, 19);
        Attach(e, otherModule, 20);
        Cost("attached modules override saved deck", Art, 6, true);
        e.Info.Created = true;
        Cost("generated card uses its own attached modules", Art, 6, true);
        e.Info.Stolen = true;
        Cost("stolen card uses its own attached modules", Art, 6, true);
        e = Reset(Art, Twin, Perfect);
        e.Info.Created = true;
        Cost("generated card cannot inherit deck modules", Art, 0, false);
        e = Reset(Art, Twin, Perfect);
        e.Info.Stolen = true;
        Cost("stolen card cannot inherit deck modules", Art, 0, false);
        e = Reset(Art, Twin, Perfect);
        e.Info.OriginalController = 2;
        Cost("foreign original controller cannot inherit our deck", Art, 0, false);
        e = Reset(Art, Twin, Perfect);
        Core.Game.Player.CardsPlayedThisMatch.Add(new Entity { Id = 18, Card = new Card { Id = "OTHER" } });
        Cost("unrelated latest play does not reuse earlier configuration", Art, 0, false);
        e = Reset(Art, Twin, Perfect);
        Attach(e, Twin, 19);
        Cost("partial attachment falls back to proven original deck", Art, 9, true);
        e.Info.Created = true;
        Cost("partial generated attachment does not guess cost", Art, 0, false);
        Attach(e, Twin, 20);
        Cost("duplicate attachments do not count as complete modules", Art, 0, false);
        e = Reset(Art, Twin);
        Cost("partial deck configuration does not guess cost", Art, 0, false);
        e = Reset(Art, Twin, Perfect, new Card { Id = "ART", Cost = 99, ZilliaxCustomizableCosmeticModule = true });
        Cost("cosmetic module cost is excluded", Art, 9, true);
        var countedArt = new Card { Id = "TOY_330t11", Count = 3, ZilliaxCustomizableCosmeticModule = true };
        Cost("resolution preserves repeat count and cosmetic id", countedArt, 9, true);
        Core.Game.IsInMenu = true;
        Core.Game.Player.CardsPlayedThisMatch.Clear();
        Cost("menu preview uses saved modules", Art, 9, true);
        Cost("ordinary mana cost is untouched", new Card { Id = "ORDINARY", Cost = 7 }, 7, false);
        if (ZilliaxDisplayCost.Resolve(null) != null) throw new Exception("null display card");
        count++;
        return count;
    }
}

