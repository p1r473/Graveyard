using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;

namespace HDT.Plugins.Graveyard
{
    [Flags]
    internal enum ComboPart { None = 0, Copy = 1, Freeze = 2, Bounce = 4 }

    internal sealed class CardEffectProfile
    {
        internal ComboPart Combo;
        internal int Gifts;
        internal int Draws;
        internal int OwnDeckGifts;
        internal int DrawUntil;
        internal bool RequiresBoardSpace;
        internal bool RepeatAll;
        internal bool RepeatLast;
        internal bool OutcastOnlyYou;

        internal int PotentialGain(int handCount, int opponentDeckCount, int ownDeckCount)
        {
            return Gifts + Math.Min(OwnDeckGifts, Math.Max(0, ownDeckCount))
                + Math.Min(Draws + Math.Max(0, DrawUntil - handCount), Math.Max(0, opponentDeckCount));
        }

        internal static CardEffectProfile Combine(IEnumerable<CardEffectProfile> effects)
        {
            var combined = new CardEffectProfile();
            foreach (var effect in effects)
            {
                combined.Gifts = Math.Min(50, combined.Gifts + effect.Gifts);
                combined.Draws = Math.Min(50, combined.Draws + effect.Draws);
                combined.OwnDeckGifts = Math.Min(50, combined.OwnDeckGifts + effect.OwnDeckGifts);
                combined.DrawUntil = Math.Max(combined.DrawUntil, effect.DrawUntil);
                combined.Combo |= effect.Combo;
            }
            return combined;
        }
    }

    internal static class CardEffectRules
    {
        private const string Quantity = @"(?:\d+|a|an|one|two|three|four|five|six|seven|eight|nine|ten|all)";
        private static readonly Dictionary<string, int> Numbers = new Dictionary<string, int>
        {
            { "a", 1 }, { "an", 1 }, { "one", 1 }, { "two", 2 }, { "three", 3 },
            { "four", 4 }, { "five", 5 }, { "six", 6 }, { "seven", 7 }, { "eight", 8 },
            { "nine", 9 }, { "ten", 10 }, { "all", 50 }
        };

        internal static string Normalize(string text)
        {
            text = WebUtility.HtmlDecode(Regex.Replace(text ?? "", "<[^>]*>", " "));
            text = text.Replace("[x]", "").Replace('_', ' ').Replace('\u2019', '\'');
            return Regex.Replace(text, @"\s+", " ").Trim().ToLowerInvariant();
        }

        internal static string BaseId(string id)
        {
            if (id != null && (id.StartsWith("CORE_", StringComparison.Ordinal)
                || id.StartsWith("VAN_", StringComparison.Ordinal)))
                return id.Substring(id.IndexOf('_') + 1);
            return id;
        }

        private static int Count(string text)
        {
            var match = Regex.Match(text, @"^(?:(?:your|their|the|top|bottom|up to)\s+)*(?<n>" + Quantity + @")\b");
            if (!match.Success) return 1;
            int number;
            return int.TryParse(match.Groups["n"].Value, out number)
                ? Math.Min(50, number) : Numbers[match.Groups["n"].Value];
        }

