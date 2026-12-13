using System.Text.RegularExpressions;
using SoftIndex.Models;

namespace SoftIndex.Services;

public sealed record GameGenre(string Id, string Name, string EnglishName);

internal static class GameCatalog
{
    public static IReadOnlyList<GameGenre> Genres { get; } =
    [
        new("fps", "第一人称射击（FPS）", "First-person shooter (FPS)"),
        new("shooter", "第三人称与其他射击", "Third-person and other shooters"),
        new("action", "动作", "Action"),
        new("adventure", "冒险", "Adventure"),
        new("rpg", "角色扮演", "Role-playing"),
        new("mmo", "大型多人在线", "MMO"),
        new("moba", "多人在线战术竞技", "MOBA"),
        new("strategy", "策略", "Strategy"),
        new("card", "卡牌", "Card games"),
        new("tabletop", "棋牌与桌游", "Tabletop games"),
        new("casual", "休闲", "Casual"),
        new("puzzle", "解谜", "Puzzle"),
        new("simulation", "模拟经营", "Simulation"),
        new("sandbox", "沙盒", "Sandbox"),
        new("survival", "生存", "Survival"),
        new("horror", "恐怖", "Horror"),
        new("sports", "体育", "Sports"),
        new("racing", "竞速", "Racing"),
        new("fighting", "格斗", "Fighting"),
        new("platformer", "平台跳跃", "Platformers"),
        new("rhythm", "音乐节奏", "Rhythm"),
        new("party", "派对", "Party games"),
        new("launcher", "游戏平台与工具", "Launchers and tools"),
    ];

