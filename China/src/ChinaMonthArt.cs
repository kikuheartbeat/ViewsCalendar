using System;
using System.Windows;
using System.Windows.Media;

namespace Views {
sealed partial class MonthArt {
    void Oval(string color,double x,double y,double rx,double ry){
        d.DrawEllipse(Print.ColorOf(color),null,new Point(x,y),rx,ry);
    }

    void ChinaMap(){
        // Simplified silhouette from data/world.json. The same projection as the province layer.
        var outline=Geometry.Parse(
            "M21.1,19.9 20.8,20.9 20,18.3 21.8,15.8 22.2,16.3Z M4.9,21.6 3.3,20.9 3.4,19.6 1.6,18.8 -0.1,20 "+
            "-2.8,20.1 -2.8,22.1 -3.4,22 -3.6,21.2 -4.8,21.6 -5.1,20.8 -6,20.6 -5.6,19.4 -6.4,19 -6.4,17.6 "+
            "-8,17.9 -7.7,15.9 -6.6,15 -6.6,12.4 -7.9,10.9 -9.6,11.1 -9.2,10.5 -9.9,9.5 -10.7,10.1 -11.6,9.7 "+
            "-14.9,12.1 -17.5,11.3 -18.7,12.7 -19.1,11.6 -22.3,11.8 -27.2,8.2 -28.4,8.6 -31.3,6.7 -31.8,4.8 "+
            "-30.7,4.9 -31,2.1 -31.9,1.6 -32.2,0.3 -34.5,-0.2 -34.9,-1.4 -36.7,-2.2 -35.8,-2.6 -36.2,-4.1 "+
            "-37.4,-4.4 -37.7,-5.7 -36.2,-7.3 -34.3,-7.1 -33.6,-8.1 -32.1,-8.2 -29.5,-9.6 -29.6,-10.6 "+
            "-28.8,-11.3 -29.2,-13.7 -29.9,-14 -27.7,-14.7 -26.6,-14.3 -26,-17.5 -23.8,-16.9 -23,-17.3 "+
            "-22.7,-19.2 -21,-20.4 -20.1,-20.5 -19.9,-19.5 -17,-18.2 -16.1,-16.5 -16.3,-14.4 -13,-14.1 -10.7,-13 "+
            "-9.4,-10.7 -3.1,-10.4 1.2,-9 3.4,-10 6.7,-10.3 9.8,-12.2 9.2,-13.2 9.8,-14.2 11.9,-13.8 16.7,-16.5 "+
            "19.7,-16.7 18,-18.7 14.8,-18.2 14.3,-18.9 15.7,-21.5 17.2,-21 18.9,-21.8 20.8,-24.9 20,-26 "+
            "21.1,-26.7 23.9,-27.1 26.8,-26.4 29.2,-21.4 32.9,-20 33.4,-18.3 35.3,-18.3 37.6,-19.3 38.1,-18.3 "+
            "36.1,-14.3 34.5,-14.6 33.5,-13.9 33.8,-11.7 32.9,-10.4 32.1,-11.1 31.9,-10.3 29.8,-9.6 29.9,-8.6 "+
            "28.2,-9.1 25.1,-6.4 21.3,-4.6 22.1,-5.6 21.4,-5.8 22.6,-7.3 22.1,-8 21.3,-7.9 18.6,-5.3 17.1,-5.2 "+
            "16.9,-4.1 18.5,-3.6 18.7,-2.3 19.5,-2.2 20.8,-3.2 23.1,-2.6 22.7,-1.7 20.1,-0.8 18.8,1.3 20.2,2.2 "+
            "20.9,4.6 22.1,5.8 19.9,5.7 20.7,5.6 22.1,7.1 20.1,8.3 21.4,8.2 22.4,8.9 21.7,9.4 22.3,9.4 21.6,10 "+
            "21.8,11.3 20.8,11.7 19.9,13.8 19.3,13.6 19.7,14.2 18.8,14.6 19.4,14.7 19.4,15.7 17.2,17.1 17.4,17.4 "+
            "15.5,19.4 12.4,20 11.8,19.1 11.8,20.5 8,21.8 7.9,23.4 7.3,23.3 6.9,21.3 6.4,21.7 5.6,21Z M8.5,23.9 "+
            "7.5,26.3 5.8,26.1 5.8,24.9 6.5,24Z");
        d.DrawGeometry(Print.ColorOf(Red),PenOf(Red,.44),outline);
        d.PushClip(outline);
        d.DrawGeometry(null,PenOf("#F7B786",.45),Land.Provinces(
            new Place{Lon=104,Lat=35.7},new Point(),1.52));
        d.Pop();
        // South China Sea inset
        d.DrawRoundedRectangle(null,PenOf("#D59366",.85),new Rect(29,7,11,19),1,1);
        Line(Red,.85,"M30 9L34 8 M31 12L32 14 M32 16L33 18 M34 21L35 23 M37 22L38 20 M38 17L39 15 M39 12V10");
        Dot(Red,34,12,.8);Dot(Red,35,16,.55);Dot(Red,36,19,.55);
        Spark(-43,-15,4.2,Gold);Spark(-34,17,3,Gold);Spark(45,-3,3.4,Gold);
    }

