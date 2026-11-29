# 在线多人记账系统（lab3）

多人共享账本系统，采用 .NET 10、ASP.NET Core API、Blazor Server、Entity Framework Core 和 MySQL。主要功能覆盖账号认证、账本及成员管理、账目审批、分摊、结算、通知和审计。项目结构和数据库说明见 [`docs/README.md`](docs/README.md)。

## 当前状态与课程 Demo 评估

**适合作为课程项目的功能型 Demo，但不是开箱即用的完整桌面应用。** Web 界面、API、业务服务和 MySQL 持久化已接通；桌面端已有 WPF 最小可用版本。本机验证中，整个解决方案构建成功，测试项目 85 个测试全部通过。运行演示仍需先准备 MySQL 数据库、应用连接串并应用迁移。

桌面端目前支持 HTTPS 登录/注册、账本与成员管理、账目列表/详情和新增账目（平均分摊）、审批、结算预览与报告、通知列表、个人资料、修改密码、账号注销、所有权移交以及账本删除申请/撤销；会话令牌仅保存在进程内。通知标记已读和审计查看尚未接入桌面 UI（当前 API 未提供对应操作/查询端点）。课程演示建议仍以功能更完整的 **Web + API** 为主。项目测试通过说明当前测试覆盖行为可运行，不等于所有需求都已由端到端验收。

## 环境要求

- Windows 10/11（下方命令使用 PowerShell；桌面 WPF 项目仅支持 Windows）
- .NET 10 SDK
- MySQL 8.0 或更高版本
- 用 HTTPS 本地运行时，需信任 ASP.NET Core 开发证书

## 准备数据库

1. 在仓库根目录复制 `.env.example` 为 `.env`，为应用账号和迁移账号填写本机 MySQL 凭据：

   ```powershell
   Copy-Item .env.example .env
   ```

2. 按照 [`docs/database/database-setup.md`](docs/database/database-setup.md) 创建 `expense_split` 数据库和账号，并应用 EF Core 迁移。不要把真实密码提交到 Git；`.env` 已被 Git 忽略。
3. API 从 `EXPENSE_SPLIT_APP_MYSQL`（`.env`）读取运行时连接串；迁移使用 `EXPENSE_SPLIT_MIGRATION_MYSQL`。确保两项指向同一个本地演示数据库。

## 构建与测试

在仓库根目录打开 PowerShell：

```powershell
cd lab3

dotnet restore ExpenseSplit.slnx
dotnet build ExpenseSplit.slnx --configuration Release
dotnet test tests\ExpenseSplit.Tests\ExpenseSplit.Tests.csproj --configuration Release
```

构建会生成可执行入口及其依赖项，默认输出在各项目的 `bin\Release` 目录。例如 Web 和 API 的应用入口为：

```text
src\ExpenseSplit.Web\bin\Release\net10.0\ExpenseSplit.Web.exe
src\ExpenseSplit.Api\bin\Release\net10.0\ExpenseSplit.Api.exe
```

请保留可执行文件旁的配置文件和其他发布文件，不要只复制 `.exe`。上述程序需连接 API、数据库或 HTTPS 服务，直接构建出 `.exe` 不代表可独立离线运行。

### 发布 Windows x64 可执行程序

若目标演示机没有安装 .NET 运行时，可在联网且已安装 .NET 10 SDK 的 Windows 机器上分别发布 API、Web 和 Desktop。自包含发布会把 .NET 运行时一并打包；API 与 Web 是独立进程，Desktop 是调用 API 的 Windows 客户端，启动 API 后才能进行业务操作：

```powershell
dotnet publish src\ExpenseSplit.Api\ExpenseSplit.Api.csproj `
  --configuration Release --runtime win-x64 --self-contained true `
  -p:PublishSingleFile=true --output artifacts\api

dotnet publish src\ExpenseSplit.Web\ExpenseSplit.Web.csproj `
  --configuration Release --runtime win-x64 --self-contained true `
  -p:PublishSingleFile=true --output artifacts\web

dotnet publish src\ExpenseSplit.Desktop\ExpenseSplit.Desktop.csproj `
  --configuration Release --runtime win-x64 --self-contained true `
  -p:PublishSingleFile=true --output artifacts\desktop
```

