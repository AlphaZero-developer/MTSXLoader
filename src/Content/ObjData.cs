using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Mgs.Content;

internal sealed class ObjData
{
    internal readonly List<(float X, float Y, float Z)> Points = new();
    internal readonly List<int> Colors = new();
    internal readonly List<List<int>> Parts = new();
    internal int Triangles;
    internal string FileName = "";

    internal static ObjData Read(string path)
    {
        var file = new FileInfo(path);
        if (!file.Exists || file.Length > 4194304 || (file.Attributes & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("Missing, linked or oversized OBJ " + file.Name);
        var mesh = new ObjData { FileName = file.Name };
        int line = 0, color = 0xD6DBE1;
        InvalidDataException Bad(string reason) => new($"{file.Name}:{line} {reason}");
        float Coordinate(string s) =>
            float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var n)
                && n >= -1000 && n <= 1000 ? n : throw Bad("Invalid coordinate");
        int Index(string s)
        {
            int slash = s.IndexOf('/');
            if (slash >= 0) s = s.Substring(0, slash);
            if (!int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture,
                out var n) || n == 0) throw Bad("Invalid vertex");
            int i = n < 0 ? mesh.Points.Count + n : n - 1;
            return i >= 0 && i < mesh.Points.Count ? i : throw Bad("Vertex out of bounds");
        }
        var face = new HashSet<int>();
        foreach (var raw in File.ReadLines(path, new UTF8Encoding(false, true)))
        {
            line++;
            if (raw.Length > 8192) throw Bad("Line too long");
            var parts = raw.Split('#')[0].Split(new[] {' ', '\t'}, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) continue;
            switch (parts[0])
            {
                case "v":
                    if (parts.Length != 4 || mesh.Points.Count >= 60000) throw Bad("Invalid vertex count");
                    mesh.Points.Add((-Coordinate(parts[1]), Coordinate(parts[2]), Coordinate(parts[3])));
                    break;
                case "usemtl":
                    color = 0xD6DBE1;
                    if (parts.Length == 2 && parts[1].StartsWith("rgb_", StringComparison.Ordinal)
                        && (parts[1].Length != 10 || !int.TryParse(parts[1].Substring(4),
                            NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out color)))
                        throw Bad("Expected rgb_RRGGBB");
                    break;
                case "f":
                    if (parts.Length < 4 || parts.Length > 65) throw Bad("Expected 3..64 vertices");
                    int slot = mesh.Colors.IndexOf(color);
                    if (slot < 0)
                    {
                        if (mesh.Colors.Count >= 16) throw Bad("At most 16 colors");
                        slot = mesh.Colors.Count;
                        mesh.Colors.Add(color);
                        mesh.Parts.Add(new List<int>());
                    }
                    var indices = mesh.Parts[slot];
                    int a = Index(parts[1]), b = Index(parts[2]);
                    face.Clear();
                    face.Add(a);
                    face.Add(b);
                    for (int j = 3; j < parts.Length; j++)
                    {
                        int c = Index(parts[j]);
                        if (++mesh.Triangles > 100000 || a == b || !face.Add(c))
                            throw Bad("Invalid triangle or too many faces");
                        var u = mesh.Points[a];
                        var v = mesh.Points[b];
                        var w = mesh.Points[c];
                        double x = v.X - u.X, y = v.Y - u.Y, z = v.Z - u.Z;
                        double p = w.X - u.X, q = w.Y - u.Y, r = w.Z - u.Z;
                        if (y*r == z*q && z*p == x*r && x*q == y*p) throw Bad("Zero area");
                        indices.Add(a);
                        indices.Add(c);
                        indices.Add(b);
                        b = c;
                    }
                    break;
                case "o": case "g": case "s": case "vt": case "vn": case "mtllib":
                    break;
                default: throw Bad("Unsupported directive " + parts[0]);
            }
        }
        if (mesh.Triangles == 0) throw Bad("No faces");
        return mesh;
    }
}

internal sealed partial class ContentPack
{
    internal readonly Dictionary<string, (ObjData Mesh, bool Replace, float Scale, float X,
        float Y, float Z, float Yaw)> Models = new();

    void AddModel(XElement e, string path)
    {
        Check(e, "desk", "file", "mode", "scale", "x", "y", "z", "yaw");
        string desk = Key(e, "desk");
        string file = e.Attribute("file")!.Value;
        if (!Regex.IsMatch(file, @"\A[A-Za-z0-9_-][A-Za-z0-9._-]{0,95}\.obj\z"))
            throw Error(e, "Expected adjacent .obj file");
        if (Models.ContainsKey(desk) || Models.Count >= 32)
            throw Error(e, "Duplicate desk model or too many models");
        bool replace = e.Attribute("mode")!.Value switch
        {
            "Replace" => true, "Add" => false, _ => throw Error(e, "Expected Replace or Add")
        };
        float Value(string key, float min, float max)
        {
            if (!float.TryParse(e.Attribute(key)!.Value, NumberStyles.Float,
                CultureInfo.InvariantCulture, out var n) || !(n >= min && n <= max))
                throw Error(e, "Invalid " + key);
            return n;
        }
        var data = Models.Values.Select(m => m.Mesh).FirstOrDefault(m => m.FileName == file)
            ?? ObjData.Read(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, file));
        Models.Add(desk, (data, replace, Value("scale", .001f, 100),
            Value("x", -50, 50), Value("y", -50, 50), Value("z", -50, 50), Value("yaw", -360, 360)));
    }
}
