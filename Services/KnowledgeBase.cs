using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using SoftIndex.Models;
using TinyPinyin;

namespace SoftIndex.Services;

public sealed record KnowledgeInfo(string Category, LocalizedText Description, string[] Aliases, string ReviewReason = "");

public static class KnowledgeBase
{
    private sealed record Entry(Regex Regex, string Category, LocalizedText Description, string[] Aliases);

    private static readonly List<Entry> Entries = new();
    private static readonly Dictionary<string, string[]> ExtraAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["微信"] = new[] { "wechat", "weixin", "wx", "聊天" },
        ["WeChat"] = new[] { "微信", "weixin", "wx", "聊天" },
        ["QQ"] = new[] { "qq", "聊天" },
        ["腾讯会议"] = new[] { "wemeet", "tencent meeting", "meeting", "会议" },
        ["腾讯视频"] = new[] { "qqlive", "视频", "videos" },
        ["QQ音乐"] = new[] { "qqmusic", "music", "音乐" },
        ["阿里云盘"] = new[] { "aliyunpan", "adrive", "云盘", "网盘" },
        ["百度网盘"] = new[] { "baidunetdisk", "baidu", "云盘", "网盘" },
        ["夸克网盘"] = new[] { "quark", "云盘", "网盘" },
        ["Gopeed"] = new[] { "gopeed", "下载", "download" },
        ["7-Zip"] = new[] { "7z", "7zip", "压缩", "解压", "zip" },
        ["Everything"] = new[] { "everything", "搜索", "文件搜索", "search" },
        ["EverythingToolbar"] = new[] { "everything", "搜索", "toolbar" },
        ["WPS Office"] = new[] { "wps", "office", "办公" },
        ["WPS文字"] = new[] { "wps", "word", "文字", "文档" },
        ["WPS表格"] = new[] { "wps", "excel", "表格" },
        ["WPS演示"] = new[] { "wps", "ppt", "powerpoint", "演示" },
        ["WPS PDF"] = new[] { "wps", "pdf" },
        ["Word"] = new[] { "word", "doc", "文档" },
        ["Excel"] = new[] { "excel", "表格" },
        ["PowerPoint"] = new[] { "powerpoint", "ppt", "幻灯片" },
        ["OneNote"] = new[] { "onenote", "笔记", "note" },
        ["Outlook"] = new[] { "outlook", "邮件", "mail" },
        ["Visual Studio Code"] = new[] { "vscode", "vs code", "编辑器", "code" },
        ["Visual Studio 2022"] = new[] { "vs", "devenv", "ide" },
        ["Android Studio"] = new[] { "android", "安卓" },
        ["DevEco Studio"] = new[] { "deveco", "harmony", "鸿蒙" },
        ["Adobe Illustrator"] = new[] { "ai", "illustrator", "矢量" },
        ["Adobe Photoshop"] = new[] { "ps", "photoshop", "修图" },
        ["GIMP"] = new[] { "gimp", "修图", "image" },
        ["Inkscape"] = new[] { "inkscape", "svg", "矢量" },
        ["OpenShot"] = new[] { "openshot", "剪辑", "视频剪辑" },
        ["EV录屏"] = new[] { "ev", "录屏", "screen recorder" },
        ["AIMP"] = new[] { "aimp", "music", "音乐播放器" },
        ["Clash Verge"] = new[] { "clash", "vpn", "proxy", "代理" },
        ["Wireshark"] = new[] { "wireshark", "抓包", "网络分析" },
        ["PuTTY"] = new[] { "putty", "ssh", "telnet", "远程" },
        ["Docker Desktop"] = new[] { "docker", "容器", "container" },
        ["WSL"] = new[] { "wsl", "linux", "ubuntu", "子系统" },
        ["HWiNFO"] = new[] { "hwinfo", "硬件", "温度", "hardware" },
        ["CrystalDiskInfo"] = new[] { "crystaldiskinfo", "硬盘", "ssd", "健康" },
        ["DiskGenius"] = new[] { "diskgenius", "分区", "磁盘" },
        ["分区助手"] = new[] { "aomei", "partition", "分区" },
        ["傲梅轻松备份"] = new[] { "aomei", "backup", "备份" },
        ["图吧工具箱"] = new[] { "图吧", "硬件检测", "toolbox" },
        ["KeyStore Explorer"] = new[] { "keystore", "证书", "java" },
        ["VeraCrypt"] = new[] { "veracrypt", "加密", "encryption" },
        ["TrueCrypt"] = new[] { "truecrypt", "加密", "encryption" },
        ["Wallpaper Engine"] = new[] { "wallpaper", "壁纸", "动态壁纸" },
        ["Seelen UI"] = new[] { "seelen", "桌面美化", "taskbar" },
        ["AutoHotkey"] = new[] { "ahk", "autohotkey", "自动化", "快捷键" },
        ["DeepSeek Harness"] = new[] { "deepseek", "dsh", "ai", "编程助手" },
        ["GitHub Copilot CLI"] = new[] { "copilot", "github", "ai", "命令行" },
        ["豆包"] = new[] { "doubao", "ai", "聊天" },
        ["TRAE CN"] = new[] { "trae", "ai", "ide" },
        ["Reasonix"] = new[] { "reasonix", "ai" },
        ["WorkBuddy"] = new[] { "workbuddy", "ai", "办公" },
        ["ZCode"] = new[] { "zcode", "ai", "code" },
        ["Steam"] = new[] { "steam", "游戏", "game" },
        ["Epic Games Launcher"] = new[] { "epic", "游戏", "game" },
        ["洛克王国：世界"] = new[] { "洛克王国", "洛克", "game" },
        ["七龙珠 电光炸裂！ZERO"] = new[] { "dragon ball", "sparking", "七龙珠", "game" },
        ["人类一败涂地"] = new[] { "human fall flat", "人类一败涂地", "game" },
        ["Cypher"] = new[] { "cypher", "game" },
        ["Stardew Valley"] = new[] { "stardew", "星露谷", "game" },
        ["搜狗输入法"] = new[] { "sogou", "输入法", "ime", "打字" },
        ["PDF编辑转换器"] = new[] { "pdf", "sogou pdf", "转换" },
        ["联想智能会议助手"] = new[] { "lenovo", "会议", "meeting" },
        ["联想智能引擎"] = new[] { "lenovo", "lenovo smart engine", "系统优化" },
    };

    static KnowledgeBase()
    {
        Add(@"\b(?:siliconcloud|silicon\s*flow)\b|硅基流动|矽基流動", "ai", new("硅基流动的大模型云服务，用于体验和调用 AI 模型。", "SiliconFlow's cloud platform for exploring and using AI models."), "SiliconCloud", "SiliconFlow", "硅基流动", "大模型", "AI");
        Add(@"\brecovery\s*drive\b|恢复介质创建程序|创建恢复驱动器", "system", new("Windows 恢复驱动器工具，用于制作 USB 系统恢复介质。", "Creates a USB recovery drive for Windows."), "Recovery Drive", "恢复驱动器", "系统恢复");
        Add(@"雀魂|\bmahjong[\s_-]*soul\b", "game", new("多人在线日式麻将游戏。", "An online multiplayer Japanese mahjong game."), "雀魂麻将", "雀魂麻將", "Mahjong Soul", "麻雀", "麻将");
        Add(@"炉石传说|爐石傳說|爐石戰記|\bhearthstone\b", "game", new("暴雪出品的策略卡牌对战游戏。", "Blizzard's strategy card game."), "炉石传说", "爐石戰記", "Hearthstone", "卡牌");
        Add(@"deepseek\s*harness|\bdsh\b", "ai", new("本地 AI 编程助手与智能工作台，支持对话和代码任务。", "A local AI coding workspace for chat and coding tasks."), "deepseek", "dsh", "ai");
        Add(@"\bdoubao\b|豆包", "ai", new("字节跳动 AI 助手，可用于对话、写作、翻译和问答。", "ByteDance's AI assistant for chat, writing, translation, and questions."), "doubao", "ai", "聊天");
        Add(@"\btrae\b", "ai", new("AI 编程 IDE，支持智能补全、代码生成与项目开发。", "An AI-assisted IDE with code completion, generation, and project tools."), "trae", "ai", "ide");
        Add(@"\breasonix\b", "ai", new("AI 助手与智能工作工具。", "An AI assistant for everyday work."), "reasonix", "ai");
        Add(@"\bworkbuddy\b", "ai", new("AI 办公助手，辅助处理日常工作任务。", "An AI assistant for everyday office tasks."), "workbuddy", "ai", "办公");
        Add(@"\bzcode\b", "ai", new("AI 编程与开发工具。", "AI tools for coding and development."), "zcode", "ai", "code");
        Add(@"\bgithub\s*copilot\b", "ai", new("GitHub Copilot 编程助手，辅助编写和理解代码。", "GitHub Copilot helps write and explain code."), "copilot", "github copilot", "ai");
        Add(@"\bcopilot\b|\bqwen(?:\s*studio)?\b|通义千问", "ai", new("AI 助手，用于对话、写作和问答。", "An AI assistant for chat, writing, and questions."), "ai", "聊天", "智能助手");
        Add(@"\binno\s*setup\b|\bcompil32\.exe\b", "dev", new("编写和编译 Windows 安装程序脚本。", "Writes and compiles Windows setup scripts."), "安装包", "打包", "installer", "Inno Setup");
        Add(@"visual\s*studio\s*code|\bvscode\b|\bcode\.exe\b", "dev", new("轻量级代码编辑器，支持多语言、调试、Git 与插件扩展。", "A lightweight code editor with debugging, Git, and extensions."), "vscode", "vs code", "编辑器", "code");
        Add(@"visual\s*studio(?!\s*code)|\bdevenv\.exe\b", "dev", new("微软集成开发环境，用于 .NET、C++ 等项目管理与调试。", "Microsoft's IDE for building and debugging .NET and C++ projects."), "vs", "visual studio", "ide");
        Add(@"android\s*studio", "dev", new("Android 应用开发 IDE，包含模拟器、调试和 Gradle 工具。", "An Android IDE with an emulator, a debugger, and Gradle tools."), "android", "安卓", "ide");
        Add(@"deveco", "dev", new("鸿蒙 HarmonyOS 应用开发 IDE。", "An IDE for developing HarmonyOS apps."), "harmony", "鸿蒙", "deveco");
        Add(@"git\s*lfs", "dev", new("Git 大文件存储扩展，管理仓库中的大型二进制文件。", "A Git extension for storing large binary files."), "git lfs", "git");
        Add(@"github\s*cli|\bgh\.exe\b", "dev", new("GitHub 官方命令行工具，管理仓库、Issue 和 Pull Request。", "GitHub's command-line tool for repositories, issues, and pull requests."), "gh", "github", "cli");
        Add(@"\bgit\b|git-bash|git-cmd", "dev", new("分布式版本控制工具，用于代码版本管理与协作。", "Distributed version control for code and collaboration."), "git", "版本控制");
        Add(@"\bnvm\b", "dev", new("Node.js 版本管理器，可切换不同 Node 版本。", "A version manager for switching between Node.js versions."), "nvm", "node");
        Add(@"\bpython\b|python3", "dev", new("Python 编程语言运行环境与开发工具。", "The Python runtime and development tools."), "python", "py");
        Add(@"anaconda|miniconda", "dev", new("Python 数据科学发行版，包含 conda、Jupyter 和常用库。", "A Python data science distribution with conda, Jupyter, and libraries."), "conda", "python", "jupyter");
        Add(@"docker", "dev", new("容器开发与运行平台，快速构建和隔离应用环境。", "A platform for developing, running, and isolating apps in containers."), "docker", "container", "容器");
        Add(@"\bwsl\b|ubuntu-", "dev", new("Windows 上的 Linux 子系统，可直接运行 Linux 工具链。", "The Windows Subsystem for Linux runs Linux development tools."), "wsl", "linux", "ubuntu", "子系统");
        Add(@"\bqt(?:[56])?\b", "dev", new("跨平台 C++/QML 开发框架与工具链。", "A cross-platform C++ and QML framework and toolchain."), "qt", "c++");
        Add(@"\b(?:texworks|texstudio|dviout)\b", "office", new("编辑或查看 TeX 排版文档。", "Edits or previews typeset TeX documents."), "latex", "tex", "论文", "排版");
        Add(@"\bunreal\s*engine\b|\bunrealeditor(?:-win64)?\.exe\b", "dev", new("用于开发游戏和交互式 3D 内容的引擎。", "An engine for building games and interactive 3D content."), "unreal", "虚幻引擎");
        Add(@"vivado|vitis|xilinx", "dev", new("Xilinx FPGA 开发、综合与嵌入式软件工具。", "Xilinx tools for FPGA design, synthesis, and embedded development."), "xilinx", "fpga", "vivado", "vitis");
        Add(@"tex\s*live|texdoctk", "dev", new("TeX 排版系统与宏包集合，用于论文和技术文档。", "A TeX distribution and packages for typesetting technical documents."), "latex", "tex", "论文");
        Add(@"\bwolframkernel\b|\bwolfram\s+[\d.]+\s+kernel\b", "study", new("Wolfram 语言的独立命令行计算内核，可运行表达式和脚本。", "The standalone command-line kernel for running Wolfram Language expressions and scripts."), "wolfram", "kernel", "命令行", "数学计算");
        Add(@"wolfram|mathematica", "study", new("Wolfram 数学计算与符号运算工具，提供交互式笔记本。", "Wolfram's interactive notebook for numerical and symbolic computation."), "mathematica", "math", "数学");
        Add(@"\bmathcha\b", "office", new("数学文档编辑器，可编排公式、文字和图表。", "A mathematics document editor for formulas, text, and diagrams."), "数学公式", "公式编辑器", "数学文档", "equation editor");
        Add(@"visual\s*studio\s*installer|blend\s*for\s*visual", "dev", new("Visual Studio 相关开发工具。", "Development tools for Visual Studio."), "visual studio", "dev");
        Add(@"\bputty\b", "network", new("SSH/Telnet 远程连接客户端。", "A remote connection client for SSH and Telnet."), "ssh", "telnet", "远程");
        Add(@"wireshark", "network", new("网络协议抓包与分析工具。", "Captures and analyzes network packets."), "抓包", "网络分析", "pcap");
        Add(@"\bclash(?:verge|x)?\b(?!\s+(?:of|royale))|\bv2rayn?\b|\bproxy\b", "network", new("网络代理客户端，用于配置连接和分流规则。", "A network proxy with rule-based routing."), "clash", "vpn", "代理");
        Add(@"uu加速器|uu\s*加速", "network", new("网易 UU 游戏加速器，降低外服游戏延迟。", "NetEase UU reduces latency when connecting to game servers."), "uu", "加速器", "游戏加速");
        Add(@"uu远程|gameviewer", "network", new("网易 UU 远程控制工具，可远程操作电脑。", "NetEase UU lets you control a computer remotely."), "uu", "远程控制", "远程");
        Add(@"eshare", "network", new("无线投屏与多屏互动工具。", "Wireless screen casting and multi-screen sharing."), "投屏", "eshare", "screen share");
        Add(@"google\s*chrome|\bchrome\b", "network", new("Google 出品的网页浏览器，支持扩展与多标签。", "Google's web browser with tabs and extensions."), "chrome", "浏览器", "browser");
        Add(@"microsoft\s*edge|\bmsedge\b", "network", new("微软 Edge 浏览器，基于 Chromium，支持扩展和垂直标签。", "Microsoft's Chromium browser with extensions and vertical tabs."), "edge", "浏览器", "browser");
        Add(@"firefox", "network", new("Mozilla Firefox 网页浏览器，注重隐私与开放标准。", "Mozilla's browser with a focus on privacy and open standards."), "firefox", "浏览器", "browser");
        Add(@"remote\s*desktop|远程桌面", "network", new("Windows 远程桌面连接工具。", "Connects to Windows PCs using Remote Desktop."), "rdp", "远程", "remote");
        Add(@"腾讯会议|wemeet|tencent\s*meeting", "chat", new("腾讯视频会议工具，支持多人通话、屏幕共享和录制。", "Tencent's video meeting app with screen sharing and recording."), "wemeet", "meeting", "会议");
        Add(@"微信|wechat|weixin", "chat", new("腾讯即时通讯工具，支持聊天、支付、小程序和文件传输。", "Tencent's messaging app for chats, payments, mini apps, and file sharing."), "微信", "wechat", "weixin", "wx", "聊天");
        Add(@"qq音乐|qqmusic", "media", new("腾讯 QQ 音乐播放器，支持在线音乐与本地播放。", "Tencent's QQ Music plays local audio and streams music."), "qqmusic", "music", "音乐");
        Add(@"\bqq\b", "chat", new("腾讯 QQ 即时通讯工具，支持聊天、群组和文件传输。", "Tencent's QQ messenger for chats, groups, and file sharing."), "qq", "聊天");
        Add(@"钉钉|dingtalk|飞书|feishu|lark|telegram|discord|\bslack\b", "chat", new("即时通讯与团队协作应用。", "Messaging and team collaboration."), "chat", "聊天", "协作");
        Add(@"阿里云盘|adrive", "cloud", new("阿里云盘客户端，用于云端文件存储、同步和分享。", "Alibaba's cloud drive for storing, syncing, and sharing files."), "aliyunpan", "adrive", "云盘", "网盘");
        Add(@"百度网盘|baidunetdisk", "cloud", new("百度网盘客户端，用于文件备份、下载和分享。", "Baidu's cloud drive for backup, downloads, and file sharing."), "baidu", "云盘", "网盘");
        Add(@"夸克网盘|夸克云盘|\bquark[\s_]*cloud[\s_]*drive\b", "cloud", new("夸克网盘客户端，用于文件存储、下载与备份。", "Quark's cloud drive for file storage, downloads, and backup."), "quark", "云盘", "网盘");
        Add(@"\bone\s*drive\b|\bgoogle\s*drive(?:fs)?\b|\bdropbox\b|坚果云", "cloud", new("云端文件存储、同步与分享工具。", "Stores, syncs, and shares files in the cloud."), "云盘", "网盘", "cloud storage", "file sync");
        Add(@"gopeed", "cloud", new("轻量级多协议下载器，支持 HTTP、BitTorrent 等。", "A lightweight downloader for HTTP, BitTorrent, and other protocols."), "gopeed", "下载", "download");
        Add(@"迅雷|(?:^|\|)thunder(?:\.exe)?(?:\||$)|\bidm\b|motrix|qbittorrent|utorrent", "cloud", new("下载工具，用于文件下载与传输。", "Downloads and transfers files."), "下载", "download", "torrent");
        Add(@"7-zip|winrar|bandizip|peazip", "system", new("压缩与解压工具，支持 7z、ZIP、RAR 等常见格式。", "Creates and extracts archives in formats such as 7z, ZIP, and RAR."), "7z", "7zip", "压缩", "解压", "zip");
        Add(@"everythingtoolbar", "system", new("把 Everything 的文件搜索集成到 Windows 任务栏。", "Adds Everything file search to the Windows taskbar."), "everything", "搜索", "toolbar");
        Add(@"\beverything\b", "system", new("毫秒级文件名搜索工具，快速定位本机文件和文件夹。", "Quickly finds local files and folders by name."), "everything", "搜索", "文件搜索", "search");
        Add(@"mem\s*reduct", "hardware", new("轻量级内存清理工具，可释放工作集和系统缓存。", "Frees memory from working sets and system caches."), "mem reduct", "内存清理", "memory");
        Add(@"crystaldiskinfo", "hardware", new("硬盘健康检测工具，查看 SMART 状态和温度。", "Checks drive health, SMART status, and temperature."), "硬盘", "ssd", "smart");
        Add(@"hwinfo", "hardware", new("硬件信息检测与传感器监控工具，查看温度、电压和频率。", "Reports hardware details and monitors temperature, voltage, and clock speed."), "硬件", "温度", "传感器");
        Add(@"diskgenius", "hardware", new("磁盘分区、数据恢复与备份工具。", "Partitions disks, recovers data, and makes backups."), "分区", "磁盘", "数据恢复");
        Add(@"分区助手|partition\s*assistant", "hardware", new("磁盘分区管理与无损调整工具。", "Manages and resizes disk partitions."), "aomei", "partition", "分区");
        Add(@"傲梅轻松备份|backupper", "hardware", new("系统、磁盘和文件备份还原工具。", "Backs up and restores systems, disks, and files."), "aomei", "backup", "备份");
        Add(@"图吧工具箱", "hardware", new("硬件检测、跑分与系统维护工具合集。", "A collection of hardware diagnostics, benchmarks, and maintenance tools."), "图吧", "硬件检测", "toolbox");
        Add(@"samsung\s*magician", "hardware", new("三星固态硬盘管理与性能优化工具。", "Manages Samsung SSDs and helps optimize their performance."), "samsung", "ssd", "硬盘");
        Add(@"intel.*diagnostic|processor\s*diagnostic", "hardware", new("英特尔处理器诊断与稳定性测试工具。", "Tests Intel processors and checks stability."), "intel", "cpu", "诊断");
        Add(@"intel.*arc|intel.*driver|driverdoc|lenovo\s*vantage", "hardware", new("硬件驱动、设备管理与性能优化工具。", "Tools for drivers, device management, and hardware performance."), "driver", "驱动", "hardware");
        Add(@"lenovo\s*smart|联想智能引擎|lenovo\s*appearance", "system", new("联想电脑的智能优化与系统管理工具。", "Tools for managing and optimizing Lenovo PCs."), "lenovo", "联想", "系统优化");
        Add(@"autohotkey|\bahk\b", "system", new("Windows 自动化脚本工具，可用快捷键和脚本自动操作。", "Automates Windows tasks with scripts and keyboard shortcuts."), "ahk", "自动化", "快捷键");
        Add(@"seelen\s*ui", "system", new("Windows 桌面美化与任务栏定制工具。", "Customizes the Windows desktop and taskbar."), "seelen", "桌面美化", "taskbar");
        Add(@"wallpaper\s*engine|壁纸引擎", "system", new("动态壁纸与桌面美化工具，支持创意工坊壁纸。", "Animated wallpapers and desktop customization with Workshop support."), "wallpaper", "壁纸", "动态壁纸");
        Add(@"powertoys", "system", new("微软官方 Windows 效率工具集，包含窗口管理、取色等。", "Microsoft Windows utilities for window management, color picking, and more."), "powertoys", "效率", "windows");
        Add(@"key\s*store\s*explorer|keystore", "security", new("Java 密钥库与证书管理工具。", "Manages Java keystores and certificates."), "keystore", "证书", "java");
        Add(@"\bveracrypt\s*expander\b", "security", new("VeraCrypt 的卷扩展工具，用于增加已有加密卷的容量。", "Expands the capacity of an existing VeraCrypt volume."), "VeraCrypt", "扩容", "加密卷", "volume expansion");
        Add(@"veracrypt|truecrypt", "security", new("磁盘与文件加密工具，创建加密卷保护隐私数据。", "Encrypts files and disks in protected volumes."), "加密", "encryption", "隐私");
        Add(@"bitwarden|keepass|1password|火绒|360安全|windows\s*安全|defender|kaspersky|norton|antivirus", "security", new("安全防护、密码管理或病毒查杀工具。", "Provides security, password management, or antivirus protection."), "安全", "security", "杀毒");
        Add(@"adobe\s*illustrator|\billustrator\b", "design", new("Adobe 矢量图形设计软件，用于插画、Logo 和排版。", "Adobe vector design software for illustrations, logos, and layouts."), "ai", "illustrator", "矢量");
        Add(@"adobe\s*photoshop|\bphotoshop\b", "design", new("Adobe 图像处理软件，用于修图、合成和数字绘画。", "Adobe image editing software for retouching, compositing, and painting."), "ps", "photoshop", "修图");
        Add(@"\bgimp\b", "design", new("开源图像编辑软件，支持修图、合成和插件。", "An open-source image editor with retouching, compositing, and plugins."), "gimp", "修图", "image");
        Add(@"inkscape", "design", new("开源矢量图形编辑软件，适合 SVG、Logo 和插画。", "An open-source vector editor for SVG, logos, and illustrations."), "svg", "矢量", "vector");
        Add(@"blender", "design", new("开源 3D 建模、动画、渲染与视频编辑软件。", "Open-source software for 3D modeling, animation, rendering, and video editing."), "3d", "建模", "blender");
        Add(@"openshot", "design", new("开源视频剪辑软件，支持多轨时间线和转场效果。", "An open-source video editor with a multitrack timeline and transitions."), "剪辑", "视频剪辑", "video editor");
        Add(@"必剪|\bbcut\b|\bbi[\s_-]*jian\b", "design", new("哔哩哔哩的视频剪辑工具，支持多轨编辑和字幕。", "Bilibili's video editor with multitrack editing and subtitles."), "必剪", "Bcut", "剪辑", "视频剪辑", "video editor", "video editing");
        Add(@"clipchamp|剪映|capcut|davinci|premiere|after\s*effects", "design", new("视频剪辑与后期制作工具。", "Tools for video editing and post-production."), "剪辑", "视频", "video");
        Add(@"obs\s*studio", "media", new("直播推流与屏幕录制软件，支持场景和音频混合。", "Live streaming and screen recording with scenes and audio mixing."), "obs", "录屏", "直播");
        Add(@"ev录屏|evcapture", "media", new("屏幕录制与直播工具，支持摄像头和麦克风。", "Screen recording and live streaming with webcam and microphone support."), "录屏", "screen recorder", "ev");
        Add(@"aimp|foobar|spotify|网易云音乐|netease\s*cloud\s*music", "media", new("音乐播放器，支持本地音频和在线音乐。", "Plays local audio and streams music."), "music", "音乐", "播放器");
        Add(@"腾讯视频|qqlive|爱奇艺|bilibili|vlc|potplayer|\bmpv\b", "media", new("视频播放器，支持常见视频格式和在线播放。", "Plays common video formats and online streams."), "视频", "播放器", "video");
        Add(@"\bwinword\b|(?:^|\|)(?:microsoft\s+)?word(?:\.exe)?(?:\||$)", "office", new("Microsoft Word 文档编辑软件，用于写作和排版。", "Microsoft's word processor for writing and formatting documents."), "word", "doc", "文档");
        Add(@"\bexcel\b", "office", new("Microsoft Excel 电子表格软件，用于数据计算与分析。", "Microsoft's spreadsheet tool for calculations and data analysis."), "excel", "表格", "数据");
        Add(@"\b(?:powerpoint|powerpnt|ppt)\b", "office", new("Microsoft PowerPoint 演示文稿软件，用于制作幻灯片。", "Microsoft's presentation tool for creating slides."), "ppt", "幻灯片", "演示");
        Add(@"\bonenote\b", "office", new("微软 OneNote 笔记软件，支持多设备同步和手写。", "Microsoft's note-taking app with handwriting and device sync."), "onenote", "笔记", "note");
        Add(@"\boutlook\b", "office", new("微软邮件与日历客户端。", "Microsoft's email and calendar client."), "outlook", "邮件", "mail");
        Add(@"microsoft\s*office", "office", new("微软 Office 办公套件，处理文档、表格、演示和邮件。", "Microsoft's office suite for documents, spreadsheets, presentations, and email."), "office", "办公");
        Add(@"\bwordpad\b|写字板", "office", new("Windows 写字板，用于编辑富文本文档。", "Windows WordPad edits rich text documents."), "写字板", "rtf", "word processor");
        Add(@"wps\s*pdf", "office", new("WPS PDF 阅读、编辑与格式转换工具。", "Reads, edits, and converts PDFs in WPS."), "pdf", "wps");
        Add(@"wps\s*文字|\bwps\b", "office", new("WPS Office 办公套件，处理文字、表格、演示和 PDF。", "An office suite for documents, spreadsheets, presentations, and PDFs."), "wps", "office", "办公");
        Add(@"pdf", "office", new("PDF 阅读、编辑或格式转换工具。", "Reads, edits, or converts PDFs."), "pdf", "文档");
        Add(@"typora", "office", new("简洁的 Markdown 编辑器，支持实时预览和导出。", "A Markdown editor with live preview and export."), "markdown", "md", "写作");
        Add(@"zotero", "study", new("文献管理与引用工具，收集、整理和引用研究资料。", "Collects, organizes, and cites research sources."), "文献", "引用", "research");
        Add(@"obsidian|notion|logseq", "office", new("笔记与知识管理工具，支持双向链接和结构化整理。", "Note-taking and knowledge management with linked notes."), "笔记", "note", "知识库");
        Add(@"\banki(?:app|desktop)?\b|多邻国|duolingo|词典|dictionary", "study", new("学习、记忆或语言查询工具。", "Tools for study, memorization, or looking up words."), "学习", "study", "词典");
        Add(@"(?:^|\|)steam(?:\.exe)?(?:\||$)", "game", new("Steam 游戏平台，购买、下载、管理和启动游戏。", "Buys, downloads, manages, and launches games through Steam."), "steam", "游戏", "game");
        Add(@"epic\s*games", "game", new("Epic Games 游戏平台与启动器。", "The Epic Games platform and game launcher."), "epic", "游戏", "game");
        Add(@"洛克王国|rock\s*kingdom", "game", new("腾讯洛克王国系列游戏。", "A game in Tencent's Rock Kingdom series."), "洛克王国", "game");
        Add(@"dragon\s*ball|sparking|七龙珠", "game", new("《七龙珠 电光炸裂！ZERO》格斗游戏。", "The Dragon Ball: Sparking! Zero fighting game."), "dragon ball", "七龙珠", "game");
        Add(@"human\s*fall\s*flat|人类一败涂地", "game", new("《人类一败涂地》物理益智合作游戏。", "The physics-based co-op puzzle game Human: Fall Flat."), "human fall flat", "game");
        Add(@"\bcypher\b", "game", new("Cypher 解谜射击游戏。", "The puzzle shooter Cypher."), "cypher", "game");
        Add(@"stardew\s*valley|星露谷", "game", new("《星露谷物语》农场经营与生活模拟游戏。", "The farming and life simulation game Stardew Valley."), "stardew", "星露谷", "game");
        Add(@"\bxbox\b|solitaire|纸牌", "game", new("Xbox 游戏服务或休闲游戏。", "Xbox gaming services or casual games."), "xbox", "game");
        Add(@"\bvmware\b|virtualbox|hyper-v", "system", new("虚拟机软件，在电脑上运行多个独立操作系统。", "Runs independent operating systems in virtual machines."), "vm", "虚拟机", "virtual machine");
        Add(@"windows\s*terminal|\bterminal\b|命令提示符|powershell", "system", new("终端与命令行工具，用于执行命令和脚本。", "Runs commands and scripts in a terminal."), "terminal", "shell", "命令行");
        Add(@"\bcalculator\b|计算器", "system", new("Windows 计算器，支持标准、科学和程序员模式。", "Windows Calculator with standard, scientific, and programmer modes."), "calculator", "计算", "calc");
        Add(@"notepad\+\+|\bnotepadplusplus\b", "dev", new("文本与代码编辑器，支持多种编程语言的语法高亮。", "A text and source code editor with syntax highlighting."), "notepad++", "代码编辑", "文本编辑");
        Add(@"\bnotepad\b|记事本", "system", new("Windows 记事本，快速记录和编辑纯文本。", "Windows Notepad for reading and editing plain text."), "notepad", "文本", "txt");
        Add(@"\bcleanmgr\.exe\b|(?:^|\|)disk cleanup(?:\||$)|磁盘空间清理管理器", "system", new("清理临时文件，释放磁盘空间。", "Removes temporary files to free up disk space."), "磁盘清理", "disk cleanup", "清理空间");
        Add(@"\bsteps recorder\b|步骤记录器|\bpsr\.exe\b", "system", new("记录操作步骤和屏幕截图，方便排查问题。", "Records steps and screenshots to help troubleshoot problems."), "步骤记录", "steps recorder");
        Add(@"(?:^|\|)windows\.immersivecontrolpanel_", "system", new("调整 Windows 系统、设备、账户和应用设置。", "Manages Windows system, device, account, and app settings."), "设置", "Windows Settings");
        Add(@"(?:^|\|)microsoft\.ppiprojection_", "network", new("将其他设备的画面无线投影到这台电脑。", "Receives wireless projections from other devices."), "投屏", "无线显示器", "wireless display");
        Add(@"\bwin32diskimager\b", "hardware", new("读取和写入可移动存储设备的磁盘镜像。", "Reads and writes disk images on removable storage."), "磁盘镜像", "disk image", "写盘");
        Add(@"\bintelgraphicsexperience_|显卡控制中心|\bgraphics command center\b", "hardware", new("调整显卡、显示器和视频设置。", "Adjusts graphics, display, and video settings."), "显卡", "显示器", "graphics");
        Add(@"\bpaint\b|画图", "design", new("Windows 画图，进行简单的图像绘制和编辑。", "Windows Paint for basic drawing and image editing."), "paint", "画图", "绘图");
        Add(@"截图工具|snipping\s*tool|snipaste", "system", new("屏幕截图与标注工具，快速截取屏幕区域。", "Captures and annotates screenshots or selected screen areas."), "截图", "screenshot", "snip");
        Add(@"\bphotos\b|照片", "media", new("照片查看与管理应用，支持相册和简单编辑。", "Views and organizes photos and offers basic editing."), "photos", "图片", "相册");
        Add(@"camera|相机", "media", new("使用摄像头拍照和录像。", "Takes photos and records video with a webcam."), "camera", "相机", "拍照");
        Add(@"时钟|\bclock\b|\bwindowsalarms_", "system", new("时钟、计时器与专注工具。", "Clock, timers, and focus tools."), "clock", "计时", "timer");
        Add(@"录音机|sound\s*recorder", "media", new("录制麦克风音频并保存。", "Records and saves audio from a microphone."), "录音", "record", "audio");
        Add(@"媒体播放器|media\s*player|电影和电视|zune", "media", new("播放本地音乐和视频。", "Plays local music and videos."), "media", "player", "视频");
        Add(@"地图|maps", "system", new("地图与位置查询应用。", "Displays maps and helps find places."), "maps", "地图", "导航");
        Add(@"天气|weather", "system", new("天气查询与预报应用。", "Shows current weather and forecasts."), "weather", "天气");
        Add(@"邮件|\bmail\b|日历|calendar", "office", new("邮件、日历与日程管理应用。", "Manages email, calendars, and schedules."), "mail", "邮件", "calendar");
        Add(@"待办|to\s*do", "office", new("任务与待办事项管理应用。", "Organizes tasks and to-do lists."), "todo", "待办", "任务");
        Add(@"便笺|sticky\s*notes", "office", new("便笺记事应用，快速记录临时想法。", "Jots down quick notes on the desktop."), "sticky notes", "便笺", "note");
        Add(@"手机连接|phone\s*link", "system", new("连接手机与电脑，同步通知、消息和照片。", "Connects a phone to a PC for notifications, messages, and photos."), "phone link", "手机", "连接");
        Add(@"microsoft\s*store|\bmicrosoft\.windowsstore_", "system", new("微软应用商店，安装和更新 Windows 应用。", "Installs and updates Windows apps through Microsoft Store."), "store", "商店", "应用商店");
        Add(@"放大镜|magnify|讲述人|narrator|语音访问|voice\s*access", "system", new("Windows 辅助功能工具。", "Windows accessibility tools."), "辅助", "accessibility");
        Add(@"搜狗输入法|sogou.*输入法|\bime\b", "system", new("搜狗拼音输入法，支持中文输入、词库和皮肤。", "Sogou Pinyin input with Chinese dictionaries and skins."), "sogou", "输入法", "ime", "打字");
        Add(@"pdf编辑转换器|sogou\s*pdf", "office", new("PDF 阅读、编辑与格式转换工具。", "Reads, edits, and converts PDFs."), "pdf", "转换");
        Add(@"联想智能会议助手|ai\s*meeting", "chat", new("联想智能会议助手，支持会议记录和语音转写。", "Lenovo's meeting assistant for notes and speech transcription."), "lenovo", "会议", "meeting");
        Add(@"联想智能引擎", "system", new("联想电脑智能优化与系统管理工具。", "Manages and optimizes Lenovo PCs."), "lenovo", "联想", "系统优化");
        Add(@"\bwps\b", "office", new("WPS Office 办公套件，处理文字、表格、演示和 PDF。", "An office suite for documents, spreadsheets, presentations, and PDFs."), "wps", "office", "办公");
        Add(@"deepseek", "ai", new("DeepSeek AI 助手，支持对话、写作、编程与知识问答。", "DeepSeek's AI assistant for chat, writing, coding, and questions."), "deepseek", "ai");
        Add(@"\bclaude\b|chatgpt|\bgemini\b", "ai", new("AI 对话助手，用于问答、写作和内容生成。", "An AI chat assistant for questions, writing, and content generation."), "ai", "chat");
        Add(@"ai工具箱|ai\s*toolbox", "ai", new("AI 工具聚合入口。", "A collection of AI tools."), "ai", "工具箱");
        Add(@"utools", "system", new("uTools 效率工具集，通过关键词快速调用插件和功能。", "uTools launches productivity plugins and features by keyword."), "utools", "效率", "工具");
        Add(@"v2rayn|\bv2ray\b", "network", new("V2Ray 代理客户端，用于网络分流与代理连接。", "A V2Ray proxy client for routing connections."), "v2ray", "代理", "vpn");
        Add(@"dnsjumper", "network", new("DNS 服务器测速与切换工具。", "Tests and switches DNS servers."), "dns", "网络");
        Add(@"realvnc|vncviewer|\bvnc\b", "network", new("VNC 远程桌面客户端，连接并控制远程电脑。", "Connects to and controls a remote computer over VNC."), "vnc", "远程", "remote");
        Add(@"wiztree", "hardware", new("磁盘空间分析工具，快速查看文件夹和文件占用。", "Shows how much disk space files and folders use."), "磁盘", "空间", "disk");
        Add(@"losslesscut", "media", new("无损视频剪切工具，快速裁剪音视频片段。", "Trims audio and video without re-encoding."), "视频", "剪辑", "video");
        Add(@"\bqimgv\b", "media", new("轻量级图片查看器，支持快速浏览和缩放。", "A lightweight image viewer for browsing and zooming."), "图片", "看图", "image");
        Add(@"asn1editor", "dev", new("ASN.1 数据结构编辑与查看工具。", "Views and edits ASN.1 data structures."), "asn1", "开发");
        Add(@"openssl", "dev", new("OpenSSL 加密库与命令行工具，用于证书和加密操作。", "The OpenSSL library and command-line tools for certificates and cryptography."), "ssl", "证书", "加密");
        Add(@"\bgeek\b", "system", new("Geek Uninstaller 软件卸载与残留清理工具。", "Geek Uninstaller removes apps and cleans up leftover files."), "卸载", "uninstall", "清理");
        Add(@"application verifier|app\s*cert\s*kit|\bwindbg\b", "dev", new("Windows 开发、调试与应用程序验证工具。", "Windows tools for development, debugging, and application verification."), "debug", "开发", "windows");
        Add(@"character\s*map|charmap", "system", new("Windows 字符映射表，查看和复制特殊字符。", "Windows Character Map for finding and copying special characters."), "字符", "char", "unicode");
        Add(@"dfrgui|defrag", "hardware", new("Windows 磁盘碎片整理与驱动器优化工具。", "Defragments and optimizes Windows drives."), "碎片", "磁盘", "优化");
        Add(@"iscsi", "network", new("iSCSI 发起程序，连接网络存储设备。", "Connects to network storage using iSCSI."), "iscsi", "存储", "网络");
        Add(@"live\s*captions", "system", new("Windows 实时字幕辅助功能。", "The Windows Live Captions accessibility feature."), "字幕", "辅助");
        Add(@"memory\s*diagnostics|mdsched", "hardware", new("Windows 内存诊断工具，检查内存硬件问题。", "Checks system memory for hardware problems."), "内存", "诊断");
        Add(@"odbc", "dev", new("ODBC 数据源管理器，配置数据库连接。", "Manages ODBC data sources and database connections."), "数据库", "odbc");
        Add(@"on-screen\s*keyboard|\bosk\b", "system", new("Windows 屏幕键盘辅助工具。", "The Windows On-Screen Keyboard accessibility tool."), "键盘", "辅助");
        Add(@"registry\s*editor|regedit", "system", new("Windows 注册表编辑器，查看和修改系统配置。", "Views and edits the Windows registry."), "注册表", "regedit");
        Add(@"resource\s*monitor|perfmon", "system", new("Windows 性能与资源监视工具。", "Monitors Windows performance and resource usage."), "性能", "监视");
        Add(@"speech\s*recognition", "system", new("Windows 语音识别工具。", "Windows speech recognition."), "语音", "识别");
        Add(@"system\s*configuration|msconfig", "system", new("Windows 系统配置工具，管理启动项和服务。", "Windows System Configuration for startup settings and services."), "启动", "配置");
        Add(@"system\s*information|msinfo", "hardware", new("Windows 系统信息查看工具。", "Displays Windows system information."), "系统信息", "硬件");
        Add(@"task\s*manager", "system", new("Windows 任务管理器，查看进程、性能和启动项。", "Windows Task Manager for processes, performance, and startup apps."), "进程", "任务", "性能");
        Add(@"hyper-v|vmcreate", "system", new("Windows 虚拟化工具，创建和管理虚拟机。", "Creates and manages virtual machines on Windows."), "虚拟机", "hyper-v");
        Add(@"\bubuntu\b", "dev", new("Ubuntu Linux 子系统，运行 Linux 开发环境。", "Runs Ubuntu Linux development tools on Windows."), "wsl", "linux", "ubuntu");
        Add(@"dolby\s*atmos", "media", new("杜比全景声音频增强应用。", "Enhances audio with Dolby Atmos."), "音效", "dolby", "音频");
        Add(@"lenovo\s*hotkeys|smart\s*noise", "hardware", new("联想电脑的快捷键、麦克风降噪等硬件功能。", "Lenovo hotkeys, microphone noise reduction, and other hardware features."), "lenovo", "联想", "硬件");
        Add(@"translucenttb", "system", new("Windows 任务栏透明化美化工具。", "Makes the Windows taskbar transparent."), "任务栏", "美化", "透明");
        Add(@"windows\s*备份|windows\s*backup", "system", new("Windows 系统备份与还原工具。", "Backs up and restores Windows."), "备份", "还原");
        Add(@"\bcortana\b|\bfamily\b|\bglance\b|混合现实", "system", new("Windows 系统附带功能应用。", "A feature included with Windows."), "windows", "系统");
        Add(@"\bjournal\b|whiteboard", "office", new("手写笔记与白板协作应用。", "Handwritten notes and collaborative whiteboards."), "笔记", "白板", "note");
        Add(@"中国专利|专利认证|专利公告", "study", new("专利查询与知识产权相关应用。", "Patent search and intellectual property tools."), "专利", "知识产权", "查询");
        Add(@"ecc_sign|ecc\s*sign", "security", new("数字证书与签名相关工具。", "Tools for digital certificates and signing."), "证书", "签名", "security");
        Add(@"软件索引|soft\s*index|softindex", "system", new("本机软件分类、搜索与快速启动工具。", "Organizes, searches, and launches installed apps."), "软件索引", "softindex", "应用库");
    }

    private static void Add(string pattern, string category, LocalizedText description, params string[] aliases)
    {
        var regex = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
        Entries.Add(new Entry(regex, category, description, aliases));
    }

    private static Entry? Match(string haystack) => Entries.FirstOrDefault(entry => entry.Regex.IsMatch(haystack));

    private static KnowledgeInfo DescribeEntry(Entry entry, string appName, string reviewReason)
    {
        var aliases = entry.Aliases.AsEnumerable();
        if (ExtraAliases.TryGetValue(appName, out var extra))
        {
            aliases = aliases.Concat(extra);
        }
        return new KnowledgeInfo(entry.Category, entry.Description,
            aliases.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(), reviewReason);
    }

    private static KnowledgeInfo GameCategory(string reviewReason = "") =>
        new("game", CategoryFallback("game"), [], reviewReason);

    private static readonly (Regex Pattern, string[] Terms)[] SearchPurposes = new (string, string[])[]
    {
        (@"\bvideo (?:editor|editing)\b|视频(?:剪辑|编辑)|影片(?:剪輯|編輯)", ["剪辑", "剪輯", "视频剪辑", "影片編輯", "video editor", "video editing"]),
        (@"\bscreen (?:recorder|recording)\b|录屏|錄屏|螢幕錄製|屏幕录制", ["录屏", "螢幕錄製", "屏幕录制", "screen recorder", "screen recording"]),
        (@"\bscreen\s*shot\b|\bsnipping tool\b|截图|截圖|屏幕截图", ["截图", "截圖", "截屏", "screenshot", "screen shot", "snipping tool"]),
        (@"\b(?:pdf (?:viewer|editor|reader)|read(?:s)? PDF)\b|PDF\s*(?:阅读器|閱讀器|编辑器|編輯器)", ["PDF阅读", "PDF閱讀", "pdf reader", "pdf viewer"]),
        (@"\bfile archiver\b|\b(?:compress(?:es)? and extract(?:s)?|extracts archives)\b|压缩与解压|压缩和解压|壓縮與解壓", ["压缩", "解压", "壓縮", "解壓", "file archiver", "archive extraction"]),
        (@"\bfile search\b|文件搜索|檔案搜尋", ["文件搜索", "文件查找", "檔案搜尋", "file search", "find files"]),
        (@"\b(?:video conferencing|video meetings?)\b|视频会议|視訊會議", ["视频会议", "視訊會議", "线上会议", "video conferencing", "video meetings"]),
        (@"\b(?:source code editor|code editor|text editor)\b|代码编辑器|文本编辑器", ["代码编辑", "文本编辑", "code editor", "text editor"]),
        (@"\b(?:image editor|photo editor|photo editing)\b|修图|图像编辑|图片编辑", ["修图", "图片编辑", "图像编辑", "image editor", "photo editor"]),
        (@"\b(?:remote desktop|remote control)\b|远程控制|远程桌面", ["远程控制", "远程桌面", "remote desktop", "remote control"]),
        (@"\b(?:cloud storage|cloud drive|file sync)\b|网盘|云盘|云存储", ["网盘", "云盘", "云存储", "cloud drive", "cloud storage"]),
        (@"\b(?:password manager|password vault)\b|密码管理器|密码保险箱", ["密码管理", "密码保险箱", "password manager", "password vault"]),
    }.Select(rule => (new Regex(rule.Item1, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant), rule.Item2))
        .ToArray();

    internal static string[] GetPurposeSearchTerms(AppEntry app)
    {
        var text = string.Join("|", app.Name, app.ProductName, app.FileDescription, app.Description,
            app.EnglishDescription, string.Join("|", app.Aliases));
        return SearchPurposes.Where(rule => rule.Pattern.IsMatch(text)).SelectMany(rule => rule.Terms).ToArray();
    }

    private static readonly (string Category, Regex Pattern)[] PurposeRules = new (string, string)[]
    {
        ("dev", @"\b(?:source code editor|database client|debugger|disassembler)\b|源码编辑器|数据库客户端|反汇编器"),
        ("ai", @"\b(?:large language model|llm inference|ai image generation)\b|大语言模型|模型推理|人工智能图像生成"),
        ("design", @"\b(?:video editing|video editor|vector graphics|image editor|photo editor|3d modeling)\b|视频剪辑|影片剪輯|矢量绘图|图像编辑|图片编辑|三维建模"),
        ("office", @"\b(?:pdf (?:viewer|editor|reader)|word processor|spreadsheet editor)\b|PDF\s*(?:阅读器|编辑器)|电子表格|字处理软件"),
        ("media", @"\b(?:media player|audio editor|audio player|screen recorder)\b|媒体播放器|音频编辑器|录屏软件"),
        ("game", @"\b(?:video game launcher|game emulator)\b|游戏启动器|游戏模拟器"),
        ("network", @"\b(?:network analy[sz]er|packet capture|ssh client|vpn client|remote desktop)\b|网络分析工具|抓包工具|远程桌面"),
        ("chat", @"\b(?:instant messaging|video conferencing|team messaging)\b|即时通讯|视频会议|团队聊天"),
        ("cloud", @"\b(?:cloud storage|download manager|bittorrent client|file sync client)\b|云存储|下载管理器|种子下载"),
        ("system", @"\b(?:file archiver|file manager|disk cleanup|screenshot tool)\b|文件归档工具|文件管理器|磁盘清理|截图工具"),
        ("security", @"\b(?:password manager|file encryption|antivirus scanner)\b|密码管理器|文件加密工具|病毒扫描"),
        ("study", @"\b(?:electronic dictionary|spaced repetition|flashcard app)\b|电子词典|间隔重复|单词卡片"),
        ("hardware", @"\b(?:hardware monitor(?:ing)?|fan control|firmware updater)\b|硬件监控|风扇调速|固件更新工具"),
    }.Select(rule => (rule.Item1, new Regex(rule.Item2, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)))
        .ToArray();

    public static KnowledgeInfo Classify(AppEntry app) =>
        Classify(app, GameCatalog.Identify(app, out var matchesGameTitle), matchesGameTitle);

    internal static KnowledgeInfo Classify(AppEntry app, string[] gameGenres, bool matchesGameTitle)
    {
        var identity = string.Join("|", app.Name, Path.GetFileName(app.ExePath),
            Path.GetFileName(app.LaunchTarget));
        var entry = Match(identity);
        if (entry is not null)
        {
            return DescribeEntry(entry, app.Name, "");
        }

        if (matchesGameTitle || app.HasStoreGameMarker)
        {
            return GameCategory();
        }

        // The display name is often the only useful metadata for portable or packaged tools.
        // Do not infer a phrase by joining the end of one field to the start of the next.
        var metadata = string.Join("|", app.Name, app.ProductName, app.FileDescription);
        var purposeMatches = PurposeRules.Where(rule => rule.Pattern.IsMatch(metadata)).Take(2).ToArray();
        var conflictingMetadata = purposeMatches.Length > 1;
        if (gameGenres.Length > 0)
        {
            return GameCategory(purposeMatches.Any(rule => rule.Category != "game") ? "conflictingMetadata" : "");
        }
        if (app.LaunchKind == "steam" || app.EpicLaunchTarget.Length > 0 ||
            app.InstallPath.Contains(@"\steamapps\common\", StringComparison.OrdinalIgnoreCase) ||
            app.ExePath.Contains(@"\steamapps\common\", StringComparison.OrdinalIgnoreCase))
        {
            return GameCategory("gameHint");
        }

        if (purposeMatches.Length == 1)
        {
            var category = purposeMatches[0].Category;
            return new KnowledgeInfo(category, CategoryFallback(category), []);
        }
        if (purposeMatches.Length == 0)
        {
            entry = Match(app.ProductName);
            if (entry is not null)
            {
                return DescribeEntry(entry, app.Name, "");
            }
        }

        if (app.IsGame)
        {
            return GameCategory(conflictingMetadata ? "conflictingMetadata" : "gameHint");
        }

        if (conflictingMetadata)
        {
            return new KnowledgeInfo("other", CategoryFallback("other"), [], "conflictingMetadata");
        }

        var textFields = new[] { app.Name, Path.GetFileNameWithoutExtension(app.ExePath), app.ProductName };
        var tokenFields = textFields.Select(field => " " + Regex.Replace(
                Regex.Replace(field, @"(?<=[a-z0-9])(?=[A-Z])", " "), @"[^\p{L}\p{N}]+", " ") + " ")
            .ToArray();
        var scores = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        void Score(string category, params (string Word, int Weight)[] words)
        {
            foreach (var (word, weight) in words)
            {
                var matches = char.IsAscii(word[0])
                    ? tokenFields.Any(field => field.Contains(" " + word + " ", StringComparison.OrdinalIgnoreCase))
                    : textFields.Any(field => field.Contains(word, StringComparison.OrdinalIgnoreCase));
                if (matches)
                {
                    scores[category] = scores.GetValueOrDefault(category) + weight;
                }
            }
        }

        Score("dev",
            ("code", 3), ("developer", 4), ("debug", 3), ("git", 3),
            ("python", 4), ("java", 3), ("docker", 4), ("wsl", 4), ("terminal", 2),
            ("sdk", 3), ("ide", 3), ("compiler", 4), ("qt", 2), ("anaconda", 4),
            ("nvm", 4), ("sql", 2), ("database", 2), ("unity", 3), ("unreal", 3),
            ("vivado", 5), ("vitis", 5), ("xilinx", 5), ("node", 2));
        Score("ai",
            ("copilot", 5), ("chatgpt", 5), ("ollama", 5), ("lm studio", 5),
            ("comfyui", 5), ("stable diffusion", 5), ("hugging", 4), ("agent", 2),
            ("ai", 2), ("大模型", 4), ("智能助手", 4));
        Score("design",
            ("photoshop", 6), ("illustrator", 6), ("gimp", 6), ("inkscape", 6),
            ("blender", 6), ("figma", 6), ("krita", 6), ("autocad", 6),
            ("3d", 3), ("video editor", 4), ("openshot", 5), ("davinci", 5),
            ("premiere", 5), ("after effects", 5), ("clipchamp", 5), ("canva", 5),
            ("设计", 4), ("绘图", 3), ("剪辑", 4), ("修图", 4));
        Score("office",
            ("office", 5), ("word", 3), ("excel", 4), ("powerpoint", 5),
            ("pdf", 3), ("wps", 5), ("onenote", 4), ("typora", 4),
            ("obsidian", 4), ("notion", 3), ("zotero", 4), ("acrobat", 4),
            ("foxit", 4), ("mail", 2), ("calendar", 2), ("文档", 2), ("办公", 3));
        Score("media",
            ("music", 3), ("video", 2), ("player", 3), ("audio", 3),
            ("record", 3), ("vlc", 4), ("potplayer", 4), ("foobar", 4),
            ("spotify", 4), ("aimp", 4), ("obs", 3), ("录屏", 4),
            ("音乐", 3), ("视频", 3), ("播放器", 4), ("媒体", 3));
        Score("game",
            ("game", 5), ("steam", 5), ("epic", 4), ("xbox", 5),
            ("游戏", 5), ("launcher", 1));
        Score("network",
            ("browser", 4), ("chrome", 4), ("edge", 3), ("firefox", 4),
            ("vpn", 5), ("proxy", 4), ("clash", 5), ("wireshark", 5),
            ("putty", 4), ("ssh", 4), ("remote", 3), ("network", 3),
            ("加速器", 4), ("远程", 3), ("浏览器", 4), ("网络", 3));
        Score("chat",
            ("wechat", 5), ("qq", 3), ("telegram", 5), ("discord", 5),
            ("slack", 5), ("meeting", 4), ("zoom", 5), ("teams", 4),
            ("feishu", 5), ("dingtalk", 5), ("微信", 5), ("会议", 4),
            ("聊天", 4), ("通讯", 4));
        Score("cloud",
            ("cloud drive", 4), ("cloud storage", 4), ("file sync", 4), ("download", 4),
            ("torrent", 4), ("网盘", 5), ("下载", 4), ("传输", 3));
        Score("system",
            ("clean", 3), ("disk", 2),
            ("file", 1), ("explorer", 2), ("terminal", 2), ("shell", 2),
            ("autohotkey", 4), ("wallpaper", 4), ("7 zip", 5), ("rar", 3),
            ("zip", 3), ("everything", 5), ("settings", 2), ("系统", 2));
        Score("security",
            ("security", 4), ("password", 5), ("crypt", 5), ("antivirus", 5),
            ("defender", 4), ("360", 3), ("火绒", 5), ("keystore", 5),
            ("证书", 4), ("加密", 5), ("安全", 3));
        Score("study",
            ("learn", 3), ("study", 3), ("dictionary", 4), ("anki", 5),
            ("zotero", 5), ("wolfram", 5), ("math", 3), ("教育", 4),
            ("词典", 5), ("学习", 4));
        Score("hardware",
            ("driver", 4), ("hardware", 4), ("hwinfo", 5), ("crystaldisk", 5),
            ("diskgenius", 5), ("partition", 4), ("backup", 4), ("intel", 2),
            ("samsung", 2), ("lenovo", 2), ("cpu", 3), ("gpu", 3),
            ("monitor", 2), ("硬件", 4), ("驱动", 4), ("分区", 4));

        var ranked = scores.OrderByDescending(kv => kv.Value).Take(2).ToArray();
        var best = ranked.FirstOrDefault();
        if (best.Value >= 3)
        {
            var closeScores = ranked.Length == 2 && ranked[1].Value >= 3 && best.Value - ranked[1].Value <= 1;
            var category = closeScores ? "other" : best.Key;
            return new KnowledgeInfo(category, CategoryFallback(category), [], closeScores ? "closeScores" : "keywords");
        }

        if (app.IsStore)
        {
            return new KnowledgeInfo("other", new("Windows 应用商店应用。", "A Microsoft Store app."), [], "storeOnly");
        }

        return new KnowledgeInfo("other", CategoryFallback("other"), [], "insufficient");
    }

    public static LocalizedText CategoryFallback(string category) => category switch
    {
        "dev" => new("开发编程相关工具，用于编写、调试或管理项目。", "Tools for coding, debugging, or managing development projects."),
        "ai" => new("AI 工具，可用于对话、内容生成或智能辅助。", "AI tools for chat, content generation, or assistance."),
        "design" => new("设计与创意工具，用于图像、视频或 3D 创作。", "Creative tools for images, video, or 3D design."),
        "office" => new("办公与文档工具，用于写作、表格、演示或 PDF。", "Productivity tools for documents, spreadsheets, presentations, or PDFs."),
        "media" => new("影音媒体工具，用于播放、录制或管理音视频。", "Tools for playing, recording, or organizing audio and video."),
        "game" => new("游戏或游戏平台，点击启动即可开始游戏。", "A game or game launcher."),
        "network" => new("网络相关工具，用于浏览、连接、代理或诊断。", "Tools for browsing, connecting, routing, or diagnosing networks."),
        "chat" => new("通讯与协作工具，用于聊天、会议或团队沟通。", "Tools for messaging, meetings, or team collaboration."),
        "cloud" => new("网盘或下载工具，用于文件存储、同步与传输。", "Tools for storing, syncing, downloading, or transferring files."),
        "system" => new("系统工具，用于文件、磁盘、桌面或系统维护。", "Tools for maintaining Windows, files, storage, or the desktop."),
        "security" => new("安全与隐私工具，用于加密、密码或安全防护。", "Tools for encryption, passwords, privacy, or protection."),
        "study" => new("学习与科研工具，用于阅读、词典、笔记或文献。", "Tools for learning, reading, taking notes, or researching."),
        "hardware" => new("硬件工具，用于检测、驱动、分区或性能监控。", "Tools for hardware diagnostics, drivers, storage, or monitoring."),
        _ => new("本机安装的应用程序。", "An app installed on this PC."),
    };

    public static (string Pinyin, string Initials) ToPinyin(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return ("", "");
        }

        try
        {
            var full = PinyinHelper.GetPinyin(text, "").ToLowerInvariant();
            var initials = new StringBuilder();
            foreach (var rune in text.EnumerateRunes())
            {
                var s = rune.ToString();
                if (s.Length == 1 && IsChinese(s[0]))
                {
                    var py = PinyinHelper.GetPinyin(s[0]);
                    if (!string.IsNullOrEmpty(py))
                    {
                        initials.Append(char.ToLowerInvariant(py[0]));
                    }
                }
                else if (char.IsLetterOrDigit(s[0]))
                {
                    initials.Append(char.ToLowerInvariant(s[0]));
                }
            }
            return (full, initials.ToString());
        }
        catch
        {
            return ("", "");
        }
    }

    private static bool IsChinese(char c) => c >= 0x4E00 && c <= 0x9FFF;

    public static string NormalizeForSearch(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "";
        }

        var sb = new StringBuilder(text.Length);
        foreach (var c in text.Normalize(NormalizationForm.FormKC).ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(c) || IsChinese(c))
            {
                sb.Append(c);
            }
        }
        return sb.ToString();
    }
}
