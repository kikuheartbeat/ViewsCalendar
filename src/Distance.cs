using System;
using System.Collections.Generic;
using System.Device.Location;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Views {
class City {
    public string Id,Name,Region,Aliases;
    public GeoCoordinate Point;
    public override string ToString(){return Name+"    ·    "+Region;}
    public static IEnumerable<City> Read(){
        foreach(string line in File.ReadLines(Path.Combine(Book.Root,"data","cities.tsv"))){
            string[] f=line.Split('\t');
            double lat,lon;
            if(f.Length!=6||!double.TryParse(f[4],NumberStyles.Float,CultureInfo.InvariantCulture,out lat)
                ||!double.TryParse(f[5],NumberStyles.Float,CultureInfo.InvariantCulture,out lon)
                ||!(Math.Abs(lat)<=90&&Math.Abs(lon)<=180))continue;
            yield return new City{Id=f[0],Name=f[1],Region=f[2],Aliases=f[3],Point=new GeoCoordinate(lat,lon)};
        }
    }
    public static IEnumerable<City> Search(IEnumerable<City> cities,string query){
        string q=query.Trim();
        if(q=="")return cities;
        if(q.Length>1&&q.EndsWith("市"))q=q.Substring(0,q.Length-1);
        return cities.Where(c=>c.Name.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0
            ||c.Aliases.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0
            ||c.Region.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0)
            .OrderBy(c=>c.Rank(q));
    }
    int Rank(string q){
        const StringComparison mode=StringComparison.OrdinalIgnoreCase;
        // Equal ranks preserve catalog order, including population for namesakes.
        if(Name.Equals(q,mode)||Name.StartsWith(q+"  ",mode)||Name.EndsWith("  "+q,mode))return 0;
        if(("|"+Aliases+"|").IndexOf("|"+q+"|",mode)>=0)return 1;
        if(Name.StartsWith(q,mode)||Aliases.StartsWith(q,mode))return 2;
        return Name.IndexOf(q,mode)>=0?3:4;
    }
}

// All state transitions run on the UI dispatcher. Poll a one-shot request from
// the widget's existing clock so a cancelled request cannot replace a manual city.
class DistanceSource : IDisposable {
    readonly Book book;
    GeoCoordinateWatcher watcher;
    readonly Stopwatch elapsed=new Stopwatch();
    GeoCoordinate origin;
    string cityName;
    public string OriginLabel {get{return Automatic?"当前位置":cityName??"出发地";}}
    public bool Ready {get{return origin!=null;}}
    public bool Automatic {get{return book.Origin=="auto";}}
    public bool Locating {get{return watcher!=null;}}
    public string Status {get;private set;}
    public DistanceSource(Book b){
        book=b;
        Status="距离显示已关闭";
        if(book.Origin==""||book.Origin=="auto")return;
        try{
            var city=City.Read().FirstOrDefault(c=>c.Id==book.Origin);
            if(city!=null){Select(city);return;}
        }catch(IOException){}catch(UnauthorizedAccessException){}
        Status="找不到已选城市，请重新选择或使用自动定位";
    }
    public void Select(City city){
        StopRequest();
        book.Origin=city==null?"":city.Id;
        cityName=city==null?null:city.Name;
        origin=city==null?null:city.Point;
        Status=city==null?"距离显示已关闭":"出发地   "+city;
    }
    public void Locate(){
        StopRequest();
        book.Origin="auto";
        origin=null;
        Status="正在获取 Windows 位置…";
        try{
            watcher=new GeoCoordinateWatcher(GeoPositionAccuracy.Default);
            elapsed.Restart();
            watcher.Start(false);
        }catch(Exception){Finish(null);}
    }
    public bool Poll(){
        if(!Locating)return false;
        try{
            return Accept(watcher.Status,watcher.Permission,watcher.Position,elapsed.Elapsed);
        }catch(Exception){Finish(null);return true;}
    }
    internal bool Accept(GeoPositionStatus status,GeoPositionPermission permission,
        GeoPosition<GeoCoordinate> position,TimeSpan waiting){
        if(!Automatic)return false;
        if(status==GeoPositionStatus.Disabled||permission==GeoPositionPermission.Denied)Finish(null);
        else if(status==GeoPositionStatus.Ready&&position!=null&&position.Location!=null
            &&!position.Location.IsUnknown&&position.Timestamp>=DateTimeOffset.UtcNow.AddMinutes(-15))
            Finish(position.Location);
        else if(waiting.TotalSeconds>=15)Finish(null);
        else return false;
        return true;
    }
    void Finish(GeoCoordinate point){
        StopRequest();
        origin=point;
        Status=Ready?"自动定位   ·   "+DateTime.Now.ToString("HH:mm")+" 已更新"
            :"定位失败，请检查 Windows 位置服务或手动选择城市";
    }
    public string Label(Place place){
        if(!Ready)return Locating?"定位中…":"设置位置";
        double km=origin.GetDistanceTo(new GeoCoordinate(place.Lat,place.Lon))/1000;
        return km<1?"<1 km":km.ToString("N0",CultureInfo.InvariantCulture)+" km";
    }
    void StopRequest(){
        if(watcher!=null){watcher.Dispose();watcher=null;}
        elapsed.Stop();
    }
    public void Dispose(){StopRequest();origin=null;}
}
}
