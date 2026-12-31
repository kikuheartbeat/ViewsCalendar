using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Tray=System.Windows.Forms;

namespace Views {
class Widget : FrameworkElement {
    Book b;
    Print print;
    Window win;
    readonly Canvas surface=new Canvas();
    double leftMargin,topMargin;
    DateTime month;
    DateTime? browsing;
    DateTime Page {get{return browsing??b.Shown;}}
    bool album,fromAlbum;
    Point pressPoint,pressWindow;
    string pressedAction;
    bool dragging;
    enum Transition {None,Turn,Reverse,Tear,Flip}
    Transition effect;
    bool animating {get{return effect!=Transition.None;}}
    int queued;
    DispatcherTimer timer=new DispatcherTimer();
    Stopwatch motion=new Stopwatch();
    BitmapSource oldTicket,newTicket;
    CardTurn cardTurn;
    Geometry[] halves;
    Tray.NotifyIcon tray;
    readonly StartupLink startup=new StartupLink(Environment.GetFolderPath(Environment.SpecialFolder.Startup),
        System.Reflection.Assembly.GetExecutingAssembly().Location);
    LocationDialog locationDialog;
    Guide guide;
    const int pad=16;
    public Widget(Book book,Window window){
        win=window;b=book;print=new Print(b);month=Book.Month(b.Shown);halves=CutEdges();
        Focusable=true;RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
        win.Title=Edition.Title+" · Daily Pass";win.WindowStyle=WindowStyle.None;win.AllowsTransparency=true;
        win.Background=Brushes.Transparent;win.ResizeMode=ResizeMode.NoResize;
        win.ShowInTaskbar=false;win.Topmost=b.Pin;win.WindowStartupLocation=WindowStartupLocation.Manual;
        surface.Children.Add(this);
        win.Content=new Viewbox{Child=surface};
        Fit();
        win.KeyDown+=(s,e)=>{
            SyncClock(DateTime.Now);
            if(pressedAction!=null&&e.Key==Key.Escape){CancelPress();return;}
            if(e.Key==Key.Escape){
                if(!animating){if(print.LargeCode)DoAction("qr");else if(print.CardBack)Flip();else if(album||browsing.HasValue)Back();else win.Hide();}
            }else if(e.Key==Key.M)OpenAlbum();
            else if(e.Key==Key.Home)GoToday();
            else if(album){
                if(e.Key==Key.Right)ChangeMonth(1);
                if(e.Key==Key.Left)ChangeMonth(-1);
            }else if(e.Key==Key.Right||e.Key==Key.Space||e.Key==Key.Left){
                if(!e.IsRepeat)NextPage(e.Key==Key.Left?-1:1);
            }
        };
        win.Closed+=(s,e)=>{timer.Stop();print.Distance.Dispose();CompositionTarget.Rendering-=Frame;if(tray!=null)tray.Dispose();Persist();};
        timer.Interval=TimeSpan.FromSeconds(1);
        timer.Tick+=(s,e)=>{
            SyncClock(DateTime.Now);
            if(print.Distance.Poll()){
                if(locationDialog!=null)locationDialog.Refresh();
                if(guide!=null)guide.RefreshLocation();
                ResetHover();InvalidateVisual();
            }
        };
        timer.Start();
    }
    public void InstallTray(){
        var icon=System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);
        tray=new Tray.NotifyIcon{Text=Edition.Title,Icon=icon,Visible=true};
        var menu=new Tray.ContextMenuStrip();
        menu.Items.Add("显示日历",null,(s,e)=>Restore());
        menu.Items.Add("打开月历",null,(s,e)=>{Restore();if(!animating&&guide==null&&locationDialog==null)OpenAlbum();});
        menu.Items.Add("我的位置…",null,(s,e)=>{Restore();if(guide==null)EditLocation();});
        menu.Items.Add(Guide.MenuTitle,null,(s,e)=>{Restore();if(locationDialog==null)ShowGuide();});
        var auto=new Tray.ToolStripMenuItem("开机自启动");
        var enable=new Tray.ToolStripMenuItem("开启",null,(s,e)=>SetStartup(true));
        var disable=new Tray.ToolStripMenuItem("关闭",null,(s,e)=>SetStartup(false));
        auto.DropDownItems.Add(enable);auto.DropDownItems.Add(disable);
        auto.DropDownOpening+=(s,e)=>{bool? active=StartupStatus();enable.Checked=active==true;disable.Checked=active==false;};
        menu.Items.Add(auto);
        menu.Items.Add("退出",null,(s,e)=>win.Close());
        tray.ContextMenuStrip=menu;
        tray.MouseClick+=(s,e)=>{if(e.Button==Tray.MouseButtons.Left)Restore();};
    }
    public void Restore(){
        if(guide!=null){guide.Activate();return;}
        if(locationDialog!=null){locationDialog.Activate();return;}
        win.Show();win.Activate();Focus();InvalidateVisual();
    }
    void Persist(){
        try{b.Save();}catch(Exception ex){MessageBox.Show("暂时无法保存收藏和位置。\n"+ex.Message,win.Title);}
    }
    bool? StartupStatus(){
        try{return startup.Enabled;}
        catch(Exception){return null;}
    }
    void SetStartup(bool enabled){
        try{startup.Set(enabled);}
        catch(Exception ex){MessageBox.Show("无法更改开机自启动设置。\n"+ex.Message,win.Title,MessageBoxButton.OK,MessageBoxImage.Warning);}
    }
    int DisplayW {get{return album?Print.W:print.PageWidth;}}
    int DisplayH {get{return album?Print.MH:print.PageHeight;}}
    void SwitchLayout(){
        if(animating)return;
        b.Card=!b.Card;
        print.CardBack=false;album=false;
        halves=CutEdges();
        Fit(true);Persist();
    }
    void Fit(bool reveal=false){
        CancelPress();
        Width=DisplayW+2*pad;Height=DisplayH+2*pad;
        Rect area=SystemParameters.WorkArea;
        double scale=Math.Min(b.Zoom,Math.Min(area.Width/Width,area.Height/Height));
        double visibleWidth=Width*scale,visibleHeight=Height*scale;
        double x=Double.IsNaN(b.X)?area.Right-visibleWidth-24:b.X;
        double y=Double.IsNaN(b.Y)?area.Y+28:b.Y;
        // A drop may leave part of the paper off screen. Keep a grip within reach.
        var bounds=new Rect(SystemParameters.VirtualScreenLeft,SystemParameters.VirtualScreenTop,SystemParameters.VirtualScreenWidth,SystemParameters.VirtualScreenHeight);
        if(!bounds.IntersectsWith(new Rect(x,y,visibleWidth,visibleHeight))){
            x=area.Right-visibleWidth-12;y=area.Top+12;
        }
        if(reveal&&area.Contains(new Point(x+35,y+40))){
            x=Math.Max(area.Left,Math.Min(x,area.Right-visibleWidth));
            y=Math.Max(area.Top,Math.Min(y,area.Bottom-visibleHeight));
        }
        x=Math.Max(bounds.Left+64-visibleWidth,Math.Min(x,bounds.Right-64));
        y=Math.Max(bounds.Top+64-visibleHeight,Math.Min(y,bounds.Bottom-64));
        // Windows caps the native window size. Trim only animation space so the
        // Viewbox never scales the paper down or shifts it when the drag ends.
        double spareX=Math.Max(0,SystemParameters.PrimaryScreenWidth-visibleWidth);
        double spareY=Math.Max(0,SystemParameters.PrimaryScreenHeight-visibleHeight);
        double right=album?0:Math.Min(spareX,(b.Card?88:CardTurn.ExtraRight)*scale);
        double bottom=album?0:Math.Min(spareY,CardTurn.ExtraBottom*scale);
        leftMargin=album?0:Math.Min(spareX-right,Math.Max(0,Math.Min(x-bounds.Left,(b.Card?150:CardTurn.ExtraLeft)*scale)));
        topMargin=album?0:Math.Min(spareY-bottom,Math.Max(0,Math.Min(y-bounds.Top,(b.Card?225:CardTurn.ExtraTop)*scale)));
        Canvas.SetLeft(this,leftMargin/scale);Canvas.SetTop(this,topMargin/scale);
        surface.Width=Width+(leftMargin+right)/scale;
        surface.Height=Height+(topMargin+bottom)/scale;
        win.Width=surface.Width*scale;win.Height=surface.Height*scale;
        win.Left=x-leftMargin;win.Top=y-topMargin;
        ResetHover();InvalidateVisual();
    }
    void SyncClock(DateTime now){
        bool rollover=now.Date!=b.Today;
        if(!rollover&&now.Minute==print.Now.Minute&&now.Hour==print.Now.Hour)return;
        if(rollover){
            CancelPress();
            StopEffect();
            browsing=null;fromAlbum=false;print.CardBack=false;
            b.Tick(now);
            ResetHover();
        }
        print.Now=now;InvalidateVisual();
    }
    void Stamp(DateTime day){
        if(b.Collect(day))Persist();
        InvalidateVisual();
    }
    void OpenAlbum(){
        if(effect==Transition.Tear)return;
        StopEffect();
        if(!album)month=Book.Month(Page);
        print.CardBack=false;album=true;Fit(true);
    }
    void Back(){
        if(album){album=false;Fit();}
        else if(fromAlbum)OpenAlbum();
        else GoToday();
    }
    void Preview(DateTime day){
        if(!b.Days.ContainsKey(day))return;
        browsing=day==b.Shown?(DateTime?)null:day;
        fromAlbum=true;album=false;Fit();
    }
    void GoToday(){
        if(effect==Transition.Tear)return;
        StopEffect();
        fromAlbum=false;print.CardBack=false;
        if(album){album=false;Fit();}
        if(b.Pending){
            browsing=null;
            Tear();
        }else if(browsing.HasValue)Turn(b.Shown,true);
    }
    void ChangeMonth(int n){
        var target=month.AddMonths(n);
        if(target>=Book.Month(b.First)&&target<=Book.Month(b.Last))month=target;
        print.Hover="";InvalidateVisual();
    }
    void Export(){
        if(!b.Complete(month))return;
        var dialog=new Microsoft.Win32.SaveFileDialog{Filter="PNG 图片|*.png",FileName=Edition.ExportPrefix+month.ToString("yyyy-MM")+".png"};
        if(dialog.ShowDialog(win)==true){
            try{print.Export(dialog.FileName,month,b.Days[Page].Accent);}
            catch(Exception ex){MessageBox.Show("导出失败，"+ex.Message);}
        }
    }
    void EditLocation(){
        if(locationDialog!=null){locationDialog.Activate();return;}
        locationDialog=new LocationDialog(win,print.Distance,b.Days[Page].Accent,()=>{
            ResetHover();InvalidateVisual();Persist();
        });
        try{locationDialog.ShowDialog();}
        finally{locationDialog=null;}
    }
    void ShowGuide(){
        if(guide!=null||animating)return;
        guide=new Guide(print);
        if(win.IsVisible){guide.Owner=win;guide.ShowInTaskbar=false;}
        try{
            guide.ShowDialog();
            if(guide.Card!=b.Card)SwitchLayout();
            else{ResetHover();InvalidateVisual();Persist();}
        }finally{guide=null;}
    }
    void More(){
        var menu=new ContextMenu{FontFamily=new FontFamily(Print.Sans),FontSize=14};
        Action<string,Action> add=(text,act)=>{var item=new MenuItem{Header=text};item.Click+=(s,e)=>act();menu.Items.Add(item);};
        add(b.Card?"切换为机票":"切换为拍立得卡片",SwitchLayout);
        if(b.Card&&!album){
            add(print.CardBack?"查看卡片正面":"查看卡片背面",Flip);
            if(Page<=b.Shown&&Page<=b.Today&&!b.Saved.Contains(Page))
                add("收藏到月历",()=>Stamp(Page));
        }
        menu.Items.Add(new Separator());
        add(b.Pending?"继续撕页    Home":"回到今日    Home",GoToday);
        add("风景月历    M",OpenAlbum);
        add("我的位置…",EditLocation);
        add(Guide.MenuTitle,ShowGuide);
        menu.Items.Add(new Separator());
        add(b.Pin?"取消置顶":"窗口置顶",()=>{win.Topmost=b.Pin=!b.Pin;Persist();});
        var auto=new MenuItem{Header="开机自启动"};
        var enable=new MenuItem{Header="开启"};
        var disable=new MenuItem{Header="关闭"};
        enable.Click+=(s,e)=>SetStartup(true);
        disable.Click+=(s,e)=>SetStartup(false);
        auto.Items.Add(enable);auto.Items.Add(disable);
        auto.SubmenuOpened+=(s,e)=>{bool? active=StartupStatus();enable.IsChecked=active==true;disable.IsChecked=active==false;};
        menu.Items.Add(auto);
        foreach(double z in new[]{.7,.85,1,1.15,1.3}){
            double size=z;add((Math.Abs(b.Zoom-z)<.01?"✓  ":"    ")+(int)Math.Round(z*100)+"%",()=>{b.Zoom=size;Fit(true);Persist();});
        }
        menu.Items.Add(new Separator());
        add("隐藏到托盘    Esc",()=>win.Hide());add("退出日历",()=>win.Close());
        menu.PlacementTarget=this;menu.IsOpen=true;
    }
    string Hit(Point pt){
        double x=pt.X-pad,y=pt.Y-pad;
        if(x<0||y<0||x>DisplayW||y>DisplayH)return "";
        if(album){
            if(y<70){
                if(x>735)return "return";
                if(x>=290&&x<=345&&month>Book.Month(b.First))return "prev";
                if(x>=525&&x<=583&&month<Book.Month(b.Last))return "next";
            }
            if(Print.OverProgress(month,x,y))return "progress";
            if(y>592&&x>=690&&b.Complete(month))return "export";
            if(x>=36&&x<834&&y>=112&&y<582){
                int off=((int)month.DayOfWeek+6)%7,total=DateTime.DaysInMonth(month.Year,month.Month);
                int k=(int)((y-112)*((off+total+6)/7)/470)*7+(int)((x-36)/114)-off;
                if(k>=0&&k<total&&b.Days.ContainsKey(month.AddDays(k)))return "day"+k;
            }
        }else{
            if(b.Card)return print.CardHit(b.Days[Page],x,y,browsing.HasValue);
            if(print.LargeCode)return "qr";
            if(print.BarcodeBox.Contains(new Point(x,y)))return "barcode";
            if(b.Origin!=""&&x>=353&&x<=473&&y>=237&&y<=274)return "distance";
            if(Math.Abs(y-Print.IconY)<=19){
                if(Math.Abs(x-Print.CalendarX)<=18)return "month";
                if(browsing.HasValue&&Math.Abs(x-Print.TodayX)<=18)return "today";
            }
            return "page";
        }
        return "";
    }
    void ResetHover(){print.Hover="";Cursor=Cursors.Arrow;ToolTip=null;}
    Point ScreenPoint(MouseEventArgs e){
        // Window positions use desktop DIPs, independent of the ticket's Viewbox zoom.
        var fromPixels=PresentationSource.FromVisual(win).CompositionTarget.TransformFromDevice;
        return fromPixels.Transform(win.PointToScreen(e.GetPosition(win)));
    }
    void BeginPress(string action,Point screen){
        pressedAction=action;pressPoint=screen;
        pressWindow=new Point(win.Left,win.Top);
    }
    void MovePress(Point screen){
        var delta=screen-pressPoint;
        if(!dragging){
            if(Math.Abs(delta.X)<SystemParameters.MinimumHorizontalDragDistance&&
               Math.Abs(delta.Y)<SystemParameters.MinimumVerticalDragDistance)return;
            dragging=true;ResetHover();Cursor=Cursors.SizeAll;
        }
        // DragMove constrains the invisible animation canvas at the desktop edge.
        // Let that canvas move off screen and refit it only after release.
        win.Left=pressWindow.X+delta.X;
        win.Top=pressWindow.Y+delta.Y;
    }
    void EndPress(Point screen,string action){
        MovePress(screen);
        bool moved=dragging,click=action==pressedAction;
        dragging=false;
        CancelPress();
        if(moved){
            b.X=win.Left+leftMargin;b.Y=win.Top+topMargin;
            Fit();Persist();
        }else if(click)DoAction(action);
    }
    void CancelPress(){
        pressedAction=null;
        if(dragging){
            dragging=false;
            win.Left=pressWindow.X;win.Top=pressWindow.Y;
            ResetHover();
        }
        if(IsMouseCaptured)ReleaseMouseCapture();
    }
    protected override void OnMouseMove(MouseEventArgs e){
        var pt=e.GetPosition(this);
        if(pressedAction!=null){
            if(e.LeftButton==MouseButtonState.Pressed)MovePress(ScreenPoint(e));
            return;
        }
        if(animating)return;
        string hover=Hit(pt);
        if(hover==print.Hover)return;
        print.Hover=hover;Cursor=hover==""||hover=="progress"||hover=="back"?Cursors.Arrow:Cursors.Hand;
        string tip=null;
        if(hover=="page"&&b.Pending&&!browsing.HasValue)tip=b.Card?"撕下并收藏这张旧卡":"撕下并收藏这张旧票";
        if(hover=="flip")tip=print.CardBack?"点击名称翻回正面":"点击名称查看地图、距离和二维码";
        if(hover=="qr"&&!print.LargeCode)tip="点击放大二维码，扫码查看卡片信息";
        if(hover=="barcode")tip="点击条形码，显示当天的二维码";
        if(hover=="month")tip="打开月历  M";
        if(hover=="today")tip=b.Pending?"继续撕页  Home":"回到今日  Home";
        if(hover=="distance")tip=print.Distance.Status+"\n"+(print.Distance.Ready?print.Distance.Label(b.Days[Page]).Replace(" km"," 公里")+"，大圆距离，非实际航程。\n":"")+"点击设置出发地";
        if(hover.StartsWith("day")){
            var d=month.AddDays(int.Parse(hover.Substring(3)));
            tip=b.Days[d].Name+"  ·  "+(d>b.Shown||d>b.Today?"仅预览":b.Saved.Contains(d)?"查看票面":"贴入月历");
        }
        ToolTip=tip;InvalidateVisual();
    }
    protected override void OnMouseLeave(MouseEventArgs e){ResetHover();InvalidateVisual();}
    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e){if(!animating){CancelPress();More();}}
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e){
        if(effect==Transition.Tear||effect==Transition.Flip)return;
        SyncClock(DateTime.Now);
        Focus();
        if(CaptureMouse())BeginPress(Hit(e.GetPosition(this)),ScreenPoint(e));
    }
    protected override void OnLostMouseCapture(MouseEventArgs e){CancelPress();}
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e){
        if(pressedAction!=null)EndPress(ScreenPoint(e),Hit(e.GetPosition(this)));
    }
    void DoAction(string action){
        if(action.StartsWith("day")){
            var d=month.AddDays(int.Parse(action.Substring(3)));
            if(d<=b.Shown&&d<=b.Today&&!b.Saved.Contains(d))Stamp(d);else Preview(d);
            return;
        }
        switch(action){
            case "flip":Flip();break;
            case "barcode":case "qr":print.LargeCode=!print.LargeCode;ResetHover();InvalidateVisual();break;
            case "distance":EditLocation();break;
            case "month":OpenAlbum();break;
            case "return":Back();break;
            case "prev":ChangeMonth(-1);break;
            case "next":ChangeMonth(1);break;
            case "export":Export();break;
            case "today":GoToday();break;
            case "page":NextPage(1);break;
        }
    }
    Geometry[] CutEdges(){
        Geometry[] edges=new Geometry[2];
        for(int side=0;side<2;side++){
            double x=side==0?-1:print.PageWidth+1;var rand=new Random(86);
            StreamGeometry shape=new StreamGeometry();
            using(var ctx=shape.Open()){
                ctx.BeginFigure(new Point(x,-1),true,true);
                for(int y=-1;y<=print.PageHeight+2;y+=3)ctx.LineTo(new Point(print.TearX+rand.NextDouble()*4-2,y),true,false);
                ctx.LineTo(new Point(x,print.PageHeight+2),true,false);
            }
            shape.Freeze();edges[side]=shape;
        }
        return edges;
    }
    BitmapSource Shot(DateTime day,bool preview,bool ready){
        return Print.Render(print.PageWidth,print.PageHeight,1.5,dc=>{print.D=dc;print.DailyPage(b.Days[day],preview,ready);});
    }
    void Flip(){
        if(!b.Card||animating||album)return;
        ResetHover();
        bool ready=!browsing.HasValue&&b.Pending;
        oldTicket=Shot(Page,browsing.HasValue,ready);
        print.CardBack=!print.CardBack;
        newTicket=Shot(Page,browsing.HasValue,ready);
        StartEffect(Transition.Flip);
    }
    void NextPage(int direction){
        if(album||effect==Transition.Tear||b.Days.Count<2)return;
        if(animating){queued+=direction;return;}
        if(!browsing.HasValue&&b.Pending){Tear();return;}
        var page=Page;
        DateTime target=direction>0
            ? (page==b.Last?b.First:b.Days.Keys.First(d=>d>page))
            : (page==b.First?b.Last:b.Days.Keys.Last(d=>d<page));
        Turn(target,direction<0);
    }
    // Browsing is transient. Only tearing changes the persisted daily ticket.
    void Turn(DateTime target,bool reverse){
        ResetHover();
        oldTicket=Shot(Page,browsing.HasValue,false);
        print.CardBack=false;
        browsing=target==b.Shown?(DateTime?)null:target;
        newTicket=Shot(target,browsing.HasValue,!browsing.HasValue&&b.Pending);
        cardTurn=new CardTurn(oldTicket,newTicket,reverse,print.PageOutline);
        StartEffect(reverse?Transition.Reverse:Transition.Turn);
    }
    void Tear(){
        if(!b.Pending||animating)return;
        ResetHover();
        oldTicket=Shot(b.Shown,false,true);
        print.CardBack=false;
        b.Collect(b.Shown);b.Advance();Persist();
        fromAlbum=false;browsing=null;
        newTicket=Shot(b.Shown,false,b.Pending);
        StartEffect(Transition.Tear);
    }
    void StartEffect(Transition next){
        effect=next;motion.Restart();CompositionTarget.Rendering+=Frame;InvalidateVisual();
    }
    const double TurnDuration=570,FlipDuration=420;
    void Frame(object sender,EventArgs e){
        if(motion.Elapsed.TotalMilliseconds>=(effect==Transition.Tear?880:effect==Transition.Flip?FlipDuration:TurnDuration))FinishEffect();
        InvalidateVisual();
    }
    void StopEffect(){
        queued=0;effect=Transition.None;motion.Stop();CompositionTarget.Rendering-=Frame;
        oldTicket=newTicket=null;cardTurn=null;InvalidateVisual();
    }
    void FinishEffect(){
        int remaining=queued;
        StopEffect();
        if(remaining!=0){
            int step=Math.Sign(remaining);
            NextPage(step);
            if(effect==Transition.Turn||effect==Transition.Reverse)queued=remaining-step;
        }
    }
    void PaintTurn(DrawingContext dc,double ms){
        cardTurn.Draw(dc,ms/TurnDuration);
    }
    public static void TestActions(DateTime first){
        string state=System.IO.Path.Combine(Book.Root,"preview","turn-"+Guid.NewGuid()+".ini");
        var model=new Book(first,state);
        model.Save();
        var w=new Widget(model,new Window());
        Action<int,int> click=(x,y)=>w.DoAction(w.Hit(new Point(x+pad,y+pad)));
        Action<bool,string> check=(ok,label)=>{if(!ok)throw new Exception(label);};
        var area=SystemParameters.WorkArea;
        model.X=area.Right-180;model.Y=area.Bottom-160;
        w.Fit();
        check(Math.Abs(w.win.Left+w.leftMargin-model.X)<.01&&Math.Abs(w.win.Top+w.topMargin-model.Y)<.01,
            "partially visible ticket snapped back after drop");
        foreach(bool card in new[]{false,true}){
            model.Card=card;
            foreach(double zoom in new[]{.7,.85,1,1.15,1.3}){
                model.Zoom=zoom;
                model.X=area.Left+50;model.Y=area.Top+area.Height*.6;
                w.Fit();
                check(w.win.Height<=SystemParameters.PrimaryScreenHeight+.01&&w.win.Width<=SystemParameters.PrimaryScreenWidth+.01,
                    "animation margins fit the native window");
                double top=area.Top+3;
                var start=new Point(model.X+90,model.Y+70);
                var end=new Point(start.X+30,top+70);
                w.BeginPress("page",start);
                w.MovePress(end);
                check(Math.Abs(w.win.Top+w.topMargin-top)<.01,"drag past transparent top margin");
                w.EndPress(end,"page");
                check(!w.animating&&Math.Abs(w.win.Top+w.topMargin-top)<.01&&Math.Abs(w.win.Left+w.leftMargin-end.X+90)<.01,
                    "release at top without turning or jumping");
                var saved=new Book(first,state);
                check(Math.Abs(saved.Y-top)<.01&&Math.Abs(saved.X-area.Left-80)<.01,"restart at drop location");
                w.BeginPress("month",end);
                w.MovePress(start);
                w.CancelPress();
                check(!w.album&&Math.Abs(w.win.Top+w.topMargin-top)<.01,"cancel drag over calendar icon");
            }
        }
        model.Card=false;model.Zoom=1;model.X=model.Y=double.NaN;w.Fit();
        w.OpenAlbum();
        w.BeginPress("day24",new Point(250,350));
        w.EndPress(new Point(250,150),"day24");
        check(w.album&&!model.Saved.Any(),"drag over date does not collect");
        w.BeginPress("return",new Point(250,150));
        w.EndPress(new Point(250,150),"return");
        check(!w.album,"click without dragging still works");
        model.X=model.Y=double.NaN;w.Fit();w.Persist();
        var distancePoint=new Point(390+pad,255+pad);
        check(w.Hit(distancePoint)=="page","original ticket without distance");
        check(w.Hit(new Point(420+pad,255+pad))=="barcode","wide barcode when distance off");
        check(w.Hit(new Point(520+pad,200+pad))=="page","no QR above barcode");
        click(420,255);
        check(w.print.LargeCode&&w.Page==first&&!w.animating,"ticket QR opens without turning");
        click(110,130);
        check(!w.print.LargeCode&&w.Page==first&&!w.animating,"ticket QR dismiss");
        w.print.Distance.Select(City.Search(City.Read(),"上海").First());
        check(w.Hit(distancePoint)=="distance","click distance");
        check(w.Hit(new Point(520+pad,250+pad))=="barcode","narrow barcode with distance");
        click(520,250);
        check(w.print.LargeCode&&w.Page==first&&!w.animating,"barcode opens with distance");
        click(390,255);
        check(!w.print.LargeCode&&!w.animating,"dismiss QR over distance");
        w.print.Distance.Select(null);
        click(580,135);
        check(w.effect==Transition.Turn&&w.Page==first.AddDays(1),"next day");
        Print.Save("preview/turn.png",Print.Render(Proof.FrameWidth,Proof.FrameHeight,1,dc=>{
            dc.PushTransform(new TranslateTransform(Proof.FrameLeft,Proof.FrameTop));w.PaintTurn(dc,TurnDuration*.55);dc.Pop();
        }));
        Print.Save("preview/browse.png",w.newTicket);
        Proof.TurnPreview(w.cardTurn,new CardTurn(w.newTicket,w.oldTicket,true,w.print.Outline()));
        click(85,110);click(720,160);
        w.FinishEffect();w.FinishEffect();w.FinishEffect();
        check(!w.animating&&w.Page==first.AddDays(3)&&model.Shown==first&&!model.Saved.Any(),"consecutive turns");
        w.Persist();
        var reopened=new Book(first,state);
        check(reopened.Shown==first&&!reopened.Pending&&!reopened.Saved.Any(),"restart after browsing");
        click(Print.TodayX,Print.IconY);
        check(w.effect==Transition.Reverse&&w.Page==first&&!w.browsing.HasValue,"home");
        Print.Render(Print.W,Print.H,1,dc=>w.PaintTurn(dc,210));w.FinishEffect();
        w.NextPage(-1);w.FinishEffect();
        check(w.Page==model.Last,"previous page wraps");
        click(220,100);w.FinishEffect();
        check(w.Page==first&&!model.Saved.Any(),"wrap at end");
        click(710,170);w.SyncClock(first.AddDays(1));
        check(w.Page==first&&model.Pending&&!w.animating,"midnight during turn");
        click(512,255);click(432,100);
        check(!w.print.LargeCode&&model.Pending&&!model.Saved.Any(),"ticket QR does not tear or collect");
        click(99,131);
        check(w.effect==Transition.Tear&&!model.Pending&&model.Shown==first.AddDays(1),"first click tears");
        Print.Save("preview/tear.png",Print.Render(Print.W,Print.H,1,dc=>w.PaintTear(dc,440)));
        click(721,144);w.FinishEffect();
        check(model.Saved.SetEquals(new[]{first})&&w.Page==model.Shown,"one tear only");
        reopened=new Book(first.AddDays(1),state);
        check(!reopened.Pending&&reopened.Saved.SetEquals(new[]{first})&&reopened.Shown==first.AddDays(1),"restart after tear");
        click(730,140);w.FinishEffect();
        check(w.Page==first.AddDays(2)&&model.Saved.Count==1,"same day turns only");
        click(Print.CalendarX,Print.IconY);
        check(w.album&&model.Saved.Count==1,"open album no stamp");
        check(w.Hit(new Point(435+pad,620+pad))=="progress","centered collection hover");
        check(w.Hit(new Point(92+pad,620+pad))=="","decoration is passive");
        click(435,620);
        check(w.album&&model.Saved.Count==1,"progress does not stamp");
        click(553,37);click(549,146);
        check(w.browsing==new DateTime(2027,1,1),"future from album");
        click(Print.CalendarX,Print.IconY);click(800,37);
        check(!w.album&&w.Page.Year==2027&&model.Saved.Count==1,"close month to same page");
        click(Print.TodayX,Print.IconY);w.FinishEffect();
        check(w.Page==model.Shown&&!model.Saved.Contains(model.Shown),"today has no new stamp");
        click(Print.CalendarX,Print.IconY);click(660,446);
        check(model.Saved.Contains(model.Shown),"manual album stamp");
        click(790,37);click(725,144);w.FinishEffect();
        w.SyncClock(first.AddDays(7));
        check(model.Pending&&w.Page==first.AddDays(1),"midnight during browsing");
        for(int i=1;i<7;i++){
            var day=first.AddDays(i);
            check(model.Pending&&w.Page==day,"each missed ticket is shown "+day);
            click(240,160);
            check(w.effect==Transition.Tear&&w.Page==day.AddDays(1),"one ticket per click "+day);
            w.FinishEffect();
            check(model.Saved.Count==i+1&&model.Saved.Contains(day),"stamp once "+day);
            if(i==3){
                reopened=new Book(model.Today,state);
                check(reopened.Shown==w.Page&&reopened.Pending&&reopened.Saved.SetEquals(model.Saved),"resume mid-catch-up");
            }
        }
        check(!model.Pending&&w.Page==model.Today&&!model.Saved.Contains(w.Page)&&model.Complete(first),"cross-year tears");
        w.SwitchLayout();
        check(model.Card&&w.DisplayW==Print.CardW&&w.DisplayH==Print.CardH&&new Book(model.Today,state).Card,"card layout saved");
        check(w.Hit(new Point(327+pad,409+pad))!="flip","no fixed flip button");
        click(180,405);
        check(w.effect==Transition.Flip&&w.print.CardBack&&w.Page==model.Shown,"card reverse");
        Print.Render(Print.CardW,Print.CardH,1,dc=>w.PaintFlip(dc,135));
        w.FinishEffect();
        check(w.Hit(new Point(90+pad,343+pad))=="distance","set location from card");
        click(180,181);
        check(w.print.CardBack&&!w.animating,"map tap stays on reverse");
        click(281,340);
        check(w.print.LargeCode&&model.Saved.Count==7,"zoom code without collecting");
        click(160,120);
        check(!w.print.LargeCode&&w.print.CardBack,"dismiss enlarged code");
        w.Stamp(w.Page);
        check(model.Saved.Count==8&&new Book(model.Today,state).Saved.Contains(w.Page),"one stamp shared with album");
        foreach(int y in new[]{27,56,78}){
            click(42,y);w.FinishEffect();
            check(!w.print.CardBack&&w.Page==model.Shown,"reverse name returns to same day");
            if(y!=78){click(180,405);w.FinishEffect();}
        }
        click(177,212);
        check(w.effect==Transition.Turn&&w.Page==model.Shown.AddDays(1),"card next day");
        Print.Render(Print.CardW,Print.CardH,1,dc=>w.PaintTurn(dc,240));w.FinishEffect();
        click(180,405);w.FinishEffect();click(281,340);
        check(w.print.LargeCode&&model.Saved.Count==8,"future code without collection");
        w.SwitchLayout();
        check(!model.Card&&!w.print.CardBack&&!w.print.LargeCode&&w.Page==model.Shown.AddDays(1)&&w.DisplayW==Print.W,"switch retains date");
        w.SwitchLayout();
        click(Print.CardCalendarX,Print.CardIconY);
        check(w.album&&w.DisplayW==Print.W&&w.DisplayH==Print.MH,"card to album");
        click(800,37);click(Print.CardTodayX,Print.CardIconY);w.FinishEffect();
        check(!w.album&&w.Page==model.Shown&&model.Card,"card home");
        w.SyncClock(model.Today.AddDays(3));
        click(180,405);w.FinishEffect();
        check(model.Pending&&w.print.CardBack,"name flip does not tear");
        click(42,27);w.FinishEffect();
        click(150,180);
        check(w.effect==Transition.Tear&&model.Shown==model.Today.AddDays(-2)&&model.Pending,"tear one missed card");
        Print.Render(Print.CardW,Print.CardH,1,dc=>w.PaintTear(dc,440));w.FinishEffect();
        click(150,180);w.FinishEffect();
        check(model.Pending&&model.Shown==model.Today.AddDays(-1)&&model.Saved.Count==9,"second missed card");
        click(150,180);w.FinishEffect();
        check(!model.Pending&&model.Shown==model.Today&&model.Saved.Count==10,"tear cards up to today");
        w.timer.Stop();w.win.Close();System.IO.File.Delete(state);
    }
    void PaintFlip(DrawingContext dc,double ms){
        double t=Math.Min(1,ms/FlipDuration);
        double angle=Math.PI*t*t*(3-2*t),lift=Math.Sin(angle);
        var r=new Rect(0,0,Print.CardW,Print.CardH);
        dc.PushTransform(new ScaleTransform(Math.Max(.009,Math.Abs(Math.Cos(angle))),1+.03*lift,r.Width/2,r.Height/2));
        dc.DrawImage(t<.5?oldTicket:newTicket,r);
        dc.PushOpacity(.24*lift*lift);
        dc.DrawGeometry(Print.ColorOf(Print.Ink),null,print.PageOutline);
        dc.Pop();dc.Pop();
    }
    void PaintTear(DrawingContext dc,double ms){
        double t=Math.Min(1,ms/880),open=Math.Min(1,t*2.5),drop=Math.Pow(Math.Max(0,(t-.21)/.79),2);
        var r=new Rect(0,0,print.PageWidth,print.PageHeight);
        dc.DrawImage(newTicket,r);
        if(t>=1)return;
        dc.PushOpacity(.3*(1-t));dc.DrawGeometry(Brushes.Black,null,print.PageOutline);dc.Pop();
        for(int side=0;side<2;side++){
            int dir=side==0?-1:1;
            dc.PushOpacity(Math.Min(1,Math.Max(0,(1-t)*3)));
            dc.PushTransform(new TranslateTransform(dir*(5*open+106*drop),-9*Math.Sin(t*Math.PI)+drop*(side==0?151:223)));
            dc.PushTransform(new RotateTransform(dir*(4*open+22*drop),print.TearX,print.PageHeight));
            dc.PushClip(halves[side]);dc.DrawImage(oldTicket,r);
            dc.Pop();dc.Pop();dc.Pop();dc.Pop();
        }
    }
    protected override void OnRender(DrawingContext dc){
        dc.PushTransform(new TranslateTransform(pad,pad));
        for(int i=1;effect!=Transition.Flip&&i<=12;i++){
            double a=i*.75;
            dc.DrawRoundedRectangle(Print.ColorOf("#050D1821"),null,new Rect(-a,3-a,DisplayW+2*a,DisplayH+2*a),13+a,13+a);
        }
        print.D=dc;
        if(effect==Transition.Tear)PaintTear(dc,motion.Elapsed.TotalMilliseconds);
        else if(effect==Transition.Flip)PaintFlip(dc,motion.Elapsed.TotalMilliseconds);
        else if(animating)PaintTurn(dc,motion.Elapsed.TotalMilliseconds);
        else if(album)print.Album(month,false,b.Days[Page].Accent);
        else print.DailyPage(b.Days[Page],browsing.HasValue,!browsing.HasValue&&b.Pending);
        dc.Pop();
    }
    public static void Start(){
        bool first;
        using(var single=new Mutex(true,@"Local\"+Edition.Id+".Desktop.v1",out first))
        using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\"+Edition.Id+".Show.v1")){
            if(!first){signal.Set();return;}
            var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
            var w=new Window();
            app.MainWindow=w;
            string state=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),Edition.Id,"collection.ini");
            var b=new Book(DateTime.Today,state);
            var view=new Widget(b,w);
            var watcher=ThreadPool.RegisterWaitForSingleObject(signal,(s,t)=>app.Dispatcher.BeginInvoke((Action)view.Restore),null,-1,false);
            if(!File.Exists(state))view.ShowGuide();
            else if(b.Origin=="auto")view.print.Distance.Locate();
            view.InstallTray();
            app.Run(w);watcher.Unregister(null);
        }
    }
}
}
