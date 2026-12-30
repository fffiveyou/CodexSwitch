# CodexSwitch 编程助手指南

本指南适用于整个仓库。CodexSwitch 是 Windows 上的非官方 C# WinForms 工具，用于切换 Codex 登录方式和估算本机 API 花费。

## 先定位当前版本

- 从仓库根目录执行 `git status -sb` 和 `git ls-files`，保留用户未提交的改动。先读 [README.md](README.md) 了解实际操作流程。
- **正式源码在 `Preview/`**。三个源文件共同定义 `partial class Switcher`。本机若有根目录同名源码、旧 EXE 或 `Fluent/`，不要把它们当作构建输入。
- `Preview/Switcher.cs` 负责入口、登录文件、凭据备份、等待退出、切换和自动启动。
- `Preview/Budget.cs` 负责用量统计、阈值、托盘、提醒、进程暂停与恢复。预算表单和自测入口也在这里。
- `Preview/Display.cs` 负责控件绘制、布局和缩放。构建还需要 `Preview/app.manifest` 与根目录的 `Switch.ico`。

## 操作边界

- 开发和测试默认使用模拟数据。未经明确授权，不切换真实登录、不修改真实预算、不停止或挂起用户进程、不发起付费请求、不替换桌面程序。
- 不输出或提交真实密钥、令牌、登录文件、用户路径、会话日志、预算数据或未脱敏截图。排错时优先使用模拟样例和不含敏感内容的错误类型。
- 活动登录文件 `auth.json` 在 API 模式下含明文密钥。工具用 Windows DPAPI 当前用户范围加密本地的 `chat.bin` 和 `key.bin`。`budget.json` 含未加密的预算和日志路径。三者都不应进入仓库。
- 不绕过受管登录策略和自定义服务检查。保留切换前的备份及解密校验、并发变更检查和原子替换。等待退出期间允许再次点击取消。

## 修改时检查

- **预算**：每次估算为 `((输入量 − 缓存输入量) × 输入单价 + 缓存输入量 × 缓存单价 + 输出量 × 输出单价) / 1,000,000`。按美元计，使用 decimal。保留日志去重、断点续读及订阅期间不累计的行为。
- **暂停与恢复**：三项阈值分别为累计支出上限、剩余金额下限和剩余比例下限。0 关闭单项，等于阈值即触发。检查监控异常、部分进程暂停失败、用户关闭保护以及退出时的恢复路径。不得承诺真实余额同步或绝对停止扣费。
- **界面**：沿用中文、深色布局和可见焦点。纯界面任务保持事件绑定、数值精度、范围和输入顺序不变。七项依次为起始余额、支出上限、保留金额、保留比例、输入价、缓存输入价、输出价。
- **缩放**：用模拟数据检查 100%、125%、150%、200% 下的文字、最大数值、焦点和滚动。覆盖订阅、API、等待、成功、失败和暂停状态。区分离屏检查与实际多显示器验收。

## 构建与测试

在 Windows 64 位系统的仓库根目录运行以下 PowerShell。沿用 .NET Framework 自带编译器，避免引入不兼容的新语法。输出写入临时目录，保留已有程序。

```powershell
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$exe = Join-Path $env:TEMP ("CodexSwitch-" + [guid]::NewGuid() + ".exe")
& $csc /nologo /target:winexe /win32manifest:Preview\app.manifest /win32icon:Switch.ico "/out:$exe" /r:System.Web.Extensions.dll /r:System.Security.dll /r:Microsoft.CSharp.dll Preview\Switcher.cs Preview\Budget.cs Preview\Display.cs
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
foreach ($test in '--test', '--budget-test') {
    $p = Start-Process -FilePath $exe -ArgumentList $test -WindowStyle Hidden -Wait -PassThru
    if ($p.ExitCode -ne 0) { throw "$test failed ($($p.ExitCode))" }
    Write-Output "$test OK"
}
```

- `--test` 使用临时凭据验证切换、恢复及损坏备份保护。`--budget-test` 使用合成日志和自建的模拟进程验证计算、阈值、暂停与恢复。测试结束后仅清理本次生成的临时 EXE。
- **不要默认执行 `--ui-test`**。它会打开窗口、检查登录状态并扫描会话目录。需要隔离的模拟环境或用户明确许可。不要对真实进程手动调用内部参数 `--hold`。
- 文档修改检查路径、链接和命令。代码修改运行相关自测，报告实际结果和未验证项。自测通过不能证明真实计费、登录或恢复成功。

## 提交与发布

- 仓库公开，`.gitignore` 使用白名单。只放行必要文件，按路径暂存，检查 `git diff --cached --check`、`git diff --cached --stat` 和实际差异。检查作者与提交者隐私，不使用个人邮箱。
- 用户可见的操作变化同步更新 [中文说明](README.md) 和 [English guide](README.en.md)。预览图只用模拟数据。
- 提交、推送、公开发布和本机部署分别按用户授权执行。不要把 EXE 提交到 Git。发布时确认目标提交、版本标签与附件来源，验证下载文件的 SHA-256，更新双语说明中的下载链接及校验值。不要覆盖既有版本标签。
