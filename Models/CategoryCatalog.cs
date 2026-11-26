namespace SoftIndex.Models;

public sealed record CategoryDef(string Id, string Name, string Description);

public static class CategoryCatalog
{
    public static readonly IReadOnlyList<CategoryDef> All = new List<CategoryDef>
    {
        new("dev", "开发编程", "写代码、调试程序、版本控制与开发环境"),
        new("ai", "AI 工具", "AI 对话、内容生成、编程助手与本地模型"),
        new("design", "设计创作", "图像、视频、3D、排版与创意制作"),
        new("office", "办公文档", "文档、表格、幻灯片、PDF 与知识管理"),
        new("media", "影音媒体", "音乐、视频播放、录制与媒体管理"),
        new("game", "游戏娱乐", "游戏平台、游戏本体与娱乐应用"),
        new("network", "网络工具", "浏览器、代理、远程连接与网络诊断"),
        new("chat", "通讯社交", "即时通讯、视频会议与团队协作"),
        new("cloud", "下载网盘", "网盘、下载器与文件传输"),
        new("system", "系统工具", "文件、磁盘、桌面、自动化与系统维护"),
        new("security", "安全防护", "加密、密码、杀毒、证书与隐私"),
        new("study", "学习教育", "阅读、词典、笔记、科研与学习"),
        new("hardware", "硬件工具", "硬件检测、驱动、外设与性能监控"),
        new("other", "其他", "尚未归入以上分类的应用"),
    };

    public static CategoryDef Get(string id) =>
        All.FirstOrDefault(c => c.Id == id) ?? All[^1];

    public static bool Exists(string id) => All.Any(c => c.Id == id);
}
