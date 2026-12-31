using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Views {
// Use a per-user Windows shortcut. Tests supply a private folder instead.
sealed class StartupLink {
    readonly string folder,exe;
    public StartupLink(string directory,string executable){
        folder=directory;exe=executable;
    }
    string LinkPath {
        get {
            if(string.IsNullOrEmpty(folder))throw new IOException("无法找到当前用户的启动文件夹。");
            return Path.Combine(folder,Edition.Id+".lnk");
        }
    }
    public bool Enabled {
        get{return File.Exists(LinkPath)&&string.Equals(ShortcutTarget(false),exe,StringComparison.OrdinalIgnoreCase);}
    }
    public void Set(bool enabled){
        if(!enabled){File.Delete(LinkPath);return;}
        Directory.CreateDirectory(Path.GetDirectoryName(LinkPath));
        ShortcutTarget(true);
        if(!Enabled)throw new IOException("未能保存启动快捷方式。");
    }
    string ShortcutTarget(bool save){
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
        dynamic link=null;
        try{
            link=shell.CreateShortcut(LinkPath);
            if(save){
                link.TargetPath=exe;
                link.WorkingDirectory=Path.GetDirectoryName(exe);
                link.Arguments="";
                link.Description=Edition.Title;
                link.Save();
            }
            return (string)link.TargetPath;
        }finally{
            if(link!=null)Marshal.ReleaseComObject(link);
            Marshal.ReleaseComObject(shell);
        }
    }
}
}
