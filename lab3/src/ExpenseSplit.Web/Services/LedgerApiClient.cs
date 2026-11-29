using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ExpenseSplit.Contracts.Authentication;
using ExpenseSplit.Contracts.Ledgers;

namespace ExpenseSplit.Web.Services;

public sealed class LedgerApiClient(HttpClient httpClient)
{
    public Task<LedgerApiResult<IReadOnlyList<LedgerSummaryResponse>>> ListAsync(
        string sessionToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<LedgerSummaryResponse>>(
            HttpMethod.Get,
            "api/ledgers",
            sessionToken,
            null,
            cancellationToken);

    public Task<LedgerApiResult<LedgerSummaryResponse>> CreateAsync(
        string sessionToken,
        string name,
        CancellationToken cancellationToken = default) =>
        SendAsync<LedgerSummaryResponse>(
            HttpMethod.Post,
            "api/ledgers",
            sessionToken,
            new CreateLedgerRequest(name),
            cancellationToken);

    public Task<LedgerApiResult<LedgerSummaryResponse>> RequestDeletionAsync(
        string sessionToken,
        Guid ledgerId,
        long expectedVersion,
        string idempotencyKey,
        string? reason = null,
        CancellationToken cancellationToken = default) =>
        SendAsync<LedgerSummaryResponse>(
            HttpMethod.Post,
            $"api/ledgers/{ledgerId}/deletion",
            sessionToken,
            new RequestLedgerDeletionRequest(expectedVersion, reason),
            cancellationToken,
            idempotencyKey);

    public Task<LedgerApiResult<LedgerSummaryResponse>> CancelDeletionAsync(
        string sessionToken,
        Guid ledgerId,
        string idempotencyKey,
        CancellationToken cancellationToken = default) =>
        SendAsync<LedgerSummaryResponse>(
            HttpMethod.Post,
            $"api/ledgers/{ledgerId}/deletion/cancel",
            sessionToken,
            null,
            cancellationToken,
            idempotencyKey);

    public Task<LedgerApiResult<IReadOnlyList<LedgerMemberResponse>>> ListMembersAsync(
        string sessionToken,
        Guid ledgerId,
        CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<LedgerMemberResponse>>(
            HttpMethod.Get,
            $"api/ledgers/{ledgerId}/members",
            sessionToken,
            null,
            cancellationToken);

    public Task<LedgerApiResult<IReadOnlyList<LedgerMemberCandidateResponse>>> SearchCandidatesAsync(
        string sessionToken,
        Guid ledgerId,
        string query,
        CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<LedgerMemberCandidateResponse>>(
            HttpMethod.Get,
            $"api/ledgers/{ledgerId}/member-candidates?query={Uri.EscapeDataString(query)}",
            sessionToken,
            null,
            cancellationToken);

    public Task<LedgerApiResult<LedgerMemberResponse>> InviteAsync(
        string sessionToken,
        Guid ledgerId,
        string username,
        string role,
        CancellationToken cancellationToken = default) =>
        SendAsync<LedgerMemberResponse>(
            HttpMethod.Post,
            $"api/ledgers/{ledgerId}/members",
            sessionToken,
            new InviteLedgerMemberRequest { Username = username, Role = role },
            cancellationToken);

    public Task<LedgerApiResult<bool>> ChangeRoleAsync(
        string sessionToken,
        Guid ledgerId,
        Guid membershipId,
        string role,
        CancellationToken cancellationToken = default) =>
        SendAsync<bool>(
            HttpMethod.Patch,
            $"api/ledgers/{ledgerId}/members/{membershipId}/role",
            sessionToken,
            new ChangeLedgerMemberRoleRequest { Role = role },
            cancellationToken);

    public Task<LedgerApiResult<bool>> RemoveAsync(
        string sessionToken,
        Guid ledgerId,
        Guid membershipId,
        CancellationToken cancellationToken = default) =>
        SendAsync<bool>(
            HttpMethod.Delete,
            $"api/ledgers/{ledgerId}/members/{membershipId}",
            sessionToken,
            null,
            cancellationToken);

    public Task<LedgerApiResult<bool>> TransferOwnershipAsync(
        string sessionToken,
        Guid ledgerId,
        Guid membershipId,
        CancellationToken cancellationToken = default) =>
        SendAsync<bool>(
            HttpMethod.Post,
            $"api/ledgers/{ledgerId}/members/{membershipId}/transfer-ownership",
            sessionToken,
            null,
            cancellationToken);

    public Task<LedgerApiResult<IReadOnlyList<ExpenseEntryResponse>>> ListEntriesAsync(
        string sessionToken,
        Guid ledgerId,
        string? status = null,
        string? category = null,
        Guid? payerMembershipId = null,
        DateTimeOffset? from = null,
        DateTimeOffset? to = null,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(status)) query.Add($"status={Uri.EscapeDataString(status)}");
        if (!string.IsNullOrWhiteSpace(category)) query.Add($"category={Uri.EscapeDataString(category)}");
        if (payerMembershipId is not null) query.Add($"payerMembershipId={payerMembershipId}");
        if (from is not null) query.Add($"from={Uri.EscapeDataString(from.Value.ToString("O"))}");
        if (to is not null) query.Add($"to={Uri.EscapeDataString(to.Value.ToString("O"))}");
        var suffix = query.Count == 0 ? string.Empty : $"?{string.Join("&", query)}";
        return SendAsync<IReadOnlyList<ExpenseEntryResponse>>(
            HttpMethod.Get, $"api/ledgers/{ledgerId}/entries{suffix}", sessionToken, null, cancellationToken);
    }

    public Task<LedgerApiResult<ExpenseEntryResponse>> GetEntryAsync(
        string sessionToken,
        Guid ledgerId,
        Guid entryId,
        CancellationToken cancellationToken = default) =>
        SendAsync<ExpenseEntryResponse>(HttpMethod.Get,
            $"api/ledgers/{ledgerId}/entries/{entryId}", sessionToken, null, cancellationToken);

    public Task<LedgerApiResult<ExpenseEntryResponse>> SaveEntryAsync(
        string sessionToken,
        Guid ledgerId,
        Guid? entryId,
        SaveExpenseEntryRequest request,
        CancellationToken cancellationToken = default) =>
        SendAsync<ExpenseEntryResponse>(entryId is null ? HttpMethod.Post : HttpMethod.Put,
            entryId is null ? $"api/ledgers/{ledgerId}/entries" : $"api/ledgers/{ledgerId}/entries/{entryId}",
            sessionToken, request, cancellationToken);

    public Task<LedgerApiResult<bool>> WithdrawEntryAsync(
        string sessionToken,
        Guid ledgerId,
        Guid entryId,
        CancellationToken cancellationToken = default) =>
        SendAsync<bool>(HttpMethod.Post,
            $"api/ledgers/{ledgerId}/entries/{entryId}/withdraw", sessionToken, null, cancellationToken);

    public Task<LedgerApiResult<IReadOnlyList<ExpenseApprovalResponse>>> ListApprovalsAsync(
        string sessionToken,
        Guid ledgerId,
        CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<ExpenseApprovalResponse>>(HttpMethod.Get,
            $"api/ledgers/{ledgerId}/approvals", sessionToken, null, cancellationToken);

    public Task<LedgerApiResult<bool>> ReviewApprovalAsync(
        string sessionToken,
        Guid ledgerId,
        Guid approvalId,
        bool approve,
        string? remark,
        CancellationToken cancellationToken = default) =>
        SendAsync<bool>(HttpMethod.Post,
            $"api/ledgers/{ledgerId}/approvals/{approvalId}/review",
            sessionToken,
            new ReviewExpenseApprovalRequest { Decision = approve ? "approve" : "reject", Remark = remark },
            cancellationToken);

    private async Task<LedgerApiResult<T>> SendAsync<T>(
        HttpMethod method,
        string requestUri,
        string sessionToken,
        object? body,
        CancellationToken cancellationToken,
        string? idempotencyKey = null)
    {
        try
        {
            using var request = new HttpRequestMessage(method, requestUri);
            request.Headers.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", sessionToken);
            if (!string.IsNullOrWhiteSpace(idempotencyKey))
            {
                request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
            }
            if (body is not null)
            {
                request.Content = JsonContent.Create(body);
            }

            using var response = await httpClient.SendAsync(request, cancellationToken);
            if ((int)response.StatusCode is >= 300 and < 400)
            {
                return LedgerApiResult<T>.Failure(
                    (int)response.StatusCode,
                    ApiProtocolErrors.UnexpectedRedirect());
            }

            if (response.IsSuccessStatusCode)
            {
                if (response.StatusCode == HttpStatusCode.NoContent && typeof(T) == typeof(bool))
                {
                    return LedgerApiResult<T>.Success((int)response.StatusCode, (T)(object)true);
                }

                try
                {
                    var value = await response.Content.ReadFromJsonAsync<T>(cancellationToken);
                    return value is null
                        ? LedgerApiResult<T>.Failure(
                            (int)response.StatusCode,
                            new ApiErrorResponse("invalid_response", "账本服务返回了无效响应"))
                        : LedgerApiResult<T>.Success((int)response.StatusCode, value);
                }
                catch (JsonException)
                {
                    return LedgerApiResult<T>.Failure(
                        (int)response.StatusCode,
                        new ApiErrorResponse("invalid_response", "账本服务返回了无法解析的数据"));
                }
                catch (NotSupportedException)
                {
                    return LedgerApiResult<T>.Failure(
                        (int)response.StatusCode,
                        new ApiErrorResponse("invalid_response", "账本服务返回了无法解析的数据"));
                }
            }

            return LedgerApiResult<T>.Failure(
                (int)response.StatusCode,
                await ReadErrorAsync(response, cancellationToken));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return LedgerApiResult<T>.Failure(
                0,
                new ApiErrorResponse("timeout", "账本服务响应超时，请稍后重试"));
        }
        catch (HttpRequestException)
        {
            return LedgerApiResult<T>.Failure(
                0,
                new ApiErrorResponse("service_unavailable", "暂时无法连接账本服务"));
        }
    }

    private static async Task<ApiErrorResponse> ReadErrorAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<ApiErrorResponse>(cancellationToken)
                ?? new ApiErrorResponse(
                    "request_failed",
                    $"账本请求失败（HTTP {(int)response.StatusCode}）");
        }
        catch (NotSupportedException)
        {
            return new ApiErrorResponse(
                "request_failed",
                $"账本请求失败（HTTP {(int)response.StatusCode}）");
        }
        catch (JsonException)
        {
            return new ApiErrorResponse(
                "request_failed",
                $"账本请求失败（HTTP {(int)response.StatusCode}）");
        }
    }
}

public sealed record LedgerApiResult<T>(
    bool Succeeded,
    int StatusCode,
    T? Value,
    ApiErrorResponse? Error)
{
    public static LedgerApiResult<T> Success(int statusCode, T value) =>
        new(true, statusCode, value, null);

    public static LedgerApiResult<T> Failure(int statusCode, ApiErrorResponse error) =>
        new(false, statusCode, default, error);
}
