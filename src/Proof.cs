using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Device.Location;
using System.Windows;
using System.Windows.Media;
using System.Globalization;
using System.Windows.Media.Imaging;
namespace Views {
partial class Guide {
    internal static void Test(DateTime day,string path){
        var book=new Book(day,path);
        var print=new Print(book);
        var guide=new Guide(print);
        if(guide.Card||print.Distance.Locating||book.Origin!="")throw new Exception("guide defaults");
        var root=(FrameworkElement)((System.Windows.Controls.Viewbox)guide.Content).Child;
        for(int i=0;i<5;i++){
            if(i>0)guide.Advance();
            root.Measure(new Size(root.Width,root.Height));
            root.Arrange(new Rect(0,0,root.Width,root.Height));
            root.UpdateLayout();
            if(guide.page!=i||guide.body.DesiredSize.Height>guide.body.ActualHeight||
                ((FrameworkElement)guide.body.Content).ActualHeight>guide.body.ActualHeight)
                throw new Exception("guide content overflow at "+i);
            var shot=new RenderTargetBitmap((int)root.Width,(int)root.Height,96,96,PixelFormats.Pbgra32);
            shot.Render(root);
            Print.Save("preview/guide-"+(i+1)+".png",shot);
            if(i==0)guide.card.IsChecked=true;
            if(i==1){
                if(print.Distance.Locating||book.Origin!="")throw new Exception("guide location opt-in");
                var search=guide.location.Children.OfType<System.Windows.Controls.TextBox>().Single();
                search.Text="shanghai";
                var use=guide.location.Children.OfType<System.Windows.Controls.DockPanel>().Last().Children
                    .OfType<System.Windows.Controls.Button>().Last();
                use.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                if(!print.Distance.Ready||print.Distance.OriginLabel!="上海")throw new Exception("guide choose city");
            }
        }
        guide.ShowPage(0);
        if(!guide.Card||guide.ticket.IsChecked==true||book.Saved.Count!=0||book.Shown!=day)
            throw new Exception("guide back and preview");
        book.Card=guide.Card;book.Save();guide.Close();
        var reopened=new Book(day,path);
        var replay=new Guide(new Print(reopened));
        if(!replay.Card||reopened.Origin!=book.Origin)throw new Exception("guide restore");
        replay.Close();File.Delete(path);
    }
}
class Proof {
    internal const int FrameLeft=CardTurn.ExtraLeft+24, FrameTop=CardTurn.ExtraTop+24;
    internal const int FrameWidth=FrameLeft+Print.W+36, FrameHeight=FrameTop+Print.H+34;
    internal static void TurnPreview(CardTurn forward,CardTurn reverse){
        const int steps=19;
        var left=new Point(0,Print.H/2);
        var right=new Point(Print.W,Print.H/2);
        double lastY=right.Y;
        var workspace=new Rect(-CardTurn.ExtraLeft-16,-CardTurn.ExtraTop-16,
            Print.W+CardTurn.ExtraLeft+CardTurn.ExtraRight+32,Print.H+CardTurn.ExtraTop+CardTurn.ExtraBottom+32);
        for(int i=0;i<=100;i++){
            var turn=forward.Pose(i/100.0);
            var point=turn.Transform(right);
            var near=turn.Transform(left);
            if(i>0)Check(near.X<left.X&&near.Y<left.Y&&near.Y>point.Y,"left edge glides");
            Check(point.Y<=lastY&&Math.Abs((point-near).Length-Print.W)<1e-6,"rigid upward sweep");
            Check((point-reverse.Pose(1-i/100.0).Transform(right)).Length<1e-6,"reverse sweep");
            Check(workspace.Contains(turn.TransformBounds(new Rect(0,0,Print.W,Print.H))),"sweep bounds");
            lastY=point.Y;
        }
        using(var output=new BinaryWriter(File.Create("preview/flip.gif"))){
        for(int i=0;i<2*steps;i++){
            var turn=i<steps?forward:reverse;
            var image=Print.Render(FrameWidth,FrameHeight,.76,dc=>{
                dc.DrawRectangle(Print.ColorOf("#DAE1DD"),null,new Rect(0,0,FrameWidth,FrameHeight));
                dc.PushTransform(new TranslateTransform(FrameLeft,FrameTop));
                for(int j=1;j<=12;j++)
                    dc.DrawRoundedRectangle(Print.ColorOf("#050D1821"),null,new Rect(-j,4-j,Print.W+2*j,Print.H+2*j),13+j,13+j);
                turn.Draw(dc,(i%steps)/(double)steps);
                dc.Pop();
            });
            var indexed=new FormatConvertedBitmap(image,PixelFormats.Indexed8,new BitmapPalette(image,256),0);
            // WPF ignores per-frame delays. Keep its locally paletted image blocks
            // and supply the loop and timing extensions when assembling the preview.
            var gif=new GifBitmapEncoder();
            gif.Frames.Add(BitmapFrame.Create(indexed));
            using(var frame=new MemoryStream()){
                gif.Save(frame);
                var data=frame.ToArray();
                Check(data[13]==0x2c&&(data[22]&128)!=0&&data[data.Length-1]==0x3b,"GIF local palette");
                if(i==0){
                    output.Write(data,0,13);
                    output.Write(new byte[]{0x21,0xff,11});
                    output.Write(System.Text.Encoding.ASCII.GetBytes("NETSCAPE2.0"));
                    output.Write(new byte[]{3,1,0,0,0});
                }
                output.Write(new byte[]{0x21,0xf9,4,4,(byte)(i%steps==0?108:3),0,0,0});
                output.Write(data,13,data.Length-14);
            }
        }
        output.Write((byte)0x3b);
        }
    }
    static void VerifyText(Drawing drawing, Place place){
        var group=drawing as DrawingGroup;
        if(group!=null)foreach(var child in group.Children)VerifyText(child,place);
        var run=drawing as GlyphRunDrawing;
        if(run!=null && run.GlyphRun.GlyphIndices.Contains((ushort)0))
            throw new Exception("Missing glyph: "+place.Name+" "+place.LocalName+" "+run.GlyphRun.GlyphTypeface.FontUri);
    }
    static void Check(bool yes,string desc){if(!yes)throw new Exception(desc);}
    static void CheckStartup(){
        string folder=Path.Combine(Book.Root,"preview","启动 测试 "+Guid.NewGuid());
        var link=new StartupLink(folder,System.Reflection.Assembly.GetExecutingAssembly().Location);
        try{
            Check(!link.Enabled&&!Directory.Exists(folder),"startup off by default");
            link.Set(true);
            Check(link.Enabled,"startup shortcut target");
            link.Set(true);
            Check(Directory.GetFiles(folder).Length==1,"no duplicate startup entries");
            link.Set(false);
            Check(!link.Enabled&&Directory.GetFiles(folder).Length==0,"disable startup");
        }finally{
            if(Directory.Exists(folder)){link.Set(false);Directory.Delete(folder);}
        }
    }
    static IEnumerable<GlyphRunDrawing> TextRuns(Drawing drawing){
        var run=drawing as GlyphRunDrawing;
        if(run!=null)yield return run;
        var group=drawing as DrawingGroup;
        if(group!=null)foreach(var child in group.Children)
            foreach(var item in TextRuns(child))yield return item;
    }
    static void CheckWeekendColors(){
        var jan=new DateTime(2027,1,1);
        var p=new Print(new Book(jan.AddDays(1),null)); // Saturday is today.
        foreach(bool export in new[]{false,true}){
            string accent=export?"#426B9E":"#B45448";
            var visual=new DrawingVisual();
            using(var dc=visual.RenderOpen()){p.D=dc;p.Album(jan,export,accent);}
            var runs=TextRuns(visual.Drawing).ToArray();
            for(int column=5;column<=6;column++){
                var header=runs.First(r=>r.Bounds.Contains(new Point(93+column*114,91)));
                Check(header.ForegroundBrush==Print.ColorOf(accent),"weekend header");
                for(int row=0;row<5;row++){
                    var center=new Point(51+column*114,127+row*94);
                    var number=runs.First(r=>r.Bounds.Contains(center));
                    Check(number.ForegroundBrush==header.ForegroundBrush,"weekend date matches header");
                }
            }
        }
    }
    static void CheckCodes(Print p,List<Place> all){
        var reader=new ZXing.BarcodeReaderGeneric();
        reader.AutoRotate=true;
        reader.Options.PossibleFormats=new[]{ZXing.BarcodeFormat.QR_CODE};
        var unique=new HashSet<string>();
        foreach(var place in all)
        foreach(var r in new[]{Print.CodeBox,Print.LargeCodeBox,Print.LargeTicketCodeBox}){
            bool ticket=r==Print.LargeTicketCodeBox;
            p.LargeCode=r!=Print.CodeBox;
            var bmp=Print.Render((int)r.Width,(int)r.Height,1,dc=>{
                dc.PushTransform(new TranslateTransform(-r.X,-r.Y));
                p.D=dc;
                if(ticket)p.Ticket(place,false,false);else p.CardReverse(place);
                dc.Pop();
            });
            var pixels=new byte[bmp.PixelWidth*bmp.PixelHeight*4];
            bmp.CopyPixels(pixels,bmp.PixelWidth*4,0);
            var result=reader.Decode(pixels,bmp.PixelWidth,bmp.PixelHeight,ZXing.RGBLuminanceSource.BitmapFormat.BGRA32);
            Check(result!=null&&result.Text==CardCode.Text(place),(ticket?"ticket":"card")+" QR "+place.Key+" "+r.Width);
            if(r==Print.CodeBox)Check(unique.Add(result.Text),"duplicate QR "+place.Key);
        }
        p.LargeCode=false;
    }
    static void CheckMap(){
        var land=new Land();
        var center=new Point(513,96);
        Func<double,double,bool> onLand=(lat,lon)=>
            land.Map(new Place{Lat=lat,Lon=lon},center,9).FillContains(center);
        // A coast drawn the long way across the date line flips these entire latitude bands.
        Check(onLand(67,25),"Finnish Lapland rendered as sea");
        Check(!onLand(67,-5)&&!onLand(71.2,0),"false land bands in the Norwegian Sea");
        Check(!onLand(-16.51,-130),"false land band across the South Pacific");
        Check(onLand(67,179)&&onLand(67,-179),"Chukotka crosses the date line");
        Check(onLand(71.2,179.8)&&onLand(71.2,-179.8),"Wrangel Island crosses the date line");
        Check(onLand(-87,0),"Antarctic interior rendered as sea");
#if CHINA
        // A point on Beijing's eastern edge must follow both map projections.
        var beijing=new Place{Lat=39.9,Lon=116.4};
        foreach(double scale in new[]{8.0,9.0}){
            var lines=Land.Provinces(beijing,center,scale);
            var edge=new Point(center.X+.344*Math.Cos(39.9*Math.PI/180)*scale,center.Y-.059*scale);
            Check(lines.IsFrozen&&lines.StrokeContains(new Pen(Brushes.Black,.5),edge),"projected province boundary");
        }
#endif
    }
    static void CheckDistance(Book b,Print p,string state){
        var first=b.Days[b.First];
        var route=p.Distance;
        Check(!route.Ready&&b.Origin=="","location opt-in");
        var cities=City.Read().ToList();
        var sh=City.Search(cities,"上海市").First();
        Check(sh.Name=="上海"&&City.Search(cities,"SHANGHAI").First().Id==sh.Id,"city search");
        Check(City.Search(cities,"Shenzhen").First().Name=="深圳"&&City.Search(cities,"xian").First().Name=="西安","prefer exact pinyin");
        Check(City.Search(cities,"Paris").First().Region=="法国","disambiguate namesakes");
        Check(!City.Search(cities,"无匹配地点XYZ").Any(),"unknown city");
        route.Select(sh);
        Check(route.Ready&&route.Label(new Place{Lat=sh.Point.Latitude,Lon=sh.Point.Longitude})=="<1 km","same origin");
        string km=route.Label(first);
#if CHINA
        Check(km=="948 km"&&km!=route.Label(b.Days[b.First.AddDays(1)]),"Shanghai to Zhaozhou Bridge");
#else
        Check(km.StartsWith("1,91")&&km!=route.Label(b.Days[b.First.AddDays(1)]),"distance changes with ticket");
#endif
        Print.Save("preview/distance.png",Print.Render(Print.W,Print.H,1.5,dc=>{p.D=dc;p.Ticket(first,false,false);}));
        p.LargeCode=true;
        Print.Save("preview/ticket-qr.png",Print.Render(Print.W,Print.H,1.5,dc=>{p.D=dc;p.Ticket(first,false,false);}));
        p.LargeCode=false;
        var stored=new Book(b.First,state);
        stored.Origin=b.Origin;stored.Save();
        stored=new Book(b.First,state);
        var restored=new DistanceSource(stored);
        Check(restored.Ready&&restored.Label(first)==km,"restore city");
        // Exercise the same decision logic as the Windows sensor without reading a real location.
        stored.Origin="auto";
        var sample=new GeoPosition<GeoCoordinate>(DateTimeOffset.UtcNow.AddHours(-1),new GeoCoordinate(0,179.9));
        Check(!restored.Accept(GeoPositionStatus.Ready,GeoPositionPermission.Granted,sample,TimeSpan.Zero),"ignore stale fix");
        Check(restored.Accept(GeoPositionStatus.NoData,GeoPositionPermission.Granted,sample,TimeSpan.FromSeconds(16))&&!restored.Ready,"timeout");
        sample.Timestamp=DateTimeOffset.UtcNow;
        Check(restored.Accept(GeoPositionStatus.Ready,GeoPositionPermission.Granted,sample,TimeSpan.Zero),"fresh fix");
        Check(restored.Label(new Place{Lat=0,Lon=-179.9})=="22 km","date line");
        stored.Save();
        var fresh=new Book(b.First,state);
        Check(fresh.Origin=="auto"&&!new DistanceSource(fresh).Ready&&!File.ReadAllText(state).Contains("179.9"),"automatic fix stays in memory");
        restored.Accept(GeoPositionStatus.Ready,GeoPositionPermission.Denied,sample,TimeSpan.Zero);
        Check(!restored.Ready&&restored.Label(first)=="设置位置","unavailable location");
        restored.Select(sh);
        Check(!restored.Accept(GeoPositionStatus.Ready,GeoPositionPermission.Granted,sample,TimeSpan.Zero)
            &&restored.Label(first)==km,"manual choice wins");
        restored.Select(null);stored.Save();
        Check(new Book(b.First,state).Origin==""&&!restored.Ready,"clear origin");
        File.Delete(state);
    }
    static void CheckThemes(Print p,List<Place> all){
        Check(all.All(v=>v.Accent!=Place.ClassicAccent),"missing or unknown scenery type");
        Check(all.Select(v=>v.Accent).Distinct().Count()==7,"seven scenery colors");
        var inland=new[]{"湖泊","河流","瀑布","湿地","运河","温泉"};
        Check(all.All(v=>(v.Kind=="海洋")==(v.Accent=="#398D92")),"coastal teal");
        Check(all.All(v=>inland.Contains(v.Kind)==(v.Accent=="#426B9E")),"inland blue");
        var samples=new[]{"山","湖泊","海洋","草原",all.Any(v=>v.Kind=="极光")?"极光":"冰雪景观","城镇","建筑"}
            .Select(kind=>all.First(v=>v.Kind==kind)).ToList();
        const int gap=12;
        Print.Save("preview/themes.png",Print.Render(Print.W,(Print.H+gap)*samples.Count-gap,1,dc=>{
            p.D=dc;
            for(int i=0;i<samples.Count;i++){
                dc.PushTransform(new TranslateTransform(0,i*(Print.H+gap)));
                p.Ticket(samples[i],true,false);
                dc.Pop();
            }
        }));
    }
    static void CheckFooter(Print p,DateTime jan){
        DateTime test=jan.AddMonths(-1);
        Check(MonthArt.IsTest(test)&&!MonthArt.IsTest(jan.AddMonths(11)),"separate test and regular December");
#if CHINA
        for(int i=-1;i<12;i++){
            var icon=new DrawingVisual();
            using(var dc=icon.RenderOpen())MonthArt.Draw(dc,jan.AddMonths(i));
            var rect=icon.Drawing.Bounds;
            Check(!rect.IsEmpty&&new Rect(32,586,120,68).Contains(rect),"China footer art "+i+" "+rect);
        }
#endif
        Check(p.Progress(test,3,7,false)=="测试周   /   已收集  3  /  7","test progress");
        p.Hover="progress";
        Check(p.Progress(jan,1,31,false).Contains("＋")&&p.Progress(test,7,7,false).Contains("导出"),"progress hover");
        Check(p.Progress(test,7,7,true)=="测试周   /   已收集  7  /  7","clean export");
        p.Hover="";
        Check(p.Progress(jan,1,31,false)=="已收集  1  /  31","restore progress");
        Print.Save("preview/month-decorations.png",Print.Render(624,412,2,dc=>{
            p.D=dc;p.Box(0,0,624,412,Print.Paper);
            for(int i=0;i<12;i++){
                int x=78+i%4*156,y=46+i/4*98;
                dc.PushTransform(new TranslateTransform(x-92,y-620));
                MonthArt.Draw(dc,jan.AddMonths(i));dc.Pop();
                p.T((i+1)+" 月",x,y+43,12,Print.Gray,Print.Sans,true,.5);
            }
            p.Box(24,311,576,1,Print.Line);
            p.T("2026 年 12 月  ·  测试周",141,359,14,Print.Ink,Print.Sans,true,.5);
#if CHINA
            dc.PushTransform(new TranslateTransform(376,359));
#else
            dc.PushTransform(new TranslateTransform(253,359));
#endif
            dc.PushTransform(new ScaleTransform(1.35,1.35));
            dc.PushTransform(new TranslateTransform(-MonthArt.ArtCenter(0),-620));
            MonthArt.Draw(dc,test);dc.Pop();dc.Pop();dc.Pop();
            p.Grain(412);
        }));
        Print.Save("preview/test-month.png",Print.Render(Print.W,Print.MH,1.5,dc=>{
            p.D=dc;p.Album(test,false,p.B.Days[p.B.First].Accent);
        }));
#if CHINA
        p.Export("preview/2027-10.png",jan.AddMonths(9),p.B.Days[jan.AddMonths(9)].Accent);
        p.Export("preview/2027-12.png",jan.AddMonths(11),p.B.Days[jan.AddMonths(11)].Accent);
#endif
    }
    public static void Run(){
        Directory.CreateDirectory("preview");
        CheckStartup();
        CheckWeekendColors();
        CheckMap();
        string state="preview/check-"+Guid.NewGuid()+".ini";state=Path.GetFullPath(state);
        var day=new DateTime(2026,12,25);
        Guide.Test(day,state);
        Widget.TestActions(day);
        Book b=new Book(day,state);
        Check(b.Days.Count==372&&b.Shown==day&&!b.Pending,"schedule");
        Check(!b.Collect(day.AddDays(1))&&b.Collect(day)&&!b.Collect(day),"collection");
        b.Save();b=new Book(day.AddDays(1),state);
        Check(b.Shown==day&&b.Pending&&b.Saved.Contains(day),"restart");
        b.Advance();Check(b.Shown==day.AddDays(1),"advance");
        b.Save();b=new Book(day.AddDays(7),state);
        for(int i=2;i<=7;i++){
            Check(b.Pending,"missed day on restart");
            b.Advance();Check(b.Shown==day.AddDays(i),"advance one scheduled day");
        }
        b.Advance();
        Check(!b.Pending&&b.Shown==b.Today,"stop at the new year");
        foreach(var date in b.InMonth(day))b.Collect(date);
        Check(b.Complete(day)&&!b.Complete(b.Shown),"month gate");
        File.Delete(state);
        b=new Book(day,null);
        Print p=new Print(b);
        if(Directory.Exists("src")&&!File.Exists("src/pass.ico"))p.WriteIcon();
        Print.Save("preview/today.png",Print.Render(Print.W,Print.H,1.5,dc=>{p.D=dc;p.Ticket(b.Days[day],false,false);}));
        CheckDistance(b,p,state);
        b.Tick(b.Last);
        while(b.Pending)b.Advance();
        var all=b.Days.Values.ToList();
        CheckThemes(p,all);
#if CHINA
        var sample=all[7];
#else
        var sample=all[4];
#endif
        p.Distance.Select(City.Search(City.Read(),"上海").First());
        Check(p.Distance.OriginLabel=="上海","card origin city");
        b.Collect(sample.Date);
        Print.Save("preview/card.png",Print.Render(Print.CardW*2+60,Print.CardH+40,1.5,dc=>{
            p.D=dc;
            p.Box(0,0,Print.CardW*2+60,Print.CardH+40,"#DDE5E3");
            dc.PushTransform(new TranslateTransform(20,20));
            p.PhotoCard(sample,false,false);
            dc.PushTransform(new TranslateTransform(Print.CardW+20,0));
            p.CardReverse(sample);
            dc.Pop();dc.Pop();
        }));
        Check(all.All(p0=>!string.IsNullOrWhiteSpace(p0.LocalName)&&!string.IsNullOrWhiteSpace(p0.EnglishName)),"local names");
#if CHINA
        Check(all[0].LocalName=="赵州桥"&&all[0].EnglishName=="Zhaozhou Bridge"&&all[371].Name=="深圳湾天际线","China name mapping");
        Check(all.All(v=>v.Lat>17&&v.Lat<54&&v.Lon>73&&v.Lon<135&&v.Name==v.LocalName),"China coordinates and names");
        Check(all.Select(v=>v.Number).Distinct().Count()==372&&all.Select(v=>v.Country).Distinct().Count()==34,"China coverage");
        Check(all.Select(v=>new {v.Sheet,v.Row,v.Col}).Distinct().Count()==372,"distinct atlas cells");
        Check(all.Take(7).Select(v=>v.Accent).Distinct().Count()==7,"test week colors");
#else
        Check(all[0].LocalName=="銀山温泉"&&all[0].EnglishName=="Ginzan Onsen"&&all[155].LocalName=="Colosseo","name mapping");
#endif
        Print.Save("preview/card-dates.png",Print.Render(Print.CardW,240,1.5,dc=>{
            p.D=dc;
            var start=new DateTime(2027,1,1);
            foreach(int i in new[]{0,3,5}){
                dc.PushClip(new RectangleGeometry(new Rect(0,0,Print.CardW,72)));
                p.PhotoCard(b.Days[start.AddDays(i)],i==3,i==5);
                dc.Pop();
                dc.PushTransform(new TranslateTransform(0,80));
            }
            dc.Pop();dc.Pop();dc.Pop();
        }));
#if CHINA
        var cardSamples=new[]{all[0],all[2],all[7],all[13],all.OrderByDescending(v=>v.EnglishName.Length).First(),
#else
        var cardSamples=new[]{all[0],all[2],all.First(v=>v.Typography=="thai"),
            all.First(v=>v.Typography=="tibetan"),all.First(v=>v.Typography=="cyrillic"),
#endif
            all.OrderByDescending(v=>v.LocalName.Length).First()};
        Print.Save("preview/card-names.png",Print.Render(720,120*cardSamples.Length,1.5,dc=>{
            p.D=dc;p.Box(0,0,720,120*cardSamples.Length,Print.Paper);
            foreach(var v in cardSamples){
                dc.PushTransform(new TranslateTransform(0,-345));
                Lettering.CardNames(dc,v,false);dc.Pop();
                dc.PushTransform(new TranslateTransform(360,10));
                Lettering.CardNames(dc,v,true);dc.Pop();
                dc.PushTransform(new TranslateTransform(0,120));
            }
            foreach(var v in cardSamples)dc.Pop();
        }));
        for(int i=0;i<all.Count;i++){
            var v=all[i];Check(v.Date==day.AddDays(i)&&Math.Abs(v.Lat)<=90&&Math.Abs(v.Lon)<=180,"sequence");
            Check(p.Gallery.Art(v).PixelWidth>=160,"art "+i);b.Collect(v.Date);
            Check(p.Distance.Label(v).EndsWith(" km"),"distance "+v.Name);
            var visual=new DrawingVisual();
            using(var dc=visual.RenderOpen()){p.D=dc;p.Ticket(v,false,false);}
            VerifyText(visual.Drawing,v);
            Check(new Rect(200,47,359,129).Contains(p.LetteringBounds),"title bounds "+v.Name+" "+p.LetteringBounds);
            using(var dc=visual.RenderOpen())Lettering.CardNames(dc,v,false);
            Check(new Rect(18,381,324,47).Contains(visual.Drawing.Bounds),"card local name "+v.Name+" "+visual.Drawing.Bounds);
            using(var dc=visual.RenderOpen())Lettering.CardNames(dc,v,true);
            Check(new Rect(18,9,324,81).Contains(visual.Drawing.Bounds),"card translations "+v.Name+" "+visual.Drawing.Bounds);
            using(var dc=visual.RenderOpen()){p.D=dc;p.PhotoCard(v,true,false);p.CardReverse(v);}
            VerifyText(visual.Drawing,v);
            Check(new Rect(-1,-1,Print.CardW+2,Print.CardH+2).Contains(visual.Drawing.Bounds),"card bounds "+v.Name);
        }
        CheckCodes(p,all);
        p.Distance.Select(null);
        var jan=new DateTime(2027,1,1);
        CheckFooter(p,jan);
        p.Export("preview/2027-01.png",jan,b.Days[jan].Accent);
        var samples=new[]{0,1,2,7,9,12,17,18,25,38,50,54,74,93,105,111,124,153,156,212,244,274,282,296,305,330,336,344,348,358,361,363};
        Print.Save("preview/type.png",Print.Render(1500,8*180,1,dc=>{
            p.D=dc;
            for(int i=0;i<samples.Length;i++){
                dc.PushTransform(new TranslateTransform(375*(i%4)-193,180*(i/4)-47));
                dc.PushClip(new RectangleGeometry(new Rect(193,47,374,179)));
                p.Ticket(all[samples[i]],false,false);dc.Pop();dc.Pop();
            }
        }));
        Print.Save("preview/languages.png",Print.Render(Print.W,Print.H*4,1,dc=>{
            p.D=dc;foreach(int i in new[]{2,12,93,155}){p.Ticket(all[i],false,false);dc.PushTransform(new TranslateTransform(0,Print.H));}for(int i=0;i<4;i++)dc.Pop();
        }));
        Print.Save("preview/month.png",Print.Render(Print.W,Print.MH,1,dc=>{p.D=dc;p.Album(jan,false,b.Days[jan].Accent);}));
        Print.Save("preview/places.png",Print.Render(Print.W,Print.H*4,1,dc=>{
            p.D=dc;foreach(int i in new[]{1,6,7,371}){p.Ticket(all[i],false,false);dc.PushTransform(new TranslateTransform(0,Print.H));}for(int i=0;i<4;i++)dc.Pop();
        }));
        for(int s=0;s<2;s++){
            int start=s==0?0:192, n=s==0?192:180;
            Print.Save("preview/index"+s+".png",Print.Render(1320,(n/12)*120,1,dc=>{
                p.D=dc;p.Box(0,0,1320,2000,Print.Paper);
                for(int i=0;i<n;i++){Place v=all[start+i];int x=i%12*110,y=i/12*120;
                    p.Image(v,x+7,y,96);p.T(v.Name,x+55,y+105,11,Print.Ink,Print.Sans,false,.5,106);}
            }));
        }
        b.Tick(b.Last.AddDays(1));Check(!b.Pending,"end of schedule");
        File.WriteAllText("preview/result.txt","OK - "+Edition.Id+", 372 days, barcode clicks and matching QR codes decoded from ticket popups and both card sizes, card faces, layout switching, stamps, Arctic and Pacific land/sea fills, date line, polar cap, 12 monthly decorations, test week, progress hover, seven scenery colors, distances, city search, location settings, images, multilingual titles and glyph checks, collection, restart, cross-year, month export, continuous page turns, return to today, midnight tear, month clicks, end of schedule "+DateTime.Now);
    }
    [STAThread] static void Main(string[] args){
        AppDomain.CurrentDomain.AssemblyResolve+=CardCode.Resolve;
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Directory.SetCurrentDirectory(Book.Root);
        bool check=args.Contains("--check");
        try{if(check)Run();else Widget.Start();}
        catch(Exception e){
            if(check)File.WriteAllText("preview/result.txt",e.ToString());
            else MessageBox.Show(e.Message,Edition.Title);
            Environment.ExitCode=1;
        }
    }
}
}
