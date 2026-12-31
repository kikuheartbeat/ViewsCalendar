using System.IO;
using System.Windows;
using System.Windows.Media;

namespace Views {
partial class Land {
    static readonly Geometry provinceLines=ReadProvinces();
    static Geometry ReadProvinces(){
        using(var input=typeof(Land).Assembly.GetManifestResourceStream("provinces.path"))
        using(var reader=new StreamReader(input)){
            var lines=Geometry.Parse(reader.ReadToEnd());
            lines.Freeze();
            return lines;
        }
    }
    public static Geometry Provinces(Place p,Point center,double unit){
        double dx=LongitudeScale(p,unit);
        var lines=new GeometryGroup();
        lines.Children.Add(provinceLines);
        // Transform geometry only so the stroke stays thin at both print scales.
        lines.Transform=new MatrixTransform(dx,0,0,-unit,center.X-p.Lon*dx,center.Y+p.Lat*unit);
        lines.Freeze();
        return lines;
    }
}
}
