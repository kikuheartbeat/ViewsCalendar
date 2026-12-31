using System.Reflection;

[assembly: AssemblyTitle(Views.Edition.Title)]
[assembly: AssemblyProduct(Views.Edition.Id)]
[assembly: AssemblyCompany("kikuheartbeat")]
#if !CHINA
[assembly: AssemblyVersion("1.0.1.0")]
[assembly: AssemblyFileVersion("1.0.1.0")]

namespace Views {
static class Edition {
    public const string Id="ViewsCalendar",Title="每日风景日历",
        Calendar="每日风景日历.md",ExportPrefix="风景月历-";
}
}
#endif
