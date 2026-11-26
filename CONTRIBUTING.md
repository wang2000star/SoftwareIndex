# 参与贡献

感谢你愿意改进软件索引。

## 提交 Issue

请尽量提供：

- Windows 版本和系统架构（x64 / ARM64）
- 软件索引版本
- 复现步骤和期望结果
- 相关截图；如果涉及扫描遗漏，请说明软件名称和安装方式

## 提交 Pull Request

1. Fork 本仓库并创建分支。
2. 保持改动聚焦，一个 PR 尽量只解决一个问题。
3. C# 代码遵循现有命名和文件组织；前端保持无框架、无外部 CDN 依赖。
4. 提交前运行：

~~~powershell
dotnet build SoftwareIndex.csproj -c Release
pwsh -File build.ps1 -Version 1.0.0 -SkipInstaller
~~~

5. 在 PR 描述中说明改动内容、验证方式和可能的兼容性影响。

## 代码风格

- C#：4 空格缩进，启用 nullable，优先使用清晰的同步/异步边界
- JavaScript / CSS / HTML：2 空格缩进
- 文案：面向普通用户，优先中文，避免暴露内部实现细节

## 安全

如果发现会导致任意程序启动、路径注入或数据泄露的问题，请不要公开提交 Issue，先通过仓库维护者联系方式私下报告。
