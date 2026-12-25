using System;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Views {
class Place {
    public DateTime Date;
    public string Name,Country,Location,Number,LocalName,EnglishName,Typography;
    public double Lat,Lon;
    public int Sheet,Row,Col,N;
    public string Key {get{return Date.ToString("yyyy-MM-dd");}}
    public string Coords {get{return Math.Abs(Lat).ToString("F2")+"°"+(Lat>=0?"N":"S")+"  "+Math.Abs(Lon).ToString("F2")+"°"+(Lon>=0?"E":"W");}}
}
class Book {
    public static string Root=AppDomain.CurrentDomain.BaseDirectory;
    public SortedDictionary<DateTime,Place> Days=new SortedDictionary<DateTime,Place>();
    public HashSet<DateTime> Saved=new HashSet<DateTime>();
    public DateTime Shown,Today;
    public DateTime First {get{return Days.Keys.First();}}
    public DateTime Last {get{return Days.Keys.Last();}}
    public double Zoom=1, X=Double.NaN,Y=Double.NaN;
    public bool Pin;
    public static DateTime Month(DateTime d){return new DateTime(d.Year,d.Month,1);}
    public List<DateTime> InMonth(DateTime d){return Days.Keys.Where(x=>Month(x)==Month(d)).ToList();}
    public bool Complete(DateTime d){var days=InMonth(d);return days.Count>0&&days.All(Saved.Contains);}
    public bool Pending {get{return Shown<Today && Shown<Last && Days.ContainsKey(Shown) && Days.Keys.Any(d=>d>Shown&&d<=Today);}}
    public void Tick(DateTime today){
        Today=today.Date;
        if(!Days.ContainsKey(Shown)||Shown>Today) Shown=Days.Keys.LastOrDefault(x=>x<=Today);
        if(Shown==default(DateTime)) Shown=First;
    }
    public void Advance(){Shown=Days.Keys.Last(x=>x<=Today);}
    public bool Collect(DateTime day){return day<=Shown&&day<=Today&&Days.ContainsKey(day)&&Saved.Add(day);}
    string state;
    public Book(DateTime today,string stateFile){
        state=stateFile;
        var places=File.ReadAllLines(Path.Combine(Root,"data","places.tsv")).Select((line,index)=>new{v=line.Split('\t'),i=index}).ToDictionary(o=>o.v[4]);
        var names=File.ReadAllLines(Path.Combine(Root,"data","names.tsv")).Select(line=>line.Split('\t')).ToDictionary(a=>a[0]);
        foreach(string line in File.ReadLines(Path.Combine(Root,"每日风景日历.md"))){
            string[] f=line.Split('|').Select(s=>s.Trim()).ToArray();
            DateTime d;
            if(f.Length<7||!DateTime.TryParseExact(f[1],"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out d))continue;
            if(!places.ContainsKey(f[3]))throw new Exception("请先在 data/places.tsv 添加该地点的坐标及图稿信息："+f[3]);
            var item=places[f[3]];int i=item.i;
            int n=i<9?3:i<84?5:6;
            int k=i<9?i:i<84?i-9:i-84;
            int alt=Array.IndexOf(new[]{"禾木村","火地岛海岸森林","东京塔与城市夜景","菲茨罗伊峰"},f[3]);
            int sheet=(i<9?0:i<84?1:4)+k/(n*n);
            if(alt>=0){sheet=12;k=alt;n=2;}
            string[] title;
            if(!names.TryGetValue(f[3],out title)||title.Length!=4)
                throw new Exception("请在 data/names.tsv 中填写当地名称、英文名称和字体样式："+f[3]);
            Days.Add(d,new Place{
                Date=d,Number=int.Parse(f[2]).ToString("000"),Name=f[3].Split('（')[0],Country=f[4],Location=f[5],
                LocalName=title[1],EnglishName=title[2],Typography=title[3],
                Lat=double.Parse(item.v[1],CultureInfo.InvariantCulture),Lon=double.Parse(item.v[2],CultureInfo.InvariantCulture),
                Sheet=sheet,N=n,Row=k/n%n,Col=k%n});
        }
        if(Days.Count==0)throw new Exception("日历中没有找到排期");
        if(state!=null && File.Exists(state)){
            foreach(string line in File.ReadLines(state)){
                string[] a=line.Split('=');
                if(a.Length!=2)continue;
                DateTime day;
                if(DateTime.TryParseExact(a[1],"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out day)&&Days.ContainsKey(day)){
                    if(a[0]=="shown")Shown=day;
                    if(a[0]=="stamp")Saved.Add(day);
                }
                double v;
                if(double.TryParse(a[1],NumberStyles.Float,CultureInfo.InvariantCulture,out v)&&!double.IsInfinity(v)&&!double.IsNaN(v)){
                    if(a[0]=="zoom")Zoom=Math.Max(.65,Math.Min(1.6,v));
                    if(a[0]=="x")X=v;
                    if(a[0]=="y")Y=v;
                    if(a[0]=="pin")Pin=v==1;
                }
            }
        }
        Tick(today);
    }
    public void Save(){
        if(state==null)return;
        var lines=new List<string>{"shown="+Shown.ToString("yyyy-MM-dd"),"zoom="+Zoom.ToString(CultureInfo.InvariantCulture),"x="+X.ToString(CultureInfo.InvariantCulture),"y="+Y.ToString(CultureInfo.InvariantCulture),"pin="+(Pin?"1":"0")};
        lines.AddRange(Saved.OrderBy(d=>d).Select(d=>"stamp="+d.ToString("yyyy-MM-dd")));
        Directory.CreateDirectory(Path.GetDirectoryName(state));
        File.WriteAllLines(state+".new",lines);
        if(File.Exists(state))File.Replace(state+".new",state,null);else File.Move(state+".new",state);
    }
}
class Land {
    class Ring {public Rect Box;public Point[] P;}
    List<Ring> rings=new List<Ring>();
    public Land(){
        using(var f=new BinaryReader(File.OpenRead(Path.Combine(Book.Root,"data","map.bin")))){
            while(f.BaseStream.Position<f.BaseStream.Length){
                var p=new Point[f.ReadInt32()];Rect b=Rect.Empty;
                for(int i=0;i<p.Length;i++){p[i]=new Point(f.ReadSingle(),f.ReadSingle());b.Union(p[i]);}
                rings.Add(new Ring{Box=b,P=p});
            }
        }
    }
    public StreamGeometry Map(Place p,Point center,double unit){
        double dx=unit*Math.Cos(p.Lat*Math.PI/180);
        Rect area=new Rect(p.Lon-360/dx,p.Lat-180/unit,720/dx,360/unit);
        var geo=new StreamGeometry();
        using(var ctx=geo.Open()){
            foreach(var ring in rings){
                if(!ring.Box.IntersectsWith(area))continue;
                bool first=true;
                foreach(var q in ring.P){
                    Point z=new Point(center.X+(q.X-p.Lon)*dx,center.Y-(q.Y-p.Lat)*unit);
                    if(first)ctx.BeginFigure(z,true,true);else ctx.LineTo(z,true,false);
                    first=false;
                }
            }
        }
        geo.Freeze();return geo;
    }
}
class Gallery {
    Dictionary<int,BitmapSource> sheets=new Dictionary<int,BitmapSource>();
    Dictionary<string,BitmapSource> pics=new Dictionary<string,BitmapSource>();
    public BitmapSource Art(Place p){
        if(pics.ContainsKey(p.Key))return pics[p.Key];
        string file=Path.Combine(Book.Root,"art",p.Key+".png");
        BitmapSource pic;
        if(File.Exists(file))pic=Read(file);
        else{
            if(!sheets.ContainsKey(p.Sheet))sheets[p.Sheet]=Read(Path.Combine(Book.Root,"art",p.Sheet.ToString("00")+".png"));
            var sheet=sheets[p.Sheet];
            int w=sheet.PixelWidth,h=sheet.PixelHeight;
            int x=p.Col*w/p.N,y=p.Row*h/p.N;
            int edge=(p.Col+1)*w/p.N, bottom=(p.Row+1)*h/p.N;
            x=Gutter(sheet,x,y,bottom,true);edge=Gutter(sheet,edge,y,bottom,true);
            y=Gutter(sheet,y,x,edge,false);bottom=Gutter(sheet,bottom,x,edge,false);
            pic=new CroppedBitmap(sheet,new Int32Rect(x,y,edge-x,bottom-y));
        }
        pic.Freeze();pics[p.Key]=pic;return pic;
    }
    // Locate the strip of bare paper between adjacent drawings, locally per cell.
    static int Gutter(BitmapSource src,int mark,int start,int end,bool vertical){
        int max=vertical?src.PixelWidth:src.PixelHeight;
        if(mark==0||mark==max)return mark;
        int r=(end-start)/10,len=end-start-12;
        var region=vertical?new Int32Rect(mark-r,start+6,2*r,len):new Int32Rect(start+6,mark-r,len,2*r);
        var pixels=new byte[region.Width*region.Height*4];
        src.CopyPixels(region,pixels,region.Width*4,0);
        int best=mark,score=int.MaxValue;
        for(int j=0;j<2*r;j++){
            int cost=Math.Abs(j-r);
            for(int i=0;i<len;i++){
                int offset=4*(vertical?i*region.Width+j:j*region.Width+i);
                if(pixels[offset]<208||pixels[offset+1]<222||pixels[offset+2]<225)cost+=10;
            }
            if(cost<score){best=mark-r+j;score=cost;}
        }
        return best;
    }
    static BitmapSource Read(string file){
        using(var stream=File.OpenRead(file)){
            var bmp=BitmapFrame.Create(stream,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad);
            BitmapSource src=new CachedBitmap(new FormatConvertedBitmap(bmp,PixelFormats.Bgra32,null,0),BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
            src.Freeze();return src;
        }
    }
}
}