    private static readonly (Regex Pattern, string[] Genres)[] Titles =
    [
        Rule(@"雀魂|\bmahjong[\s_-]*soul\b", "tabletop", "casual"),
        Rule(@"(?:^|\|)[^|]*(?:麻将|麻將|斗地主|德州扑克|德州撲克|五子棋|象棋|围棋|圍棋)(?:\.exe)?(?:\||$)|\bmicrosoft\s+mahjong\b", "tabletop"),
        Rule(@"\bmicrosoft\s+solitaire\b|\bminesweeper\b|(?:^|\|)扫雷(?:\.exe)?(?:\||$)", "casual", "puzzle"),
        Rule(@"炉石传说|爐石傳說|爐石戰記|\bhearthstone\b", "card", "strategy"),
        Rule(@"反恐精英|\bcounter[\s-]*strike\b|\bcs2\b", "fps"),
        Rule(@"无畏契约|無畏契約|特戰英豪|\bvalorant\b|valorant[-_]win64", "fps"),
        Rule(@"穿越火线|穿越火線|(?:^|\|)crossfire(?:\.exe)?(?:\||$)", "fps"),
        Rule(@"守望先锋|鬥陣特攻|\boverwatch\b", "fps"),
        Rule(@"使命召唤|決勝時刻|\bcall\s+of\s+duty\b", "fps"),
        Rule(@"\bapex\s*legends\b|\br5apex\b", "fps"),
        Rule(@"绝地求生|絕地求生|\bpubg\b|\btslgame\b", "shooter", "survival"),
        Rule(@"堡垒之夜|堡壘之夜|\bfortnite\b|fortniteclient", "shooter"),
        Rule(@"\bhelldivers\s*2\b|绝地潜兵\s*2|絕地戰兵\s*2", "shooter", "action"),
        Rule(@"英雄联盟|英雄聯盟|\bleague\s+of\s+legends\b|\bleagueclient\b|\bdota\s*2\b", "moba"),
        Rule(@"云顶之弈|聯盟戰棋|\bteamfight\s+tactics\b", "strategy"),
        Rule(@"原神|\bgenshin\s*impact\b|\byuanshen\b|崩坏[：:\s]*星穹铁道|\bhonkai[：:\s]*star\s+rail\b", "rpg", "adventure"),
        Rule(@"艾尔登法环|艾爾登法環|\belden\s*ring\b|黑神话[：:\s]*悟空|\bblack\s*myth[：:\s]*wukong\b", "action", "rpg"),
        Rule(@"魔兽世界|魔獸世界|\bworld\s+of\s+warcraft\b", "mmo", "rpg"),
        Rule(@"最终幻想\s*14|最終幻想\s*14|\bfinal\s+fantasy\s+(?:xiv|14)\b|\bffxiv(?:_dx11)?\b", "mmo", "rpg"),
        Rule(@"洛克王国|洛克王國|\brock\s*kingdom\b", "rpg", "adventure"),
        Rule(@"杀戮尖塔|殺戮尖塔|\bslay\s+the\s+spire\b|\bbalatro\b|小丑牌|万智牌[：:\s]*竞技场|\bmtg\s*arena\b", "card", "strategy"),
        Rule(@"文明\s*[5-7五六七]|\bcivilization\s*(?:[5-7]|vi{0,2})\b|帝国时代|世紀帝國|\bage\s+of\s+empires\b", "strategy"),
        Rule(@"星露谷|\bstardew\s*valley\b", "simulation", "casual"),
        Rule(@"\bf1[®™\s]*manager\s*\d{2,4}\b|F1[®™\s]*车队经理|F1[®™\s]*車隊經理", "simulation", "strategy"),
        Rule(@"\bclash of clans\b|部落冲突|部落衝突", "strategy"),
        Rule(@"\bclash royale\b|皇室战争|皇室戰爭", "strategy", "card"),
        Rule(@"\bthe\s+sims\s*4\b|模拟人生\s*4|模擬市民\s*4|都市[：:\s]*天际线|\bcities[：:\s]*skylines\b", "simulation"),
        Rule(@"\bminecraft\b|我的世界|當個創世神|\bterraria\b|泰拉瑞亚|泰拉瑞亞", "sandbox", "survival"),
        Rule(@"饥荒|飢荒|\bdon.t\s+starve\b|深海迷航|\bsubnautica\b", "survival", "adventure"),
        Rule(@"\bportal\s*2\b|传送门\s*2|傳送門\s*2", "puzzle", "adventure"),
        Rule(@"人类一败涂地|\bhuman[：:\s-]*fall\s*flat\b|胡闹厨房|\bovercooked\b", "party", "casual"),
        Rule(@"\bplants?\s+vs\.?\s+zombies\b|\bplantsvszombies\b|植物大战僵尸|植物大戰殭屍", "strategy", "casual"),
        Rule(@"\bforza\b|极限竞速|極限競速|\bneed\s+for\s+speed\b|极品飞车|極速快感", "racing"),
        Rule(@"\bea\s+sports\s+fc\b|\bfifa\s*(?:[1-2][0-9])\b|\bnba\s*2k\d*\b|实况足球|實況足球|\befootball\b", "sports"),
        Rule(@"七龙珠\s*电光炸裂|電光炸裂|\bdragon\s*ball\b.{0,12}\bsparking\b|\bstreet\s*fighter\s*[56]\b|街头霸王[56]|\btekken\s*[78]\b|铁拳[78]", "fighting", "action"),
        Rule(@"\bhollow\s+knight\b|空洞骑士|窟窿騎士|(?:^|\|)(?:celeste|蔚蓝|蔚藍)(?:\.exe)?(?:\||$)", "platformer", "adventure"),
        Rule(@"(?:^|\|)osu!(?:\.exe)?(?:\||$)|\bbeat\s+saber\b|节奏光剑|節奏光劍|\bproject\s*diva\b", "rhythm"),
        Rule(@"\bresident\s*evil\b|生化危机|惡靈古堡|恐鬼症|\bphasmophobia\b", "horror"),
        Rule(@"(?:^|\|)(?:steam|steamchina|蒸汽平台|epic\s*games(?:\s*(?:launcher|启动器))?)(?:\.exe)?(?:\||$)", "launcher"),
        Rule(@"(?:^|\|)(?:gog\s*galaxy|galaxyclient|itch(?:\.io)?|itch-setup|xbox|gamingapp)(?:\.exe)?(?:\||$)", "launcher"),
        Rule(@"(?:^|\|)(?:ea\s*(?:app|desktop|origin)|ubisoft\s*connect|uplay|battle\.net|战网|戰網)(?:\.exe)?(?:\||$)", "launcher"),
        Rule(@"(?:^|\|)(?:rockstar\s*games\s*launcher|amazon\s*games|prime\s*gaming|humble\s*app)(?:\.exe)?(?:\||$)", "launcher"),
        Rule(@"(?:^|\|)(?:(?:腾讯\s*)?wegame|hoyoplay|米哈游启动器|方块游戏|凤凰游戏|杉果(?:游戏)?)(?:\.exe)?(?:\||$)", "launcher"),
        Rule(@"(?:^|\|)(?:geforce\s*now|xbox\s*cloud\s*gaming|amazon\s*luna|playstation\s*plus|pspluslauncher|腾讯\s*start|(?:腾讯\s*)?start\s*云游戏|网易云游戏|咪咕快游)(?:\.exe)?(?:\||$)", "launcher"),
    ];

