using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Views {
partial class Guide : Window {
    public const string MenuTitle="操作引导教程";
    readonly Print print;
    readonly Image route=new Image{Height=28};
    readonly TextBlock heading=Label("",25,Print.Ink,true),intro=Label("",14,Print.Gray);
    readonly ContentControl body=new ContentControl{VerticalAlignment=VerticalAlignment.Center};
    readonly Button previous,next,skip;
    readonly RadioButton ticket,card;
    readonly Grid choices=new Grid();
    LocationPanel location;
    int page;
    public bool Card {get{return card.IsChecked==true;}}
    const string Accent="#A94632";
    static TextBlock Label(string text,double size,string color,bool bold=false){
        return new TextBlock{Text=text,FontSize=size,Foreground=Print.ColorOf(color),
            FontWeight=bold?FontWeights.Bold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap};
    }
    static Button Command(string text,Action run){
        var button=new Button{Content=text,Height=38,MinWidth=92,Cursor=Cursors.Hand,
            Background=Print.ColorOf("#FFFDF9"),BorderBrush=Print.ColorOf(Print.Line),Foreground=Print.ColorOf(Print.Ink)};
        button.Click+=(s,e)=>run();
        return button;
    }
    public Guide(Print calendar){
        print=calendar;
        Title=MenuTitle+" · "+Edition.Title;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        ResizeMode=ResizeMode.NoResize;SizeToContent=SizeToContent.WidthAndHeight;
        Background=Print.ColorOf(Print.Paper);FontFamily=new FontFamily(Print.Sans);FontSize=14;
        var root=new DockPanel{Width=600,Height=552,Background=Background};
        Content=new Viewbox{Child=root,StretchDirection=StretchDirection.DownOnly,
            MaxWidth=SystemParameters.WorkArea.Width-24,MaxHeight=SystemParameters.WorkArea.Height-56};
        var header=new StackPanel{Margin=new Thickness(30,18,30,0)};
        header.Children.Add(route);
        heading.Margin=new Thickness(0,16,0,6);
        header.Children.Add(heading);header.Children.Add(intro);
        DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);

        var footer=new DockPanel{Margin=new Thickness(30,16,30,22)};
        skip=Command("跳过引导",Close);
        skip.Background=skip.BorderBrush=Brushes.Transparent;
        skip.HorizontalContentAlignment=HorizontalAlignment.Left;
        footer.Children.Add(skip);
        next=Command("下一步",Advance);
        next.IsDefault=true;
        next.Width=110;next.Background=next.BorderBrush=Print.ColorOf(Print.Ink);next.Foreground=Brushes.White;
        DockPanel.SetDock(next,Dock.Right);footer.Children.Add(next);
        previous=Command("上一步",()=>ShowPage(page-1));
        previous.Margin=new Thickness(0,0,12,0);previous.HorizontalAlignment=HorizontalAlignment.Right;
        footer.Children.Add(previous);
        var line=new Border{Child=footer,BorderBrush=Print.ColorOf(Print.Line),BorderThickness=new Thickness(0,1,0,0)};
        DockPanel.SetDock(line,Dock.Bottom);root.Children.Add(line);
        body.Margin=new Thickness(30,0,30,0);root.Children.Add(body);
        choices.ColumnDefinitions.Add(new ColumnDefinition());
        choices.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(18)});
        choices.ColumnDefinitions.Add(new ColumnDefinition());
        ticket=Option("横版机票",Print.W,Print.H,0);
        card=Option("拍立得卡片",Print.CardW,Print.CardH,2);
        (print.B.Card?card:ticket).IsChecked=true;
        KeyDown+=(s,e)=>{if(e.Key==Key.Escape)Close();};
        ShowPage(0);
    }
    RadioButton Option(string name,int width,int height,int column){
        var option=new RadioButton{Content=name,FontWeight=FontWeights.Bold,FontSize=17,
            Foreground=Print.ColorOf(Print.Ink),VerticalContentAlignment=VerticalAlignment.Center,
            HorizontalAlignment=HorizontalAlignment.Center,Cursor=Cursors.Hand};
        var panel=new StackPanel();
        var outline=new System.Windows.Shapes.Rectangle{Width=width*.24,Height=height*.24,RadiusX=4,RadiusY=4,
            StrokeThickness=2,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        panel.Children.Add(new Border{Child=outline,Height=166});
        panel.Children.Add(option);
        var size=Label(width+" × "+height,14,Print.Gray);
        size.HorizontalAlignment=HorizontalAlignment.Center;size.Margin=new Thickness(0,8,0,27);
        panel.Children.Add(size);
        var frame=new Border{Child=panel,CornerRadius=new CornerRadius(10),BorderThickness=new Thickness(2),Cursor=Cursors.Hand};
        Action paint=()=>{
            bool selected=option.IsChecked==true;
            frame.Background=Print.ColorOf(selected?"#F9EDE2":"#FFFDF9");
            frame.BorderBrush=Print.ColorOf(selected?Accent:frame.IsMouseOver?Print.Gray:Print.Line);
            outline.Stroke=option.Foreground=Print.ColorOf(selected?Accent:Print.Ink);
        };
        option.GroupName="Layout";
        option.Checked+=(s,e)=>paint();option.Unchecked+=(s,e)=>paint();
        frame.MouseEnter+=(s,e)=>paint();frame.MouseLeave+=(s,e)=>paint();
        frame.MouseLeftButtonDown+=(s,e)=>{option.Focus();option.IsChecked=true;};
        Grid.SetColumn(frame,column);choices.Children.Add(frame);paint();
        return option;
    }
    public void RefreshLocation(){if(location!=null)location.Refresh();}
    void Advance(){
        if(page==4)Close();else ShowPage(page+1);
    }
    void ShowPage(int index){
        page=index;
        route.Source=print.GuideRoute(page);
        AutomationProperties.SetName(route,"第 "+(page+1)+" 页，共 5 页");
        previous.Visibility=page==0?Visibility.Hidden:Visibility.Visible;
        skip.Visibility=page==4?Visibility.Hidden:Visibility.Visible;
        UpdateNext();
        switch(page){
            case 0:
                heading.Text="选择日历的显示格式";
                intro.Text="两种样式共用同一本月历。右键点击日历，随时可以切换样式。";
                body.Content=choices;
                break;
            case 1:
                heading.Text="从哪里出发？";
                intro.Text="设置出发地后，日历会显示到景点的距离。以后可在「我的位置」里更改。";
                if(location==null)location=new LocationPanel(print.Distance,Accent,UpdateNext);
                body.Content=location;
                break;
            case 2:
                Tip("右键打开菜单","右键点击机票或拍立得，就能切换样式、调整大小或将窗口置顶。",
                    "按住日历拖动来调整位置。按 Esc 隐藏后，单击托盘里的机票图标即可恢复。",
                    "想再看一遍这些提示？右键点击日历或托盘图标，选择「"+MenuTitle+"」。");
                break;
            case 3:
                Tip("点插画翻页，点名称翻面","两种样式都可以点击插画翻到下一天。按 Home 回到今天。",
                    "在拍立得上，点击插画下方的景点名，查看背面的地图和二维码。",
                    "再点背面的名称或按 Esc，就能翻回正面。翻面不会改变日期。");
                break;
            case 4:
                Tip("把喜欢的风景贴进月历","按 M 或点击日历图标打开月历。点格子里的 ＋ 补贴当天或过去的风景。",
                    "隔了几天再打开，每点一次插画就撕下并收藏一张旧票，直到今天。",
                    "右键拍立得也能「收藏到月历」。集齐当月风景后，就能导出 PNG。");
                break;
        }
        if(IsVisible){
            if(page==1)location.FocusSearch();else next.Focus();
        }
    }
    void UpdateNext(){
        next.Content=page==4?"开始使用":page==1&&print.B.Origin==""?"暂不设置":"下一步";
    }
    void Tip(string title,string subtitle,string first,string second){
        heading.Text=title;intro.Text=subtitle;
        var panel=new StackPanel();
        var demo=new Image{Source=print.GuideExample(page),Height=226};
        AutomationProperties.SetName(demo,title+"示意图");
        panel.Children.Add(demo);
        foreach(var text in new[]{first,second}){
            var line=Label(text,14,Print.Ink);
            line.Margin=new Thickness(0,13,0,0);panel.Children.Add(line);
        }
        body.Content=panel;
    }
}

