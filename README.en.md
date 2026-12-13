# SoftwareIndex

[简体中文](README.md)

Organize, search, and launch the apps installed on your Windows PC. SoftwareIndex groups apps by purpose and keeps your index and preferences on your device.

[Install from Microsoft Store](https://apps.microsoft.com/detail/9PG9KTK0TTB0?hl=en-US&gl=US) · [Download site](https://wfz521.com/softwareindex/en/) · [GitHub releases](https://github.com/wang2000star/SoftwareIndex/releases/latest) · [Changelog](CHANGELOG.md)

If you like SoftwareIndex, please give the project a star.

## Features

- Indexes installed programs, Start menu shortcuts, and Microsoft Store apps.
- Groups apps by purpose and shows descriptions, icons, publishers, and versions.
- Searches Chinese and English names, keywords, pinyin, and pinyin initials.
- Launches apps and opens their installation folders when available.
- Saves favorites, recently launched apps, and manual categories locally.
- Supports English and Simplified Chinese. Use **Language** in the toolbar to switch, or leave it set to **Use Windows language**.

## Install

| Download | How to use it | Data location |
| --- | --- | --- |
| Microsoft Store edition | Install and receive updates through Microsoft Store. | Select **Open data folder** in the app's About panel. |
| Windows installer (`.exe`) | Run setup, then open SoftwareIndex from Start. Run a newer installer to upgrade. | `%LOCALAPPDATA%\SoftIndex` |
| Portable edition (`.zip`) | Extract everything to a writable folder and run `软件索引.exe`. | The `data` folder beside the executable |

Move the entire portable folder to carry your settings and favorites to another PC. To verify an EXE or ZIP download, compare the output of `Get-FileHash -Algorithm SHA256 <file>` with `SHA256SUMS.txt`.

SoftwareIndex needs Windows 11 x64 or a supported Windows 10 x64 release (build 17763 or newer), plus [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/#download-section). The .NET runtime is included.

## Find and organize apps

Press **Ctrl+K** to focus search. Try an app name such as “Chrome,” a keyword such as “screenshot,” or pinyin such as `weixin`. While searching, press **Enter** to open the first result's details or **Esc** to clear the query.

Search covers all indexed apps by default and recognizes Chinese and English terms for tasks. For example, search for “video editing”, “剪辑” or `jianji` to find Bcut. Selecting **Needs review** or a specific game genre limits search to that list.

If there are no direct matches, **Similar matches** can find apps even with a small typo, such as “chorme” for “Chrome” or “Bcut vidoe” for “Bcut video”.

To move an app to another category, open its details and choose a category. Select **Automatic** to restore automatic classification. Language changes use the same favorites, history, and category settings.

A red exclamation mark appears beside categories assigned with low confidence. Select it to see why and confirm or change the category in the app's details.

Open **Needs review** in the sidebar to see all uncertain categories in one place. Choose a category and select **Confirm** to save it and remove the app from the list. Select **Undo** in the notification to reverse that change, or choose **Automatic** in app details later.

Open **Games** to filter by genre, such as first-person shooters, card games, casual games, strategy, role-playing, or racing. A game can appear under several genres. Games with insufficient local information appear under **Unclassified**. SoftwareIndex reads Steam installation records, local Epic Games Launcher manifests, and accessible Xbox or Microsoft Store game markers. It also recognizes Windows clients such as WeGame and HoYoPlay.

## Build from source

Install the .NET 10 SDK and PowerShell 7. Building the installer also requires Inno Setup 6.7 or later.

```powershell
dotnet run --project SoftwareIndex.csproj
pwsh -File build.ps1
```

The EXE installer, portable ZIP, and checksum file go in `dist`. To build only the portable edition, pass `-SkipInstaller`.

Pass `-IncludeMsix` to also build an MSIX. This requires MakeAppx and MakePri from the Windows SDK. For a Partner Center submission, pass the three manifest values from **Product identity** as `-MsixIdentityName`, `-MsixPublisher`, and `-MsixPublisherDisplayName`. The Store signs the submitted package after certification. [Privacy policy](https://wfz521.com/softwareindex/en/privacy.html)

## License

[MIT](LICENSE). See [third-party notices](THIRD-PARTY-NOTICES.md) for bundled dependencies.
