using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Views {
// The left edge glides slightly while the right side swings upward.
// Both axes stay orthogonal and unit length so the card keeps its shape.
sealed class CardTurn {
    const double MaxAngle=31.5;
    internal const int ExtraLeft=88, ExtraTop=470, ExtraRight=12, ExtraBottom=10;
    readonly Rect Page;
    readonly BitmapSource moving,stationary;
    readonly bool reverse;
    readonly Geometry outline;
    public CardTurn(BitmapSource oldTicket,BitmapSource newTicket,bool reverse,Geometry outline){
        this.reverse=reverse;this.outline=outline;
        Page=outline.Bounds;
        moving=reverse?newTicket:oldTicket;
        stationary=reverse?oldTicket:newTicket;
    }
    static double Ease(double x){
        x=Math.Max(0,Math.Min(1,x));
        return x*x*(3-2*x);
    }
    internal MatrixTransform Pose(double progress){
        double u=Ease(reverse?1-progress:progress);
        double angle=MaxAngle*u*Math.PI/180;
        double cos=Math.Cos(angle),sin=Math.Sin(angle);
        // The left edge starts by sliding sideways, then clears the stack
        // vertically. Its travel is independent from the angular motion.
        double left=-10*Math.Sin(u*Math.PI/2);
        double midY=Page.Height/2-32*u*u-6*Math.Sin(u*Math.PI);
        return new MatrixTransform(cos,-sin,sin,cos,left-sin*Page.Height/2,midY-cos*Page.Height/2);
    }
    public void Draw(DrawingContext dc,double progress){
        double t=reverse?1-progress:progress;
        if(t<=0){dc.DrawImage(moving,Page);return;}
        dc.DrawImage(stationary,Page);
        if(t>=1)return;
        double lift=Math.Sin(Math.PI*t);
        // Fade the outgoing card only after it has swung clear of the illustration.
        double alpha=1-Ease((t-.57)/.43);
        dc.PushOpacity(alpha);
        dc.PushTransform(Pose(progress));
        for(int i=1;i<=9;i++){
            double spread=i*(.35+.8*lift);
            dc.PushTransform(new TranslateTransform(1+lift*3,2+lift*6));
            dc.PushTransform(new ScaleTransform(1+spread*2/Page.Width,1+spread*2/Page.Height,Page.Width/2,Page.Height/2));
            dc.DrawGeometry(Print.ColorOf("#07251309"),null,outline);
            dc.Pop();dc.Pop();
        }
        dc.PushTransform(new TranslateTransform(0,1.6*lift));
        dc.DrawGeometry(Print.ColorOf("#BEAE95"),null,outline);
        dc.Pop();
        dc.DrawImage(moving,Page);
        dc.Pop();dc.Pop();
    }
}
}
