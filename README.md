# 每日风景日历 · ViewsCalendar

一款离线运行的 Windows 桌面日历。2027 年每天一张风景票，另含 2026 年 12 月 25 日至 31 日的七张测试票。可以翻阅、撕票、收藏，也可以将集齐的月历导出为 PNG。

**[下载 Windows 64 位免安装版](https://github.com/kikuheartbeat/ViewsCalendar/releases/latest/download/ViewsCalendar-win-x64.zip)** · [版本记录与 SHA-256 校验文件](https://github.com/kikuheartbeat/ViewsCalendar/releases/latest) · [使用说明](使用说明.md)

## 下载后怎么用

1. 将整个 ZIP 解压到一个固定的文件夹。请保留程序旁的 `art`、`data` 和 `每日风景日历.md`。
2. 双击 `ViewsCalendar.exe`。需要 64 位 Windows 和 .NET Framework 4.8，无需自行编译或安装字体。
3. 更新时先右键退出旧版，再解压并运行新版。收藏和设置保存在 `%LOCALAPPDATA%\ViewsCalendar\collection.ini`，自定义插画和排期请另行备份。

## 日历与收藏

首次启动时，先按[空白轮廓](preview/guide-1.png)选择横版机票或拍立得，再按需设置出发地。接下来的三页图解介绍右键菜单、翻页与翻面、月历收藏。右键日历或托盘图标，选择「操作引导教程」即可重新查看。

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
| `src/` | WPF 源码、图标、地图转换脚本和二维码依赖 |
| `art/`、`data/`、`每日风景日历.md` | 插画、地名、城市、坐标、字体和排期 |
| `docs/`、`preview/` | 快速开始、插画说明和界面示例 |
| `dist/` | 本地打包后生成的免安装 ZIP 和校验文件 |

## 从源码编译与打包

在装有 .NET Framework 4.8 的 64 位 Windows 上，进入项目根目录，用 PowerShell 运行以下命令。

```powershell
.\build.ps1
.\ViewsCalendar.exe
```

请将生成的 `ViewsCalendar.exe` 与 `每日风景日历.md`、`art` 和 `data` 保持在同一目录。程序直接读取随附的字体，无需安装。

编译时自动嵌入 [ZXing.Net 0.16.11](https://www.nuget.org/packages/ZXing.Net/0.16.11) 的 .NET Framework 4.8 版本及其 [Apache 2.0 许可证](src/lib/Apache-2.0.txt)，无需单独安装二维码组件。

运行 `.\package.ps1` 可单独构建免安装版。脚本会解压生成的 ZIP，在独立目录中运行 `--check` 测试。测试通过后，`dist/` 中会生成 `ViewsCalendar-win-x64.zip` 和对应的 `.sha256` 文件。
