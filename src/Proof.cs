using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Globalization;
using System.Windows.Media.Imaging;
namespace Views {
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
    public static void Run(){
        Directory.CreateDirectory("preview");
        string state="preview/check-"+Guid.NewGuid()+".ini";state=Path.GetFullPath(state);
        var day=new DateTime(2026,12,25);
        Widget.TestActions(day);
        Book b=new Book(day,state);
        Check(b.Days.Count==372&&b.Shown==day&&!b.Pending,"schedule");
        Check(!b.Collect(day.AddDays(1))&&b.Collect(day)&&!b.Collect(day),"collection");
        b.Save();b=new Book(day.AddDays(1),state);
        Check(b.Shown==day&&b.Pending&&b.Saved.Contains(day),"restart");
        b.Advance();Check(b.Shown==day.AddDays(1),"advance");
        b.Tick(day.AddDays(7));b.Advance();
        Check(b.Shown.Year==2027&&b.Shown.Day==1,"skip to new year");
        foreach(var date in b.InMonth(day))b.Collect(date);
        Check(b.Complete(day)&&!b.Complete(b.Shown),"month gate");
        File.Delete(state);
        b=new Book(day,null);
        Print p=new Print(b);
        if(Directory.Exists("src")&&!File.Exists("src/pass.ico"))p.WriteIcon();
        Print.Save("preview/today.png",Print.Render(Print.W,Print.H,1.5,dc=>{p.D=dc;p.Ticket(b.Days[day],false,false);}));
        b.Tick(b.Last);b.Advance();
        var all=b.Days.Values.ToList();
        Check(all.All(p0=>!string.IsNullOrWhiteSpace(p0.LocalName)&&!string.IsNullOrWhiteSpace(p0.EnglishName)),"local names");
        Check(all[0].LocalName=="銀山温泉"&&all[0].EnglishName=="Ginzan Onsen"&&all[155].LocalName=="Colosseo","name mapping");
        for(int i=0;i<all.Count;i++){
            var v=all[i];Check(v.Date==day.AddDays(i)&&Math.Abs(v.Lat)<=90&&Math.Abs(v.Lon)<=180,"sequence");
            Check(p.Gallery.Art(v).PixelWidth>=160,"art "+i);b.Collect(v.Date);
            var visual=new DrawingVisual();
            using(var dc=visual.RenderOpen()){p.D=dc;p.Ticket(v,false,false);}
            VerifyText(visual.Drawing,v);
            Check(new Rect(200,47,359,129).Contains(p.LetteringBounds),"title bounds "+v.Name+" "+p.LetteringBounds);
        }
        var jan=new DateTime(2027,1,1);p.Export("preview/2027-01.png",jan);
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
        Print.Save("preview/month.png",Print.Render(Print.W,Print.MH,1,dc=>{p.D=dc;p.Album(jan,false);}));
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
        File.WriteAllText("preview/result.txt","OK - 372 days, images, multilingual titles and glyph checks, collection, restart, cross-year, month export, continuous page turns, return to today, midnight tear, month clicks, end of schedule "+DateTime.Now);
    }
    [STAThread] static void Main(string[] args){
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Directory.SetCurrentDirectory(Book.Root);
        bool check=args.Contains("--check");
        try{if(check)Run();else Widget.Start();}
        catch(Exception e){
            if(check)File.WriteAllText("preview/result.txt",e.ToString());
            else MessageBox.Show(e.Message,"每日风景日历");
            Environment.ExitCode=1;
        }
    }
}
}
