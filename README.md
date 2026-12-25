# 每日风景日历 · ViewsCalendar

一款离线运行的 Windows 桌面日历。每天一张风景票，可以翻阅、撕票、收藏，也可以将集齐的月历导出为 PNG。

![风景票预览](preview/today.png)

## 编译与运行

在装有 .NET Framework 4.8 的 64 位 Windows 上，进入项目根目录，用 PowerShell 运行以下命令。

```powershell
.\build.ps1
.\ViewsCalendar.exe
```

请将生成的 `ViewsCalendar.exe` 与 `每日风景日历.md`、`art` 和 `data` 保持在同一目录。程序直接读取随附的字体，无需安装。

点击票面翻页，按 `Home` 回到今天，按 `M` 打开月历。更多操作和自定义方法见[使用说明](使用说明.md)。