    private static readonly (Regex Pattern, string[] Genres)[] Descriptions =
    [
        Rule(@"\bfirst[- ]person shooter\b|\bfps game\b|第一人称射击|第一人稱射擊", "fps"),
        Rule(@"\bthird[- ]person shooter\b|第三人称射击|第三人稱射擊", "shooter"),
        Rule(@"\baction game\b|动作游戏|動作遊戲", "action"),
        Rule(@"\badventure game\b|冒险游戏|冒險遊戲", "adventure"),
        Rule(@"\brole[- ]playing game\b|\baction RPG\b|角色扮演游戏|角色扮演遊戲", "rpg"),
        Rule(@"\bMMORPG\b|大型多人在线角色扮演|大型多人線上角色扮演", "mmo", "rpg"),
        Rule(@"\bmultiplayer online battle arena\b|多人在线战术竞技|多人線上戰術競技", "moba"),
        Rule(@"\bstrategy game\b|策略游戏|策略遊戲", "strategy"),
        Rule(@"\b(?:deck[- ]building|(?:collectible |trading |strategy )?card) game\b|卡牌(?:对战|對戰)?游戏|卡牌(?:对战|對戰)?遊戲", "card"),
        Rule(@"\b(?:tabletop|board|mahjong) game\b|麻[将將雀](?:游戏|遊戲)|棋牌(?:游戏|遊戲)|桌游|桌遊", "tabletop"),
        Rule(@"\bcasual (?:racing |puzzle |party |card |simulation )?game\b|休闲游戏|休閒遊戲", "casual"),
        Rule(@"\bpuzzle game\b|解谜游戏|解謎遊戲", "puzzle"),
        Rule(@"\bsimulation game\b|模拟经营游戏|模擬經營遊戲", "simulation"),
        Rule(@"\bsandbox game\b|沙盒游戏|沙盒遊戲", "sandbox"),
        Rule(@"\bsurvival game\b|生存游戏|生存遊戲", "survival"),
        Rule(@"\bhorror game\b|恐怖游戏|恐怖遊戲", "horror"),
        Rule(@"\bsports game\b|体育游戏|體育遊戲", "sports"),
        Rule(@"\bracing game\b|竞速游戏|競速遊戲", "racing"),
        Rule(@"\bfighting game\b|格斗游戏|格鬥遊戲", "fighting"),
        Rule(@"\b(?:puzzle |action |precision )?platformer game\b|平台跳跃游戏|平台跳躍遊戲", "platformer"),
        Rule(@"\brhythm game\b|音乐节奏游戏|音樂節奏遊戲|节奏游戏|節奏遊戲", "rhythm"),
        Rule(@"\bparty game\b|派对游戏|派對遊戲", "party"),
        Rule(@"\b(?:game launcher|game emulator)\b|游戏启动器|遊戲啟動器|游戏模拟器|遊戲模擬器", "launcher"),
    ];

    private static (Regex, string[]) Rule(string pattern, params string[] genres) =>
        (new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled), genres);

    public static string[] Identify(AppEntry app, out bool matchesTitle)
    {
        var identity = string.Join("|", app.Name, Path.GetFileName(app.ExePath), Path.GetFileName(app.LaunchTarget),
            app.ProductName);
        foreach (var (pattern, genres) in Titles)
        {
            if (pattern.IsMatch(identity))
            {
                matchesTitle = true;
                return genres;
            }
        }

        matchesTitle = false;
        var description = string.Join("|", app.Name, app.ProductName, app.FileDescription);
        return Descriptions.Where(rule => rule.Pattern.IsMatch(description))
            .SelectMany(rule => rule.Genres)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }
}
