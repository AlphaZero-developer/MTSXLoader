using System;
using Mgs.Content;

namespace Mgs.ModApi;

public sealed class DeskModel
{
    readonly ObjData data;
    public string FileName => data.FileName;
    public int Vertices => data.Points.Count;
    public int Triangles => data.Triangles;
    public int Parts => data.Parts.Count;
    public bool Replace { get; }
    public float Scale { get; }
    public float X { get; }
    public float Y { get; }
    public float Z { get; }
    public float Yaw { get; }
    public (float X, float Y, float Z) Point(int index) => data.Points[index];
    public int Color(int part) => data.Colors[part];
    public int[] Indices(int part) => data.Parts[part].ToArray();

    internal DeskModel(ObjData data, bool replace, float scale, float x, float y, float z, float yaw)
    {
        if (!(scale >= .001f && scale <= 100 && Math.Abs(x) <= 50 && Math.Abs(y) <= 50
            && Math.Abs(z) <= 50 && Math.Abs(yaw) <= 360)) throw new ArgumentOutOfRangeException();
        this.data = data;
        Replace = replace;
        Scale = scale;
        X = x;
        Y = y;
        Z = z;
        Yaw = yaw;
    }

    public static DeskModel Load(string path, bool replace = false, float scale = 1,
        float x = 0, float y = 0, float z = 0, float yaw = 0) =>
        new(ObjData.Read(path), replace, scale, x, y, z, yaw);
}

public sealed partial class Context
{
    public void AttachModel(string desk, DeskModel model)
    {
        if (Closed || model == null) throw new InvalidOperationException("Attach during Load");
        string id = prefix + Key(desk);
        var item = Types.Find(v => v.Kind == Kind.Desk && v.Id == id);
        if (item == null || item.Model != null) throw new ArgumentException("Missing or duplicate desk");
        item.Model = model;
    }
}
