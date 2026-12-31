using System.Globalization;
using System.Windows;

namespace DynamicIsland.App;

/// <summary>
/// Ngôn ngữ của giao diện. XAML dùng {DynamicResource S.Tên} nên tự đổi ngay; chữ do ViewModel ghép thì dùng Lang.T
/// và được làm mới qua MainViewModel.RefreshText.
/// </summary>
internal static class Lang
{
    private static ResourceDictionary? _current;

    public static bool IsEnglish { get; private set; }

    /// <summary>Kiểu viết số theo ngôn ngữ: 1,3 MB/s hoặc 1.3 MB/s.</summary>
    public static CultureInfo Numbers => CultureInfo.GetCultureInfo(IsEnglish ? "en-US" : "vi-VN");

    /// <param name="code">"en" là tiếng Anh, mọi giá trị khác là tiếng Việt.</param>
    public static void Use(string code)
    {
        IsEnglish = code == "en";
        var next = new ResourceDictionary { Source = new Uri($"/DynamicIsland;component/Strings/{(IsEnglish ? "en" : "vi")}.xaml", UriKind.Relative) };
        var all = Application.Current.Resources.MergedDictionaries;
        all.Add(next); // thêm bản mới trước khi gỡ bản cũ để không có lúc nào thiếu chữ
        if (_current is not null) all.Remove(_current);
        _current = next;
    }

    public static string T(string key, params object[] values)
    {
        var text = (string)Application.Current.FindResource("S." + key);
        return values.Length == 0 ? text : string.Format(Numbers, text, values);
    }
}
