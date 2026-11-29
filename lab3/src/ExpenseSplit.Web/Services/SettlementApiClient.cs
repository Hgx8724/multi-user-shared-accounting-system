using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ExpenseSplit.Contracts.Authentication;
using ExpenseSplit.Contracts.Settlements;

namespace ExpenseSplit.Web.Services;

public sealed class SettlementApiClient(HttpClient httpClient)
{
    public Task<LedgerApiResult<SettlementDashboardResponse>> GetDashboardAsync(
        string sessionToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<SettlementDashboardResponse>(
            HttpMethod.Get, "api/settlements/dashboard", sessionToken, null, null, cancellationToken);

    public Task<LedgerApiResult<SettlementPreviewResponse>> GetPreviewAsync(
        string sessionToken,
        Guid ledgerId,
        CancellationToken cancellationToken = default) =>
        SendAsync<SettlementPreviewResponse>(
            HttpMethod.Get, $"api/ledgers/{ledgerId}/settlement-preview", sessionToken, null, null, cancellationToken);

    public Task<LedgerApiResult<IReadOnlyList<SettlementReportSummaryResponse>>> ListReportsAsync(
        string sessionToken,
        Guid ledgerId,
        CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<SettlementReportSummaryResponse>>(
            HttpMethod.Get, $"api/ledgers/{ledgerId}/settlements", sessionToken, null, null, cancellationToken);

    public Task<LedgerApiResult<SettlementReportResponse>> GetReportAsync(
        string sessionToken,
        Guid ledgerId,
        Guid reportId,
        CancellationToken cancellationToken = default) =>
        SendAsync<SettlementReportResponse>(
            HttpMethod.Get, $"api/ledgers/{ledgerId}/settlements/{reportId}", sessionToken, null, null, cancellationToken);

    public Task<LedgerApiResult<SettlementReportResponse>> CreateAsync(
        string sessionToken,
        Guid ledgerId,
        string idempotencyKey,
        CancellationToken cancellationToken = default) =>
        SendAsync<SettlementReportResponse>(
            HttpMethod.Post,
            $"api/ledgers/{ledgerId}/settlements",
            sessionToken,
            null,
            idempotencyKey,
            cancellationToken);

    private async Task<LedgerApiResult<T>> SendAsync<T>(
        HttpMethod method,
        string requestUri,
        string sessionToken,
        object? body,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(method, requestUri);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", sessionToken);
            if (!string.IsNullOrWhiteSpace(idempotencyKey))
            {
                request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
            }

            if (body is not null) request.Content = JsonContent.Create(body);
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if ((int)response.StatusCode is >= 300 and < 400)
            {
                return LedgerApiResult<T>.Failure(
                    (int)response.StatusCode,
                    ApiProtocolErrors.UnexpectedRedirect());
            }

            if (response.IsSuccessStatusCode)
            {
                var value = await response.Content.ReadFromJsonAsync<T>(cancellationToken);
                return value is null
                    ? LedgerApiResult<T>.Failure(
                        (int)response.StatusCode,
                        new ApiErrorResponse("invalid_response", "结算服务返回了无效响应"))
                    : LedgerApiResult<T>.Success((int)response.StatusCode, value);
            }

            var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(cancellationToken)
                ?? new ApiErrorResponse("request_failed", $"结算请求失败（HTTP {(int)response.StatusCode}）");
            return LedgerApiResult<T>.Failure((int)response.StatusCode, error);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return LedgerApiResult<T>.Failure(
                0, new ApiErrorResponse("timeout", "结算服务响应超时，请稍后重试"));
        }
        catch (HttpRequestException)
        {
            return LedgerApiResult<T>.Failure(
                0, new ApiErrorResponse("service_unavailable", "暂时无法连接结算服务"));
        }
        catch (JsonException)
        {
            return LedgerApiResult<T>.Failure(
                0, new ApiErrorResponse("invalid_response", "结算服务返回了无法解析的数据"));
        }
        catch (NotSupportedException)
        {
            return LedgerApiResult<T>.Failure(
                0, new ApiErrorResponse("invalid_response", "结算服务返回了不支持的数据格式"));
        }
    }
}
