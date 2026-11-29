using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using ExpenseSplit.Contracts.Accounts;
using ExpenseSplit.Contracts.Authentication;
using ExpenseSplit.Contracts.Ledgers;
using ExpenseSplit.Contracts.Notifications;
using ExpenseSplit.Contracts.Settlements;

namespace ExpenseSplit.Desktop;

public partial class MainWindow : Window
{
    private ExpenseSplitApiClient? _apiClient;
    private AuthSessionResponse? _session;
    private Guid? _selectedLedgerId;
    private LedgerSummaryResponse? _selectedLedger;
    private bool _changingLedgerSelection;
    private bool _loadingWorkspaceTab;
    private bool _loadingSettlementReports;

    public MainWindow()
    {
        InitializeComponent();
        OccurredDatePicker.SelectedDate = DateTime.Today;
        Closed += (_, _) => _apiClient?.Dispose();
    }

    private async void Login_Click(object sender, RoutedEventArgs e) => await AuthenticateAsync(register: false);

    private async void Register_Click(object sender, RoutedEventArgs e) => await AuthenticateAsync(register: true);

    private async Task AuthenticateAsync(bool register)
    {
        LoginStatusText.Text = string.Empty;
        if (string.IsNullOrWhiteSpace(UsernameBox.Text) || string.IsNullOrEmpty(PasswordBox.Password))
        {
            LoginStatusText.Text = "请输入用户名和密码。";
            return;
        }

        var candidate = new ExpenseSplitApiClient();
        try
        {
            var session = register
                ? await candidate.RegisterAsync(UsernameBox.Text.Trim(), PasswordBox.Password)
                : await candidate.LoginAsync(UsernameBox.Text.Trim(), PasswordBox.Password);

            _apiClient?.Dispose();
            _apiClient = candidate;
            _session = session;
            PasswordBox.Clear();
            LoginView.Visibility = Visibility.Collapsed;
            WorkspaceView.Visibility = Visibility.Visible;
            WelcomeText.Text = $"你好，{session.Username}";
            WorkspaceStatusText.Text = "已连接 API";
            await LoadLedgersAsync();
        }
        catch (Exception ex) when (ex is ExpenseSplitApiException or HttpRequestException or TaskCanceledException)
        {
            candidate.Dispose();
            LoginStatusText.Text = GetErrorMessage(ex);
        }
    }

    private async void Logout_Click(object sender, RoutedEventArgs e)
    {
        if (_apiClient is null || _session is null)
        {
            ShowLogin("登录状态已结束，请重新登录。");
            return;
        }

        try
        {
            await _apiClient.LogoutAsync(_session.SessionToken);
            ShowLogin("已安全退出登录。");
        }
        catch (Exception ex) when (ex is ExpenseSplitApiException or HttpRequestException or TaskCanceledException)
        {
            WorkspaceStatusText.Text = $"退出失败：{GetErrorMessage(ex)}";
        }
    }

    private async void RefreshLedgers_Click(object sender, RoutedEventArgs e) => await LoadLedgersAsync();

    private async Task LoadLedgersAsync()
    {
        if (_apiClient is null || _session is null) return;

        try
        {
            var selectedId = _selectedLedgerId;
            var ledgers = await _apiClient.GetLedgersAsync(_session.SessionToken);
            _changingLedgerSelection = true;
            LedgersList.ItemsSource = ledgers;
            LedgersList.SelectedItem = ledgers.FirstOrDefault(x => x.Id == selectedId)
                ?? ledgers.FirstOrDefault();
            _changingLedgerSelection = false;
            WorkspaceStatusText.Text = ledgers.Count == 0 ? "创建一个账本以开始记录共同开销。" : $"已加载 {ledgers.Count} 个账本。";

            if (LedgersList.SelectedItem is LedgerSummaryResponse ledger)
            {
                await LoadLedgerWorkspaceAsync(ledger);
            }
            else
            {
                _selectedLedgerId = null;
                _selectedLedger = null;
                SelectedLedgerTitle.Text = "请选择一个账本";
                EntriesGrid.ItemsSource = null;
                MembersGrid.ItemsSource = null;
                ApprovalsGrid.ItemsSource = null;
                ParticipantsList.ItemsSource = null;
            }
        }
        catch (Exception ex) when (ex is ExpenseSplitApiException or HttpRequestException or TaskCanceledException)
        {
            _changingLedgerSelection = false;
            HandleWorkspaceError(ex);
        }
    }

