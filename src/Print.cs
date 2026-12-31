using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;
using System.Linq;
using System.IO;
namespace Views {
partial class Print {
    public Book B;
    public readonly DistanceSource Distance;
    public Gallery Gallery=new Gallery();
    Land earth=new Land();
    public const int W=870,H=288,Cut=580,MH=658;
    public const string Ink="#203548",Gray="#516575",Line="#C5C6BC",Paper="#FCF8F0",Mono="Consolas",Sans="Microsoft YaHei UI",Serif="Times New Roman";
    static Dictionary<string,Brush> inks=new Dictionary<string,Brush>();
    public static Brush ColorOf(string color){
        if(!inks.ContainsKey(color)){var brush=(SolidColorBrush)new BrushConverter().ConvertFromString(color);brush.Freeze();inks.Add(color,brush);}
        return inks[color];
    }
    static Pen Stroke(string color,double w){return new Pen(ColorOf(color),w){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};}
    public DrawingContext D;
    public string Hover="";
    public const int CalendarX=284, TodayX=323, IconY=33;
    public DateTime Now=DateTime.Now;
    readonly Lettering lettering=new Lettering();
    internal Rect LetteringBounds {get{return lettering.Bounds;}}
    public Print(Book book){B=book;Distance=new DistanceSource(book);}
    public double T(string s,double x,double y,double size,string color=Ink,string font=Sans,bool bold=false,double align=0,double max=1000){
        var face=new Typeface(new FontFamily(font),FontStyles.Normal,bold?FontWeights.Bold:FontWeights.Normal,FontStretches.Normal);
        var t=new FormattedText(s,CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,face,size,ColorOf(color),1.0);
        if(t.Width>max)t.SetFontSize(size*max/t.Width);
        D.DrawText(t,new Point(x-align*t.Width,y-t.Height/2));return t.Width;
    }
    void L(double x,double y,double u,double v,string color=Line,double w=1){D.DrawLine(Stroke(color,w),new Point(x,y),new Point(u,v));}
    void Dot(double x,double y,double r,string c,string border=null,double w=1){D.DrawEllipse(c==null?null:ColorOf(c),border==null?null:Stroke(border,w),new Point(x,y),r,r);}
    public void Box(double x,double y,double w,double h,string c,double r=0,string border=null){
        D.DrawRoundedRectangle(c==null?null:ColorOf(c),border==null?null:Stroke(border,1),new Rect(x,y,w,h),r,r);
    }
    void Plane(double x,double y,string accent){
        D.PushTransform(new TranslateTransform(x,y));
        D.PushTransform(new RotateTransform(-24));
        D.DrawGeometry(ColorOf(accent),null,Geometry.Parse("M -12,-1 L -9,-1.5 -6,-1.4 -10,-5 -8,-5 -4,-2 1,-2 -3,-11 0,-11 6,-2 11,-2 Q 17,0 11,2 L 6,2 0,11 -3,11 1,2 -4,2 -8,5 -10,5 -6,1.4 -12,1 Z"));
        D.Pop();D.Pop();
    }
    void Calendar(double x,double y,string c){
        D.DrawRoundedRectangle(null,Stroke(c,1.55),new Rect(x,y,17,16),2,2);
        L(x,y+5,x+17,y+5,c,1.4);
        for(int i=4;i<=13;i+=9)L(x+i,y-2,x+i,y+2,c,1.7);
        for(int i=4;i<=14;i+=5)Dot(x+i,y+10,1,c);
    }
    void TodayIcon(double x,double y,string c){
        D.PushTransform(new TranslateTransform(x,y));
        D.DrawGeometry(null,Stroke(c,1.8),Geometry.Parse("M -8,-3 A 8.5,8.5 0 1 1 -7,5 M -8,-9 L -8,-3 -2,-3"));
        Dot(0,0,2.2,c);
        D.Pop();
    }
    void Target(double x,double y,string c){
        Dot(x,y,6,null,c,1.25);Dot(x,y,1.7,c);
        foreach(int i in new[]{-1,1}){L(x+i*5,y,x+i*9,y,c,1.25);L(x,y+i*5,x,y+i*9,c,1.25);}
    }
    static ImageBrush texture;
    public void Grain(int h,int width=W){
        if(texture==null){
            var pixels=new byte[160*160*4];Random rand=new Random(17);
            for(int i=0;i<pixels.Length;i+=4){
                byte a=(byte)rand.Next(0,12);
                pixels[i+3]=a;pixels[i]=pixels[i+1]=pixels[i+2]=(byte)(rand.Next(0,2)==0?0:a);
            }
            var tile=BitmapSource.Create(160,160,96,96,PixelFormats.Pbgra32,null,pixels,640);tile.Freeze();
            texture=new ImageBrush(tile){TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,100,100),Stretch=Stretch.Fill};
            texture.Freeze();
        }
        D.DrawRectangle(texture,null,new Rect(0,0,width,h));
    }
    Geometry outline;
    public Geometry Outline(){
        if(outline==null){
            Geometry shape=new RectangleGeometry(new Rect(0,0,W,H),13,13);
            foreach(int y in new[]{0,H})shape=new CombinedGeometry(GeometryCombineMode.Exclude,shape,new EllipseGeometry(new Point(Cut,y),11,11));
            shape.Freeze();outline=shape;
        }
        return outline;
    }
    const string MapCoast="#A7B7B5",MapGrid="#C6D1CE",MapAxis="#97AFAA";
    void DrawLand(Geometry land,Geometry borders){
        D.DrawGeometry(ColorOf("#DFE5E0"),Stroke(MapCoast,.95),land);
        if(borders!=null){
            D.PushClip(land);
            D.DrawGeometry(null,Stroke("#9BAEAD",.82),borders);
            D.Pop();
        }
    }
    void MapMarker(Point pt,string accent){
        D.PushOpacity(.52);Dot(pt.X,pt.Y,11,null,accent,1);D.Pop();
        Dot(pt.X,pt.Y,5.5,accent,Paper,2);
    }
    Place cached;
    StreamGeometry map;
    Geometry mapBorders=null;
    void BackMap(Place p){
        Point pt=new Point(513,96);
        double unit=p.Country=="日本"?16:9;
        if(p.Country=="法罗群岛")unit=125;
        if(p!=cached){
            map=earth.Map(p,pt,unit);
#if CHINA
            mapBorders=Land.Provinces(p,pt,unit);
#endif
            cached=p;
        }
        D.PushClip(new RectangleGeometry(new Rect(183,0,397,226)));
        var fade=new LinearGradientBrush(Colors.Transparent,Colors.Black,new Point(0,0),new Point(1,0));
        fade.GradientStops.Add(new GradientStop(Color.FromArgb(60,0,0,0),.46));
        // Use absolute positions so even very large continental outlines fade locally.
        fade.MappingMode=BrushMappingMode.Absolute;fade.StartPoint=new Point(178,0);fade.EndPoint=new Point(558,0);
        D.PushOpacityMask(fade);
        DrawLand(map,mapBorders);
        double dx=unit*Math.Cos(p.Lat*Math.PI/180);
        int step=1;while(step*dx<39)step++;
        for(double x=pt.X-step*dx*10;x<W;x+=step*dx)L(x,0,x,226,MapGrid,.75);
        double dy=unit*Math.Ceiling(42/unit);
        for(double y=pt.Y-dy*6;y<226;y+=dy)L(180,y,580,y,MapGrid,.75);
        L(180,pt.Y,580,pt.Y,MapAxis);L(pt.X,0,pt.X,226,MapAxis);
        D.Pop();D.Pop();
        MapMarker(pt,p.Accent);
    }
    public void Image(Place p,double x,double y,double size){
        D.DrawImage(Gallery.Art(p),new Rect(x,y,size,size));
    }
    public Rect BarcodeBox {get{return B.Origin==""?new Rect(414,242,136,25):new Rect(481,242,69,25);}}
    public static readonly Rect LargeTicketCodeBox=new Rect(323,16,224,224);
    void Barcode(Place p){
        var box=BarcodeBox;
        var pattern=new Random(p.Date.DayOfYear+int.Parse(p.Number));
        for(int x=(int)box.Left;x<box.Right;){
            int width=pattern.Next(1,4);
            Box(x,box.Top,width,box.Height,Hover=="barcode"?p.Accent:Ink);
            x+=width+pattern.Next(1,4);
        }
    }
    Place codePlace;
    DrawingGroup code;
    DrawingGroup CodeFor(Place p){
        if(codePlace!=p){
            code=CardCode.Create(p);
            codePlace=p;
        }
        return code;
    }
    void DrawLargeCode(Place p,Rect enlarged,Geometry outlineShape){
        D.DrawGeometry(ColorOf("#A0203548"),null,outlineShape);
        Box(enlarged.X-10,enlarged.Y-10,enlarged.Width+20,enlarged.Height+54,Paper,12);
        CardCode.Draw(D,CodeFor(p),enlarged);
        T(p.Name,enlarged.X+enlarged.Width/2,enlarged.Bottom+16,17,Ink,Sans,true,.5,enlarged.Width-16);
    }
    void Coordinates(Place p,double x,double y,bool centered=false){
        const double gap=19,radius=9;
        double textX=x+(centered?(gap+radius)/2:gap);
        double width=T(p.Coords,textX,y,15,Gray,Mono,true,centered?.5:0,162);
        Target(textX-gap-(centered?width/2:0),y,Gray);
    }
    void Route(Place p){
        bool enabled=B.Origin!="";
        Coordinates(p,enabled?169:220,255);
        if(enabled){
            D.PushTransform(new TranslateTransform(367,255));
            D.PushTransform(new ScaleTransform(.76,.76));
            Plane(0,0,p.Accent);
            D.Pop();D.Pop();
            T(Distance.Label(p),385,255,15,Hover=="distance"?p.Accent:Gray,
                Distance.Ready?Mono:Sans,true,0,80);
        }
        Barcode(p);
    }
    static string Weekday(DateTime day){
        return "星期"+"日一二三四五六"[(int)day.DayOfWeek]+"   "+day.ToString("ddd",CultureInfo.InvariantCulture).ToUpperInvariant();
    }
    public void Ticket(Place p,bool preview,bool ready){
        DateTime day=p.Date;
        D.PushClip(Outline());Box(0,0,W,H,Paper);
        BackMap(p);
        L(182,27,182,206,"#C2C5BF",1);
        L(26,226,552,226,"#AEBAB8");
        Plane(39,32,p.Accent);
        T("D A I L Y   P A S S",61,32,12,Ink,"Bahnschrift",true);
        T(day.ToString("yyyy  /  MM"),91,72,17,p.Accent,Mono,true,.5);
        T(day.ToString("dd"),90,131,113,Ink,Serif,false,.5);
        T(Weekday(day),91,199,16,Ink,Sans,true,.5);
        Dot(46,255,8,null,Gray,1.4);L(46,250,46,255,Gray,1.4);L(46,255,50,257,Gray,1.4);
        T(Now.ToString("HH:mm"),65,255,26,Ink,Mono,true);
        T("N° "+p.Number,211,33,15,Gray,Mono);
        Calendar(CalendarX-8.5,IconY-8,Hover=="month"?p.Accent:Ink);
        if(preview)TodayIcon(TodayX,IconY,Hover=="today"?Ink:p.Accent);
        if(ready)T("点击撕开旧票 →",426,32,13,p.Accent,Sans,true);
        lettering.Draw(D,p);
        T(p.Country+"   /   "+p.Location,211,196,16,Ink,Sans,false,0,339);
        Route(p);
        Image(p,596,15,258);
        for(int y=17;y<276;y+=10)L(Cut,y,Cut,y+4,ready?p.Accent:"#9EAAA7",1.45);
        Grain(H);D.Pop();D.DrawGeometry(null,Stroke("#4080735B",1),Outline());
        if(LargeCode)DrawLargeCode(p,LargeTicketCodeBox,Outline());
    }
    public static bool OverProgress(DateTime month,double x,double y){
        return Math.Abs(y-620)<=18&&Math.Abs(x-W/2)<=(MonthArt.IsTest(month)?104:72);
    }
    internal string Progress(DateTime month,int count,int total,bool export){
        if(!export&&Hover=="progress")
            return count==total?"点击日期查看票面，或导出月历 PNG":"点击 ＋ 补贴已到站的风景，点击日期查看票面";
        return (MonthArt.IsTest(month)?"测试周   /   ":"")+"已收集  "+count+"  /  "+total;
    }
    public void Album(DateTime month,bool export,string accent){
        D.PushClip(new RectangleGeometry(new Rect(0,0,W,MH),export?0:13,export?0:13));
        Box(0,0,W,MH,Paper);
        var days=B.InMonth(month);
        int count=days.Count(B.Saved.Contains);
        bool full=count==days.Count;
        Plane(42,39,accent);T("风 景 月 历",69,39,18,Ink,Sans,true);
        T(month.ToString("yyyy  /  MM"),435,41,31,Ink,Serif,true,.5);
        if(!export){
            if(month>Book.Month(B.First))T("‹",317,37,34,Hover=="prev"?accent:Gray,Serif,false,.5);
            if(month<Book.Month(B.Last))T("›",553,37,34,Hover=="next"?accent:Gray,Serif,false,.5);
            T("返回日历  ×",837,39,15,Hover=="return"?accent:Ink,Sans,true,1);
        }else T(month.ToString("MMMM",CultureInfo.InvariantCulture).ToUpperInvariant(),836,39,17,Gray,Mono,true,1);
        for(int i=0;i<7;i++)T("周"+"一二三四五六日"[i],93+114*i,91,14,i>=5?accent:Gray,Sans,true,.5);
        L(36,68,834,68);L(36,112,834,112);
        int offset=((int)month.DayOfWeek+6)%7,total=DateTime.DaysInMonth(month.Year,month.Month);
        int rows=(offset+total+6)/7;
        double height=470.0/rows;
        for(int i=1;i<=rows;i++)L(36,112+height*i,834,112+height*i);
        for(int i=1;i<7;i++)L(36+114*i,112,36+114*i,582,"#DEDCD2");
        for(int i=0;i<total;i++){
            DateTime date=month.AddDays(i);int k=offset+i;
            double x=36+114*(k%7),y=112+height*(k/7);
            bool has=B.Days.ContainsKey(date),stamped=B.Saved.Contains(date);
            bool open=has&&date<=B.Shown&&date<=B.Today;
            if(!export&&Hover=="day"+i&&has)Box(x+1,y+1,112,height-2,"#ECEDE6",4);
            string dayAccent=has?B.Days[date].Accent:accent;
            bool weekend=k%7>=5,today=date==B.Today&&!export;
            if(today){
                if(weekend)Dot(x+15,y+15,11,null,accent,1.5);
                else Dot(x+15,y+15,11,dayAccent);
            }
            string numberColor=weekend?accent:today?Paper:!has?"#C5C5BC":Ink;
            T((i+1).ToString(),x+15,y+15,14,numberColor,Mono,true,.5);
            if(stamped){
                double size=Math.Min(78,height-22);
                Image(B.Days[date],x+59-size/2,y+3,size);
                T(B.Days[date].Name,x+57,y+height-11,11,Ink,Sans,false,.5,105);
            }else if(open&&!export)T("＋",x+57,y+height/2,24,dayAccent,Sans,false,.5);
        }
        MonthArt.Draw(D,month);
        bool hint=!export&&Hover=="progress";
        T(Progress(month,count,days.Count,export),W/2,620,hint?14:16,hint?Gray:Ink,Sans,!hint,.5,292);
        if(export)T("D A I L Y    P A S S",834,619,14,accent,Mono,true,1);
        else{
            Box(702,601,132,38,full?(Hover=="export"?Ink:accent):"#E4E5DE",5);
            T("导出月历 PNG",768,620,14,full?Paper:"#748081",Sans,true,.5);
        }
        Grain(MH);D.Pop();
    }
    public static RenderTargetBitmap Render(int w,int h,double scale,Action<DrawingContext> draw){
        DrawingVisual v=new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(v,BitmapScalingMode.HighQuality);
        using(var dc=v.RenderOpen()){dc.PushTransform(new ScaleTransform(scale,scale));draw(dc);dc.Pop();}
        var bmp=new RenderTargetBitmap((int)Math.Ceiling(w*scale),(int)Math.Ceiling(h*scale),96,96,PixelFormats.Pbgra32);
        bmp.Render(v);bmp.Freeze();return bmp;
    }
    public static void Save(string path,BitmapSource bitmap){
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using(var f=File.Create(path))encoder.Save(f);
    }
    public void WriteIcon(){
        var icon=Render(64,64,4,dc=>{
            D=dc;Box(2,2,60,60,Ink,14);Box(7,13,50,39,Paper,6);
            for(int y=16;y<52;y+=6)L(44,y,44,y+2,Ink,1.8);
            D.PushTransform(new TranslateTransform(25,32));D.PushTransform(new ScaleTransform(1.17,1.17));Plane(0,0,Place.ClassicAccent);D.Pop();D.Pop();
        });
        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(icon));
        using(var stream=new MemoryStream()){
            enc.Save(stream);
            using(var file=new BinaryWriter(File.Create("src/pass.ico"))){
                file.Write(new byte[]{0,0,1,0,1,0,0,0,0,0,1,0,32,0});
                file.Write((int)stream.Length);file.Write(22);file.Write(stream.ToArray());
            }
        }
    }
    public void Export(string path,DateTime month,string accent){
        if(!B.Complete(month))throw new InvalidOperationException("尚未集满本月");
        Save(path,Render(W,MH,3,dc=>{D=dc;Album(month,true,accent);}));
    }
}
}

