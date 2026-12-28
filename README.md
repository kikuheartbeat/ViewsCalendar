# 每日风景日历 · ViewsCalendar

一款离线运行的 Windows 桌面日历。每天一张风景票，可以翻阅、撕票、收藏，也可以将集齐的月历导出为 PNG。

![从上海出发的风景票预览](preview/distance.png)

飞机、年月和地图定位点随风景类型换色。江河湖泊用湖水蓝，海洋海岸用海洋青。[查看全部七种配色](preview/themes.png)

按 `M` 打开月历，鼠标移到下方的「已收集」可查看操作提示。左下角展示[每月专属装饰](preview/month-decorations.png)，[测试月](preview/test-month.png)按排期排列七大洲。

右键票面或托盘图标，打开「我的位置」，即可启用 Windows 自动定位或离线搜索出发城市。小飞机旁显示到当前景点的大圆距离。点击距离可更换出发地或关闭显示。默认不定位。

## 编译与运行

在装有 .NET Framework 4.8 的 64 位 Windows 上，进入项目根目录，用 PowerShell 运行以下命令。

```powershell
.\build.ps1
.\ViewsCalendar.exe
```

请将生成的 `ViewsCalendar.exe` 与 `每日风景日历.md`、`art` 和 `data` 保持在同一目录。程序直接读取随附的字体，无需安装。

点击票面翻页，按 `Home` 回到今天，按 `M` 打开月历。更多操作和自定义方法见[使用说明](使用说明.md)。
