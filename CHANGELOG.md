# Changelog

## 1.0.5

- 新增「待确认」列表，可集中查看分类依据、调整分类、确认和撤销。
- 改进按用途、拼音和多个关键词搜索的效果，标出近似匹配。修复名称和发布者等字段拼接造成的误命中。
- 优化自动分类和手动修改后的说明。区分记事本与 Notepad++，并为不同 Office 应用提供独立说明。
- 修复启动目录变化可能导致商店应用收藏、手动分类和最近使用记录失效的问题。改进升级迁移、写入失败和备份恢复。

- Review uncertain categories together, confirm a choice, or undo it.
- Search by purpose, pinyin, or multiple words. Similar matches are labeled, and unrelated fields no longer create accidental matches.
- Improved app recognition and descriptions, including distinct entries for Notepad, Notepad++, and individual Office apps.
- Preserve Store app preferences across working directory changes and improve recovery when an upgrade or file write is interrupted.

## 1.0.4

- 改进自动分类，减少把系统恢复工具、AI 应用和其他同类软件误分到「下载网盘」的情况。
- 合并已确认属于同一软件的重复记录。保留用途不同的同名入口，并显示路径和启动参数以便区分。
- 在应用卡片上显示可读取的已安装版本。
- 合并条目时保留收藏、手动分类和最近使用记录。

- Improved automatic categorization for system recovery tools, AI apps, and other apps that could be mistaken for download tools.
- Merged confirmed duplicate records. Distinct launch entries with the same name show their paths and launch arguments.
- App cards display the installed version when available.
- Merging entries preserves favorites, manual categories, and recently used apps.

## 1.0.3

- 扩展本机游戏识别，支持 Steam 安装记录、Epic 游戏清单和可读取的 Xbox / Microsoft Store 游戏标记。
- 「游戏娱乐」支持按第一人称射击、卡牌、休闲、竞速、角色扮演等类型筛选。同一个游戏可归入多个类型。
- 低置信度的自动分类在卡片上显示感叹号，点击可查看原因并确认或修改分类。
- 顶部搜索默认查找全库，补充剪辑、录屏、截图等常见用途的中英文关键词。搜索「剪辑」可找到必剪（Bcut）。
- 找不到明确匹配时，名称、别名、拼音和用途词可容忍少量拼写错误。

- Improved game detection using Steam installation records, Epic game manifests, and accessible Xbox or Microsoft Store game markers.
- Added genre filters in Games, including FPS, card games, casual games, racing, and role-playing. A title can have several genres.
- Low-confidence automatic categories show an exclamation mark. Select it to see the reason and confirm or change the category.
- Searches the full library by default and recognizes Chinese and English terms for common purposes such as video editing and screenshots. Editing-related searches find Bcut.
- Falls back to typo-tolerant matching of names, aliases, pinyin, and purpose terms.

## 1.0.2

- 支持简体中文和英文。默认跟随 Windows 显示语言，也可在应用内切换。分类说明、应用详情和安装向导均提供双语。
- 同一份收藏、最近使用和手动分类设置可在两种语言之间使用。两种语言都支持中文、英语和拼音搜索。

- Added Simplified Chinese and English for the interface, categories, app descriptions, and setup wizard. Follows the Windows display language by default and can be switched in the app.
- Both languages share favorites, recently used apps, and manual categories. Search accepts Chinese, English, and pinyin in either language.

## 1.0.1

### 修复

- 保留同名但启动路径或应用包标识不同的软件。
- 扫描来源暂时失败时保留可用的上次结果，并提示扫描不完整。
- 收藏和分类保存失败时提示用户，保留原有设置。支持从上次设置备份恢复。
- 修复重复启动时的退出异常，并限制 WebView2 桌面操作的来源。

### 改进

- 通过明确的产品名称和文件描述补充冷门软件的自动分类。手动分类继续优先。
- 升级至 .NET 10 LTS，并使应用、安装程序和下载附件使用同一版本号。
- 添加回归测试、便携版启动扫描和安装版覆盖升级验证。下载附件使用稳定的 ASCII 文件名。

## 1.0.0 - 2026-11-27

首个公开版本。

### 新增

- 扫描注册表卸载记录、开始菜单快捷方式和 Microsoft Store 应用
- 14 个用途分类，支持手动修改分类
- 中文功能说明、发布者、版本和图标展示
- 中文、英文、拼音全拼、拼音首字母搜索
- 启动应用、打开安装目录、资源管理器定位
- 收藏和最近使用
- 安装版与便携版
- 本地 JSON 缓存和图标缓存
- 安装版中文向导、桌面/开始菜单快捷方式和卸载程序
