using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace DynamicIsland.Core.Tests;

/// <summary>Đọc thẳng mã nguồn để bắt lỗi thiếu bản dịch, vì lỗi này chỉ lộ ra khi mở đúng màn hình.</summary>
public partial class StringsTests
{
    private static readonly string App = Path.Combine(Root(), "src", "DynamicIsland.App");

    private static string Root()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "DynamicIsland.sln"))) folder = folder.Parent!;
        return folder.FullName;
    }

    private static Dictionary<string, string> Load(string language)
    {
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        return XDocument.Load(Path.Combine(App, "Strings", language + ".xaml")).Root!.Elements()
            .ToDictionary(e => e.Attribute(x + "Key")!.Value[2..], e => e.Value);
    }

    private static IEnumerable<string> Sources(string pattern) =>
        Directory.EnumerateFiles(App, pattern, SearchOption.AllDirectories)
            .Where(f => !Path.GetRelativePath(App, f).StartsWith("obj") && !Path.GetRelativePath(App, f).StartsWith("bin") && !f.Contains("Strings"));

    [Fact]
    public void Both_languages_have_the_same_keys_and_placeholders()
    {
        var vi = Load("vi");
        var en = Load("en");
        Assert.Equal(vi.Keys.Order(), en.Keys.Order());
        foreach (var (key, text) in vi)
        {
            Assert.False(string.IsNullOrWhiteSpace(en[key]), key);
            Assert.Equal(Holes().Matches(text).Select(m => m.Value).Order(), Holes().Matches(en[key]).Select(m => m.Value).Order());
        }
    }

    [Fact]
    public void Every_used_key_exists_and_every_key_is_used()
    {
        var keys = Load("vi").Keys.ToHashSet();
        var xaml = string.Join('\n', Sources("*.xaml").Select(File.ReadAllText));
        var code = string.Join('\n', Sources("*.cs").Select(File.ReadAllText));

        var used = XamlKeys().Matches(xaml).Select(m => m.Groups[1].Value).Concat(CodeKeys().Matches(code).Select(m => m.Groups[1].Value));
        var missing = used.Where(k => !keys.Contains(k)).Distinct().ToList();
        Assert.Empty(missing);
        var unused = keys.Where(k => !xaml.Contains($"S.{k}}}") && !code.Contains($"\"{k}\"")).ToList();
        Assert.Empty(unused);
    }

    [Fact]
    public void No_vietnamese_is_left_in_the_views()
    {
        var left = Sources("*.xaml").SelectMany(f => XDocument.Load(f).Descendants().Attributes())
            .Select(a => a.Value).Where(v => v != "Tiếng Việt" && Vietnamese().IsMatch(v));
        Assert.Empty(left);
    }

    /// <summary>Thiếu màu hoặc kiểu thì vẫn biên dịch được, nhưng app sập khi mở màn hình đó.</summary>
    [Fact]
    public void Every_static_resource_exists()
    {
        var files = Sources("*.xaml").ToDictionary(f => f, File.ReadAllText);
        var shared = files.Where(f => Path.GetFileName(f.Key) is "Theme.xaml" or "App.xaml").Select(f => f.Value).ToList();
        var missing = files.SelectMany(f => StaticKeys().Matches(f.Value).Select(m => m.Groups[1].Value).Distinct()
            .Where(k => !f.Value.Contains($"x:Key=\"{k}\"") && !shared.Any(s => s.Contains($"x:Key=\"{k}\"")))
            .Select(k => $"{Path.GetFileName(f.Key)}: {k}")).ToList();
        Assert.Empty(missing);
    }

    [GeneratedRegex(@"StaticResource (\w+)\}")] private static partial Regex StaticKeys();
    [GeneratedRegex(@"\{\d\}")] private static partial Regex Holes();
    [GeneratedRegex(@"DynamicResource S\.(\w+)")] private static partial Regex XamlKeys();
    [GeneratedRegex(@"Lang\.T\(""(\w+)""")] private static partial Regex CodeKeys();
    [GeneratedRegex("[À-ỹ]")] private static partial Regex Vietnamese();
}