    void Peach(string pink){
        for(int i=0;i<5;i++)At(0,0,1,72*i,()=>{
            Shape(pink,"M0 1C-10 -6 -7 -15 0 -16C7 -15 10 -6 0 1Z");
            Shape("#DE526F","M0 1Q-5 -4 0 -10Q4 -5 0 1Z");
        });
        Dot("#BE3A56",0,0,4.5);
        for(int i=0;i<8;i++)At(0,0,1,45*i,()=>{
            Line(Cream,.72,"M0 -1V-5");Dot(Sun,0,-5.3,1.05);
        });
        Dot(Gold,0,0,1.8);
    }
    void PeachBlossoms(){
        Shape("#834A3B","M-51 18Q-22 7 -10 4L-26 -12L-6 2Q21 -5 44 -18Q30 -7 17 -2L36 5L14 1Q-25 10 -49 22Z");
        Shape(Green,"M-27 9Q-46 8 -49 -4Q-34 -5 -27 9 M11 -2Q8 -15 17 -22Q22 -10 11 -2 M26 2Q40 -5 50 2Q40 10 26 2");
        Shape(Leaf,"M-11 7Q-9 20 -26 22Q-24 11 -11 7 M14 2Q25 11 16 21Q9 12 14 2");
        At(-31,1,.72,13,()=>Peach("#FF9BA5"));
        At(28,-9,.85,23,()=>Peach("#FA95A2"));
        At(-3,1,1.15,-9,()=>Peach("#F67890"));
        At(-24,-14,.52,-44,()=>Shape("#E94B75","M0 5Q-14 -3 0 -15Q14 -3 0 5"));
        Shape("#EC7994","M39 16Q48 9 51 16Q47 22 39 16 M-8 -21Q-4 -27 3 -23Q-1 -17 -8 -21");
    }

    void Kite(){
        Line(Sky,1.45,"M-48 -6H-27Q-20 -6 -22 -11Q-24 -15 -28 -12 M-37 -15H-50 M33 12H50Q55 12 52 8Q49 5 47 9 M36 18H47");
        Line("#916039",1.35,"M12 10C2 36 -10 9 -28 15Q-46 22 -50 12");
        foreach(int j in new[]{0,1,2})At(new[]{-40,-18,3}[j],new[]{17,14,19}[j],.88,new[]{-6,12,-22}[j],()=>{
            Shape(j==1?Gold:Red,"M-5 -5L0 -1 5 -5 4 5 0 1 -4 5Z");
        });
        At(19,-7,1,23,()=>{
            Shape(Blue,"M0 -19L23 -4 0 24 -23 -4Z");
            Shape("#F15B41","M0 -19V-4H-23Z M0 -4H23L0 24Z");
            Shape(Sun,"M0 -19L23 -4H0Z M-23 -4H0L0 24Z");
            Shape("#279394","M-23 -4H0L0 24Z");
            Line(Cream,1.25,"M-22 -4H22 M0 -18V23");
            Shape(Ruby,"M0 -11L8 -4 0 6 -8 -4Z");
            Shape(Cream,"M0 -8L4 -4 0 1 -4 -4Z");
        });
        Spark(-9,-15,4,Gold);
    }