发布文件分别位于 `artifacts\api`、`artifacts\web` 和 `artifacts\desktop`。桌面程序入口是 `artifacts\desktop\ExpenseSplit.Desktop.exe`。运行发布版本前仍须配置 MySQL 连接串、HTTPS 监听地址和有效证书，并为 Web 配置指向 API 的 HTTPS `ApiBaseUrl`；部署配置不要使用 `.env` 中的演示凭据。
Release 的 `bin\Release` 是构建输出，不是 Web 部署目录：直接运行其中的 Web `.exe` 可能找不到 Web 静态资源，造成页面缺少样式或脚本。应运行 `dotnet publish` 生成的发布目录，其中包含 `wwwroot` 和静态资源清单。直接运行 `.exe` 时默认使用 Production 环境，`appsettings.Development.json` 和 `launchSettings.json` 不会自动应用；API 必须显式设置 `ASPNETCORE_URLS` 为 HTTPS `7198`，Web 则配置指向该 API 的 HTTPS `ApiBaseUrl`。

本机首次运行前，若尚未信任开发 HTTPS 证书，请在 PowerShell 执行 `dotnet dev-certs https --trust`。下面两个进程要分别在独立 PowerShell 窗口启动。先启动 API（从 `lab3` 根目录执行；连接串需已在环境变量或仓库根目录 `.env` 中配置）：

```powershell
$env:ASPNETCORE_URLS = "https://localhost:7198;http://localhost:5194"
Push-Location .\artifacts\api
& ".\ExpenseSplit.Api.exe"
Pop-Location
```

看到 API 显示监听 `https://localhost:7198` 后，再在另一个窗口启动 Web：

```powershell
dotnet publish src\ExpenseSplit.Web\ExpenseSplit.Web.csproj `
  --configuration Release --output artifacts\web

$env:ApiBaseUrl = "https://localhost:7198"
$env:ASPNETCORE_URLS = "https://localhost:7261;http://localhost:5100"
Push-Location .\artifacts\web
& ".\ExpenseSplit.Web.exe"
Pop-Location
```

从发布目录启动可确保 Web 找到随发布内容提供的静态资源；显式设置 `ASPNETCORE_URLS` 可避免 API 和 Web 都默认监听 `http://localhost:5000`。若端口已被占用，请改为可用端口：API 的 HTTPS 端口还必须与 Web 的 `ApiBaseUrl` 一致。生产部署应为 HTTPS 配置有效证书，不能依赖本机开发证书。若只是本机课程演示，建议使用下面的开发启动命令，项目已提供 HTTPS 启动配置。

## 启动 Web Demo

先确保数据库已建好并应用迁移，然后在仓库根目录运行：

1. 信任本机开发证书（首次使用时执行）：

   ```powershell
   dotnet dev-certs https --trust
   ```

2. 在第一个 PowerShell 窗口启动 API：

   ```powershell
   cd lab3
   dotnet run --project src\ExpenseSplit.Api\ExpenseSplit.Api.csproj --launch-profile https
   ```

   API 使用 `https://localhost:7198`；开发环境的 OpenAPI 文档位于 `https://localhost:7198/openapi/v1.json`。

3. 在第二个 PowerShell 窗口启动 Web：

   ```powershell
   cd lab3
   dotnet run --project src\ExpenseSplit.Web\ExpenseSplit.Web.csproj --launch-profile https
   ```

4. 打开 `https://localhost:7261`，在登录页注册演示账号并按界面操作。Web 的开发配置已将 API 地址设为 `https://localhost:7198`。演示数据会写入配置的 MySQL 数据库；请勿使用生产数据或生产凭据。

## 单独构建桌面项目

```powershell
cd lab3
dotnet build src\ExpenseSplit.Desktop\ExpenseSplit.Desktop.csproj --configuration Release
```

该命令可以构建 WPF 桌面客户端。运行前先按上文准备 MySQL 并启动 API；程序默认连接 `https://localhost:7198/`。当前桌面版本功能范围及尚未接入的操作见 [`桌面 UI 设计说明`](docs/ui/desktop/桌面UI设计说明.md)。
