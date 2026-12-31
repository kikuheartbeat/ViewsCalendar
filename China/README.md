# 每日风景日历 · 中国篇

**[下载中国篇 1.0.5 免安装版（Windows x64 ZIP）](https://github.com/kikuheartbeat/ViewsCalendar/releases/download/china-v1.0.5/ViewsCalendarChina-win-x64.zip)** · [快速开始](快速开始.txt) · [返回项目首页](../README.md)

完整解压 ZIP，在 `ViewsCalendarChina` 文件夹中双击 `ViewsCalendarChina.exe`。压缩包包含所有运行资源，无需下载国际版。请保留程序旁的 `art`、`data` 和 `国内每日风景日历.md`。

中国篇沿用国际版的机票和拍立得布局、翻页、撕票、收藏、月历导出、出发地和自启动设置。两版可以同时运行。中国篇的收藏和设置在 `%LOCALAPPDATA%\ViewsCalendarChina\collection.ini`，开机启动快捷方式为 `ViewsCalendarChina.lnk`。

## 景点与插画

- [国内排期](国内每日风景日历.md)含 2027 年 365 天及 2026 年末 7 天测试周。测试月左下角为带省界的中国地图。
- 中国篇 1.0.5 的月历与导出图片按月展示雪花、春节、桃花、清明风筝、麦穗、端午粽子、西瓜、冲浪、中秋月饼与圆月、稻穗、红枫叶、饺子与汤圆。
- 中文标题下方列出风景类型和英文名。地区栏和二维码采用清单中的省级行政区。距离为出发地到景区代表点的大圆距离估算。坐标保留两位小数，部分沿用国际版，其余按景点或附近地标近似定位，未经逐点实地核验，请勿用于导航。
- [图集](art/)由内置 imagegen 按日期和景名创作，详见[插画提示词](插画提示词.md)。每张 5 行 5 列，按行读取。`data/places.tsv` 的行序决定图集格位，`data/names.tsv` 按景名匹配中英文标题。修改日期时只调整排期。可将自定义单张插画放在 `art/YYYY-MM-DD.png` 覆盖对应日期。
- 部分地点可查阅[南昌五星白鹤保护小区](https://nchdz.nc.gov.cn/ncgxq/wxbgbhxqa/common_list.shtml)、[伊春红星大平台雾凇](https://yc.gov.cn/ycsrmzf/c101995/202408/362931.shtml)、[刘家峡黄洮交汇](https://www.gswbj.gov.cn/a/2025/03/05/24228.html)和[阿尔山国家森林公园](https://www.forestry.gov.cn/c/www/zhzs/521143.jhtml)的介绍。

## 从源码构建

请下载完整仓库。在项目根目录用 PowerShell 运行以下命令。编译时会加载 [中国篇源码](src/) 和 [共用源码](../src/)，并将城市库、地图、字体和许可证复制到 `China/data/`。修改排期只需编辑 [国内每日风景日历.md](国内每日风景日历.md)。

```powershell
.\build.ps1 -China
.\China\ViewsCalendarChina.exe
.\package.ps1 -China
```

打包时会在独立临时目录解压并运行自检，通过后生成 `dist/ViewsCalendarChina-win-x64.zip` 和 SHA-256 校验文件。如需 MSI 安装包，使用 WiX 3.14.1 运行 `.\installer\build.ps1 -China -WixTools 'C:\路径\wix\tools'`。省略 `-China` 时构建国际版。

### 省界数据

机票暗纹与拍立得背面的省界取自 [Natural Earth 1:50m 一级行政区界线](https://github.com/nvkelso/natural-earth-vector/blob/v5.1.2/geojson/ne_50m_admin_1_states_provinces_lines.geojson)，与海岸线共用投影。[省界文件](data/provinces.path)随源码提供，编译时嵌入程序。仅在需要重新提取时，将源文件保存为 `dist/province-source.geojson`，在项目根目录运行 `node China/src/provinces.js dist/province-source.geojson`。
