using System;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Mgs.ModApi.AI;

internal sealed partial class TrainingSet
{
    Row Parse(string[] cells, int line)
    {
        InvalidDataException Bad(string reason) => new($"CSV line {line}: {reason}");
        if (cells.Length != 7 || (cells[0] != "train" && cells[0] != "test"))
            throw Bad("Expected train or test and six values");
        int Integer(int index, int min, int max) =>
            int.TryParse(cells[index], NumberStyles.AllowLeadingSign, Inv, out int n)
                && n >= min && n <= max ? n : throw Bad("Invalid column " + (index + 1));
        long Money(int index) =>
            long.TryParse(cells[index], NumberStyles.AllowLeadingSign, Inv, out long n)
                ? n : throw Bad("Invalid money");
        float Number(int index, float max) =>
            float.TryParse(cells[index], NumberStyles.Float, Inv, out float n) && n >= 0 && n <= max
                ? n : throw Bad("Invalid column " + (index + 1));
        int choice = Integer(6, -519, 519);
        var r = new Row { Test = cells[0] == "test", Line = line, Label = Spec.Choices.IndexOf(choice) };
        if (r.Label < 0) throw Bad("Choice not declared in XML");
        if (Production)
        {
            var costs = cells[5].Split('|');
            if (costs.Length != 6) throw Bad("Expected six size costs separated by |");
            int Cost(string raw) => int.TryParse(raw, NumberStyles.None, Inv, out int cost)
                ? cost : throw Bad("Invalid size cost");
            r.Project = new ProductionContext(0, Math.Max(0, Spec.ProductionGenre), Integer(1, 1, 9999),
                Number(2, 5), Integer(3, 0, 2), (PlatformMode)Integer(4, 0, 5), costs.Select(Cost).ToArray());
            if (!r.Project.Valid) throw Bad("Invalid production context");
            r.Mask = ProductionPolicy.Encode(Spec, r.Input, r.Project);
            if ((r.Mask & (1 << r.Label)) == 0) throw Bad("Production plan exceeds size or budget");
        }
        else if (Platforms)
        {
            if (!bool.TryParse(cells[4], out bool publisher) || !bool.TryParse(cells[5], out bool unlocked))
                throw Bad("Expected publisher and mobileUnlocked as true or false");
            r.Studio = new PlatformContext(0, Math.Max(0, Spec.PlatformGenre), Integer(1, 1, 9999),
                Number(2, 5), Integer(3, 0, 2), publisher, unlocked);
            r.Mask = PlatformPolicy.Encode(Spec, r.Input, r.Studio);
            if ((r.Mask & (1 << r.Label)) == 0) throw Bad("Unavailable platform mode");
        }
        else if (Pricing)
        {
            r.Game = new PriceContext(0, 0, 0, Math.Max(0, Spec.PriceGenre),
                Integer(1, 0, 100), Integer(2, 0, 255), Number(3, 100), Number(4, 100),
                Integer(5, 0, int.MaxValue), GameFormat.Standard);
            PricingPolicy.Encode(r.Input, r.Game);
            r.Mask = (1 << Spec.Choices.Count) - 1;
        }
        else if (Market)
        {
            bool Flag(int column) => bool.TryParse(cells[column], out bool flag)
                ? flag : throw Bad("Expected true or false in column " + (column + 1));
            GenrePolicy.Encode(r.Input, Number(1, 100), Integer(2, 0, int.MaxValue),
                Flag(3), Flag(4), Flag(5));
            r.Mask = 3;
        }
        else if (Coach)
        {
            r.Money = Money(1);
            r.Profit = Money(2);
            r.Count = Integer(3, 1, 10000);
            r.Mean = Number(4, 100);
            r.Low = Number(5, r.Mean);
            if (r.Mean >= Spec.Below || r.Money <= Spec.Reserve ||
                (r.Count == 1 && r.Mean != r.Low) ||
                ((double)r.Mean * r.Count >= r.Low + (r.Count - 1) * (double)Spec.Below && r.Count > 1))
                throw Bad("Expected eligible team and balance above reserve");
            long available = Math.Min((long)Spec.Cap, r.Money - Spec.Reserve);
            r.Mask = Mask(Spec, r.Count, available);
            if ((r.Mask & (1 << r.Label)) == 0) throw Bad("Bonus exceeds reserve or cap");
            CoachPolicy.Encode(r.Input, available, r.Profit, r.Count, r.Mean, r.Low, Spec.Cap);
        }
        else
        {
            r.Year = Integer(2, 1, 9999);
            if (!bool.TryParse(cells[3], out bool mobile)) throw Bad("Expected true or false");
            r.Rival = new Rival(1, -1, Genre, 0, Integer(1, 1, 520), Integer(5, 0, 2),
                Number(4, 5), 0, 0, true, true, mobile);
            StrategyRunner.Encode(r.Input, r.Rival, r.Year, r.Rival.Weeks);
            r.Mask = (1 << Spec.Choices.Count) - 1;
        }
        return r;
    }
}
