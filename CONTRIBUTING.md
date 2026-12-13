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
dotnet test SoftwareIndex.sln -c Release
node --check wwwroot/app.js
node --check wwwroot/localization.js
node --test tests/search.test.js tests/release.test.js
pwsh -File build.ps1 -SkipInstaller
pwsh -File scripts/test-release.ps1 -Version ([xml](Get-Content -Raw SoftwareIndex.csproj)).Project.PropertyGroup.Version
~~~

5. 在 PR 描述中说明改动内容、验证方式和可能的兼容性影响。

已安装 Microsoft Edge 和 Playwright 的开发环境可用 `node --test tests/ui.test.js` 检查中英文界面、键盘导航、搜索、分类确认和撤销。测试使用模拟的 WebView 消息和示例应用。

给验证脚本传入 `-PreviousPortable <旧版便携包路径>` 可以在隔离的临时目录里实测跨目录升级和重启。脚本通过本机的一个商店应用和一个桌面应用核对收藏、手动分类、最近使用记录和语言。如果构建包含 MSIX，脚本还会校验包内文件和清单。

在干净的 Windows 测试环境中可用 `-TestInstaller -PreviousInstaller <旧版安装包路径>` 验证安装、覆盖升级和卸载。发布工作流会先校验并运行两种产物，再用相同版本的 CHANGELOG 条目发布附件。

## 代码风格

- C#：4 空格缩进，启用 nullable，优先使用清晰的同步/异步边界
- JavaScript / CSS / HTML：2 空格缩进
- 文案：面向普通用户，优先中文，避免暴露内部实现细节

## 安全

如果发现会导致任意程序启动、路径注入或数据泄露的问题，请不要公开提交 Issue，先通过仓库维护者联系方式私下报告。
