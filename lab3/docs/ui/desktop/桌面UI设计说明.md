# 桌面端 UI 原型说明

- 原型目录：`桌面原型/`
- 截图目录：`桌面版/`
- 画布尺寸：1440 × 900
- 设计目标：Windows 桌面应用，后续可使用 Blazor Hybrid、Blazor Web App 或 .NET MAUI 实现
- 导航图标：`桌面原型/icons/` 中的 5 个 SVG

## 1. 一级导航

底部导航固定为五项，从左到右：

| 顺序 | 导航 | 路由建议 | 主要职责 |
| ---: | --- | --- | --- |
| 1 | 首页 | `/home` | 跨账本概览、待办和最近动态 |
| 2 | 账本 | `/ledgers/{ledgerId}` | 账目、成员、设置、审批和审计 |
| 3 | 结算 | `/settlements/{ledgerId}` | 净额匹配、建议支付路径和结算历史 |
| 4 | 通知 | `/notifications` | 应用内通知与已读状态 |
| 5 | 个人中心 | `/profile` | 账号、角色、设备和安全设置 |

审批、新增账目、成员管理和审计日志都属于账本的子页面，不单独占用一级导航。

## 2. 页面清单

| 文件 | 页面 | 说明 |
| --- | --- | --- |
| `01-登录认证.png` | 登录认证 | 用户名密码登录、注册和账号帮助 |
| `02-首页.png` | 首页 | 跨账本汇总、待处理事项和最近账本 |
| `03-账本.png` | 账本 | 账目列表、筛选、导出和账本内标签页 |
| `04-新增账目.png` | 新增账目 | 多付款人、分摊成员、分摊策略和份额预览 |
| `05-审批中心.png` | 审批中心 | 待审核列表和申请详情 |
| `06-结算中心.png` | 结算中心 | 成员净额、建议支付路径和结算历史 |
| `07-通知中心.png` | 通知中心 | 通知列表和通知详情 |
| `08-个人中心.png` | 个人中心 | 用户资料、账本角色、偏好和安全 |
| `09-审计日志.png` | 审计日志 | 账本内操作留痕和筛选 |

## 3. 组件与行为

| 组件 | 输入 | 输出/事件 | 主要状态 |
| --- | --- | --- | --- |
| `AppShell` | 当前用户、当前路由 | 导航、退出登录 | 已登录、会话过期 |
| `BottomNav` | 当前 Tab、未读数 | `TabSelected` | 五个一级项、通知红点 |
| `HomeDashboard` | 用户账本汇总 | 打开账本、打开待办 | Loading、Empty、Error |
| `LedgerTabs` | `ledgerId` | `TabSelected` | 账目、成员、设置、审计 |
| `EntryTable` | 筛选条件、分页 | 打开详情、编辑、导出 | Loading、Empty、Forbidden |
| `ExpenseEditor` | 账本、成员、当前用户 | `Submitted`、`SavedDraft` | 校验、提交中、错误 |
| `ApprovalWorkspace` | 待审核申请 | `Approved`、`Rejected` | 待审核、处理中、冲突 |
| `SettlementPanel` | 未结算汇总 | `SettlementConfirmed` | 可结算、空、并发冲突 |
| `NotificationCenter` | 当前用户通知 | `MarkRead` | 未读、已读、空 |
| `ProfilePage` | 当前账号 | 更新资料、安全管理 | 正常、会话失效 |

### 3.1 导航行为

- 登录页不显示底部导航。
- 一级导航仅切换根页面，不重复堆叠相同页面。
- 进入账本子页面时，“账本”保持选中。
- 进入结算详情时，“结算”保持选中。
- 通知未读数来自后端查询，不存为页面局部常量。
- 用户无目标账本权限时，不显示该账本，也不允许通过 ID 直接访问。
- `/ledgers` 中的账本卡片进入 `/ledgers/{ledgerId}` 账本工作区。

### 3.2 成员管理行为

- 成员列表展示账本内备注名（备注为空时显示用户名）、角色和加入时间。
- 所有者和管理员可按用户名子串搜索活跃账号；搜索至少输入 2 个字符，最多显示 20 个尚未加入当前账本的结果。
- 邀请成功后用户立即加入所选角色，并收到站内通知；管理员只能邀请普通成员或只读访客，所有者可邀请管理员及以下角色。
- 只有所有者可调整其他成员角色或移交所有权；移交确认后目标成为所有者，原所有者降为管理员。
- 所有者和管理员仅可移除严格低于自己权限等级的成员，且不能移除自己；移除前二次确认，历史账目和未结算份额保留。
- 成员权限由服务端验证，界面隐藏不可用操作仅用于改善交互体验。

### 3.3 账目行为

- 账本工作区默认打开“账目”页；账目列表支持按状态和预设类别筛选，筛选变化后重新请求当前账本数据，当前最多返回 500 条。
- 新增账目和审批队列均通过账本上下文打开；账目详情显示垫付、分摊、审批记录和修改历史。
- 普通成员新增或修改账目后进入待审核；管理员和所有者的新增、修改直接生效。管理员及所有者可批准或驳回成员申请，申请人不能审批自己的申请。
- 只有待审申请的提交者可撤回；撤回新增申请后账目标记为已撤销，撤回修改申请不改变原账目。
- 新增时垫付人固定为当前用户；平均分摊和手工分摊均展示份额预览，手工分摊模式需要展示每个已选成员的可编辑金额。
- 已结清账目不显示修改操作；导出、免审规则管理和审计日志尚未接入当前工作区。

