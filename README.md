# 每日风景日历 · ViewsCalendar

一款离线运行的 Windows 桌面日历。2027 年每天一张风景票，另含 2026 年 12 月 25 日至 31 日的七张测试票。可以翻阅、撕票、收藏，也可以将集齐的月历导出为 PNG。

| 日历 | Windows 下载 | 说明 |
| --- | --- | --- |
| 中国篇 1.0.5 | **[免安装版 ZIP](https://github.com/kikuheartbeat/ViewsCalendar/releases/download/china-v1.0.5/ViewsCalendarChina-win-x64.zip)** | [快速开始](China/快速开始.txt) · [国内排期](China/国内每日风景日历.md) · [中国篇目录](China/) |
| 国际版 1.0.1 | [安装版 MSI](https://github.com/kikuheartbeat/ViewsCalendar/releases/latest/download/ViewsCalendar-Setup-x64.msi) · [免安装版 ZIP](https://github.com/kikuheartbeat/ViewsCalendar/releases/latest/download/ViewsCalendar-win-x64.zip) | [使用说明](使用说明.md) · [更新记录与校验文件](https://github.com/kikuheartbeat/ViewsCalendar/releases/latest) |

## 下载后怎么用

适用于 64 位 Windows 和 .NET Framework 4.8，无需自行编译或安装字体。两版可同时运行，收藏和设置分别保存。

**中国篇**完整解压 ZIP，打开 `ViewsCalendarChina` 文件夹，双击 `ViewsCalendarChina.exe`。请保留同目录下的 `art`、`data` 和 `国内每日风景日历.md`。

**国际版**可按下表选择安装方式。

| 版本 | 启动方式 |
| --- | --- |
| 安装版 MSI | 双击安装包，按向导完成安装，再从开始菜单打开「每日风景日历」。仅为当前用户安装。 |
| 免安装版 ZIP | 完整解压到固定文件夹，双击 `ViewsCalendar.exe`。保留程序旁的 `art`、`data` 和 `每日风景日历.md`。 |

**从旧版升级**时，先右键日历或托盘图标退出旧版。新版会沿用 `%LOCALAPPDATA%\ViewsCalendar\collection.ini` 中的收藏和设置。自定义插画和排期请另行备份。

## v1.0.1 更新

- 新增 Windows 安装包和可选的开机自启动。
- 修复了日历拖不到屏幕上半部、松手后回弹和放大后偏移的问题。
- [月历](preview/month.png)中的周末日期与「周六」「周日」标题同色，导出的 PNG 也保持一致。

## 日历与收藏

首次启动时，先按[空白轮廓](preview/guide-1.png)选择横版机票或拍立得，再按需设置出发地。接下来的三页图解介绍右键菜单、翻页与翻面、月历收藏。右键日历或托盘图标，选择「操作引导教程」即可重新查看。

右键日历或托盘图标，在「开机自启动」中选择「开启」或「关闭」。默认关闭，开启后仅在当前 Windows 用户登录时启动。

右键日历，选择「切换为拍立得卡片」。点击景点名称切换正反面，点击插画翻到下一天。右键选择「切换为机票」即可切回。两种样式共用月历和收藏。

![拍立得卡片正反面，以上海为出发地](preview/card.png)

点击机票底部的条形码或拍立得背面的二维码，即可[显示大号二维码](preview/ticket-qr.png)。用手机扫描弹出的二维码，读取日期、编号、中文景点名和国家或地区。再次点击或按 Esc 收起。两种样式共用当天的二维码，均在本地生成，不含用户位置。右键卡片选择「收藏到月历」可收藏当前或过去的风景。

![从上海出发的风景票预览](preview/distance.png)

飞机、年月和地图定位点随风景类型换色。江河湖泊用湖水蓝，海洋海岸用海洋青。[查看全部七种配色](preview/themes.png)

隔了几天再打开，每次点击撕下并收藏一张旧票，直到今天。按 `M` 打开月历，鼠标移到下方的「已收集」可查看操作提示。左下角展示[每月专属装饰](preview/month-decorations.png)，[测试月](preview/test-month.png)按排期排列七大洲。

右键票面或托盘图标，打开「我的位置」，即可启用 Windows 自动定位或离线搜索出发城市。小飞机旁显示到当前景点的大圆距离。点击距离可更换出发地或关闭显示。默认不定位。

## 项目目录

| 路径 | 内容 |
| --- | --- |
| [`China/`](China/) | 中国篇专用源码、插画、地名、坐标、省界、排期和使用说明 |
| `src/` | 两版共用的 WPF 源码、图标、地图转换脚本和二维码依赖，以及国际版配置 |
| `installer/` | 两版共用的 Windows 安装包构建脚本和 WiX 定义 |
| `art/`、`data/`、`每日风景日历.md` | 国际版插画、地名、坐标和排期，以及两版共用的城市库、地图和字体 |
| `docs/`、`preview/` | 快速开始、插画说明和界面示例 |
| `dist/` | 本地打包后生成的 ZIP、MSI 和校验文件 |

## 从源码编译与打包

在装有 .NET Framework 4.8 的 64 位 Windows 上，进入项目根目录，用 PowerShell 运行命令。构建[中国篇](China/README.md#从源码构建)使用 `.\build.ps1 -China`，打包使用 `.\package.ps1 -China`。以下命令用于国际版。

```powershell
.\build.ps1
.\ViewsCalendar.exe
```

请将生成的 `ViewsCalendar.exe` 与 `每日风景日历.md`、`art` 和 `data` 保持在同一目录。程序直接读取随附的字体，无需安装。

编译时自动嵌入 [ZXing.Net 0.16.11](https://www.nuget.org/packages/ZXing.Net/0.16.11) 的 .NET Framework 4.8 版本及其 [Apache 2.0 许可证](src/lib/Apache-2.0.txt)，无需单独安装二维码组件。

运行 `.\package.ps1` 可单独构建免安装版。脚本会解压生成的 ZIP，在独立目录中运行 `--check` 测试。测试通过后，`dist/` 中会生成 `ViewsCalendar-win-x64.zip` 和对应的 `.sha256` 文件。

需要 MSI 时，先完成上述 ZIP 打包，再运行 `.\installer\build.ps1 -WixTools 'C:\路径\wix\tools'`。参数指向 [WiX 3.14.1](https://www.nuget.org/packages/WiX/3.14.1) 中包含 `candle.exe` 和 `light.exe` 的目录。安装版使用同一份已校验的程序文件，仅安装到当前用户的目录。