    private async void LedgersList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_changingLedgerSelection || LedgersList.SelectedItem is not LedgerSummaryResponse ledger) return;
        await LoadLedgerWorkspaceAsync(ledger);
    }

    private async Task LoadLedgerWorkspaceAsync(LedgerSummaryResponse ledger)
    {
        if (_apiClient is null || _session is null) return;

        try
        {
            _selectedLedgerId = ledger.Id;
            _selectedLedger = ledger;
            SelectedLedgerTitle.Text = ledger.Name;
            WorkspaceStatusText.Text = "正在加载账本内容…";
            var members = await _apiClient.GetMembersAsync(_session.SessionToken, ledger.Id);
            var entries = await _apiClient.GetEntriesAsync(_session.SessionToken, ledger.Id);
            MembersGrid.ItemsSource = members.Select(x => new DesktopMember(
                x.MembershipId, x.Username,
                string.IsNullOrWhiteSpace(x.Remark) ? x.Username : x.Remark,
                x.Role, x.JoinedAtUtc)).ToArray();
            ParticipantsList.ItemsSource = members
                .Where(x => x.Role != "Viewer")
                .Select(x => new MemberOption(x.MembershipId, string.IsNullOrWhiteSpace(x.Remark) ? x.Username : x.Remark))
                .ToArray();
            ParticipantsList.SelectAll();
            EntriesGrid.ItemsSource = entries;
            EntryDetailText.Text = entries.Count == 0
                ? "该账本还没有账目。"
                : "选择一条账目查看付款人、分摊成员与备注。";
            var canManage = ledger.Role is "Owner" or "Admin";
            InviteMemberButton.IsEnabled = canManage;
            ChangeMemberRoleButton.IsEnabled = canManage;
            RemoveMemberButton.IsEnabled = canManage;
            LedgerLifecycleButton.IsEnabled = ledger.Role == "Owner";
            LedgerLifecycleButton.Content = ledger.Status == "PendingDeletion" ? "取消删除请求" : "申请删除账本";
            TransferOwnershipButton.IsEnabled = ledger.Role == "Owner";
            ApproveButton.IsEnabled = canManage;
            RejectButton.IsEnabled = canManage;
            CreateSettlementButton.IsEnabled = canManage;
            CreateEntryButton.IsEnabled = ledger.Role != "Viewer";
            WorkspaceStatusText.Text = $"{members.Count} 位成员 · {entries.Count} 条账目";
        }
        catch (Exception ex) when (ex is ExpenseSplitApiException or HttpRequestException or TaskCanceledException)
        {
            HandleWorkspaceError(ex);
        }
    }

    private async void CreateLedger_Click(object sender, RoutedEventArgs e)
    {
        if (_apiClient is null || _session is null) return;
        var name = LedgerNameBox.Text.Trim();
        if (name.Length == 0)
        {
            WorkspaceStatusText.Text = "请输入账本名称。";
            return;
        }

        try
        {
            var createdLedger = await _apiClient.CreateLedgerAsync(_session.SessionToken, name);
            _selectedLedgerId = createdLedger.Id;
            LedgerNameBox.Clear();
            await LoadLedgersAsync();
            WorkspaceStatusText.Text = $"账本“{name}”已创建。";
        }
        catch (Exception ex) when (ex is ExpenseSplitApiException or HttpRequestException or TaskCanceledException)
        {
            HandleWorkspaceError(ex);
        }
    }

    private async void RefreshEntries_Click(object sender, RoutedEventArgs e)
    {
        if (LedgersList.SelectedItem is LedgerSummaryResponse ledger)
        {
            await LoadLedgerWorkspaceAsync(ledger);
        }
    }

    private void EntriesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (EntriesGrid.SelectedItem is not ExpenseEntryResponse entry) return;
        var payers = string.Join("、", entry.Payments.Select(x => $"{x.DisplayName} {x.Amount:N2} 元"));
        var shares = entry.Shares.Count == 0
            ? "待审核后生成分摊快照"
            : string.Join("、", entry.Shares.Select(x => $"{x.DisplayName} {x.Amount:N2} 元"));
        EntryDetailText.Text = $"垫付：{payers}    分摊：{shares}    备注：{(string.IsNullOrWhiteSpace(entry.Remark) ? "无" : entry.Remark)}";
    }

    private async void CreateEntry_Click(object sender, RoutedEventArgs e)
    {
        if (_apiClient is null || _session is null || _selectedLedgerId is null)
        {
            WorkspaceStatusText.Text = "请先选择一个账本。";
            return;
        }

        if (string.IsNullOrWhiteSpace(PurposeBox.Text)
            || !decimal.TryParse(AmountBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var amount)
            || amount <= 0 || decimal.Round(amount, 2) != amount)
        {
            WorkspaceStatusText.Text = "请填写用途，并输入大于 0 且最多两位小数的金额。";
            return;
        }

        var participants = ParticipantsList.SelectedItems.Cast<MemberOption>().ToArray();
        if (participants.Length == 0)
        {
            WorkspaceStatusText.Text = "请至少选择一位分摊成员。";
            return;
        }

        if (OccurredDatePicker.SelectedDate is not DateTime date || CategoryBox.SelectedItem is not ComboBoxItem category)
        {
            WorkspaceStatusText.Text = "请选择发生日期和类别。";
            return;
        }

        var localOccurredAt = date.Date.Add(DateTime.Now.TimeOfDay);
        var occurredAtUtc = new DateTimeOffset(localOccurredAt, TimeZoneInfo.Local.GetUtcOffset(localOccurredAt)).ToUniversalTime();
        var request = new SaveExpenseEntryRequest
        {
            Purpose = PurposeBox.Text.Trim(),
            OccurredAtUtc = occurredAtUtc,
            Category = category.Content?.ToString() ?? "Other",
            Amount = amount,
            Remark = string.IsNullOrWhiteSpace(RemarkBox.Text) ? null : RemarkBox.Text.Trim(),
            SplitMethod = "Average",
            ParticipantMembershipIds = [.. participants.Select(x => x.MembershipId)],
            ManualShares = []
        };

        try
        {
            var created = await _apiClient.CreateEntryAsync(_session.SessionToken, _selectedLedgerId.Value, request);
            PurposeBox.Clear();
            AmountBox.Clear();
            RemarkBox.Clear();
            WorkspaceStatusText.Text = $"账目已提交，当前状态：{created.Status}。";
            if (LedgersList.SelectedItem is LedgerSummaryResponse ledger)
            {
                await LoadLedgerWorkspaceAsync(ledger);
            }
        }
        catch (Exception ex) when (ex is ExpenseSplitApiException or HttpRequestException or TaskCanceledException)
        {
            HandleWorkspaceError(ex);
        }
    }

    private async void WorkspaceTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, WorkspaceTabs) || _loadingWorkspaceTab
            || WorkspaceTabs.SelectedItem is not TabItem tab)
        {
            return;
        }

        _loadingWorkspaceTab = true;
        try
        {
            switch (tab.Header?.ToString())
            {
                case "审批":
                    await LoadApprovalsAsync();
                    break;
                case "结算":
                    await LoadSettlementAsync();
                    break;
                case "通知":
                    await LoadNotificationsAsync();
                    break;
                case "个人中心":
                    await LoadProfileAsync();
                    break;
            }
        }
        finally
        {
            _loadingWorkspaceTab = false;
        }
    }

    private async void RefreshApprovals_Click(object sender, RoutedEventArgs e) => await LoadApprovalsAsync();

    private async Task LoadApprovalsAsync()
    {
        if (_apiClient is null || _session is null || _selectedLedger is null) return;
        if (_selectedLedger.Role is not ("Owner" or "Admin"))
        {
            ApprovalsGrid.ItemsSource = null;
            WorkspaceStatusText.Text = "只有账本管理员和所有者可以查看待审批申请。";
            return;
        }

        try
        {
            ApprovalsGrid.ItemsSource = await _apiClient.GetApprovalsAsync(_session.SessionToken, _selectedLedger.Id);
            WorkspaceStatusText.Text = "待审批列表已刷新。";
        }
        catch (Exception ex) when (ex is ExpenseSplitApiException or HttpRequestException or TaskCanceledException)
        {
            HandleWorkspaceError(ex);
        }
    }

    private async void Approve_Click(object sender, RoutedEventArgs e) => await ReviewSelectedApprovalAsync(approve: true);

    private async void Reject_Click(object sender, RoutedEventArgs e) => await ReviewSelectedApprovalAsync(approve: false);

    private async Task ReviewSelectedApprovalAsync(bool approve)
    {
        if (_apiClient is null || _session is null || _selectedLedger is null
            || ApprovalsGrid.SelectedItem is not ExpenseApprovalResponse approval)
        {
            WorkspaceStatusText.Text = "请先选择一条待审批申请。";
            return;
        }

        var action = approve ? "批准" : "驳回";
        if (MessageBox.Show($"确定{action}“{approval.ProposedEntry?.Purpose ?? approval.RequestType}”吗？",
                $"确认{action}", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            await _apiClient.ReviewApprovalAsync(_session.SessionToken, _selectedLedger.Id, approval.Id, approve, null);
            await LoadApprovalsAsync();
            await LoadLedgerWorkspaceAsync(_selectedLedger);
            WorkspaceStatusText.Text = $"已{action}申请。";
        }
        catch (Exception ex) when (ex is ExpenseSplitApiException or HttpRequestException or TaskCanceledException)
        {
            HandleWorkspaceError(ex);
        }
    }

    private async void InviteMember_Click(object sender, RoutedEventArgs e)
    {
        if (_apiClient is null || _session is null || _selectedLedger is null) return;
        var username = InviteUsernameBox.Text.Trim();
        if (username.Length == 0)
        {
            WorkspaceStatusText.Text = "请输入要邀请的用户名。";
            return;
        }

        try
        {
            await _apiClient.InviteMemberAsync(_session.SessionToken, _selectedLedger.Id, username,
                ((ComboBoxItem)InviteRoleBox.SelectedItem).Content.ToString()!);
            InviteUsernameBox.Clear();
            await LoadLedgerWorkspaceAsync(_selectedLedger);
            WorkspaceStatusText.Text = $"已邀请 {username}。";
        }
        catch (Exception ex) when (ex is ExpenseSplitApiException or HttpRequestException or TaskCanceledException)
        {
            HandleWorkspaceError(ex);
        }
    }

    private async void ChangeMemberRole_Click(object sender, RoutedEventArgs e)
    {
        if (_apiClient is null || _session is null || _selectedLedger is null
            || MembersGrid.SelectedItem is not DesktopMember member)
        {
            WorkspaceStatusText.Text = "请先选择一位成员。";
            return;
        }

        if (((ComboBoxItem)ChangeRoleBox.SelectedItem).Content.ToString() is not { } role) return;
        if (MessageBox.Show($"确定将 {member.DisplayName} 的角色改为 {role} 吗？", "确认修改角色",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

        try
        {
            await _apiClient.ChangeMemberRoleAsync(_session.SessionToken, _selectedLedger.Id, member.MembershipId, role);
            await LoadLedgerWorkspaceAsync(_selectedLedger);
            WorkspaceStatusText.Text = "成员角色已更新。";
        }
        catch (Exception ex) when (ex is ExpenseSplitApiException or HttpRequestException or TaskCanceledException)
        {
            HandleWorkspaceError(ex);
        }
    }

    private async void RemoveMember_Click(object sender, RoutedEventArgs e)
    {
        if (_apiClient is null || _session is null || _selectedLedger is null
            || MembersGrid.SelectedItem is not DesktopMember member)
        {
            WorkspaceStatusText.Text = "请先选择一位成员。";
            return;
        }

        if (MessageBox.Show($"确定从账本移除 {member.DisplayName} 吗？历史账目和未结算份额会保留。",
                "确认移除成员", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

        try
        {
            await _apiClient.RemoveMemberAsync(_session.SessionToken, _selectedLedger.Id, member.MembershipId);
            await LoadLedgerWorkspaceAsync(_selectedLedger);
            WorkspaceStatusText.Text = "成员已移除。";
        }
        catch (Exception ex) when (ex is ExpenseSplitApiException or HttpRequestException or TaskCanceledException)
        {
            HandleWorkspaceError(ex);
        }
    }

    private async void RefreshSettlement_Click(object sender, RoutedEventArgs e) => await LoadSettlementAsync();

    private async void PreviewSettlement_Click(object sender, RoutedEventArgs e) => await LoadSettlementAsync();

    private async Task LoadSettlementAsync()
    {
        if (_apiClient is null || _session is null) return;
        try
        {
            var dashboard = await _apiClient.GetSettlementDashboardAsync(_session.SessionToken);
            SettlementSummaryText.Text = $"所有账本待结算：{dashboard.TotalPendingEntryCount} 笔 · {dashboard.TotalPendingAmount:N2} 元";
            if (_selectedLedger is null) return;

            var ledgerSummary = dashboard.Ledgers.FirstOrDefault(x => x.LedgerId == _selectedLedger.Id);
            SettlementSummaryText.Text += ledgerSummary is null
                ? "\n当前账本没有待结算账目。"
                : $"\n{ledgerSummary.LedgerName}：{ledgerSummary.PendingEntryCount} 笔 · {ledgerSummary.PendingAmount:N2} 元";
            _loadingSettlementReports = true;
            try
            {
                SettlementReportsGrid.ItemsSource = await _apiClient.GetSettlementReportsAsync(_session.SessionToken, _selectedLedger.Id);
            }
            finally
            {
                _loadingSettlementReports = false;
            }
            try
            {
                var preview = await _apiClient.GetSettlementPreviewAsync(_session.SessionToken, _selectedLedger.Id);
                SettlementPreviewText.Text = FormatSettlementPreview(preview);
                CreateSettlementButton.IsEnabled = preview.CanSettle;
            }
            catch (ExpenseSplitApiException ex) when (ex.ErrorCode == "no_unsettled_entries")
            {
                SettlementPreviewText.Text = "当前账本没有可结算的账目。\n可以在右侧查看历史结算报告。";
                CreateSettlementButton.IsEnabled = false;
            }
        }
        catch (Exception ex) when (ex is ExpenseSplitApiException or HttpRequestException or TaskCanceledException)
        {
            HandleWorkspaceError(ex);
        }
    }

    private static string FormatSettlementPreview(SettlementPreviewResponse preview)
    {
        var lines = preview.Lines.Select(x => $"{x.DisplayName}：分摊 {x.ShareTotal:N2} 元，净额 {x.NetAmount:N2} 元");
        var transfers = preview.Transfers.Count == 0
            ? "无须线下转账建议。"
            : string.Join(Environment.NewLine, preview.Transfers.Select(x => $"{x.DebtorName} → {x.CreditorName}：{x.Amount:N2} 元"));
        var entries = preview.Entries.Count == 0
            ? "无待结算账目。"
            : string.Join(Environment.NewLine, preview.Entries.Select(x => $"• {x.Purpose} · {x.Amount:N2} 元"));
        return $"预览 · {preview.EntryCount} 笔 · 合计 {preview.TotalAmount:N2} 元\n\n成员净额\n{string.Join(Environment.NewLine, lines)}\n\n建议线下转账\n{transfers}\n\n纳入账目\n{entries}";
    }

    private async void CreateSettlement_Click(object sender, RoutedEventArgs e)
    {
        if (_apiClient is null || _session is null || _selectedLedger is null) return;
        if (_selectedLedger.Role is not ("Owner" or "Admin"))
        {
            WorkspaceStatusText.Text = "只有账本管理员和所有者可以生成结算报告。";
            return;
        }
        if (MessageBox.Show("将生成结算报告并把当前所有符合条件的账目标记为已结清。建议付款路径仅供线下协商，不会执行转账。继续吗？",
                "确认结算", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

        try
        {
            var report = await _apiClient.CreateSettlementAsync(_session.SessionToken, _selectedLedger.Id);
            SettlementPreviewText.Text = FormatSettlementPreview(new SettlementPreviewResponse(
                report.LedgerId, report.LedgerName, _selectedLedger.Role, true, report.EntryCount, report.TotalAmount,
                report.Lines, report.Transfers, report.Entries));
            await LoadSettlementAsync();
            await LoadLedgerWorkspaceAsync(_selectedLedger);
            WorkspaceStatusText.Text = $"结算报告已生成：{report.GeneratedAtUtc.ToLocalTime():yyyy-MM-dd HH:mm}";
        }
        catch (Exception ex) when (ex is ExpenseSplitApiException or HttpRequestException or TaskCanceledException)
        {
            HandleWorkspaceError(ex);
        }
    }

    private async void SettlementReportsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!ReferenceEquals(sender, SettlementReportsGrid) || _loadingSettlementReports
            || _apiClient is null || _session is null || _selectedLedger is null
            || SettlementReportsGrid.SelectedItem is not SettlementReportSummaryResponse summary)
        {
            return;
        }

        try
        {
            var report = await _apiClient.GetSettlementReportAsync(_session.SessionToken, _selectedLedger.Id, summary.Id);
            SettlementPreviewText.Text = $"历史报告 · {report.GeneratedAtUtc.ToLocalTime():yyyy-MM-dd HH:mm} · {report.EntryCount} 笔 · {report.TotalAmount:N2} 元\n\n" +
                FormatSettlementPreview(new SettlementPreviewResponse(report.LedgerId, report.LedgerName,
                    _selectedLedger.Role, false, report.EntryCount, report.TotalAmount, report.Lines, report.Transfers, report.Entries));
        }
        catch (Exception ex) when (ex is ExpenseSplitApiException or HttpRequestException or TaskCanceledException)
        {
            HandleWorkspaceError(ex);
        }
    }

    private async void RefreshNotifications_Click(object sender, RoutedEventArgs e) => await LoadNotificationsAsync();

    private async Task LoadNotificationsAsync()
    {
        if (_apiClient is null || _session is null) return;
        try
        {
            var notifications = await _apiClient.GetNotificationsAsync(_session.SessionToken);
            NotificationsGrid.ItemsSource = notifications;
            WorkspaceStatusText.Text = $"已加载 {notifications.Count} 条通知。服务端当前未提供标记已读操作。";
        }
        catch (Exception ex) when (ex is ExpenseSplitApiException or HttpRequestException or TaskCanceledException)
        {
            HandleWorkspaceError(ex);
        }
    }

    private async void RefreshProfile_Click(object sender, RoutedEventArgs e) => await LoadProfileAsync();

    private async Task LoadProfileAsync()
    {
        if (_apiClient is null || _session is null) return;
        try
        {
            var profile = await _apiClient.GetProfileAsync(_session.SessionToken);
            ProfileText.Text = $"用户名：{profile.Username}\n账号状态：{profile.Status}\n认证方式：{profile.AuthType}\n注册时间：{profile.CreatedAtUtc.ToLocalTime():yyyy-MM-dd HH:mm}\n最近登录：{(profile.LastLoginAtUtc is null ? "尚无记录" : profile.LastLoginAtUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm"))}\n当前会话到期：{profile.SessionExpiresAtUtc.ToLocalTime():yyyy-MM-dd HH:mm}";
            var preflight = await _apiClient.GetAccountClosurePreflightAsync(_session.SessionToken);
            AccountClosureStatusText.Text = preflight.CanClose
                ? "当前满足注销条件。注销会终止所有会话，请确认这是你要执行的操作。"
                : "当前不能注销：\n" + string.Join("\n", preflight.Blockers.Select(x => $"• {x.Message}"));
        }
        catch (Exception ex) when (ex is ExpenseSplitApiException or HttpRequestException or TaskCanceledException)
        {
            HandleWorkspaceError(ex);
        }
    }

    private async void ChangePassword_Click(object sender, RoutedEventArgs e)
    {
        if (_apiClient is null || _session is null) return;
        if (string.IsNullOrEmpty(CurrentPasswordBox.Password) || NewPasswordBox.Password.Length < 8)
        {
            WorkspaceStatusText.Text = "请输入当前密码；新密码至少需要 8 个字符。";
            return;
        }
        if (MessageBox.Show("修改密码后请使用新密码重新登录。继续吗？", "确认修改密码",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

        try
        {
            await _apiClient.ChangePasswordAsync(_session.SessionToken, CurrentPasswordBox.Password, NewPasswordBox.Password);
            CurrentPasswordBox.Clear();
            NewPasswordBox.Clear();
            ShowLogin("密码已修改，请使用新密码重新登录。");
        }
        catch (Exception ex) when (ex is ExpenseSplitApiException or HttpRequestException or TaskCanceledException)
        {
            HandleWorkspaceError(ex);
        }
    }

    private async void LedgerLifecycle_Click(object sender, RoutedEventArgs e)
    {
        if (_apiClient is null || _session is null || _selectedLedger is null) return;
        if (_selectedLedger.Role != "Owner")
        {
            LedgerActionStatus.Text = "只有账本所有者可以执行此操作。";
            return;
        }

        var isPendingDeletion = _selectedLedger.Status == "PendingDeletion";
        var prompt = isPendingDeletion
            ? $"确定取消“{_selectedLedger.Name}”的删除申请并恢复账本吗？"
            : $"确定申请删除“{_selectedLedger.Name}”吗？账本会进入 7 天冷静期，期间可以取消。";
        if (MessageBox.Show(prompt, isPendingDeletion ? "取消删除" : "申请删除账本",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

        try
        {
            var updated = isPendingDeletion
                ? await _apiClient.CancelLedgerDeletionAsync(_session.SessionToken, _selectedLedger.Id)
                : await _apiClient.RequestLedgerDeletionAsync(_session.SessionToken, _selectedLedger);
            _selectedLedgerId = updated.Id;
            await LoadLedgersAsync();
            LedgerActionStatus.Text = isPendingDeletion ? "已取消账本删除申请。" : "已提交删除申请，账本进入 7 天冷静期。";
        }
        catch (Exception ex) when (ex is ExpenseSplitApiException or HttpRequestException or TaskCanceledException)
        {
            LedgerActionStatus.Text = GetErrorMessage(ex);
            HandleWorkspaceError(ex);
        }
    }

    private async void TransferOwnership_Click(object sender, RoutedEventArgs e)
    {
        if (_apiClient is null || _session is null || _selectedLedger is null
            || MembersGrid.SelectedItem is not DesktopMember member)
        {
            LedgerActionStatus.Text = "请先在“成员”页选择一位新所有者。";
            return;
        }
        if (_selectedLedger.Role != "Owner")
        {
            LedgerActionStatus.Text = "只有当前所有者可以移交所有权。";
            return;
        }
        if (MessageBox.Show($"将“{_selectedLedger.Name}”的所有权移交给 {member.DisplayName}？你将降为管理员。",
                "确认移交所有权", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

        try
        {
            await _apiClient.TransferOwnershipAsync(_session.SessionToken, _selectedLedger.Id, member.MembershipId);
            await LoadLedgersAsync();
            LedgerActionStatus.Text = $"已将所有权移交给 {member.DisplayName}。";
        }
        catch (Exception ex) when (ex is ExpenseSplitApiException or HttpRequestException or TaskCanceledException)
        {
            LedgerActionStatus.Text = GetErrorMessage(ex);
            HandleWorkspaceError(ex);
        }
    }

    private async void CheckAccountClosure_Click(object sender, RoutedEventArgs e)
    {
        if (_apiClient is null || _session is null) return;
        try
        {
            var preflight = await _apiClient.GetAccountClosurePreflightAsync(_session.SessionToken);
            AccountClosureStatusText.Text = preflight.CanClose
                ? "当前满足注销条件。注销会终止所有登录会话。"
                : "当前不能注销：\n" + string.Join("\n", preflight.Blockers.Select(x => $"• {x.Message}"));
        }
        catch (Exception ex) when (ex is ExpenseSplitApiException or HttpRequestException or TaskCanceledException)
        {
            AccountClosureStatusText.Text = GetErrorMessage(ex);
            HandleWorkspaceError(ex);
        }
    }

    private async void CloseAccount_Click(object sender, RoutedEventArgs e)
    {
        if (_apiClient is null || _session is null) return;
        if (string.IsNullOrWhiteSpace(CloseAccountPasswordBox.Password)
            || CloseAccountConfirmationBox.Text.Trim() != "注销账号")
        {
            AccountClosureStatusText.Text = "请输入当前密码，并准确输入“注销账号”确认。";
            return;
        }

        try
        {
            var preflight = await _apiClient.GetAccountClosurePreflightAsync(_session.SessionToken);
            if (!preflight.CanClose)
            {
                AccountClosureStatusText.Text = "当前不能注销：\n" + string.Join("\n", preflight.Blockers.Select(x => $"• {x.Message}"));
                return;
            }
            if (MessageBox.Show("账号注销后将无法继续使用，所有登录会话会被终止。确认永久注销？",
                    "永久注销账号", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

            await _apiClient.CloseAccountAsync(_session.SessionToken, CloseAccountPasswordBox.Password, CloseAccountConfirmationBox.Text.Trim());
            ShowLogin("账号已注销。");
        }
        catch (Exception ex) when (ex is ExpenseSplitApiException or HttpRequestException or TaskCanceledException)
        {
            AccountClosureStatusText.Text = GetErrorMessage(ex);
            HandleWorkspaceError(ex);
        }
    }

    private void HandleWorkspaceError(Exception exception)
    {
        if (exception is ExpenseSplitApiException { StatusCode: 401 })
        {
            ShowLogin("登录会话已过期，请重新登录。");
            return;
        }

        WorkspaceStatusText.Text = GetErrorMessage(exception);
    }

    private static string GetErrorMessage(Exception exception) => exception switch
    {
        ExpenseSplitApiException apiException => apiException.Message,
        System.Net.Http.HttpRequestException => "无法连接 API。请检查 API 是否启动、地址是否正确，以及 HTTPS 开发证书是否受信任。",
        TaskCanceledException => "API 请求超时，请稍后重试。",
        _ => "发生了未预期的错误。"
    };

    private void ShowLogin(string message)
    {
        _selectedLedger = null;
        _apiClient?.Dispose();
        _apiClient = null;
        _session = null;
        _selectedLedgerId = null;
        WorkspaceView.Visibility = Visibility.Collapsed;
        LoginView.Visibility = Visibility.Visible;
        LoginStatusText.Text = message;
        LedgersList.ItemsSource = null;
        EntriesGrid.ItemsSource = null;
        MembersGrid.ItemsSource = null;
        ApprovalsGrid.ItemsSource = null;
        NotificationsGrid.ItemsSource = null;
        SettlementReportsGrid.ItemsSource = null;
        SettlementPreviewText.Clear();
        ProfileText.Text = string.Empty;
        AccountClosureStatusText.Text = string.Empty;
        LedgerActionStatus.Text = string.Empty;
        ParticipantsList.ItemsSource = null;
        PasswordBox.Clear();
        CurrentPasswordBox.Clear();
        NewPasswordBox.Clear();
        CloseAccountPasswordBox.Clear();
        CloseAccountConfirmationBox.Clear();
    }
}
