namespace DynamicIsland.Core.Tests;

public class AppReleaseTests
{
    private const string Prefix = "https://github.com/me/app/releases/download/";

    private static string Json(string tag = "v1.8.0", string name = AppRelease.FileName, string url = Prefix + "v1.8.0/WindowIsland-Setup.exe", string digest = "\"sha256:ab12\"") =>
        $$"""{"tag_name":"{{tag}}","assets":[{"name":"notes.txt","browser_download_url":"x","digest":null},{"name":"{{name}}","browser_download_url":"{{url}}","digest":{{digest}}}]}""";

    [Fact]
    public void Reads_version_link_and_hash()
    {
        var release = AppRelease.Parse(Json(), Prefix)!;
        Assert.Equal(new Version(1, 8, 0), release.Version);
        Assert.Equal(Prefix + "v1.8.0/WindowIsland-Setup.exe", release.Location);
        Assert.Equal("ab12", release.Sha256);
    }

    [Theory]
    [InlineData("1.7.0.0", true)]
    [InlineData("1.8.0.0", false)]
    [InlineData("1.10.0.0", false)]
    public void Compares_with_the_running_version(string current, bool newer) =>
        Assert.Equal(newer, AppRelease.Parse(Json(), Prefix)!.IsNewerThan(new Version(current)));

    [Theory]
    [InlineData("WindowIsland-Setup.exe", true)]
    [InlineData("WindowIsland-Setup-1.8.0.exe", true)]
    [InlineData("WindowIsland-Setup-1.8.0 (1).exe", true)]
    [InlineData("WindowIsland-Store.msix", false)]
    [InlineData("WindowIsland-Setup-1.8.0.exe.crdownload", false)]
    [InlineData("setup.exe", false)]
    public void Accepts_setup_names_with_a_version(string name, bool accepted)
    {
        Assert.Equal(accepted, AppRelease.IsSetupFile(name));
        Assert.Equal(accepted, AppRelease.Parse(Json(name: name), Prefix) is not null);
    }

    [Fact]
    public void Refuses_anything_it_cannot_trust()
    {
        Assert.Null(AppRelease.Parse(Json(url: "https://evil.example/WindowIsland-Setup.exe"), Prefix));
        Assert.Null(AppRelease.Parse(Json(digest: "null"), Prefix));
        Assert.Null(AppRelease.Parse(Json(name: "other.exe"), Prefix));
        Assert.Null(AppRelease.Parse(Json(tag: "nightly"), Prefix));
        Assert.Null(AppRelease.Parse("""{"message":"Not Found"}""", Prefix));
        Assert.Null(AppRelease.Parse("<html>", Prefix));
    }
}
