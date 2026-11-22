using System.Text.RegularExpressions;

namespace ExpenseSplit.Application.Authentication;

public static partial class UsernamePolicy
{
    public const int MinimumLength = 3;
    public const int MaximumLength = 32;

    public static string Normalize(string username) =>
        username.Trim().ToUpperInvariant();

    public static string? Validate(string username)
    {
        var trimmed = username.Trim();

        if (trimmed.Length is < MinimumLength or > MaximumLength)
        {
            return $"用户名长度必须为 {MinimumLength} 至 {MaximumLength} 个字符";
        }

        return UsernameCharacters().IsMatch(trimmed)
            ? null
            : "用户名只能包含英文字母、数字和下划线";
    }

    [GeneratedRegex("^[A-Za-z0-9_]+$", RegexOptions.CultureInvariant)]
    private static partial Regex UsernameCharacters();
}

public static class PasswordPolicy
{
    public const int MinimumLength = 8;
    public const int MaximumLength = 128;

    public static string? Validate(string password)
    {
        if (password.Length < MinimumLength)
        {
            return $"密码至少需要 {MinimumLength} 个字符";
        }

        if (password.Length > MaximumLength)
        {
            return $"密码不能超过 {MaximumLength} 个字符";
        }

        return null;
    }
}
