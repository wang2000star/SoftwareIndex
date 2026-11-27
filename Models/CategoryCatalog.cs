namespace SoftIndex.Models;

public sealed record CategoryDef(string Id, string Name, string Description, string EnglishName, string EnglishDescription);

public static class CategoryCatalog
{
    public static readonly IReadOnlyList<CategoryDef> All = new List<CategoryDef>
    {
        new("dev", "开发编程", "写代码、调试程序、版本控制与开发环境", "Development", "Coding, debugging, version control, and developer environments"),
        new("ai", "AI 工具", "AI 对话、内容生成、编程助手与本地模型", "AI tools", "Chat, content generation, coding assistants, and local models"),
        new("design", "设计创作", "图像、视频、3D、排版与创意制作", "Design", "Images, video, 3D, typography, and creative work"),
        new("office", "办公文档", "文档、表格、幻灯片、PDF 与知识管理", "Productivity", "Documents, spreadsheets, presentations, PDFs, and knowledge management"),
        new("media", "影音媒体", "音乐、视频播放、录制与媒体管理", "Media", "Music, video playback, recording, and media libraries"),
        new("game", "游戏娱乐", "游戏平台、游戏本体与娱乐应用", "Games", "Games, game launchers, and entertainment"),
        new("network", "网络工具", "浏览器、代理、远程连接与网络诊断", "Networking", "Browsers, proxies, remote connections, and diagnostics"),
        new("chat", "通讯社交", "即时通讯、视频会议与团队协作", "Communication", "Messaging, meetings, and team collaboration"),
        new("cloud", "下载网盘", "网盘、下载器与文件传输", "Cloud & downloads", "Cloud drives, download managers, and file transfer"),
        new("system", "系统工具", "文件、磁盘、桌面、自动化与系统维护", "System tools", "Files, drives, desktops, automation, and maintenance"),
        new("security", "安全防护", "加密、密码、杀毒、证书与隐私", "Security", "Encryption, passwords, antivirus, certificates, and privacy"),
        new("study", "学习教育", "阅读、词典、笔记、科研与学习", "Education & research", "Reading, dictionaries, notes, research, and learning"),
        new("hardware", "硬件工具", "硬件检测、驱动、外设与性能监控", "Hardware", "Diagnostics, drivers, peripherals, and performance monitoring"),
        new("other", "其他", "尚未归入以上分类的应用", "Other", "Apps outside the other categories"),
    };

    public static CategoryDef Get(string id) =>
        All.FirstOrDefault(c => c.Id == id) ?? All[^1];

    public static bool Exists(string id) => All.Any(c => c.Id == id);
}
