# Changelog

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
