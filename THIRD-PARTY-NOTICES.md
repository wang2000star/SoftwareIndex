# 第三方组件与许可证

软件索引使用以下第三方组件。完整许可证文本位于 licenses 目录。

## TinyPinyin.Net

- 用途：将中文软件名转换为拼音全拼和首字母
- 项目：https://github.com/hueifeng/TinyPinyin.Net
- 许可证：MIT
- 版权：Copyright (c) 2017 Jay.M.Hu

## Microsoft.Web.WebView2

- 用途：在 WPF 窗口中承载本地 HTML/CSS/JS 界面
- 项目：https://aka.ms/webview
- 许可证：BSD 3-Clause
- 版权：Copyright (C) Microsoft Corporation

WebView2 Runtime 本身由 Microsoft Edge 安装或由用户单独安装，不随本项目源码分发。

## .NET 10 / WPF

- 用途：桌面运行时、窗口和基础类库
- 项目：https://github.com/dotnet/runtime
- 许可证：MIT
- 版权：.NET Foundation and Contributors

自包含发布包内含 .NET 运行时。完整的第三方声明见：
https://github.com/dotnet/runtime/blob/main/THIRD-PARTY-NOTICES.TXT

## Inno Setup

- 用途：仅用于构建 Windows 安装程序，不参与软件运行时
- 项目：https://jrsoftware.org/isinfo.php
- 许可证：Inno Setup License
- 中文语言文件来自 Inno Setup 官方源码仓库
- Inno Setup 6.7.3 的许可协议对非商业用途免费；如果计划商业分发安装包，请先确认其许可条款，或替换为 WiX / NSIS

## 字体和图标

- 界面使用 Windows 系统字体，不随程序分发字体文件
- 应用 Logo 和图标为本项目自制资源

如果你再分发本项目的二进制版本，请保留本文件和 licenses 目录中的许可证文本。
