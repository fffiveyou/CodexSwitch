# CodexSwitch

Windows 桌面工具，用于切换 Codex 的 ChatGPT 订阅登录和 API Key 登录，并根据本机会话日志估算 API 花费。当前桌面版本的源码位于 Preview。

## 构建

在 Windows 64 位系统上使用 .NET Framework 4.x 自带的 C# 编译器。在仓库根目录运行 PowerShell 命令。

~~~powershell
Set-Location Preview
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /win32manifest:app.manifest /win32icon:..\Switch.ico /out:CodexSwitch.Preview.exe /r:System.Web.Extensions.dll /r:System.Security.dll /r:Microsoft.CSharp.dll Switcher.cs Budget.cs Display.cs
~~~

构建不需要密钥或第三方依赖。运行生成的程序会访问当前 Windows 用户的本地登录与预算设置。切换前请结束任务并完全退出 Codex。自动启动依赖对应的 Windows 应用包。

## 使用限制

- 仅适用于程序支持的文件式登录。切换会更新共享登录文件，可能影响桌面端、CLI 和扩展。备份使用当前用户的 Windows 数据保护机制。
- 预算按本机日志和统一单价估算，不同步真实余额。阈值触发后尝试挂起可访问的 Codex 进程，已发出的请求仍可能计费。恢复后部分任务可能超时。
- 仓库仅跟踪源码、清单、图标和本文档及忽略规则。不要提交个人配置、登录数据、密钥、预算、日志或构建产物。
