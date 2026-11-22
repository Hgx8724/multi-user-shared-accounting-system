namespace ExpenseSplit.Domain.Identity;

public static class AuthTypes
{
    public const string Password = "Password";
    public const string OAuth = "OAuth";
    public const string EmailCode = "EmailCode";
    public const string PhoneCode = "PhoneCode";
    public const string WeChat = "WeChat";
}

public static class AuthProviderKeys
{
    public const string Local = "local";
}
