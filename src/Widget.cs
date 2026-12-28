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
    Point? pressed;
    enum Transition {None,Turn,Reverse,Tear}
    Transition effect;
    bool animating {get{return effect!=Transition.None;}}
    int queued;
    DispatcherTimer timer=new DispatcherTimer();
    Stopwatch motion=new Stopwatch();
    BitmapSource oldTicket,newTicket;
    CardTurn cardTurn;
    Geometry[] halves;
    Tray.NotifyIcon tray;
    LocationDialog locationDialog;
    const int pad=16;
    public Widget(Book book,Window window){
        win=window;b=book;print=new Print(b);month=Book.Month(b.Shown);halves=CutEdges();
        Focusable=true;RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
        win.Title="每日风景日历 · Daily Pass";win.WindowStyle=WindowStyle.None;win.AllowsTransparency=true;
        win.Background=Brushes.Transparent;win.ResizeMode=ResizeMode.NoResize;
        win.ShowInTaskbar=false;win.Topmost=b.Pin;win.WindowStartupLocation=WindowStartupLocation.Manual;
        surface.Children.Add(this);
        win.Content=new Viewbox{Child=surface};
        Fit();
        win.KeyDown+=(s,e)=>{
            SyncClock(DateTime.Now);
            if(e.Key==Key.Escape){
                if(!animating){if(album||browsing.HasValue)Back();else win.Hide();}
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
                ResetHover();InvalidateVisual();
            }
        };
        timer.Start();
        win.Loaded+=(s,e)=>{
            if(b.Origin=="auto")print.Distance.Locate();
            Persist();
        };
    }
    public void InstallTray(){
        var icon=System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);
        tray=new Tray.NotifyIcon{Text="每日风景日历",Icon=icon,Visible=true};
        var menu=new Tray.ContextMenuStrip();
        menu.Items.Add("显示日历",null,(s,e)=>Restore());
        menu.Items.Add("打开月历",null,(s,e)=>{Restore();if(!animating)OpenAlbum();});
        menu.Items.Add("我的位置…",null,(s,e)=>{Restore();EditLocation();});
        menu.Items.Add("退出",null,(s,e)=>win.Close());
        tray.ContextMenuStrip=menu;
        tray.MouseClick+=(s,e)=>{if(e.Button==Tray.MouseButtons.Left)Restore();};
    }
    public void Restore(){win.Show();win.Activate();Focus();InvalidateVisual();}
    void Persist(){
        try{b.Save();}catch(Exception ex){MessageBox.Show("暂时无法保存收藏和位置。\n"+ex.Message,win.Title);}
    }
    void Fit(){
        Width=Print.W+2*pad;Height=(album?Print.MH:Print.H)+2*pad;
        Rect area=SystemParameters.WorkArea;
        double scale=Math.Min(b.Zoom,Math.Min(area.Width/Width,area.Height/Height));
        double visibleWidth=Width*scale,visibleHeight=Height*scale;
        double x=Double.IsNaN(b.X)?area.Right-visibleWidth-24:b.X;
        double y=Double.IsNaN(b.Y)?area.Y+28:b.Y;
        // Respect secondary monitors while keeping at least part of the title area accessible.
        var bounds=new Rect(SystemParameters.VirtualScreenLeft,SystemParameters.VirtualScreenTop,SystemParameters.VirtualScreenWidth,SystemParameters.VirtualScreenHeight);
        if(x+visibleWidth<bounds.Left+65||x>bounds.Right-65||y<bounds.Top-10||y>bounds.Bottom-62){x=area.Right-visibleWidth-12;y=area.Y+12;}
        if(area.Contains(new Point(x+35,y+40))){x=Math.Max(area.Left,Math.Min(x,area.Right-visibleWidth));y=Math.Max(area.Top,Math.Min(y,area.Bottom-visibleHeight));}
        // Keep the visible ticket as the reference for zoom, dragging and saved
        // position. Transparent space above it is only for the rotating ticket.
        leftMargin=album?0:Math.Max(0,Math.Min(x-bounds.Left,CardTurn.ExtraLeft*scale));
        topMargin=album?0:Math.Max(0,Math.Min(y-bounds.Top,CardTurn.ExtraTop*scale));
        Canvas.SetLeft(this,leftMargin/scale);Canvas.SetTop(this,topMargin/scale);
        surface.Width=Width+leftMargin/scale+(album?0:CardTurn.ExtraRight);
        surface.Height=Height+topMargin/scale+(album?0:CardTurn.ExtraBottom);
        win.Width=surface.Width*scale;win.Height=surface.Height*scale;
        win.Left=x-leftMargin;win.Top=y-topMargin;
        ResetHover();InvalidateVisual();
    }
    void SyncClock(DateTime now){
        bool rollover=now.Date!=b.Today;
        if(!rollover&&now.Minute==print.Now.Minute&&now.Hour==print.Now.Hour)return;
        if(rollover){
            StopEffect();
            browsing=null;fromAlbum=false;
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
        album=true;Fit();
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
        fromAlbum=false;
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
        var dialog=new Microsoft.Win32.SaveFileDialog{Filter="PNG 图片|*.png",FileName="风景月历-"+month.ToString("yyyy-MM")+".png"};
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
    void More(){
        var menu=new ContextMenu{FontFamily=new FontFamily(Print.Sans),FontSize=14};
        Action<string,Action> add=(text,act)=>{var item=new MenuItem{Header=text};item.Click+=(s,e)=>act();menu.Items.Add(item);};
        add("回到今日    Home",GoToday);
        add("风景月历    M",OpenAlbum);
        add("我的位置…",EditLocation);
        menu.Items.Add(new Separator());
        add(b.Pin?"取消置顶":"窗口置顶",()=>{win.Topmost=b.Pin=!b.Pin;Persist();});
        foreach(double z in new[]{.7,.85,1,1.15,1.3}){
            double size=z;add((Math.Abs(b.Zoom-z)<.01?"✓  ":"    ")+(int)Math.Round(z*100)+"%",()=>{b.Zoom=size;Fit();Persist();});
        }
        menu.Items.Add(new Separator());
        add("隐藏到托盘    Esc",()=>win.Hide());add("退出日历",()=>win.Close());
        menu.PlacementTarget=this;menu.IsOpen=true;
    }
    string Hit(Point pt){
        double x=pt.X-pad,y=pt.Y-pad;
        if(x<0||y<0||x>Print.W||y>(album?Print.MH:Print.H))return "";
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
    protected override void OnMouseMove(MouseEventArgs e){
        var pt=e.GetPosition(this);
        if(pressed.HasValue&&e.LeftButton==MouseButtonState.Pressed){
            var delta=pt-pressed.Value;
            if(Math.Abs(delta.X)>=SystemParameters.MinimumHorizontalDragDistance||
               Math.Abs(delta.Y)>=SystemParameters.MinimumVerticalDragDistance){
                pressed=null;ReleaseMouseCapture();
                win.DragMove();b.X=win.Left+leftMargin;b.Y=win.Top+topMargin;Fit();Persist();
            }
            return;
        }
        if(animating)return;
        string hover=Hit(pt);
        if(hover==print.Hover)return;
        print.Hover=hover;Cursor=hover==""||hover=="progress"?Cursors.Arrow:Cursors.Hand;
        string tip=null;
        if(hover=="page"&&b.Pending&&!browsing.HasValue)tip="撕下旧票，前往今天";
        if(hover=="month")tip="打开月历  M";
        if(hover=="today")tip="回到今日  Home";
        if(hover=="distance")tip=print.Distance.Status+"\n"+(print.Distance.Ready?"大圆距离，非实际航程。":"")+"点击设置出发地";
        if(hover.StartsWith("day")){
            var d=month.AddDays(int.Parse(hover.Substring(3)));
            tip=b.Days[d].Name+"  ·  "+(d>b.Shown||d>b.Today?"仅预览":b.Saved.Contains(d)?"查看票面":"贴入月历");
        }
        ToolTip=tip;InvalidateVisual();
    }
    protected override void OnMouseLeave(MouseEventArgs e){ResetHover();InvalidateVisual();}
    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e){if(!animating)More();}
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e){
        if(effect==Transition.Tear)return;
        SyncClock(DateTime.Now);
        Focus();
        Point pt=e.GetPosition(this);
        string action=Hit(pt);
        if(action=="page"||action==""||action=="progress"){
            pressed=pt;CaptureMouse();
        }else DoAction(action);
    }
    protected override void OnLostMouseCapture(MouseEventArgs e){pressed=null;}
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e){
        if(!pressed.HasValue)return;
        string down=Hit(pressed.Value),up=Hit(e.GetPosition(this));
        pressed=null;ReleaseMouseCapture();
        if(down=="page"&&up=="page")DoAction("page");
    }
    void DoAction(string action){
        if(action.StartsWith("day")){
            var d=month.AddDays(int.Parse(action.Substring(3)));
            if(d<=b.Shown&&d<=b.Today&&!b.Saved.Contains(d))Stamp(d);else Preview(d);
            return;
        }
        switch(action){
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
    static Geometry[] CutEdges(){
        Geometry[] edges=new Geometry[2];
        for(int side=0;side<2;side++){
            double x=side==0?-1:Print.W+1;var rand=new Random(86);
            StreamGeometry shape=new StreamGeometry();
            using(var ctx=shape.Open()){
                ctx.BeginFigure(new Point(x,-1),true,true);
                for(int y=-1;y<=Print.H+2;y+=3)ctx.LineTo(new Point(Print.Cut+rand.NextDouble()*4-2,y),true,false);
                ctx.LineTo(new Point(x,Print.H+2),true,false);
            }
            shape.Freeze();edges[side]=shape;
        }
        return edges;
    }
    BitmapSource Shot(DateTime day,bool preview,bool ready){
        return Print.Render(Print.W,Print.H,1.5,dc=>{print.D=dc;print.Ticket(b.Days[day],preview,ready);});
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
        browsing=target==b.Shown?(DateTime?)null:target;
        newTicket=Shot(target,browsing.HasValue,!browsing.HasValue&&b.Pending);
        cardTurn=new CardTurn(oldTicket,newTicket,reverse,print.Outline());
        StartEffect(reverse?Transition.Reverse:Transition.Turn);
    }
    void Tear(){
        if(!b.Pending||animating)return;
        ResetHover();
        oldTicket=Shot(b.Shown,false,true);
        b.Collect(b.Shown);b.Advance();Persist();
        fromAlbum=false;browsing=null;
        newTicket=Shot(b.Shown,false,false);
        StartEffect(Transition.Tear);
    }
    void StartEffect(Transition next){
        effect=next;motion.Restart();CompositionTarget.Rendering+=Frame;InvalidateVisual();
    }
    const double TurnDuration=570;
    void Frame(object sender,EventArgs e){
        if(motion.Elapsed.TotalMilliseconds>=(effect==Transition.Tear?880:TurnDuration))FinishEffect();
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
        var distancePoint=new Point(390+pad,255+pad);
        check(w.Hit(distancePoint)=="page","original ticket without distance");
        w.print.Distance.Select(City.Search(City.Read(),"上海").First());
        check(w.Hit(distancePoint)=="distance","click distance");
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
        click(240,160);w.FinishEffect();
        check(w.Page==new DateTime(2027,1,1)&&model.Saved.Count==2,"skip to today");
        w.timer.Stop();w.win.Close();System.IO.File.Delete(state);
    }
    void PaintTear(DrawingContext dc,double ms){
        double t=Math.Min(1,ms/880),open=Math.Min(1,t*2.5),drop=Math.Pow(Math.Max(0,(t-.21)/.79),2);
        var r=new Rect(0,0,Print.W,Print.H);
        dc.DrawImage(newTicket,r);
        if(t>=1)return;
        dc.PushOpacity(.3*(1-t));dc.DrawGeometry(Brushes.Black,null,print.Outline());dc.Pop();
        for(int side=0;side<2;side++){
            int dir=side==0?-1:1;
            dc.PushOpacity(Math.Min(1,Math.Max(0,(1-t)*3)));
            dc.PushTransform(new TranslateTransform(dir*(5*open+106*drop),-9*Math.Sin(t*Math.PI)+drop*(side==0?151:223)));
            dc.PushTransform(new RotateTransform(dir*(4*open+22*drop),Print.Cut,Print.H));
            dc.PushClip(halves[side]);dc.DrawImage(oldTicket,r);
            dc.Pop();dc.Pop();dc.Pop();dc.Pop();
        }
    }
    protected override void OnRender(DrawingContext dc){
        dc.PushTransform(new TranslateTransform(pad,pad));
        int h=album?Print.MH:Print.H;
        for(int i=1;i<=12;i++){
            double a=i*.75;
            dc.DrawRoundedRectangle(Print.ColorOf("#050D1821"),null,new Rect(-a,3-a,Print.W+2*a,h+2*a),13+a,13+a);
        }
        print.D=dc;
        if(effect==Transition.Tear)PaintTear(dc,motion.Elapsed.TotalMilliseconds);
        else if(animating)PaintTurn(dc,motion.Elapsed.TotalMilliseconds);
        else if(album)print.Album(month,false,b.Days[Page].Accent);
        else print.Ticket(b.Days[Page],browsing.HasValue,!browsing.HasValue&&b.Pending);
        dc.Pop();
    }
    public static void Start(){
        bool first;
        using(var single=new Mutex(true,@"Local\ViewsCalendar.Desktop.v1",out first))
        using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\ViewsCalendar.Show.v1")){
            if(!first){signal.Set();return;}
            var app=new Application();
            var w=new Window();
            var b=new Book(DateTime.Today,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ViewsCalendar","collection.ini"));
            var view=new Widget(b,w);
            view.InstallTray();
            var watcher=ThreadPool.RegisterWaitForSingleObject(signal,(s,t)=>app.Dispatcher.BeginInvoke((Action)view.Restore),null,-1,false);
            app.Run(w);watcher.Unregister(null);
        }
    }
}
}
