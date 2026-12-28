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
    readonly DistanceSource source;
    readonly Action changed;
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
    public LocationDialog(Window owner,DistanceSource distance,string accent,Action onChange){
        source=distance;changed=onChange;
        Title="我的位置 · 每日风景日历";Owner=owner;ShowInTaskbar=false;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Width=460;SizeToContent=SizeToContent.Height;ResizeMode=ResizeMode.NoResize;
        Background=Print.ColorOf(Print.Paper);FontFamily=new FontFamily(Print.Sans);FontSize=14;
        var panel=new StackPanel{Margin=new Thickness(22,18,22,20)};
        Content=panel;
        var top=new DockPanel();
        locate=Command("自动定位",()=>{source.Locate();Refresh();changed();});
        DockPanel.SetDock(locate,Dock.Right);top.Children.Add(locate);
        var title=Label("我的位置",21,Print.Ink);title.FontWeight=FontWeights.Bold;
        top.Children.Add(title);panel.Children.Add(top);
        status=Label("",14,accent);status.Margin=new Thickness(0,10,0,7);
        panel.Children.Add(status);
        panel.Children.Add(Label("开启自动定位后，每次启动时读取一次 Windows 位置。日历不保存定位坐标，距离在本机计算。",12,Print.Gray));
        panel.Children.Add(new Separator{Margin=new Thickness(0,15,0,13)});
        panel.Children.Add(Label("手动选择出发城市",15,Print.Ink));
        search=new TextBox{Padding=new Thickness(8,6,8,6),Margin=new Thickness(0,8,0,6),
            BorderBrush=Print.ColorOf(Print.Line),MaxLength=80};
        panel.Children.Add(search);
        count=Label("",12,Print.Gray);
        panel.Children.Add(count);
        results=new ListBox{Height=Math.Max(100,Math.Min(224,SystemParameters.WorkArea.Height-420)),
            FontSize=14,Foreground=Print.ColorOf(Print.Ink),BorderBrush=Print.ColorOf(Print.Line),
            Margin=new Thickness(0,6,0,15)};
        var itemStyle=new Style(typeof(ListBoxItem));
        itemStyle.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(7,5,7,5)));
        results.ItemContainerStyle=itemStyle;
        panel.Children.Add(results);
        var bottom=new DockPanel();
        var off=Command("关闭距离显示",()=>{source.Select(null);changed();Close();});
        bottom.Children.Add(off);
        use=Command("使用所选城市",Choose);
        use.HorizontalAlignment=HorizontalAlignment.Right;
        use.Background=Print.ColorOf(Print.Ink);use.Foreground=Brushes.White;
        bottom.Children.Add(use);panel.Children.Add(bottom);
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
        KeyDown+=(s,e)=>{
            if(e.Key==Key.Escape)Close();
            if(e.Key==Key.Enter&&(search.IsKeyboardFocused||results.IsKeyboardFocusWithin))Choose();
        };
        Loaded+=(s,e)=>search.Focus();
        Filter();Refresh();
    }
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
        source.Select(city);changed();Close();
    }
}
}
