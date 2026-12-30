# CodexSwitch

[简体中文](README.md) · [Windows EXE](https://github.com/fffiveyou/CodexSwitch/releases/download/v1.0.0/CodexSwitch.exe) · [Release notes](https://github.com/fffiveyou/CodexSwitch/releases/tag/v1.0.0) · [Download source ZIP](https://github.com/fffiveyou/CodexSwitch/archive/refs/heads/main.zip)

An unofficial Windows utility with a Chinese interface. Switch between ChatGPT and API key sign-in for Codex, estimate local API spending, and pause accessible Codex processes when a threshold is reached.

> **This is an estimate, not a billing cap.** The app cannot read live credit balances, cancel requests already sent, or guarantee that spending stops at a threshold.

![Simulated sign-in and budget windows](Preview/Simulated.png)

The example uses simulated values. Sign-in controls are on the left and budget settings on the right.

## Get started

1. Use 64-bit Windows with .NET Framework 4.x and Codex installed. The app expects file-based credentials and the default OpenAI provider. Custom endpoints, managed login restrictions and other credential stores are unsupported.
2. Download [CodexSwitch.exe](https://github.com/fffiveyou/CodexSwitch/releases/download/v1.0.0/CodexSwitch.exe). The executable is unsigned. Open PowerShell in the download folder and verify the checksum below. Do not run it if the value differs.
3. Double-click **CodexSwitch.exe**. No installation is needed.

~~~powershell
(Get-FileHash .\CodexSwitch.exe -Algorithm SHA256).Hash
~~~

SHA-256

`99A065D11F4363B92389B69C9CB5AB5E8F3BD356D0D3190A29262CFB92964018`

## Switch modes

1. Sign in to Codex with ChatGPT first. The app encrypts a backup when switching to API mode. Supply `OPENAI_API_KEY` or enter a key and click **保存密钥** (Save key). A saved key takes precedence on the next switch to API mode.
2. Set up **预算保护** (Budget protection) if needed. Save work, finish active tasks, choose **API 按量计费** (API) and fully exit Codex and its CLI. Click the target again to cancel a pending switch. Choose **ChatGPT 订阅** to restore the backup later.
3. Check the active login in Codex. A local switch does not validate the key or check available credit. The desktop app, CLI and extensions may share the login file.

## Budget examples

Enter values in USD and percentages as whole percentage points. Zero disables an individual threshold. At least one must be enabled. Balance thresholds require a starting balance and the percentage must be below 100.

| Goal | 起始余额 · Start | 累计花费上限 · Spend | 最低剩余金额 · Reserve | 最低剩余比例 · Reserve % |
| --- | ---: | ---: | ---: | ---: |
| Pause after $10 | 0 | 10 | 0 | 0 |
| Keep $20 | 100 | 0 | 20 | 0 |
| Keep half | 100 | 0 | 0 | 50 |
| Pause at the first limit | 100 | 10 | 0 | 50 |

Set input, cached input and output rates per million tokens. The app applies one set of rates to all models. It estimates each request as `((input − cached) × input rate + cached × cached rate + output × output rate) / 1,000,000`. Local logs may be missing or delayed. Other devices, tools, top-ups and refunds are not reconciled.

- **保存并启用** saves settings and retains the running estimate. First activation starts at the current log position. Closing the main window keeps enabled monitoring in the system tray.
- **重新计费** resets the local estimate after confirmation. Update the starting balance after a top-up. This does not affect an actual invoice.
- The app checks about every two seconds. A threshold or monitoring error can suspend all accessible processes named `codex.exe`, including unrelated tasks. Check the reported failure count. Independent scripts and remote requests may continue.
- Resolve the cause, adjust limits and save, or choose **关闭并恢复** to stop monitoring and resume tasks. Exiting also attempts to resume tasks. Check progress before retrying timed-out work.

## Troubleshooting and privacy

If switching waits indefinitely, check for ChatGPT, Codex CLI and extension processes. Exit normally after saving work. Start Codex manually if package-dependent auto-launch fails. For a missing, expired or unreadable backup, sign in again through Codex. Respect managed login policies. Check session directory permissions if monitoring pauses unexpectedly.

Active credentials in `CODEX_HOME\auth.json` (default `%USERPROFILE%\.codex\auth.json`) include a plaintext key in API mode. Windows user-scoped data protection encrypts `chat.bin` and `key.bin` in `%LOCALAPPDATA%\CodexModeSwitch`. The local `budget.json` contains unencrypted settings and log paths. Removing the executable leaves local data in place. Never attach these files or session logs to issues.

## Build from source (optional)

Extract the source ZIP and run PowerShell in the directory containing `README.md` and `Switch.ico`. No API key or third-party package is needed to compile.

~~~powershell
Set-Location Preview
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /win32manifest:app.manifest /win32icon:..\Switch.ico /out:CodexSwitch.Preview.exe /r:System.Web.Extensions.dll /r:System.Security.dll /r:Microsoft.CSharp.dll Switcher.cs Budget.cs Display.cs
~~~

The build produces `Preview\CodexSwitch.Preview.exe`. The release asset is renamed to `CodexSwitch.exe`. The checksum above applies only to the published binary.
