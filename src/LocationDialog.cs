using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Views {
class LocationDialog : Window {
    readonly LocationPanel panel;
    public LocationDialog(Window owner,DistanceSource distance,string accent,Action onChange){
        Title="我的位置 · "+Edition.Title;Owner=owner;ShowInTaskbar=false;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Width=460;SizeToContent=SizeToContent.Height;ResizeMode=ResizeMode.NoResize;
        Background=Print.ColorOf(Print.Paper);FontFamily=new FontFamily(Print.Sans);FontSize=14;
        panel=new LocationPanel(distance,accent,onChange,Close){Margin=new Thickness(22,18,22,20)};
        Content=panel;
        KeyDown+=(s,e)=>{if(e.Key==Key.Escape)Close();};
        Loaded+=(s,e)=>panel.FocusSearch();
    }
    public void Refresh(){panel.Refresh();}
}

class LocationPanel : StackPanel {
    readonly DistanceSource source;
    readonly Action changed,confirmed;
    readonly TextBlock status;
    readonly TextBox search;
    readonly ListBox results;
    readonly Button locate,use;
    readonly TextBlock count;
    readonly List<City> cities=new List<City>();
    static TextBlock Label(string text,double size,string color){
        return new TextBlock{Text=text,FontSize=size,Foreground=Print.ColorOf(color),
            TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
    }
    static Button Command(string text,Action run){
        var button=new Button{Content=text,Padding=new Thickness(13,6,13,6),Cursor=Cursors.Hand,
            Background=Print.ColorOf("#FFFDF9"),BorderBrush=Print.ColorOf(Print.Line),Foreground=Print.ColorOf(Print.Ink)};
        button.Click+=(s,e)=>run();
        return button;
    }
    public LocationPanel(DistanceSource distance,string accent,Action onChange,Action onConfirm=null){
        source=distance;changed=onChange;confirmed=onConfirm;
        bool embedded=confirmed==null;
        var top=new DockPanel();
        locate=Command("自动定位",()=>{source.Locate();Refresh();changed();});
        DockPanel.SetDock(locate,Dock.Right);top.Children.Add(locate);
        Children.Add(top);
        status=Label("",14,accent);
        if(embedded)top.Children.Add(status);
        else{
            var title=Label("我的位置",21,Print.Ink);title.FontWeight=FontWeights.Bold;
            top.Children.Add(title);
            status.Margin=new Thickness(0,10,0,7);
            Children.Add(status);
        }
        Children.Add(Label("开启自动定位后，每次启动时读取一次 Windows 位置。日历不保存定位坐标，距离在本机计算。",12,Print.Gray));
        Children.Add(new Separator{Margin=new Thickness(0,12,0,10)});
        Children.Add(Label("手动选择出发城市",15,Print.Ink));
        search=new TextBox{Padding=new Thickness(8,6,8,6),Margin=new Thickness(0,8,0,6),
            BorderBrush=Print.ColorOf(Print.Line),MaxLength=80};
        Children.Add(search);
        count=Label("",12,Print.Gray);
        Children.Add(count);
        results=new ListBox{Height=embedded?94:Math.Max(100,Math.Min(224,SystemParameters.WorkArea.Height-420)),
            FontSize=14,Foreground=Print.ColorOf(Print.Ink),BorderBrush=Print.ColorOf(Print.Line),
            Margin=new Thickness(0,6,0,15)};
        var itemStyle=new Style(typeof(ListBoxItem));
        itemStyle.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(7,5,7,5)));
        results.ItemContainerStyle=itemStyle;
        Children.Add(results);
        var bottom=new DockPanel();
        var off=Command("关闭距离显示",()=>Select(null));
        bottom.Children.Add(off);
        use=Command("使用所选城市",Choose);
        use.HorizontalAlignment=HorizontalAlignment.Right;
        use.Background=Print.ColorOf(Print.Ink);
        use.IsEnabledChanged+=(s,e)=>use.Foreground=Print.ColorOf(use.IsEnabled?"#FFFFFF":Print.Gray);
        bottom.Children.Add(use);Children.Add(bottom);
        try{cities=City.Read().ToList();}
        catch(IOException){}catch(UnauthorizedAccessException){}
        search.TextChanged+=(s,e)=>Filter();
        search.PreviewKeyDown+=(s,e)=>{
            if(e.Key==Key.Down&&results.Items.Count>0){results.Focus();results.SelectedIndex=0;e.Handled=true;}
        };
        results.SelectionChanged+=(s,e)=>use.IsEnabled=results.SelectedItem!=null;
        results.MouseDoubleClick+=(s,e)=>{
            if(ItemsControl.ContainerFromElement(results,e.OriginalSource as DependencyObject) is ListBoxItem)Choose();
        };
        PreviewKeyDown+=(s,e)=>{
            if(e.Key==Key.Enter&&(search.IsKeyboardFocused||results.IsKeyboardFocusWithin)){Choose();e.Handled=true;}
        };
        Filter();Refresh();
    }
    public void FocusSearch(){search.Focus();}
    public void Refresh(){
        status.Text=source.Status;
        locate.IsEnabled=!source.Locating;
        locate.Content=source.Locating?"定位中…":source.Automatic?"重新定位":"自动定位";
    }
    void Filter(){
        var matches=City.Search(cities,search.Text).ToList();
        results.ItemsSource=matches;
        use.IsEnabled=false;
        if(matches.Count>0){
            results.ScrollIntoView(matches[0]);
            if(search.Text.Trim().Length>0)results.SelectedIndex=0;
        }
        count.Text=cities.Count==0?"无法读取 data/cities.tsv，请检查城市文件":
            matches.Count==0?"没有找到城市，请尝试其他名称或附近城市":
            search.Text.Trim().Length==0?"输入城市名或拼音搜索，双击城市即可使用":"找到 "+matches.Count+" 项，按回车使用所选城市";
    }
    void Choose(){
        City city=results.SelectedItem as City;
        if(city==null)return;
        Select(city);
    }
    void Select(City city){
        source.Select(city);Refresh();changed();
        if(confirmed!=null)confirmed();
    }
}
}