        internal static CardEffectProfile Analyze(string text, bool isMinion)
        {
            text = Normalize(text);
            var effect = new CardEffectProfile { RequiresBoardSpace = isMinion };
            var battlecry = Regex.Match(text, @"\bbattlecry(?:\s+and\s+deathrattle)?\s*:\s*");
            string body;
            if (battlecry.Success)
                body = text.Substring(battlecry.Index + battlecry.Length).TrimStart(' ', '&');
            else
            {
                if (isMinion || Regex.IsMatch(text, @"^(?:secret|deathrattle|after|whenever|at the (?:start|end))\b"))
                    return effect;
                body = text;
            }
            var delayed = Regex.Match(body, @"\b(?:deathrattle\s*:|whenever\b|after your\b|at the (?:start|end)\b)");
            if (delayed.Success) body = body.Substring(0, delayed.Index);

            if (battlecry.Success)
            {
                if (Regex.IsMatch(body, @"\bsummon\b[^.!?]*\bcop(?:y|ies) of this(?: minion)?\b")) effect.Combo |= ComboPart.Copy;
                if (Regex.Matches(body, @"\bfreeze\b(?<targets>[^.!?]*)").Cast<Match>().Any(m =>
                    !Regex.IsMatch(m.Groups["targets"].Value.TrimStart(), @"^(?:(?:a|all|other|random)\s+)*(?:friendly|your)\b")
                    || m.Groups["targets"].Value.Contains("enemy"))) effect.Combo |= ComboPart.Freeze;
                if (Regex.IsMatch(body, @"\breturn\b[^.!?]*(?:friendly minions?|your (?:other )?minions?)[^.!?]*\bhand")) effect.Combo |= ComboPart.Bounce;
            }
            effect.RepeatAll = Regex.IsMatch(body, @"\brepeat\s+all\s+(?:other\s+)?battlecries\b");
            effect.RepeatLast = Regex.IsMatch(body, @"\brepeat\s+(?:the|your)\s+last\s+battlecry\b");
            effect.OutcastOnlyYou = Regex.IsMatch(text, @"\boutcast\s*:\s*only you\b");

            foreach (Match match in Regex.Matches(body, @"\b(?:add|put|insert)\s+(?<object>[^.!?]*?)\s+(?:to|into)\s+(?:your\s+)?opponent's\s+hand\b"))
                effect.Gifts += Count(match.Groups["object"].Value);

            foreach (Match match in Regex.Matches(body, @"\bgive\s+(?:your opponent|each player|both players)\s+(?<object>[^.!?]+)"))
            {
                var gift = match.Groups["object"].Value;
                if (Regex.IsMatch(gift, @"\b(?:mana crystals?|control|this minion|your minion|attack|health|armor)\b")) continue;
                if (Regex.IsMatch(gift, @"\b(?:any|all)\s+(?:spells?|cards?)\s+drawn\b"))
                {
                    var draw = Regex.Match(body, @"\bdraw\s+(?<n>" + Quantity + @")\b");
                    effect.OwnDeckGifts += draw.Success ? Count(draw.Groups["n"].Value) : 1;
                }
                else effect.Gifts += Count(gift);
            }

            foreach (Match match in Regex.Matches(body, @"\bgive\s+(?<object>[^.!?]+?)\s+to\s+(?:your )?opponent\b"))
            {
                var gift = match.Groups["object"].Value;
                if (gift == "it" && body.Contains("choose a friendly minion")) continue;
                if (Regex.IsMatch(gift, @"\b(?:mana crystals?|control|attack|health|armor)\b")
                    || (Regex.IsMatch(gift, @"\bminions?\b") && !Regex.IsMatch(gift, @"\b(?:copy|cards?|drawn)\b"))) continue;
                if (Regex.IsMatch(gift, @"\b(?:any|all)\s+(?:spells?|cards?)\s+drawn\b"))
                {
                    var draw = Regex.Match(body, @"\bdraw\s+(?<n>" + Quantity + @")\b");
                    effect.OwnDeckGifts += draw.Success ? Count(draw.Groups["n"].Value) : 1;
                }
                else effect.Gifts += Count(gift);
            }
            if (Regex.IsMatch(body, @"\b(?:pick|choose)\s+one\s+to give to (?:your )?opponent\b"))
                effect.OwnDeckGifts = Math.Max(1, effect.OwnDeckGifts);

            foreach (Match match in Regex.Matches(body, @"\b(?:your opponent|each player|both players)\s+draws?\s+(?<object>[^.!?]+)"))
            {
                var draw = match.Groups["object"].Value;
                var until = Regex.Match(draw, @"\buntil\b[^.!?]*?(?<n>\d+)\b");
                if (until.Success) effect.DrawUntil = Math.Max(effect.DrawUntil, Count(until.Groups["n"].Value));
                else if (draw.StartsWith("your ", StringComparison.Ordinal)) effect.OwnDeckGifts += Count(draw);
                else effect.Draws += Count(draw);
            }
            if (effect.Draws == 0 && body.Contains("opponent's deck") && Regex.IsMatch(body, @"(?:^|[.!?])\s*they draw\b")) effect.Draws = 1;
            return effect;
        }
    }
}