    void Ear(){
        Line("#BC7928",1.85,"M0 24V-16");
        for(int j=0;j<4;j++){
            int y=11-7*j;
            foreach(int side in new[]{-1,1}){
                d.PushTransform(new ScaleTransform(side,1));
                At(0,y,1,0,()=>{
                    Line("#CE8E30",1,"M6 -6L9 -15");
                    Shape(side==1?"#D98525":"#EEAE30","M.5 1Q0 -6 7 -9Q8 -1 .5 1Z");
                    Line(Sun,.92,"M2 -1L5 -5");
                });
                d.Pop();
            }
        }
        Shape("#E59C2A","M0 -12Q-6 -18 0 -26Q6 -18 0 -12Z");
    }
    void Wheat(){
        Shape("#91A549","M-4 24Q-25 6 -53 10Q-39 23 -4 24 M3 24Q25 5 53 11Q37 25 3 24");
        At(-21,2,.94,-47,Ear);
        At(21,2,.94,47,Ear);
        At(0,-1,1,0,Ear);
        Line("#BC7928",1.85,"M-5 17L4 25 M5 17L-4 25");
        Line("#CC5D33",2,"M-10 20Q0 22 10 20");
        Spark(-48,-9,3,Gold);Spark(46,-13,3.5,Gold);
    }

    void RiceParcel(){
        Shape(Pine,"M-21 10L-5 -18Q0 -24 5 -18L22 10Q23 15 17 17Q0 21 -17 17Q-24 15 -21 10Z");
        Shape(Green,"M-21 10L-5 -18Q0 -24 5 -18L16 1L-9 17L-19 15Z");
        Shape("#8DAE42","M-19 7L-4 -18Q-1 -22 1 -18L-5 0Z");
        Line("#AFCC6A",1,"M-19 9L10 -6 M-17 12L12 -3 M-8 16L15 2");
        Line("#FFE39A",1.8,"M-14 -2Q0 8 17 3 M-4 -17Q-7 2 2 18");
        Line(Cream,1.4,"M-3 3C-15 -8 -15 5 -3 3C2 -9 10 -3 -3 3L-8 12 M-3 3L6 9");
    }
    void Zongzi(){
        Shape(Leaf,"M0 15Q-17 -13 -54 -5Q-36 17 0 15 M-2 13Q28 -13 54 -3Q34 20 -2 13");
        At(-19,-1,1,-10,RiceParcel);
        At(20,5,1,7,()=>{
            Shape("#E0B465","M-21 9Q-14 -10 -3 -18Q1 -21 6 -15L21 11L0 17Z");
            Shape("#FFF1C4","M-20 10Q-13 -9 -3 -16Q1 -19 6 -13L19 11L0 18Z");
            Dot("#AB3D2A",1,-2,5);Dot("#E37847",0,-4,1.6);
            Line("#E2B65B",1.45,"M-6 -6L-8 -4 M7 4L9 6 M1 -12L3 -10 M-10 2L-12 4");
            Shape(Pine,"M-27 4L-1 11L25 2L17 16L-16 17Z");
            Shape(Green,"M-27 4L6 13L-16 17Z");
        });
        Spark(36,-17,4,Gold);Spark(-46,11,3.5,Gold);
    }

    void MooncakeFace(string color){
        Dot(color,0,0,17.5);
        for(int i=0;i<12;i++)At(0,0,1,i*30,()=>Dot(color,0,-15.6,4.55));
    }
    void MidAutumn(){
        Dot("#F2B337",19,-5,21);
        Dot("#FFDC74",18,-6,20);
        Dot("#FFEBA6",12,-10,11);
        Spark(-42,-14,4.5,Gold);Spark(46,-15,3.6,Gold);
        Line("#62A3AC",2,"M25 11H48Q54 11 52 7Q50 3 46 7 M39 11C34 8 36 2 41 3Q44 4 44 7 M29 17H45");
        At(-13,3,1,-9,()=>{
            At(0,5,1,0,()=>MooncakeFace("#A84D26"));
            At(0,2.7,1,0,()=>MooncakeFace("#CC6325"));
            MooncakeFace("#E9932F");
            d.DrawEllipse(Print.ColorOf("#BE5622"),PenOf("#FFCB63",1.8),new Point(),14.8,14.8);
            for(int j=0;j<8;j++)At(0,0,1,j*45,()=>{
                Shape("#FFCD64","M0 -3Q-5 -9 0 -13Q5 -9 0 -3Z");
            });
            Dot("#FFCD64",0,0,3.6);
        });
        Line("#80B7BA",1.6,"M-53 9H-31 M-47 9C-51 1 -40 -1 -41 6 M-44 14H-34");
    }

