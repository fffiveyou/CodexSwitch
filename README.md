# CodexSwitch

**Windows 上的 Codex 登录切换与本地预算提醒工具** · 中文界面 · 非官方项目

[下载 Windows 免安装版](https://github.com/fffiveyou/CodexSwitch/releases/download/v1.0.0/CodexSwitch.exe) · [v1.0.0 发布说明](https://github.com/fffiveyou/CodexSwitch/releases/tag/v1.0.0) · [English](README.en.md) · [下载源代码](https://github.com/fffiveyou/CodexSwitch/archive/refs/heads/main.zip)

在 ChatGPT 订阅和 API Key 登录之间切换。使用 API 时，可根据本机会话日志估算支出，并在达到预设条件时提醒你、尝试暂停本机 Codex 进程。

> **预算保护有延迟，无法保证停止扣费。** 工具不读取账户真实余额，也不能撤回已发出的请求。若不能接受超支，请勿依赖本工具控制费用。

![左侧为登录模式和密钥设置，右侧为估算金额、暂停条件与单价](Preview/Simulated.png)

*界面示意图使用模拟数据。左侧切换登录，右侧设置预算。*

## 下载与运行

1. 准备 64 位 Windows、.NET Framework 4.x 和已安装的 Codex。需要使用文件式登录的默认 OpenAI 服务。自定义服务地址、强制登录策略和其他凭据存储方式不在支持范围内。
2. 下载 [CodexSwitch.exe](https://github.com/fffiveyou/CodexSwitch/releases/download/v1.0.0/CodexSwitch.exe)。程序未签名。请在下载目录打开 PowerShell，运行下方命令并核对结果。若不一致，请勿运行。
3. 校验通过后双击 **CodexSwitch.exe**，无需安装。

~~~powershell
(Get-FileHash .\CodexSwitch.exe -Algorithm SHA256).Hash
~~~

SHA-256

`99A065D11F4363B92389B69C9CB5AB5E8F3BD356D0D3190A29262CFB92964018`

## 首次切换

1. 先在 Codex 中使用 ChatGPT 登录，确认主窗口显示 **ChatGPT 订阅**。首次切到 API 时，工具会加密备份当前登录文件。
2. 已设置 `OPENAI_API_KEY` 时可直接使用。也可在密钥框输入自己的 Key，点击 **保存密钥**。本机保存的密钥优先，下次切入 API 时生效。
3. 如需监控费用，先按下方示例启用 **预算保护**。保存工作并结束正在运行的任务。
4. 点击 **API 按量计费**，完全退出 Codex 桌面端和 CLI。等待期间再次点击目标卡片可取消。可取消勾选自动启动，切换后手动打开 Codex。
5. 在 Codex 内核对登录状态。切回时点击 **ChatGPT 订阅**，按相同步骤退出 Codex。切换成功只表示本地文件已更新，无法证明密钥有效或账户有余额。

切换影响共用登录文件的桌面端、CLI 和扩展。切换前应确认没有其他工具同时改写登录信息。

## 预算怎么填

点击主窗口底部的 **预算保护**。金额单位为美元，比例填写百分数。以下每行都是一套独立设置。

| 目标 | 起始余额 | 累计花费上限 | 最低剩余金额 | 最低剩余比例 |
| --- | ---: | ---: | ---: | ---: |
| 估算花费达到 10 美元就暂停 | 0 | 10 | 0 | 0 |
| 余额从 100 美元降至 20 美元时暂停 | 100 | 0 | 20 | 0 |
| 保留一半余额 | 100 | 0 | 0 | 50 |
| 花费达到 10 美元或余额只剩一半，先到先停 | 100 | 10 | 0 | 50 |

- 三个阈值至少开启一个，填 0 关闭该项。余额类阈值需要填写起始余额，比例须小于 100。
- 根据实际模型填写每百万 Token 的输入、缓存输入和输出单价。所有会话共用一组单价，默认值不会自动更新。
- **保存并启用** 保留已有累计额。首次启用从当前日志位置开始。**重新计费** 会在确认后清零本地累计额，充值后可先更新起始余额再使用。它不会修改平台账单。
- 监控开启时，关闭主窗口会最小化到托盘。双击托盘图标可重新查看。程序退出后不再监控。

### 触发后怎样恢复

工具约每两秒检查一次。任一阈值达到或登录、日志、预算文件检查出现异常时，工具会提醒并尝试挂起所有可访问的 `codex.exe`，包括其他任务。请先查看提示中的失败数。独立脚本、其他设备和服务器请求可能继续运行。

确认预算后，提高相应上限或降低保留值并保存。也可以点击 **关闭并恢复** 停止保护并恢复任务。退出工具也会尝试恢复。恢复后可能发生超时，请检查任务进度再决定是否重试。

<details>
<summary>费用如何估算？</summary>

每次费用估算为 `[(输入量 − 缓存输入量) × 输入单价 + 缓存输入量 × 缓存单价 + 输出量 × 输出单价] ÷ 1,000,000`。

仅在检测到 API 登录时对本机会话日志中的新增用量计费。估算可能受日志缺失、请求延迟、模型差异和其他计费项目影响，无法自动同步其他设备的消费、充值或退款。

</details>

## 常见问题

| 现象 | 处理方式 |
| --- | --- |
| 一直等待退出 | 检查是否还有 ChatGPT 或 Codex 桌面进程、CLI 或扩展后台进程。先保存任务，再正常退出。 |
| 找不到订阅备份、备份无法解密或已过期 | 回到 Codex 官方登录界面，重新使用 ChatGPT 登录。不要手工拼接登录文件。 |
| 提示自定义服务或登录限制 | 保留原策略，使用 Codex 自带登录流程。 |
| 提示保护性暂停 | 检查登录状态、会话目录是否存在及本地文件权限。确认原因后再恢复。 |
| 没有自动打开 Codex | 手动启动。自动启动依赖特定 Windows 应用包。 |

## 本地数据与隐私

- 活动登录文件位于 `CODEX_HOME` 下，默认是 `%USERPROFILE%\.codex\auth.json`。API 模式下该文件包含明文密钥。请勿上传、同步或发给他人。
- `%LOCALAPPDATA%\CodexModeSwitch` 中的 `chat.bin`、`key.bin` 使用 Windows 当前用户的数据保护机制加密。`budget.json` 包含预算及日志路径等信息，未加密。删除 EXE 不会清除这些文件。
- 反馈问题时仅提供已脱敏的错误提示、版本和复现步骤。不要附带登录文件、密钥、预算文件或完整会话日志。

## 从源码构建（可选）

解压源代码，在包含 `README.md` 和 `Switch.ico` 的目录打开 PowerShell。构建无需密钥或第三方依赖。

~~~powershell
Set-Location Preview
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /win32manifest:app.manifest /win32icon:..\Switch.ico /out:CodexSwitch.Preview.exe /r:System.Web.Extensions.dll /r:System.Security.dll /r:Microsoft.CSharp.dll Switcher.cs Budget.cs Display.cs
~~~

生成文件为 `Preview\CodexSwitch.Preview.exe`。发行附件已改名为 `CodexSwitch.exe`。上述校验值只适用于发布的附件。