### 3.4 结算行为

- `/settlements` 展示用户可访问账本的待结算笔数、金额及角色；选择账本后进入 `/settlements/{ledgerId}` 查看结算预览和历史报告。
- 结算页不重新选择成员和分摊策略，只展示生效且未结清账目的付款、分摊快照、成员净额及建议付款路径。
- 建议付款路径仅供线下协商，不提供付款或核销状态；结算预览仅管理员及所有者可确认生成。
- 确认前二次确认；成功后显示报告、纳入账目、成员净额和建议付款路径，历史报告可查看详情。
- 结算使用幂等键防止重复提交，并由服务端账本写锁和事务保证报告生成、快照保存及账目结清一致；不完整或金额不一致的快照拒绝结算。

### 3.5 个人中心行为

- 显示账号基本信息。
- 显示用户在不同账本中的角色。
- 显示当前登录设备、退出登录和会话管理入口。
- 用户认证信息不进入普通页面状态，只由认证服务维护。

## 4. 导航 SVG 使用

5 个 SVG 的描边已统一为主题色 `#235C52`。

当前原型使用背景图方式：

```css
.nav-asset {
  width: 22px;
  height: 22px;
  background: var(--icon) center / contain no-repeat;
}

.nav-home { --icon: url("icons/Home.svg"); }
.nav-ledger { --icon: url("icons/Ledger.svg"); }
.nav-settlement { --icon: url("icons/Settlement.svg"); }
.nav-notification { --icon: url("icons/Notification.svg"); }
.nav-user { --icon: url("icons/User.svg"); }
```

未选中时通过透明度弱化：

```css
.nav-item:not(.active) .nav-asset {
  opacity: 0.46;
}
```

不直接使用 Mask，是为了避免本地文件协议和部分运行环境对 SVG Mask 的兼容差异。

## 5. 与 C# 前端代码的对应

### 5.1 Blazor

建议将 Figma/HTML 组件一一映射为 Razor 组件：

```razor
<BottomNav ActiveTab="ActiveTab"
           UnreadCount="UnreadCount"
           OnTabSelected="NavigateToTab" />
```

```csharp
public enum AppTab
{
    Home,
    Ledger,
    Settlement,
    Notifications,
    Profile
}
```

页面状态由 ViewModel 或页面服务提供，不把业务逻辑写进纯展示组件。

```csharp
public sealed record HomeDashboardViewModel(
    int LedgerCount,
    decimal MonthlyExpense,
    int PendingTaskCount,
    IReadOnlyList<LedgerSummary> RecentLedgers);
```

### 5.2 组件参数与事件

- 组件输入通过 `[Parameter]` 定义。
- 组件输出通过 `EventCallback<T>` 定义。
- 权限、业务校验和数据请求由应用服务完成。
- 纯展示组件不直接查询数据库或拼接 URL。

### 5.3 工具建议

- 设计：Figma
- 桌面 IDE：Visual Studio 2026 Community
- Web/桌面前端：Blazor
- 移动端：.NET MAUI
- 后端：ASP.NET Core Web API
- 数据访问：Entity Framework Core
- 数据库：MySQL 8.0
- 组件测试：bUnit
- 端到端测试：Playwright
- API 客户端：NSwag/OpenAPI 生成

## 6. Figma CSS 导出说明

Figma 的整页 CSS 导出不适合直接用于生产代码，原因是：

- Auto Layout 容易导出为绝对定位。
- 嵌套组件会产生大量重复 class。
- Mask、Effect、Constraints 等属性容易产生不兼容代码。
- 完整页面的视觉层级不等于最终组件层级。

推荐只从 Figma 提取：

- 颜色变量
- 字号和行高
- 间距
- 尺寸
- SVG/PNG 资源

HTML/CSS、Blazor 组件或 XAML 布局应在代码工程中重新组织。

## 7. 当前版本

账本列表、成员管理工作区、账目列表与详情、新增账目、审批、通知列表、结算中心及跨账本首页工作台已接入 Blazor 页面与 API。成员邀请、角色变化、成员移除、所有权移交和结算报告通知会保存在通知中心；通知列表最多加载最近 100 条。结算支持预览、幂等生成报告、历史报告及详情查看；首页以账本、结算和通知三组卡片提供摘要，不包含个人中心卡片。成员搜索采用服务端惰性枚举，管理动作和结算权限由服务端重新校验。审计界面、成员主动退出和账本删除仍按后续阶段接入。

当前桌面版原型位于：

```text
UI界面/
├── 桌面原型/
│   ├── index.html
│   ├── styles.css
│   └── icons/
└── 桌面版/
    ├── 00-桌面UI总览.png
    ├── 01-登录认证.png
    ├── ...
    └── 09-审计日志.png
```

`桌面版/` 目录仅保存 PNG；`桌面原型/` 保存可编辑源文件。