    void RiceGrain(double x,double y,double angle){
        At(x,y,1,angle,()=>{
            d.PushTransform(new ScaleTransform(.83,1));
            Shape("#CC791F","M0 0C5 2 3 8 0 10C-3 8 -5 2 0 0Z");
            Shape("#F6B832","M0 0Q4 3 0 9Q-5 4 0 0Z");
            Line("#FFE28A",1,"M-.6 2Q-1.8 4 -.6 6");
            d.Pop();
        });
    }
    void RicePanicle(){
        Line("#B67D29",1.9,"M0 23C5 -31 39 -29 49 3");
        Line("#CE8F26",1.25,"M13 -12Q10 -7 13 1 M21 -18Q17 -11 21 -2 M29 -19Q26 -10 30 0 M37 -15Q35 -5 38 5 M44 -8L45 10");
        RiceGrain(13,-12,8);RiceGrain(12,-4,19);
        RiceGrain(21,-17,12);RiceGrain(20,-9,20);RiceGrain(21,-2,6);
        RiceGrain(29,-17,2);RiceGrain(28,-9,10);RiceGrain(30,-1,9);
        RiceGrain(37,-13,-10);RiceGrain(36,-5,12);RiceGrain(38,3,7);
        RiceGrain(44,-6,-12);RiceGrain(45,2,3);RiceGrain(45,10,9);
        RiceGrain(49,2,-14);
    }
    void Rice(){
        Shape("#56863F","M-5 25Q-22 -5 -49 0Q-22 5 -5 25 M-5 25Q7 7 27 13Q11 13 -5 25");
        Shape("#90A839","M-5 25Q-13 -7 -35 -25Q-6 -12 -5 25 M-6 25Q4 -18 34 -24Q8 -12 -6 25");
        d.PushTransform(new ScaleTransform(-1,1));
        At(5,7,.76,0,RicePanicle);
        d.Pop();
        At(-5,0,1,0,RicePanicle);
        Spark(-48,-12,3.6,Gold);Spark(44,-17,4.2,Gold);
    }

    void Dumpling(){
        const string edge="#BD793E";
        var dough=Geometry.Parse("M-19 7Q-14 3 -12 -6Q-9 -11 -6 -9Q-3 -16 1 -11Q5 -14 8 -8Q13 -9 14 -1Q16 4 20 7Q2 17 -19 7Z");
        d.DrawGeometry(Print.ColorOf("#FFE3A2"),PenOf(edge,1.5),dough);
        Shape("#FFFBDF","M-14 6Q-6 -9 5 -5Q11 -4 15 6Q2 12 -14 6Z");
        Line("#D5964B",1.25,"M-12 -4L-8 0 M-6 -9L-3 -3 M1 -11L2 -5 M8 -8L7 -3 M13 -3L11 1");
    }
    void WinterSolstice(){
        Line("#8AB3B8",1.65,"M-33 -12C-41 -17 -27 -19 -33 -25 M-21 -14Q-25 -18 -21 -22 M22 -17Q17 -21 23 -26 M33 -14Q38 -19 33 -23");
        Oval("#437597",-24,13,30,9);
        Oval("#B4D9DF",-24,11,28,8);
        At(-32,0,.9,-17,Dumpling);
        At(-16,7,.89,14,Dumpling);
        At(26,3,1,0,()=>{
            Shape("#355986","M-12 13H12V19Q0 23 -12 19Z");
            Shape("#5089AA","M-25 -2Q-22 19 0 18Q22 19 25 -2Z");
            Oval("#335777",0,-2,25,8);
            Oval("#F0B85D",0,-2,23,6.5);
            foreach(var pt in new[]{new Point(-6,-8),new Point(8,-7),new Point(-15,-2),new Point(1,-1),new Point(16,-2)}){
                Dot("#C78942",pt.X,pt.Y,7.35);Dot("#FFFAE6",pt.X,pt.Y-.35,6.25);
            }
            Shape("#518DB1","M-25 -2Q-5 9 25 -2Q24 8 18 10H-18Z");
            Line("#D5F2EB",1.7,"M-24 0Q0 10 24 0 M-16 9Q0 17 16 9");
            Line(Blue,1.4,"M-16 5L-14 8 -11 6 M-8 7L-5 10 -2 8 M2 8L5 10 8 7 M11 6L14 8 16 5");
        });
    }
}
}
