using System;
using System.Windows;
using System.Windows.Media;

namespace Views {
partial class Print {
    public const int CardW=360,CardH=468,CardCalendarX=326,CardTodayX=286,CardIconY=36;
    const int LocationY=439;
    public static readonly Rect CodeBox=new Rect(238,294,100,100);
    public static readonly Rect LargeCodeBox=new Rect(30,67,300,300);
    bool cardBack;
    public bool LargeCode;
    public bool CardBack {get{return cardBack;}set{cardBack=value;LargeCode=false;}}
    readonly RectangleGeometry cardOutline=new RectangleGeometry(new Rect(0,0,CardW,CardH),16,16);
    public Geometry PageOutline {get{return B.Card?cardOutline:Outline();}}
    public int PageWidth {get{return B.Card?CardW:W;}}
    public int PageHeight {get{return B.Card?CardH:H;}}
    public int TearX {get{return B.Card?CardW/2:Cut;}}

    public void DailyPage(Place p,bool preview,bool ready){
        if(!B.Card)Ticket(p,preview,ready);
        else if(CardBack)CardReverse(p);
        else PhotoCard(p,preview,ready);
    }
    public string CardHit(Place p,double x,double y,bool preview){
        if(LargeCode)return "qr";
        if(lettering.OverName(p,CardBack,new Point(x,y)))return "flip";
        if(CardBack){
            if(CodeBox.Contains(new Point(x,y)))return "qr";
            if(x>=18&&x<=226&&y>=298&&y<=380)return "distance";
            return "back";
        }
        if(Math.Abs(y-CardIconY)<=19){
            if(Math.Abs(x-CardCalendarX)<=18)return "month";
            if(preview&&Math.Abs(x-CardTodayX)<=18)return "today";
        }
        if(B.Origin!=""&&Math.Abs(y-LocationY)<=15)return "distance";
        return "page";
    }
    void DrawNames(Place p,bool reverse){
        if(Hover=="flip")Lettering.CardNames(D,p,reverse,true);
        else D.DrawDrawing(lettering.CardText(p,reverse));
    }
    public void PhotoCard(Place p,bool preview,bool ready){
        D.PushClip(cardOutline);
        Box(0,0,CardW,CardH,Paper);
        T(p.Date.ToString("dd"),48,34,53,p.Accent,Serif,true,.5);
        L(86,18,86,54,"#D7CCBA");
        T(p.Date.ToString("yyyy'/'MM"),101,25,17,p.Accent,Mono,true);
        T(Weekday(p.Date),101,47,16,Ink,Sans,true);
        Calendar(CardCalendarX-8.5,CardIconY-8,Hover=="month"?p.Accent:Ink);
        if(preview)TodayIcon(CardTodayX,CardIconY,Hover=="today"?Ink:p.Accent);
        if(ready)T("点击撕页",283,36,13,p.Accent,Sans,true,1);

        // Fit the entire illustration, including the feathered edges of the artwork.
        var art=Gallery.Art(p);
        double scale=328.0/Math.Max(art.PixelWidth,art.PixelHeight);
        double w=art.PixelWidth*scale,h=art.PixelHeight*scale;
        D.DrawImage(art,new Rect((CardW-w)/2,227-h/2,w,h));
        DrawNames(p,false);
        string region=p.Country+"  ·  "+p.Location;
        double width=T(region,CardW/2+9,LocationY,14,Hover=="distance"?p.Accent:Gray,Sans,false,.5,CardW-54);
        D.PushTransform(new TranslateTransform(CardW/2-width/2-4,LocationY));
        D.DrawGeometry(ColorOf(p.Accent),null,Geometry.Parse("M 0,7 C -2,4 -5.5,1 -5.5,-2 A 5.5,5.5 0 1 1 5.5,-2 C 5.5,1 2,4 0,7 Z"));
        Dot(0,-2,2,Paper);
        D.Pop();
        FinishCard();
    }
    void FinishCard(){
        Grain(CardH,CardW);
        D.Pop();
        D.DrawGeometry(null,Stroke("#4080735B",1),cardOutline);
    }
    Place mappedCard;
    StreamGeometry cardLand;
    Geometry cardBorders=null;
    public void CardReverse(Place p){
        D.PushClip(cardOutline);
        Box(0,0,CardW,CardH,Paper);
        DrawNames(p,true);
        T(p.Country+"  ·  "+p.Location,22,102,13,Gray,Sans,false,0,316);
        T("№ "+p.Number,339,27,17,p.Accent,Mono,true,1);
        var frame=new RectangleGeometry(new Rect(20,120,320,146),8,8);
        var center=new Point(180,193);
        if(mappedCard!=p){
            double unit=p.Country=="法罗群岛"?100:8;
            cardLand=earth.Map(p,center,unit);
#if CHINA
            cardBorders=Land.Provinces(p,center,unit);
#endif
            mappedCard=p;
        }
        D.PushClip(frame);
        DrawLand(cardLand,cardBorders);
        for(int x=20;x<=340;x+=32)L(x,frame.Rect.Top,x,266,MapGrid,.75);
        for(double y=center.Y-64;y<=center.Y+64;y+=32)L(20,y,340,y,MapGrid,.75);
        L(20,center.Y,340,center.Y,MapAxis);
        L(center.X,frame.Rect.Top,center.X,266,MapAxis);
        MapMarker(center,p.Accent);
        D.Pop();
        D.DrawGeometry(null,Stroke(MapCoast,1),frame);
        Coordinates(p,center.X,282,true);
        Plane(36,324,p.Accent);
        T(Distance.Ready?"距"+Distance.OriginLabel:"我的位置",60,324,14,Gray,Sans,true,0,159);
        T(Distance.Label(p).Replace(" km"," 公里"),22,358,23,Hover=="distance"?p.Accent:Ink,Sans,true,0,197);
        for(int x=22;x<338;x+=8)L(x,399,x+3,399,Line);
#if CHINA
        string footer="中国篇   ·   "+p.Date.ToString("yyyy年M月d日");
#else
        string footer=p.Date.ToString("yyyy年M月d日")+"   ·   "+p.Kind;
#endif
        T(footer,CardW/2,430,15,Gray,Sans,true,.5,316);
        FinishCard();
        if(LargeCode)DrawLargeCode(p,LargeCodeBox,cardOutline);
        else{
            CardCode.Draw(D,CodeFor(p),CodeBox);
            if(Hover=="qr")D.DrawRectangle(null,Stroke(p.Accent,1),CodeBox);
        }
    }
}
}
