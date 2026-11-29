using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ExpenseSplit.Contracts.Accounts;
using ExpenseSplit.Contracts.Authentication;
using ExpenseSplit.Contracts.Ledgers;
using ExpenseSplit.Contracts.Notifications;
using ExpenseSplit.Contracts.Settlements;

namespace ExpenseSplit.Desktop;

internal sealed class ExpenseSplitApiClient : IDisposable
{
    public const string DefaultBaseUrl = "https://localhost:7198/";

    private readonly HttpClient _httpClient;

    public ExpenseSplitApiClient() : this(DefaultBaseUrl)
    {
    }

    private ExpenseSplitApiClient(string baseUrl)
    {
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri)
            || baseUri.Scheme != Uri.UriSchemeHttps)
        {
            throw new ArgumentException("API 地址必须是有效的 HTTPS URL。", nameof(baseUrl));
        }

        if (!baseUri.AbsoluteUri.EndsWith('/'))
        {
            baseUri = new Uri(baseUri.AbsoluteUri + "/", UriKind.Absolute);
        }

        _httpClient = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            BaseAddress = baseUri,
            Timeout = TimeSpan.FromSeconds(20)
        };
    }

    public Task<AuthSessionResponse> LoginAsync(string username, string password, CancellationToken cancellationToken = default) =>
        SendAsync<AuthSessionResponse>(HttpMethod.Post, "api/auth/login", null,
            new LoginRequest(username, password), cancellationToken);

    public Task<AuthSessionResponse> RegisterAsync(string username, string password, CancellationToken cancellationToken = default) =>
        SendAsync<AuthSessionResponse>(HttpMethod.Post, "api/auth/register", null,
            new RegisterRequest(username, password), cancellationToken);

    public Task LogoutAsync(string sessionToken, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, "api/account/logout", sessionToken, null, cancellationToken);

    public Task<IReadOnlyList<LedgerSummaryResponse>> GetLedgersAsync(string sessionToken, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<LedgerSummaryResponse>>(HttpMethod.Get, "api/ledgers", sessionToken, null, cancellationToken);

    public Task<LedgerSummaryResponse> CreateLedgerAsync(string sessionToken, string name, CancellationToken cancellationToken = default) =>
        SendAsync<LedgerSummaryResponse>(HttpMethod.Post, "api/ledgers", sessionToken,
            new CreateLedgerRequest(name), cancellationToken);

    public Task<LedgerSummaryResponse> RequestLedgerDeletionAsync(
        string sessionToken, LedgerSummaryResponse ledger, string? reason = null, CancellationToken cancellationToken = default) =>
        SendAsync<LedgerSummaryResponse>(HttpMethod.Post, $"api/ledgers/{ledger.Id}/deletion", sessionToken,
            new RequestLedgerDeletionRequest(ledger.Version, reason), cancellationToken, Guid.NewGuid().ToString("N"));

    public Task<LedgerSummaryResponse> CancelLedgerDeletionAsync(
        string sessionToken, Guid ledgerId, CancellationToken cancellationToken = default) =>
        SendAsync<LedgerSummaryResponse>(HttpMethod.Post, $"api/ledgers/{ledgerId}/deletion/cancel", sessionToken,
            null, cancellationToken, Guid.NewGuid().ToString("N"));

    public Task<IReadOnlyList<LedgerMemberResponse>> GetMembersAsync(string sessionToken, Guid ledgerId, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<LedgerMemberResponse>>(HttpMethod.Get,
            $"api/ledgers/{ledgerId}/members", sessionToken, null, cancellationToken);

    public Task<IReadOnlyList<ExpenseEntryResponse>> GetEntriesAsync(string sessionToken, Guid ledgerId, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<ExpenseEntryResponse>>(HttpMethod.Get,
            $"api/ledgers/{ledgerId}/entries", sessionToken, null, cancellationToken);

    public Task<ExpenseEntryResponse> CreateEntryAsync(
        string sessionToken,
        Guid ledgerId,
        SaveExpenseEntryRequest request,
        CancellationToken cancellationToken = default) =>
        SendAsync<ExpenseEntryResponse>(HttpMethod.Post,
            $"api/ledgers/{ledgerId}/entries", sessionToken, request, cancellationToken);

    public Task<IReadOnlyList<ExpenseApprovalResponse>> GetApprovalsAsync(
        string sessionToken, Guid ledgerId, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<ExpenseApprovalResponse>>(HttpMethod.Get,
            $"api/ledgers/{ledgerId}/approvals", sessionToken, null, cancellationToken);

    public Task ReviewApprovalAsync(
        string sessionToken, Guid ledgerId, Guid approvalId, bool approve, string? remark,
        CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, $"api/ledgers/{ledgerId}/approvals/{approvalId}/review", sessionToken,
            new ReviewExpenseApprovalRequest { Decision = approve ? "approve" : "reject", Remark = remark }, cancellationToken);

    public Task InviteMemberAsync(
        string sessionToken, Guid ledgerId, string username, string role,
        CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, $"api/ledgers/{ledgerId}/members", sessionToken,
            new InviteLedgerMemberRequest { Username = username, Role = role }, cancellationToken);

    public Task ChangeMemberRoleAsync(
        string sessionToken, Guid ledgerId, Guid membershipId, string role,
        CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Patch, $"api/ledgers/{ledgerId}/members/{membershipId}/role", sessionToken,
            new ChangeLedgerMemberRoleRequest { Role = role }, cancellationToken);

    public Task RemoveMemberAsync(
        string sessionToken, Guid ledgerId, Guid membershipId,
        CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Delete, $"api/ledgers/{ledgerId}/members/{membershipId}", sessionToken, null, cancellationToken);

    public Task TransferOwnershipAsync(
        string sessionToken, Guid ledgerId, Guid membershipId, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, $"api/ledgers/{ledgerId}/members/{membershipId}/transfer-ownership",
            sessionToken, null, cancellationToken);

    public Task<SettlementDashboardResponse> GetSettlementDashboardAsync(
        string sessionToken, CancellationToken cancellationToken = default) =>
        SendAsync<SettlementDashboardResponse>(HttpMethod.Get, "api/settlements/dashboard", sessionToken, null, cancellationToken);

    public Task<SettlementPreviewResponse> GetSettlementPreviewAsync(
        string sessionToken, Guid ledgerId, CancellationToken cancellationToken = default) =>
        SendAsync<SettlementPreviewResponse>(HttpMethod.Get,
            $"api/ledgers/{ledgerId}/settlement-preview", sessionToken, null, cancellationToken);

    public Task<IReadOnlyList<SettlementReportSummaryResponse>> GetSettlementReportsAsync(
        string sessionToken, Guid ledgerId, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<SettlementReportSummaryResponse>>(HttpMethod.Get,
            $"api/ledgers/{ledgerId}/settlements", sessionToken, null, cancellationToken);

    public Task<SettlementReportResponse> GetSettlementReportAsync(
        string sessionToken, Guid ledgerId, Guid reportId, CancellationToken cancellationToken = default) =>
        SendAsync<SettlementReportResponse>(HttpMethod.Get,
            $"api/ledgers/{ledgerId}/settlements/{reportId}", sessionToken, null, cancellationToken);

    public Task<SettlementReportResponse> CreateSettlementAsync(
        string sessionToken, Guid ledgerId, CancellationToken cancellationToken = default) =>
        SendAsync<SettlementReportResponse>(HttpMethod.Post,
            $"api/ledgers/{ledgerId}/settlements", sessionToken, null, cancellationToken, Guid.NewGuid().ToString("N"));

    public Task<IReadOnlyList<UserNotificationResponse>> GetNotificationsAsync(
        string sessionToken, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<UserNotificationResponse>>(HttpMethod.Get, "api/notifications", sessionToken, null, cancellationToken);

    public Task<UserProfileResponse> GetProfileAsync(
        string sessionToken, CancellationToken cancellationToken = default) =>
        SendAsync<UserProfileResponse>(HttpMethod.Get, "api/account/profile", sessionToken, null, cancellationToken);

    public Task ChangePasswordAsync(
        string sessionToken, string currentPassword, string newPassword, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, "api/account/change-password", sessionToken,
            new ChangePasswordRequest(currentPassword, newPassword), cancellationToken);

    public Task<AccountClosurePreflightResponse> GetAccountClosurePreflightAsync(
        string sessionToken, CancellationToken cancellationToken = default) =>
        SendAsync<AccountClosurePreflightResponse>(HttpMethod.Get, "api/account/closure-preflight", sessionToken, null, cancellationToken);

    public Task CloseAccountAsync(
        string sessionToken, string currentPassword, string confirmation, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, "api/account/close", sessionToken,
            new CloseAccountRequest(currentPassword, confirmation), cancellationToken);

    private async Task SendAsync(
        HttpMethod method,
        string requestUri,
        string? sessionToken,
        object? body,
        CancellationToken cancellationToken)
    {
        using var request = CreateRequest(method, requestUri, sessionToken, body);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    private async Task<TResponse> SendAsync<TResponse>(
        HttpMethod method,
        string requestUri,
        string? sessionToken,
        object? body,
        CancellationToken cancellationToken,
        string? idempotencyKey = null)
    {
        using var request = CreateRequest(method, requestUri, sessionToken, body, idempotencyKey);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NoContent && typeof(TResponse) == typeof(bool))
        {
            return (TResponse)(object)true;
        }

        try
        {
            return await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken)
                ?? throw new ExpenseSplitApiException((int)response.StatusCode, "API 返回了空响应。");
        }
        catch (JsonException)
        {
            throw new ExpenseSplitApiException((int)response.StatusCode, "API 返回的数据格式无效。");
        }
        catch (NotSupportedException)
        {
            throw new ExpenseSplitApiException((int)response.StatusCode, "API 返回了不支持的数据格式。");
        }
    }

    private static HttpRequestMessage CreateRequest(
        HttpMethod method, string requestUri, string? sessionToken, object? body, string? idempotencyKey = null)
    {
        var request = new HttpRequestMessage(method, requestUri);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
        }
        request.Headers.TryAddWithoutValidation("X-Request-Id", Guid.NewGuid().ToString("N"));
        if (!string.IsNullOrWhiteSpace(sessionToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", sessionToken);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        if ((int)response.StatusCode is >= 300 and < 400)
        {
            throw new ExpenseSplitApiException((int)response.StatusCode,
                "API 返回了重定向，请检查地址是否直接指向正确的 HTTPS/API 地址。");
        }

        ApiErrorResponse? error = null;
        try
        {
            error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(cancellationToken);
        }
        catch (JsonException)
        {
        }
        catch (NotSupportedException)
        {
        }

        var message = error?.Message;
        if (string.IsNullOrWhiteSpace(message))
        {
            message = response.StatusCode == HttpStatusCode.Unauthorized
                ? "登录状态已失效，请重新登录。"
                : $"API 请求失败（HTTP {(int)response.StatusCode}）。";
        }

        throw new ExpenseSplitApiException((int)response.StatusCode, message, error?.Code);
    }

    public void Dispose() => _httpClient.Dispose();
}

internal sealed class ExpenseSplitApiException(int statusCode, string message, string? errorCode = null) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string? ErrorCode { get; } = errorCode;
}

internal sealed record MemberOption(Guid MembershipId, string DisplayName);

internal sealed record DesktopMember(
    Guid MembershipId,
    string Username,
    string DisplayName,
    string Role,
    DateTimeOffset JoinedAtUtc);
