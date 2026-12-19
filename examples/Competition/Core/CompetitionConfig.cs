using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;

namespace Competition;

public sealed class CompetitionConfig
{
    public bool Enabled = true;
    public double CompetitionIntensity = 0.25;
    public double MaxDemandLoss = 0.35;
    public double MaxDemandGain = 0.20;
    public double MinimumAudienceOverlap = 0.05;
    public double GenreWeight = 0.35;
    public double SubgenreWeight = 0.15;
    public double ThemeWeight = 0.20;
    public double SecondaryThemeWeight = 0.10;
    public double AudienceWeight = 0.15;
    public double LanguageWeight = 0.05;
    public double ReviewWeight = 0.20;
    public double UserReviewWeight = 0.15;
    public double PriceWeight = 0.12;
    public double FreshnessWeight = 0.10;
    public double IpWeight = 0.10;
    public double HypeWeight = 0.08;
    public double StudioWeight = 0.10;
    public double FanWeight = 0.08;
    public double PublisherWeight = 0.07;
    public double SegmentCap = 0.40;
    public double EarlySegmentCap = 0.04;
    public double PeriodCap = 0.85;
    public double ComputerShare = 0.18;
    public double ConsoleShare = 0.75;
    public double WeeklyBuyerShare = 0.0125;
    public double SurgeCap = 0.72;
    public double SurgeThreshold = 3000;
    public double ReviewPriorWeight = 100;
    public double ReviewExponent = 1;
    public double FreshnessHalfLife = 16;
    public double HistoryWeight = 0;
    public bool DebugLogging = false;
    public bool TelemetryEnabled = false;
    public bool ShadowMode = false;
    public bool ShowCompetitionNotifications = false;
    public readonly double[,] Matrix =
    {
        { 1,0.40,0.10,0.05,0.70 },
        { 0.40,1,0.60,0.10,0.80 },
        { 0.10,0.60,1,0.50,0.80 },
        { 0.05,0.10,0.50,1,0.70 },
        { 0.70,0.80,0.80,0.70,1 },
    };

    static double Number(string s,double upper=1)
    {
        var n = double.Parse(s,NumberStyles.Float,CultureInfo.InvariantCulture);
        if (!(n >= 0 && n <= upper)) throw new FormatException("Invalid range: " + s);
        return n;
    }

    public static CompetitionConfig Parse(IEnumerable<string> lines)
    {
        var c = new CompetitionConfig();
        var seen = new HashSet<string>();
        foreach (var raw in lines)
        {
            string line = raw.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            var pair = line.Split('=');
            string key = pair[0].Trim();
            if (pair.Length != 2 || !seen.Add(key)) throw new InvalidDataException(key);
            string value = pair[1].Trim();
            if (key.Length == 9 && key.StartsWith("Audience",StringComparison.Ordinal)
                && key[8] >= '0' && key[8] <= '4')
            {
                var cells = value.Split(',');
                if (cells.Length != 5) throw new InvalidDataException(key);
                for (int i=0;i<5;i++) c.Matrix[key[8]-'0',i] = Number(cells[i]);
                continue;
            }
            var f = typeof(CompetitionConfig).GetField(key);
            if (f == null || f.IsInitOnly) throw new InvalidDataException(key);
            if (f.FieldType == typeof(bool)) f.SetValue(c,bool.Parse(value));
            else f.SetValue(c,Number(value,key switch
            {
                "ComputerShare" => .7, "SurgeThreshold" => 10000000,
                "ReviewPriorWeight" => 1000000, "ReviewExponent" => 4,
                "FreshnessHalfLife" => 520, "HistoryWeight" => .1, _ => 1
            }));
        }
        if (c.SurgeThreshold < 1 || c.ReviewExponent < .25 || c.FreshnessHalfLife < 1 ||
            c.GenreWeight + c.SubgenreWeight <= 0 || c.ReviewWeight + c.UserReviewWeight +
            c.PriceWeight + c.FreshnessWeight + c.IpWeight <= 0)
            throw new InvalidDataException("Invalid Competition weights");
        for (int i=0;i<5;i++)
            for (int j=0;j<5;j++)
                if (c.Matrix[i,j] != c.Matrix[j,i]) throw new InvalidDataException("Audience symmetry");
        return c;
    }
}
