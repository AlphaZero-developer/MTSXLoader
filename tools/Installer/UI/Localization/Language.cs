using System.Globalization;
using Windows.System.UserProfile;
namespace Mtsx;

internal sealed class Language
{
    static readonly string[] Choices=["system","ru","en"];
    readonly Dictionary<string,string> english=Load("en"),russian=Load("ru");
    public string Active {get; private set;}
    public int Choice {get; private set;}
    static string FileName {
        get {
#if AUDIT
            if(Environment.GetEnvironmentVariable("MTSX_CAPTURE") is string path)
                return Path.Combine(path,"language.txt");
#endif
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MTSXInstaller","language.txt");
        }
    }
    static Dictionary<string,string> Load(string code)
    {
        var table=new Dictionary<string,string>();
        foreach(var group in new[]{"Interface","Backend"}){
            using var stream=typeof(Language).Assembly.GetManifestResourceStream(
                $"Strings.{code}.{group}.txt");
            using var input=new StreamReader(stream);
            while(input.ReadLine() is string line){
                var fields=line.Split('=',2);
                if(fields.Length==2&&fields[1].Length>0)table.Add(fields[0],fields[1]);
            }
        }
        return table;
    }
    internal static string Preferred(IEnumerable<string> tags)
    {
        foreach(string tag in tags){
            var code=tag.Split('-')[0].ToLowerInvariant();
            if(code is "ru" or "en")return code;
        }
        return "en";
    }
    static string SystemLanguage()
    {
#if AUDIT
        if(Environment.GetEnvironmentVariable("MTSX_LANG_TEST") is string tags)
            return Preferred(tags.Split(','));
#endif
        try{return Preferred(GlobalizationPreferences.Languages);}
        catch(Exception){return "en";}
    }
    public Language()
    {
        try{Choice=Math.Max(0,Array.IndexOf(Choices,File.ReadAllText(FileName).Trim()));}
        catch(IOException){}
        catch(UnauthorizedAccessException){}
        Select(Choice);
    }
    public void Select(int index)
    {
        Choice=index;
        Active=index==0?SystemLanguage():Choices[index];
    }
    public void Save()
    {
        var path=FileName;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var temp=path+"."+Guid.NewGuid().ToString("N");
        try{
            File.WriteAllText(temp,Choices[Choice]);
            File.Move(temp,path,true);
        }finally{File.Delete(temp);}
    }
    public CultureInfo Culture=>CultureInfo.GetCultureInfo(Active=="ru"?"ru-RU":"en-US");
    public string Get(string key)
    {
        if(Active=="ru"&&russian.TryGetValue(key,out var value))return value;
#if AUDIT
        if(!english.ContainsKey(key))throw new InvalidDataException(key);
#endif
        return english.GetValueOrDefault(key,english["internal"]);
    }
    public string Count(string key,int n)
    {
        string suffix=Active=="ru"?n%100 is >=11 and <=14?"other":
            n%10==1?"one":n%10 is >=2 and <=4?"few":"other":n==1?"one":"other";
        return string.Format(Culture,Get(key+"."+suffix),n);
    }
}
