# 软件索引 · SoftwareIndex

[English](README.en.md)

自动按用途整理 Windows 上安装的软件，显示功能说明和图标，并支持搜索、启动和打开安装目录。

[Microsoft Store 安装](https://apps.microsoft.com/detail/9PG9KTK0TTB0?hl=zh-CN&gl=CN) · [下载网页](https://wfz521.com/softwareindex/) · [GitHub 发布页](https://github.com/wang2000star/SoftwareIndex/releases/latest) · [版本记录](CHANGELOG.md)

如果你喜欢软件索引，欢迎给这个项目点一颗星。

![软件索引界面](docs/preview.png)

## 为什么做这个

Windows 里经常装了很多软件，中英文名称混杂，想找某个工具时却想不起名字。软件索引会扫描本机软件，按用途分类，并补上功能说明。即使只记得“截图”“微信”或拼音首字母，也能快速找到。

## 功能

- 自动扫描注册表卸载记录、开始菜单快捷方式和 Microsoft Store 应用
- 按开发编程、AI 工具、设计创作、办公文档、影音媒体、游戏娱乐、网络工具、通讯社交、下载网盘、系统工具、安全防护、学习教育、硬件工具分类
- 显示名称、功能说明、图标、发布者和版本
- 简体中文和英文界面，默认跟随 Windows，可用顶部的「界面语言」切换
- 搜索支持中文、英文、拼音全拼和拼音首字母
- 点击卡片查看详情，点击「启动应用」直接运行
- 点击「打开目录」进入安装目录，或在资源管理器中定位程序
- 收藏常用软件、查看最近启动记录、手动修改分类
- 数据完全保存在本机，不联网、不上传

## 安装方式

| 版本 | 适合场景 | 数据位置 |
| --- | --- | --- |
| Microsoft Store 商店版 | 通过商店安装和自动更新 | 在应用的「关于」面板打开数据目录 |
| 安装版 SoftwareIndex-版本-win-x64-setup.exe | 长期在固定电脑使用，自动创建桌面和开始菜单快捷方式 | %LOCALAPPDATA%\SoftIndex |
| 便携版 SoftwareIndex-版本-win-x64-portable.zip | 解压即用、放 U 盘或移动硬盘，不写系统目录 | 程序旁边的 data 文件夹 |

便携版请**完整解压到可写目录**后再运行。把整个文件夹一起移动，收藏、设置和缓存也会跟着走。

要核对下载的 EXE 或 ZIP 文件，在下载目录中运行 `Get-FileHash -Algorithm SHA256 <下载的文件>`，将输出和 Release 附件 `SHA256SUMS.txt` 中对应的值比较。

## 快速开始

### 安装版

1. 运行安装程序。
2. 按向导完成安装，勾选是否创建桌面快捷方式。
3. 从桌面或开始菜单打开「软件索引」。
4. 首次打开会自动扫描，通常需要几秒钟。

### 便携版

1. 解压整个压缩包到一个可写目录。
2. 双击 软件索引.exe。
3. 首次运行会在程序旁边创建 data 文件夹。

## 调整分类

打开应用卡片的详情，在分类菜单中选一个分类。设置保存在本机，重新扫描会沿用。选「自动判断」可以恢复自动分类。

自动分类会结合本地知识库和软件元数据。用途明确的软件可以通过程序描述归类，例如「音频编辑器」归入影音媒体。软件缺少明确描述时，可通过详情手动补充。

自动分类依据不足或互相冲突时，卡片的分类旁会出现红色感叹号。点击查看原因，并可在详情中确认或调整分类。

在侧栏打开「待确认」，可以集中查看这些应用。选择合适的分类并点「确认」，该应用会从列表中移除。选错时可点击提示里的「撤销」，或稍后在应用详情里改回「自动判断」。分类和收藏保存在本机。

打开「游戏娱乐」，可按第一人称射击、卡牌、休闲、策略、角色扮演、竞速等类型筛选。同一游戏可以同时出现在多个类型中。类型还无法根据名称或本机描述判断的游戏会显示为「未细分」。游戏识别会读取 Steam 的安装记录、Epic Games Launcher 的本机清单，以及 Windows 允许读取的 Xbox / Microsoft Store 游戏标记，也支持识别 WeGame、HoYoPlay 等 Windows 客户端。

## 搜索技巧

顶部搜索默认查找全部本机应用。搜索「剪辑」或 `jianji` 可找到必剪等视频剪辑软件。进入「待确认」或选中具体游戏类型后，搜索限定在当前列表内。

没有明确匹配时，搜索会尝试容忍少量拼写错误，并显示「近似匹配」。可以用「剪缉」查找「剪辑」，也可以用空格组合多个关键词，例如「必剪 剪缉」。

- 中文名称：微信、截图
- 英文名称：Visual Studio Code、Chrome
- 拼音全拼：weixin、jietu
- 拼音首字母：wx、vs code
- 功能关键词：压缩、下载、会议

按 Ctrl+K 聚焦搜索框，Esc 清空或关闭面板。搜索状态下按 Enter 打开第一个结果的详情。

## 系统要求

- Windows 11 或仍受支持的 Windows 10 版本（最低系统内部版本 17763，例如 Windows 10 Enterprise LTSC 2019）
- x64 架构。Windows 11 ARM64 可尝试通过系统的 x64 模拟运行
- Microsoft Edge WebView2 Runtime
  - Windows 11 通常已自带
  - Windows 10 多数随 Edge 安装
  - 安装版会检测并提示下载；便携版如提示缺失，可安装 [微软 WebView2 Evergreen Runtime](https://developer.microsoft.com/microsoft-edge/webview2/#download-section)

## 从源码构建

需要：

- .NET 10 SDK
- PowerShell 7
- Inno Setup 6.7+（仅构建安装版时需要；非商业用途免费）
- Windows SDK 的 MakeAppx 和 MakePri（仅构建 MSIX 时需要）
- Windows 10/11

~~~powershell
# 调试运行
dotnet run --project SoftwareIndex.csproj

# 构建安装版 + 便携版
pwsh -File build.ps1
~~~

构建产物位于 dist：

- `SoftwareIndex-版本-win-x64-setup.exe`
- `SoftwareIndex-版本-win-x64-portable.zip`
- `SHA256SUMS.txt`

如果本机没有 Inno Setup，可只构建便携版：

~~~powershell
pwsh -File build.ps1 -SkipInstaller
~~~

### 构建 Microsoft Store MSIX

运行 `pwsh -File build.ps1 -IncludeMsix` 可以在安装版、便携版之外生成带有独立开发身份的 `-local-test.msix`，用于本机测试。

准备提交商店时，从 Partner Center 的「产品标识」页复制 `Package/Identity/Name`、`Package/Identity/Publisher` 和 `Package/Properties/PublisherDisplayName`，分别传给 `-MsixIdentityName`、`-MsixPublisher` 和 `-MsixPublisherDisplayName`。打包脚本生成 `-unsigned.msix` 供提交审核，Microsoft Store 在发布时签名。商店登记所用的隐私说明见 [软件索引隐私说明](https://wfz521.com/softwareindex/privacy.html)。

## 项目结构

~~~text
.
├─ Models/                 数据模型与分类定义
├─ Services/               扫描、合并、分类、拼音、图标、启动、持久化
├─ wwwroot/                WebView2 前端界面
├─ Assets/                 应用图标和 Logo
├─ installer/              Inno Setup 安装脚本与中文语言文件
├─ docs/                   README 截图
├─ SoftwareIndex.csproj    WPF + WebView2 工程
└─ build.ps1               一键打包脚本
~~~

### 实现概要

- **WPF + WebView2**：原生窗口承载本地 HTML/CSS/JS 界面，通过 WebMessage 与 C# 通信
- **扫描**：读取 HKLM/HKCU 卸载项，解析开始菜单快捷方式，调用 Get-StartApps 获取商店应用
- **去重合并**：按启动目标合并注册表记录和快捷方式，保留更完整的名称与元数据
- **分类和说明**：本地规则 + 常见应用知识库，支持用户手动覆盖分类
- **搜索**：TinyPinyin 生成拼音全拼和首字母，前端按名称、别名、功能说明和分类综合排序
- **图标**：通过 Windows Shell 提取 256px 图标并缓存为 PNG
- **数据**：JSON 缓存和设置，按用户或便携目录保存

## 隐私

软件索引不包含网络请求，不上传软件清单、使用记录或任何个人信息。所有扫描和索引都在本机完成。

## 已知限制

- 仅提供 x64 构建；32 位 Windows 不支持
- Microsoft Store 应用由系统管理，安装目录通常无法直接打开，只提供启动
- 需要管理员权限的软件仍会弹出 Windows UAC 提示
- 当前发布构建没有数字签名，SmartScreen 可能显示“未知发布者”

## 参与贡献

欢迎提交 Issue 和 Pull Request。请先阅读 [CONTRIBUTING.md](CONTRIBUTING.md)。

## 许可证

本项目使用 [MIT License](LICENSE)。

第三方组件和许可证见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。