partial class Print {
    public BitmapSource GuideRoute(int page){
        return GuideImage(28,()=>{
            Plane(14,14,Place.ClassicAccent);
            T("D A I L Y   P A S S     /     "+Edition.Title,36,14,12,Ink,Sans,true);
            for(int i=0;i<5;i++){
                double x=344+45*i;
                if(i<4)L(x+7,14,x+38,14,i<page?Place.ClassicAccent:Line,1.3);
                Dot(x,14,3,i<=page?Place.ClassicAccent:Line);
                if(i==page)Dot(x,14,6,null,Place.ClassicAccent,1.4);
            }
        });
    }
    BitmapSource GuideImage(int height,Action draw){
        // Draw the same faces as the widget, without its temporary overlays.
        var original=D;bool enlarged=LargeCode;string hover=Hover;
        try{
            LargeCode=false;Hover="";
            return Render(540,height,2,dc=>{D=dc;draw();});
        }finally{D=original;LargeCode=enlarged;Hover=hover;}
    }
    public BitmapSource GuideExample(int page){
        return GuideImage(226,()=>{
            Box(0,0,540,226,"#DFE7E4",10);
            var sample=B.Days[B.First];
            if(page==2){
                D.PushTransform(new TranslateTransform(24,32));
                D.PushTransform(new ScaleTransform(.56,.56));
                Ticket(sample,false,false);
                D.Pop();D.Pop();
                Box(147,56,197,155,"#21203548",7);
                Box(144,52,197,155,"#FFFDF9",7,Line);
                T("切换为拍立得卡片",161,72,14);
                T("回到今日",161,101,14);T("Home",321,101,14,Gray,Mono,false,1);
                T("风景月历",161,130,14);T("M",321,130,14,Gray,Mono,false,1);
                T("我的位置…",161,159,14);
                Box(150,174,185,27,"#E4ECEB",4);
                T(Guide.MenuTitle,161,187,14,Ink,Sans,true);
                Pointer(282,182);
            }else if(page==3){
                for(int i=0;i<2;i++){
                    D.PushTransform(new TranslateTransform(66+252*i,12));
                    D.PushTransform(new ScaleTransform(.43,.43));
                    if(i==0)PhotoCard(sample,false,false);else CardReverse(sample);
                    var mark=i==0?new Rect(24,381,312,46):new Rect(11,7,256,86);
                    D.DrawRoundedRectangle(null,Stroke(Place.ClassicAccent,4),mark,10,10);
                    D.Pop();D.Pop();
                }
                Pointer(195,188);
                T("翻面",270,95,14,Ink,Sans,true,.5);
                D.DrawGeometry(null,Stroke(Ink,1.6),Geometry.Parse("M 242,114 H 298 L 291,108 M 298,114 L 291,120"));
            }else{
                var days=B.Days.Values.Take(4).ToArray();
                Box(26,24,488,178,Paper,8,Line);
                Calendar(46,41,Ink);T("风 景 月 历",76,49,15,Ink,Sans,true);
                L(26,74,514,74);
                for(int i=0;i<days.Length;i++){
                    var day=days[i];int x=26+i*122;
                    if(i>0)L(x,74,x,202);
                    T(day.Date.ToString("dd"),x+17,91,14,Ink,Mono,true,.5);
                    if(i==Math.Min(2,days.Length-1)){
                        Dot(x+61,135,23,null,day.Accent,1.5);
                        T("＋",x+61,135,28,day.Accent,Sans,false,.5);
                        Pointer(x+71,144);
                    }else{
                        Image(day,x+21,98,80);
                        T(day.Name,x+61,184,12,Ink,Sans,false,.5,112);
                    }
                }
            }
        });
    }
    void Pointer(double x,double y){
        D.PushTransform(new TranslateTransform(x,y));
        D.DrawGeometry(ColorOf(Ink),Stroke("#FFFFFF",1.5),
            Geometry.Parse("M 0,0 L 2,23 8,17 13,27 18,24 13,14 22,13 Z"));
        D.Pop();
    }
}
}
