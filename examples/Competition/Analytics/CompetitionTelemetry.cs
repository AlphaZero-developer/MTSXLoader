using System.Globalization;
using System.IO;
using System.Text;
using Mgs.Economy;
using UnityEngine;

namespace Competition;

internal static class CompetitionTelemetry
{
    static string Text(string s)
    {
        string clean=(s??"").Replace("\r"," ").Replace("\n"," ").Replace("\"","\"\"");
        if (clean.Length>0 && "=+-@\t".IndexOf(clean[0])>=0) clean="'"+clean;
        return "\""+clean+"\"";
    }
    internal static void Export(Market m,CompetitionEngine engine,bool shadow)
    {
        var dir=Path.Combine(Path.GetDirectoryName(Application.dataPath),"MgsDiagnostics");
        Directory.CreateDirectory(dir);
        var path=Path.Combine(dir,"Competition-v1.3.csv");
        bool append=File.Exists(path) && new FileInfo(path).Length < 32*1024*1024;
        using var output=new StreamWriter(path,append,new UTF8Encoding(true));
        if (!append) output.WriteLine("year,month,week,shadow,id,title,developer,studio,publisher,"+
            "type,genre,subgenre,platforms,rating,user,age,price,initial,penalty,remainingPenalty,"+
            "strength,rivals,loss,gain,forecastBase,appliedBase,preModifiers,prePrice,copies,"+
            "revenue,fans,removed,stockLimited,theme,target,ip,studioTrust,following,publisherTrust,"+
            "capacity,load,segmentPressure,active,remaining,fame,hype,positive,negative,threshold,effectivePressure,"+
            "periodPlayers,weeklyReach,periodExposure");
        foreach (var e in engine.Rows)
        {
            var g=e.Game; var s=e.Actual;
            output.WriteLine(string.Format(CultureInfo.InvariantCulture,
                "{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13},{14:R},{15},"+
                "{16},{17:R},{18:R},{19:R},{20:R},{21},{22:R},{23:R},{24:R},{25:R},{26:R},"+
                "{27:R},{28},{29},{30},{31},{32},{33},{34},{35},"+
                "{36:R},{37:R},{38:R},{39:R},{40:R},{41:R},{42},{43},{44:R},{45:R},{46},{47},{48:R},{49:R},"+
                "{50:R},{51:R},{52:R}",
                m.Year,m.Month,m.Week,shadow,g.Id,Text(g.Name),g.Developer,Text(g.Studio),g.Publisher,
                (int)g.Type,g.Genre,g.Subgenre,$"{g.A.Id}|{g.B.Id}|{g.C.Id}|{g.D.Id}",
                g.Rating,e.User,g.Age,CompetitiveStrength.Price(g),s.OriginalBase,s.OriginalPenalty,
                s.AppliedPenalty,e.Strength,e.Count,e.Loss,e.Gain,e.Forecast,s.AppliedBase,
                s.BeforePrice,s.Demand,s.Copies,s.Revenue,s.Fans,s.Removed,s.StockLimited,
                g.Theme,g.Target,g.Ip,e.StudioTrust,e.Following,e.PublisherTrust,e.Capacity,
                e.CompetitionLoad,e.Pressure,e.Platforms.Total,e.Platforms.Remaining,g.Fame,
                g.Hype,g.Positive,g.Negative,e.Threshold,e.EffectivePressure,
                e.PeriodPlayers,e.WeeklyReach,e.PeriodExposure));
        }
    }
}
