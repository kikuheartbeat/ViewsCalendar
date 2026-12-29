using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using ZXing;
using ZXing.QrCode;

namespace Views {
static class CardCode {
    // Keep the desktop app portable. Only resolve the bundled QR dependency.
    public static Assembly Resolve(object sender,ResolveEventArgs args){
        if(new AssemblyName(args.Name).Name!="zxing")return null;
        using(var stream=typeof(CardCode).Assembly.GetManifestResourceStream("zxing.dll"))
        using(var reader=new BinaryReader(stream))return Assembly.Load(reader.ReadBytes((int)stream.Length));
    }
    public static string Text(Place p){
        return p.Key+"  № "+p.Number+"\n"+p.Name+"\n"+p.Country;
    }
    public static DrawingGroup Create(Place p){
        var options=new QrCodeEncodingOptions{
            CharacterSet="UTF-8",Margin=4,ErrorCorrection=ZXing.QrCode.Internal.ErrorCorrectionLevel.M
        };
        var bits=new QRCodeWriter().encode(Text(p),BarcodeFormat.QR_CODE,0,0,options.Hints);
        var code=new DrawingGroup();
        RenderOptions.SetEdgeMode(code,EdgeMode.Aliased);
        using(var dc=code.Open()){
            // Preserve the four-module quiet zone while letting the card paper show through.
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,bits.Width,bits.Height));
            for(int y=0;y<bits.Height;y++)
                for(int x=0;x<bits.Width;x++){
                    if(!bits[x,y])continue;
                    int start=x;
                    while(x+1<bits.Width&&bits[x+1,y])x++;
                    dc.DrawRectangle(Print.ColorOf(Print.Ink),null,new Rect(start,y,x-start+1,1));
                }
        }
        code.Freeze();
        return code;
    }
    public static void Draw(DrawingContext dc,DrawingGroup code,Rect box){
        double size=code.Bounds.Width;
        double scale=Math.Max(1,Math.Floor(box.Width/size));
        double offset=Math.Floor((box.Width-scale*size)/2);
        dc.PushTransform(new MatrixTransform(scale,0,0,scale,box.X+offset,box.Y+offset));
        dc.DrawDrawing(code);
        dc.Pop();
    }
}
}
