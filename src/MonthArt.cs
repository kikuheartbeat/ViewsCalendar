using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace Views {
// Draw at ticket scale and reuse the same vector artwork for the 3x PNG export.
sealed partial class MonthArt {
    const string Gold="#E8AB39", Sun="#FFD369", Red="#CF4434", Ruby="#A82F38",
        Green="#348664", Pine="#215B50", Leaf="#79A747", Sky="#69B9CD",
        Blue="#396D9E", Plum="#765581", Cream="#FFF1CE", Dark="#313D53";
    static readonly DrawingGroup[] art=new DrawingGroup[13];
    readonly DrawingContext d;
    MonthArt(DrawingContext context){d=context;}
    public static bool IsTest(DateTime month){return month.Year==2026&&month.Month==12;}
    public static void Draw(DrawingContext dc,DateTime month){
        int key=IsTest(month)?0:month.Month;
#if CHINA
        if(month.Year==2025&&month.Month==12)key=0;
#endif
        if(art[key]==null){
            var drawing=new DrawingGroup();
            using(var context=drawing.Open()){
                var a=new MonthArt(context);
#if CHINA
                Action[] paint={a.ChinaMap,a.Snow,a.SpringFestival,a.PeachBlossoms,a.Kite,
                    a.Wheat,a.Zongzi,a.Watermelon,a.Surf,a.MidAutumn,a.Rice,a.Maples,a.WinterSolstice};
#else
                Action[] paint={a.TestWeek,a.Snow,a.SpringFestival,a.Shamrocks,a.Tulips,
                    a.Fireworks,a.Roses,a.Watermelon,a.Surf,a.Oktoberfest,a.Maples,a.Candles,a.Christmas};
#endif
                paint[key]();
            }
            drawing.Freeze();
            art[key]=drawing;
        }
        dc.PushTransform(new TranslateTransform(ArtCenter(key),620));
        dc.DrawDrawing(art[key]);
        dc.Pop();
    }
    internal static double ArtCenter(int key){
#if CHINA
        return 92;
#else
        return key==0?36:92;
#endif
    }
    static Pen PenOf(string color,double width){
        return new Pen(Print.ColorOf(color),width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
    }
    void Shape(string color,string path){
        d.DrawGeometry(Print.ColorOf(color),null,Geometry.Parse(path));
    }
    void Line(string color,double width,string path){
        d.DrawGeometry(null,PenOf(color,width),Geometry.Parse(path));
    }
    void Dot(string color,double x,double y,double r){
        d.DrawEllipse(Print.ColorOf(color),null,new Point(x,y),r,r);
    }
    void At(double x,double y,double scale,double angle,Action draw){
        d.PushTransform(new TranslateTransform(x,y));
        d.PushTransform(new RotateTransform(angle));
        d.PushTransform(new ScaleTransform(scale,scale));
        draw();
        d.Pop();d.Pop();d.Pop();
    }
    void Spark(double x,double y,double size,string color){
        At(x,y,size/5,0,()=>Shape(color,"M0 -5 Q.8 -.8 4 0 Q.8 .8 0 5 Q-.8 .8 -4 0 Q-.8 -.8 0 -5Z"));
    }
#if !CHINA
    void TestWeek(){
        string[] colors={Red,Blue,"#CE8528",Plum,Green,"#238D98","#598DBA"};
        string[] paths={
            // Asia
            "M1 11L5 10 4 7 7 7 7 3 10 5 13 2 17 1 16 3 22 3 24 5 28 4 26 7 24 7 23 10 22 8 20 9 22 11 20 14 19 12 18 14 19 16 16 17 17 20 15 21 13 17 11 18 9 21 7 16 4 15 6 17 3 19 0 14 3 14Z M23 12L23 15 20 17 22 14Z M14 20L18 24 16 24Z M18 23L21 21 22 24 20 25Z M18 25L23 26 23 27 19 26Z M21 18L23 20 21 20Z",
            // Europe
            "M1 19L6 19 7 17 5 15 9 14 11 12 11 10 13 12 16 12 18 9 15 9 17 6 16 5 13 10 10 9 12 6 15 2 19 1 21 4 19 5 21 7 24 6 26 4 27 11 25 15 23 15 24 18 20 17 18 20 19 23 16 21 14 18 12 18 15 22 13 24 13 22 10 18 8 19 6 23 2 24Z M6 8L8 9 8 11 9 13 5 14 6 12 5 10Z M2 11L4 10 4 13 2 14Z M1 5L4 5 3 7 1 6Z M9 20L10 23 9 23Z",
            // Africa
            "M3 6L5 5 6 3 12 2 12 4 15 5 16 4 19 4 21 9 23 12 26 11 25 14 21 17 21 20 19 21 18 24 15 27 12 27 11 23 9 19 10 16 8 14 4 15 1 12 1 9Z M23 21L25 18 24 23 22 24Z",
            // North America
            "M0 5L4 3 9 5 12 3 15 6 13 8 16 11 18 8 21 11 24 12 22 14 20 14 17 17 18 20 16 19 14 18 12 19 12 21 15 20 15 23 18 25 17 26 13 23 10 22 8 18 8 20 6 16 6 12 7 10 4 7 1 9 2 7 0 7Z M18 2L23 0 28 1 26 5 23 6 21 9Z M12 1L16 0 16 3 14 3Z M16 5L18 4 19 7 17 7Z M18 21L21 22 18 22Z",
            // South America
            "M6 3L10 1 12 2 15 2 18 5 17 6 23 8 24 10 21 13 20 16 16 18 15 20 13 20 12 23 11 25 13 27 10 26 9 22 9 18 8 14 5 12 3 8 5 6Z",
            // Oceania
            "M1 14L5 12 7 9 9 10 10 8 13 8 12 10 15 12 16 6 18 11 21 14 20 18 17 21 14 20 13 17 10 16 6 17 3 19 1 19 2 17Z M15 22L18 22 17 25Z M9 3L11 2 13 3 15 2 18 4 21 7 17 6 15 5 11 6Z M25 17L27 19 25 22 24 21Z M24 21L25 23 21 26 20 25Z M23 9L26 11 25 12Z",
            // Antarctica
            "M0 4L4 7 6 11 9 12 12 8 12 5 17 3 20 5 24 5 26 9 25 11 28 13 26 16 23 17 23 20 20 23 15 24 13 21 14 18 11 18 10 21 6 19 7 17 4 16 5 13 3 10Z"
        };
        for(int i=0;i<paths.Length;i++){
            At(35*i,-15.4,1.1,0,()=>Shape(colors[i],paths[i]));
        }
    }
#endif
    void Flake(string color){
        for(int i=0;i<6;i++)At(0,0,1,i*60,()=>{
            Line(color,2.3,"M0 0V-22 M-5 -18L0 -13 5 -18 M-6 -12L0 -7 6 -12");
            Dot(color,0,-22,1.8);
        });
        Dot("#D5EEF2",0,0,4);
    }
    void Snow(){
        At(-38,6,.6,-12,()=>Flake(Sky));
        At(0,0,1,0,()=>Flake(Blue));
        At(38,-4,.7,18,()=>Flake("#4D99B5"));
        Spark(-26,-16,4,Gold);Spark(26,14,4,Gold);
        Dot(Sky,48,13,2);Dot(Sky,-49,-12,1.7);
    }
    void Crackers(){
        Line(Ruby,1.6,"M0 -19V17");
        for(int i=0;i<5;i++){
            int side=i%2==0?1:-1;
            At(5*side,i*7-13,1,-side*40,()=>{
                Shape(Red,"M-3 -6H3V7H-3Z");Shape(Ruby,"M1 -6H3V7H1Z");
                Line(Sun,1.6,"M-3 -4H3 M-3 5H3");
            });
        }
        Dot(Gold,0,-20,3);Spark(2,23,4,Gold);
    }
    void Fortune(){
        var fonts=new FontFamily(new Uri(Book.Root+"data/fonts/"),"STXingkai, ./#Yuji Syuku, KaiTi, STKaiti, Microsoft YaHei UI");
        var face=new Typeface(fonts,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal);
        var text=new FormattedText("福",CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,face,100,Print.ColorOf(Sun),1);
        // Center the brush strokes, independent of the font's side bearings and line spacing.
        var glyph=text.BuildGeometry(new Point());
        Rect b=glyph.Bounds;
        double scale=22/Math.Max(b.Width,b.Height);
        d.PushTransform(new ScaleTransform(scale,scale));
        d.PushTransform(new TranslateTransform(-b.X-b.Width/2,-b.Y-b.Height/2));
        d.DrawGeometry(Print.ColorOf(Sun),null,glyph);
        d.Pop();d.Pop();
    }
    void SpringFestival(){
        At(-37,-2,.96,12,Crackers);At(37,-2,.96,-12,Crackers);
        Shape(Ruby,"M0 -26L26 0 0 26 -26 0Z");
        Shape(Red,"M0 -23L23 0 0 23 -23 0Z");
        Line(Sun,1.3,"M0 -23L23 0 0 23 -23 0Z");
        Fortune();
        Spark(-52,-12,4,Gold);Spark(52,11,4,Gold);
    }
    void Clover(){
        Line(Pine,2.6,"M0 0Q-1 13 -11 22");
        foreach(int a in new[]{-110,0,110})At(0,0,1,a,()=>{
            Shape(Green,"M0 0C-21 -14 -7 -26 0 -18C7 -26 21 -14 0 0Z");
            Shape(Leaf,"M0 0C-21 -14 -7 -26 0 -18Z");
        });
        Dot("#C4CF63",0,0,2.6);
    }
    void Shamrocks(){
        At(-36,6,.65,-27,Clover);At(0,0,1,8,Clover);At(37,3,.72,24,Clover);
        Spark(-30,-16,5,Gold);Spark(24,-14,3.5,Gold);
    }
    void Tulip(string body,string highlight){
        Line(Green,2.5,"M0 -3V22");
        Shape(Green,"M0 22Q-13 19 -15 2Q-3 9 0 22Z");
        Shape(Leaf,"M0 22Q2 8 15 3Q12 19 0 22Z");
        Shape(body,"M-11 -21Q-6 -20 -5 -17L0 -24 6 -16 11 -21Q14 -1 0 0Q-13 -1 -11 -21Z");
        Shape(highlight,"M-11 -21Q0 -17 4 -1 Q-12 1 -11 -21Z");
    }
    void Tulips(){
        At(-32,3,.9,-19,()=>Tulip("#DB8834",Sun));
        At(31,3,.87,19,()=>Tulip("#D45567","#F49389"));
        Tulip(Ruby,"#ED584B");
    }
    void Burst(string c,string secondary){
        for(int i=0;i<16;i++)At(0,0,1,i*22.5,()=>{
            bool longRay=i%2==0;
            Line(longRay?c:secondary,1.8,longRay?"M0 -8V-18":"M0 -6V-13");
            Dot(longRay?secondary:c,0,longRay?-22:-17,1.45);
        });
        Dot(Gold,0,0,3);
    }
    void Fireworks(){
        At(-36,2,.74,7,()=>Burst(Blue,Sky));
        At(-3,-6,.92,0,()=>Burst(Red,Gold));
        At(35,0,.8,-8,()=>Burst(Plum,Red));
        Shape(Blue,"M-41 23Q-16 17 -7 4H6Q16 17 40 23Z");
        Shape("#B7DBE5","M-15 13L-7 4H6L14 13 5 10 1 14 -5 9Z");
        Line(Sky,1.5,"M-48 25H47");Spark(-22,-17,3,Gold);Spark(19,-15,4,Gold);
    }
    void Rose(){
        Shape(Pine,"M0 5Q13 -6 31 -2Q27 12 9 15Q23 16 25 24Q8 24 0 5Z");
        Shape(Green,"M-4 6Q-18 -6 -30 -2Q-26 16 -8 15Q-16 18 -18 23Q-4 24 -4 6Z");
        Shape(Ruby,"M-16 -8Q-15 -17 -9 -16Q-3 -24 6 -19Q17 -18 16 -8Q23 3 12 8Q9 18 -2 15Q-14 17 -15 7Q-23 0 -16 -8Z");
        Shape("#F36B61","M-15 -7Q-12 -19 -2 -15Q9 -23 15 -9Q6 -14 1 -10Q-7 -13 -15 -7Z");
        Shape("#EA4A43","M-15 -5Q-5 -5 3 6Q11 4 15 -3Q19 8 4 12Q-10 14 -15 -5Z");
        Line("#FFA184",2,"M-8 -4Q-8 -10 2 -8Q11 -6 6 0Q2 4 -2 -1Q-4 -5 2 -4");
    }
    void Roses(){
        At(-32,4,.76,-25,Rose);At(32,2,.8,20,Rose);At(0,-2,1,5,Rose);
    }
    void Melon(){
        Shape(Pine,"M0 -22L30 10Q0 43 -30 10Z");
        Shape("#BEDB76","M0 -22L28 8Q0 38 -28 8Z");
        Shape("#ED514B","M0 -22L25 5Q0 31 -25 5Z");
        Shape("#FC7860","M0 -22L-7 17Q-18 14 -25 5Z");
        foreach(int a in new[]{-32,-12,10,32})At(0,-22,1,a,()=>Shape(Dark,"M0 27Q-4 33 0 33Q4 33 0 27Z"));
        foreach(int a in new[]{-21,0,21})At(0,-22,1,a,()=>Dot(Dark,0,19,1.6));
    }
    void Watermelon(){
        At(-21,0,.92,-21,Melon);At(24,1,.88,21,Melon);
        Spark(0,-17,4,Gold);Spark(46,-8,3.5,Gold);
    }
    void Lens(){
        Shape(Blue,"M-14 -3Q-15 -10 -3 -10H7Q15 -10 14 -3L12 5Q10 11 0 10Q-13 9 -14 -3Z");
        Shape(Sky,"M-11 -3Q-11 -7 -4 -7H7Q11 -7 11 -3L9 4Q7 8 0 7Q-10 6 -11 -3Z");
        Line("#DEF8F4",2,"M-6 2L-1 -4 M-1 3L4 -3");
    }
    void Surf(){
        At(29,-2,1,32,()=>{
            Shape("#E97442","M0 -28C14 -19 11 11 5 25L0 22 -5 25C-11 11 -14 -19 0 -28Z");
            Shape(Sun,"M0 -28V22L-5 25C-11 11 -14 -19 0 -28Z");
            Shape(Cream,"M-10 -6L9 -14 10 -8 -10 0Z M-9 5L10 -3 9 0 -9 8Z");
        });
        At(-18,0,1,-9,()=>{
            Line("#E37545",3.5,"M-30 -1Q-22 -23 0 -20Q26 -18 30 0 M-34 -3H-27 M27 -3H34");
            Line(Blue,3.5,"M-6 -1Q0 -5 6 -1");
            At(-16,1,1,6,Lens);At(16,1,1,-6,Lens);
        });
        Line("#339AAB",2,"M-46 21Q-38 16 -30 21T-14 21T2 21T18 21T34 21T50 21");
        Spark(48,-14,5,Gold);
    }
    void Mug(){
        Line("#BC7831",4,"M9 -7Q23 -13 20 0Q20 10 9 9");
        Shape("#AE6626","M-13 -12H13V16Q13 21 9 21H-9Q-13 21 -13 16Z");
        Shape(Gold,"M-11 -12H11V16H-11Z");
        Line(Sun,3,"M-7 -3V12 M0 -3V12 M7 -3V12");
        Shape("#E3AB58","M-14 -9Q-18 -23 -7 -22Q0 -30 6 -22Q17 -23 14 -9Q10 -6 5 -8Q0 -4 -5 -7Q-9 -4 -14 -9Z");
        Shape("#FFFAE7","M-12 -10Q-16 -21 -6 -20Q0 -28 5 -20Q16 -21 12 -10Q7 -7 4 -10Q1 -5 -5 -10L-5 -4Q-8 1 -10 -4V-9Z");
    }
    void Oktoberfest(){
        At(-21,1,.94,17,Mug);At(21,1,.94,-17,()=>{
            d.PushTransform(new ScaleTransform(-1,1));Mug();d.Pop();
        });
        for(int i=-1;i<=1;i++)At(i*6,Math.Abs(i)*4-20,1,i*38,()=>Shape(Blue,"M0 -5L2 0 0 5 -2 0Z"));
        foreach(int side in new[]{-1,1})At(45*side,0,1,0,()=>{
            Shape(Sky,"M0 -12L5 -4 0 4 -5 -4Z");Shape(Blue,"M0 4L4 10 0 16 -4 10Z");
        });
    }
    void Maple(){
#if CHINA
        const string shade="#B82C31",light="#EA4834",vein="#8F2634";
#else
        const string shade="#DC472B",light="#F08335",vein=Ruby;
#endif
        Line("#99562E",2,"M0 9L-3 24");
        Shape(shade,"M0 -24L5 -13 10 -16 8 -3 15 -10 16 -5 24 -7 21 1 25 2 12 11 14 15 0 13 -14 15 -12 11 -25 2 -21 1 -24 -7 -16 -5 -15 -10 -8 -3 -10 -16 -5 -13Z");
        Shape(light,"M0 -24V13L-14 15 -12 11 -25 2 -21 1 -24 -7 -16 -5 -15 -10 -8 -3 -10 -16 -5 -13Z");
        Line(vein,1.25,"M0 -14V13 M-15 0L0 10 15 0");
    }
    void Maples(){
        At(-37,6,.62,-28,Maple);At(0,-1,1,9,Maple);At(37,-3,.7,34,Maple);
        Line(Gold,1.5,"M-52 -13Q-44 -20 -30 -17 M22 22Q35 25 49 14");
    }
    void Candle(){
        Shape("#EF9341","M-6 -6H6V18H-6Z");
        Shape(Sun,"M-6 -6H1V18H-6Z");
        Line(Ruby,2,"M-8 18H8 M0 -6V-11");
        Shape("#E65F27","M0 -10Q-11 -13 1 -26Q0 -21 5 -17Q7 -11 0 -10Z");
        Shape(Sun,"M0 -10Q-5 -13 0 -18Q6 -11 0 -10Z");
    }
    void Flower(string c,double x,double y,double size){
        At(x,y,size,0,()=>{
            for(int i=0;i<8;i++)At(0,0,1,i*45,()=>Dot(c,0,-5,2.6));
            Dot(Dark,0,0,4.6);Dot(Gold,0,0,1.4);
        });
    }
    void Candles(){
        At(-39,4,.95,0,Candle);At(39,4,.95,0,Candle);
        var face=Geometry.Parse("M-19 5C-29 -33 29 -33 19 5L13 11V18Q0 25 -13 18V11Z");
        d.DrawGeometry(Print.ColorOf(Cream),PenOf(Plum,2),face);
        Flower("#D34160",-9,0,1);Flower("#D34160",9,0,1);
        Shape(Plum,"M0 4L4 10 0 9 -4 10Z");
        Line(Dark,1.5,"M-8 13Q0 16 8 13 M-5 12V16 M0 13V17 M5 12V16");
        Flower(Gold,0,-15,.9);
        Spark(-12,-12,4,Green);Spark(12,-12,4,Green);
        Spark(-28,11,4,Gold);Spark(28,11,4,Gold);
    }
    void Gift(string color,string ribbon){
        Shape(color,"M-12 -6H12V13H-12Z M-14 -12H14V-6H-14Z");
        Line(ribbon,4,"M0 -10V13");
        Line(ribbon,2.4,"M0 -11C-14 -12 -8 -24 0 -11C14 -12 8 -24 0 -11Z");
    }
    void Christmas(){
        Shape("#955836","M-4 11H4V24H-4Z");
        Shape(Pine,"M0 -12L23 18H-23Z");
        Shape(Green,"M0 -18L19 8H-19Z");
        Shape(Leaf,"M0 -22L13 -2H-13Z");
        Shape(Gold,"M0 -29L2 -24 8 -24 3 -20 5 -15 0 -18 -5 -15 -3 -20 -8 -24 -2 -24Z");
        Line(Sun,1.4,"M-12 1Q-1 7 10 -3 M-15 10Q-4 18 15 8");
        Dot(Red,-4,-7,2.3);Dot(Red,6,6,2.7);Dot(Red,-9,12,2.5);Dot(Cream,1,14,1.6);
        At(-34,9,.98,-6,()=>Gift(Red,Sun));
        At(35,8,.96,7,()=>Gift(Blue,Sun));
        Spark(26,-16,5,Gold);Spark(-30,-18,4,Gold);
    }
}
}
