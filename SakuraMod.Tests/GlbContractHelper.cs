using System.Text.Json;

internal static class GlbContractHelper
{
    internal static JsonDocument ReadGlbHeader(string path)
    {
        using var file = new BinaryReader(File.OpenRead(path));
        Assert.Equal("glTF", new string(file.ReadChars(4)));
        Assert.Equal(2, file.ReadInt32());
        Assert.Equal(file.BaseStream.Length, (long)file.ReadUInt32());
        var length = file.ReadInt32();
        Assert.Equal("JSON", new string(file.ReadChars(4)));
        return JsonDocument.Parse(file.ReadBytes(length));
    }

    internal static Dictionary<string, float> SkinnedClipDurations(string path)
    {
        using var data = ReadGlbHeader(path);
        var root = data.RootElement;
        Assert.NotEmpty(root.GetProperty("skins").EnumerateArray());
        var accessors = root.GetProperty("accessors");
        return root.GetProperty("animations").EnumerateArray().ToDictionary(
            clip => clip.GetProperty("name").GetString()!,
            clip => clip.GetProperty("samplers").EnumerateArray()
                .Max(s => accessors[s.GetProperty("input").GetInt32()].GetProperty("max")[0].GetSingle()));
    }
}
