using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Views {
class Lettering {
    class Style {
        public Typeface Face;
        public CultureInfo Language;
        public double Size;
        public FlowDirection Direction;
        public Style(string culture,string family,double size,bool bundled=false,bool bold=false){
            var font=bundled?new FontFamily(new Uri(Path.Combine(Book.Root,"data","fonts")+Path.DirectorySeparatorChar),"./#"+family):new FontFamily(family);
            Face=new Typeface(font,FontStyles.Normal,bold?FontWeights.Bold:FontWeights.Normal,FontStretches.Normal);
            Language=CultureInfo.GetCultureInfo(culture);
            Direction=Language.TextInfo.IsRightToLeft?FlowDirection.RightToLeft:FlowDirection.LeftToRight;
            Size=size;
        }
        public FormattedText Line(string text,double size,string color){
            return new FormattedText(text,Language,Direction,Face,size,Print.ColorOf(color),1);
        }
    }
    static readonly Dictionary<string,Style> Styles=new Dictionary<string,Style>{
        {"jp",new Style("ja-JP","Yuji Syuku",52,true)},
        {"cn",new Style("zh-CN","KaiTi,STKaiti,SimSun",46,false,true)},
        {"border",new Style("vi-VN","Georgia,KaiTi,Microsoft YaHei",39,false,true)},
        {"kr",new Style("ko-KR","NanumMyeongjo",43,true,true)},
        {"arabic",new Style("ar-MA","Amiri",50,true,true)},
        {"indic",new Style("hi-IN","Tiro Devanagari Hindi",43,true)},
        {"thai",new Style("th-TH","Pridi",43,true)},
        {"lao",new Style("lo-LA","Leelawadee UI",40,false,true)},
        {"tibetan",new Style("bo-CN","Microsoft Himalaya",62)},
        {"khmer",new Style("km-KH","Leelawadee UI",38,false,true)},
        {"sinhala",new Style("si-LK","Nirmala UI",34,false,true)},
        {"punjabi",new Style("pa-IN","Nirmala UI",35,false,true)},
        {"burmese",new Style("my-MM","Myanmar Text",38,false,true)},
        {"thaana",new Style("dv-MV","MV Boli,Segoe UI",42)},
        {"ethiopic",new Style("am-ET","Ebrima",43,false,true)},
        {"armenian",new Style("hy-AM","Sylfaen",43)},
        {"georgian",new Style("ka-GE","Sylfaen",40)},
        {"greek",new Style("el-GR","Palatino Linotype",41,false,true)},
        {"cyrillic",new Style("ru-RU","Cambria",42,false,true)},
        {"roman",new Style("it-IT","Marcellus",42,true)},
        {"nordic",new Style("en-US","Barlow Semi Condensed",48,true)},
        {"serif",new Style("en-US","Spectral",42,true)}
    };
    static readonly Style Han=new Style("zh-CN",Print.Sans,14);
    static readonly Style English=new Style("en-US","Georgia",14);
    const double Left=211,TitleWidth=278,CaptionWidth=340;
    static void CenterLine(DrawingContext dc,FormattedText text,double x,double y){
        double start=text.FlowDirection==FlowDirection.RightToLeft?x+text.Width:x;
        // Align different scripts by visible ink instead of the typeface's line spacing.
        var bounds=text.BuildGeometry(new Point(start,0)).Bounds;
        dc.DrawText(text,new Point(start,y-bounds.Top-bounds.Height/2));
    }
    static string[] Split(Style style,string name){
        // Keep compound names together when wrapping across scripts.
        if(name.Contains(" · "))return name.Split('·').Select(x=>x.Trim()).ToArray();
        if(name=="あしかがフラワーパーク")return new[]{"あしかが","フラワーパーク"};
        if(name=="喀拉库勒湖与慕士塔格峰")return new[]{"喀拉库勒湖","与慕士塔格峰"};
        if(style.Line(name,26,Print.Ink).Width<=TitleWidth)return new[]{name};
        string[] result={name};
        double best=double.MaxValue;
        for(int i=1;i<name.Length-1;i++){
            if(name[i]!=' '&&style!=Styles["cn"]&&style!=Styles["jp"])continue;
            string a=name.Substring(0,i).Trim(),b=name.Substring(i).Trim();
            if(a.EndsWith("&")||a.EndsWith("-"))continue;
            double width=Math.Max(style.Line(a,26,Print.Ink).Width,style.Line(b,26,Print.Ink).Width);
            if(width<best){best=width;result=new[]{a,b};}
        }
        return result;
    }
    Place cached;
    DrawingGroup layout;
    internal Rect Bounds {get{return layout.Bounds;}}
    Place cardPlace;
    bool reverseFace;
    DrawingGroup cardText;
    public DrawingGroup CardText(Place p,bool reverse){
        if(cardPlace!=p||reverseFace!=reverse){
            cardText=new DrawingGroup();
            using(var dc=cardText.Open())CardNames(dc,p,reverse);
            cardText.Freeze();
            cardPlace=p;reverseFace=reverse;
        }
        return cardText;
    }
    public bool OverName(Place p,bool reverse,Point point){
        // Use each typeset line rather than making the entire footer clickable.
        foreach(var line in CardText(p,reverse).Children){
            Rect bounds=line.Bounds;
            bounds.Inflate(8,6);
            if(bounds.Contains(point))return true;
        }
        return false;
    }
    // Position by the visible glyphs, including accents and right-to-left runs.
    static void CardLine(DrawingContext dc,FormattedText text,Rect slot,bool centered){
        var ink=text.BuildGeometry(new Point()).Bounds;
        double scale=Math.Min(1,Math.Min(slot.Width/ink.Width,slot.Height/ink.Height));
        double x=slot.Left+(centered?(slot.Width-ink.Width*scale)/2:0);
        double y=slot.Top+(slot.Height-ink.Height*scale)/2;
        dc.PushTransform(new MatrixTransform(scale,0,0,scale,x-ink.Left*scale,y-ink.Top*scale));
        dc.DrawText(text,new Point());
        dc.Pop();
    }
    public static void CardNames(DrawingContext dc,Place p,bool reverse,bool hover=false){
        var style=Styles[p.Typography];
        string color=hover?p.Accent:Print.Ink;
        var title=style.Line(p.LocalName,style.Size*.62,color);
        if(reverse){
            CardLine(dc,title,new Rect(22,13,245,28),false);
            CardLine(dc,Han.Line(p.Subtitle,16,color),new Rect(22,48,316,17),false);
            CardLine(dc,English.Line(p.EnglishName,15,hover?p.Accent:Print.Gray),new Rect(22,70,316,16),false);
        }else if(style.Line(p.LocalName,17,Print.Ink).Width>316){
            var lines=Split(style,p.LocalName);
            double step=42.0/lines.Length;
            for(int i=0;i<lines.Length;i++)
                CardLine(dc,style.Line(lines[i],21,color),new Rect(22,386+i*step,316,step-4),true);
        }else CardLine(dc,title,new Rect(22,390,316,30),true);
    }
    public void Draw(DrawingContext dc,Place p){
        if(cached!=p){
            layout=new DrawingGroup();
            using(var output=layout.Open())Compose(output,p);
            layout.Freeze();cached=p;
        }
        dc.DrawDrawing(layout);
    }
    static void Compose(DrawingContext dc,Place p){
        Style style=Styles[p.Typography];
        var lines=Split(style,p.LocalName);
        var chinese=Han.Line(p.Subtitle,14,Print.Gray);
        var latin=English.Line(p.EnglishName,14,Print.Gray);
        bool stacked=chinese.Width+latin.Width+25>CaptionWidth;
        double center=stacked?89:94;
        double size=lines.Length==1?style.Size:29;
        double widest=lines.Max(s=>style.Line(s,size,Print.Ink).Width);
        size*=Math.Min(1,TitleWidth/widest);
        for(int i=0;i<lines.Length;i++){
            var text=style.Line(lines[i],size,Print.Ink);
            CenterLine(dc,text,Left,center+(i-(lines.Length-1)/2.0)*34);
        }
        if(stacked){
            if(latin.Width>CaptionWidth)latin.SetFontSize(14*CaptionWidth/latin.Width);
            CenterLine(dc,chinese,Left,138);CenterLine(dc,latin,Left,160);
        }else{
            CenterLine(dc,chinese,Left,149);
            dc.DrawEllipse(Print.ColorOf("#82918F"),null,new Point(Left+chinese.Width+12,149),1.5,1.5);
            CenterLine(dc,latin,Left+chinese.Width+24,149);
        }
    }
}
}
