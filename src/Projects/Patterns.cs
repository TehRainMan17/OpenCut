using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Xml.Linq;
using System.IO;
using Microsoft.Win32;
using ShapePath=System.Windows.Shapes.Path;

partial class Studio{
    record Sheet(string Name,string Fill,Geometry Cut,Geometry? Pen=null);
    List<Sheet> layers=new();
    bool Kit=>product>=9;
    static Geometry Box(double x,double y,double w,double h,double r=0)=>new RectangleGeometry(new Rect(x,y,w,h),r,r);
    static Geometry Dot(double x,double y,double r)=>new EllipseGeometry(new Point(x,y),r,r);
    static PathGeometry Bool(Geometry a,Geometry b,GeometryCombineMode mode)=>Geometry.Combine(a,b,mode,null,.008,ToleranceType.Absolute);
    static Geometry Minus(Geometry a,Geometry b)=>Bool(a,b,GeometryCombineMode.Exclude);
    static Geometry Join(Geometry a,Geometry b)=>Bool(a,b,GeometryCombineMode.Union);
    static Geometry Fit(Geometry g,double x,double y,double w,double h){
        var b=g.Bounds;double scale=Math.Min(w/b.Width,h/b.Height);
        var m=Matrix.Identity;m.Translate(-b.X-b.Width/2,-b.Y-b.Height/2);m.Scale(scale,scale);m.Translate(x+w/2,y+h/2);
        var result=g.Clone();result.Transform=new MatrixTransform(m);
        return result.GetFlattenedPathGeometry(.008,ToleranceType.Absolute);
    }
    int edition;
    List<Sheet> Pattern(int id,Geometry art,string accent,int version=0,ProjectAssets? assets=null){
        if(id>=32)return SceneLayers(version,art,accent,assets);
        if(id>=20)return GalleryPattern(id,art,accent);
        var set=new List<Sheet>();
        const string ivory="#FFF3DC",gold="#EFBD70",sage="#81ACA0";
        void Add(string name,string fill,Geometry shape,Geometry? pen=null)=>set.Add(new(name,fill,shape,pen));
        Geometry P(string s)=>Geometry.Parse(s);
        Geometry Face(double x,double y,double w,double h)=>Fit(art,x,y,w,h);
        Geometry Holes(Geometry shape)=>Minus(Minus(shape,Dot(8,8,2)),Dot(92,8,2));
        switch(id){
            case 9:case 10:case 11:{
                var square=Box(0,0,100,100);
                Add("Sky",gold,square);
                var mid=Minus(square,Box(5,5,90,89));
                Geometry horizon=id==9?P("M3 65L29 22 43 44 62 17 97 61V96H3Z"):
                    id==10?P("M3 64Q23 45 44 59T97 50V96H3Z"):
                    P("M3 68V49H16V31H27V48H35V26H47V42H56V18H68V57H78V35H88V51H97V96H3Z");
                if(version>0&&id==9)horizon=P("M2 61L18 40 22 43 33 25 49 46 64 14 77 35 82 30 98 59V96H2Z");
                mid=Join(mid,horizon);
                if(version>0&&id==9)mid=Minus(mid,P("M52 45L64 22 75 40 66 34 62 39 60 34Z M27 40L33 31 40 42 33 38 31 41Z"));
                if(version>0&&id==11){
                    mid=Join(mid,P("M60 20V12H62V20Z M37 27V22H45V27Z M81 36V29H85V36Z"));
                    mid=Minus(mid,Box(59,24,4,7));
                }
                if(id==11)foreach(int x in new[]{19,38,59,81})foreach(int y in new[]{38,46,54})
                    mid=Minus(mid,Box(x,y,4,4));
                if(id==10&&version>0){
                    foreach(var part in new[]{"M23 50Q51 54 80 47L71 63H33Z","M48 55V14H50V55Z","M49 16Q66 25 72 44L49 47Z","M49 22L29 47H49Z","M49 15L35 19L49 21Z"})
                        mid=Join(mid,P(part));
                }
                if(id==10&&version==0)mid=Join(mid,Join(P("M34 65L55 37 77 65Z"),P("M52 51V15L72 24H55V51Z")));
                Add("Horizon",sage,mid);
                var front=Minus(square,Box(7,7,86,84));
                front=Join(front,P("M4 69Q26 54 51 66T96 62V95H4Z"));
                if(id==9&&version==0)foreach(int x in new[]{16,29,80})front=Join(front,Fit(P("M10 0L0 20H7V27H13V20H20Z"),x-8,40,21,34));
                if(id==9&&version>0){
                    foreach(var (x,y,h) in new[]{(9,36,34),(21,29,41),(34,46,24),(69,40,32),(81,31,40)})
                        front=Join(front,Fit(P("M10 0L4 14H7L2 23H6L0 34H8V40H12V34H20L14 23H18L13 14H16Z"),x,y,h/2d,h));
                }
                if(id==10&&version>0)front=Join(front,P("M4 60Q11 52 20 59 T37 59 T54 59 T71 59 T88 59 L96 55 V71H4Z"));
                if(id==10&&version==0)front=Join(front,P("M5 66Q20 53 36 63T65 62T95 60V76H5Z"));
                Add("Foreground",accent,front);
                Add("Caption",ivory,Box(13,74,74,19,3),Face(17,76,66,15));break;
            }
            case 12:{
                Add("Folded base",accent,Box(0,0,100,140));
                Add("Inset",gold,Box(4,75,92,60,2));
                var lace=Box(7,78,86,54,3);
                for(int x=13;x<=87;x+=7)lace=Minus(Minus(lace,Dot(x,83,1.7)),Dot(x,127,1.7));
                Add("Message",ivory,lace,Face(12,88,76,34));break;
            }
            case 13:{
                var flag=P("M0 0H100V110L50 132 0 110Z");
                Add("Pennant",accent,Holes(flag));
                Add("Inset",gold,P("M6 16H94V106L50 125 6 106Z"));
                Add("Shield",ivory,P("M10 20H90V103L50 120 10 103Z"),Face(15,24,70,76));break;
            }
            case 14:{
                if(version>0){
                    var mark=P("M0 50 A50 50 0 0 1 100 50 V280 L50 251 0 280Z");
                    var goldTrim=P("M5 50 A45 45 0 0 1 95 50 V271 L50 242 5 271Z");
                    var face=P("M11 57 Q50 29 89 57 V260 L50 234 11 260Z");
                    for(int j=0;j<3;j++)face=Minus(face,Dot(34+16*j,218,j==1?5:3));
                    Add("Bookmark",accent,Minus(mark,Dot(50,22,7)));
                    Add("Ribbon trim",gold,Minus(goldTrim,Dot(50,22,7)));
                    Add("Name panel",ivory,face,Face(15,65,70,133));break;
                }
                Add("Bookmark",accent,Minus(Box(0,0,100,280,10),Dot(50,20,6)));
                Add("Ribbon trim",gold,Minus(Box(5,5,90,270,8),Dot(50,20,6)));
                Add("Name panel",ivory,Box(10,36,80,231,6),Face(15,45,70,210));break;
            }
            case 15:{
                var ball=Minus(Join(Dot(50,61,50),Box(38,0,24,18,4)),Dot(50,6,3));
                Add("Bauble",accent,ball);
                Add("Inner disc",gold,Dot(50,61,45));
                var rim=Dot(50,61,41);
                for(int j=0;j<24;j++)rim=Minus(rim,Dot(50+36*Math.Cos(j*Math.PI/12),61+36*Math.Sin(j*Math.PI/12),1.8));
                Add("Lace face",ivory,rim,Face(26,40,48,42));break;
            }
            case 16:{
                Add("Pocket back",accent,Box(0,0,100,130,4));
                Add("Pull out insert",gold,Box(9,6,82,113,4));
                Add("Pocket front",ivory,Minus(Box(0,43,100,87,4),Dot(50,43,14)),Face(9,62,82,61));break;
            }
            case 17:{
                Add("Tent base",accent,Box(0,0,100,110));
                Add("Gold trim",gold,Box(4,59,92,47,4));
                Add("Place name",ivory,Box(7,62,86,41,3),Face(11,65,78,35));break;
            }
            case 18:{
                var card=Box(0,0,100,100,4);
                Add("Photo mount",gold,card);
                Add("Spacer",sage,Minus(card,Box(6,-1,88,82)));
                Add("Window",accent,Minus(card,Box(10,7,80,70,2)));
                Add("Caption",ivory,Box(7,81,86,16,2),Face(10,83,80,12));break;
            }
            case 19:{
                Add("Door hanger",accent,Minus(Box(0,0,100,226,12),Dot(50,47,33)));
                Add("Collar",gold,Minus(Dot(50,47,39),Dot(50,47,33)));
                Add("Notice",ivory,Box(7,92,86,126,6),Face(12,96,76,115));break;
            }
            default:throw new InvalidDataException();
        }
        return set;
    }
    static string PathData(Geometry geo)=>geo.GetFlattenedPathGeometry(.009,ToleranceType.Absolute).ToString(Inv).Replace("F1","").Trim();
    XDocument SheetFile(Sheet sheet,double mm){
        var b=sheet.Cut.Bounds;
        XNamespace ns="http://www.w3.org/2000/svg";
        var root=new XElement(ns+"svg",new XAttribute("width",(mm*b.Width/100).ToString(Inv)+"mm"),new XAttribute("height",(mm*b.Height/100).ToString(Inv)+"mm"),
            new XAttribute("viewBox",FormattableString.Invariant($"{b.X} {b.Y} {b.Width} {b.Height}")));
        void Layer(string id,string fill,Geometry shape)=>root.Add(new XElement(ns+"path",new XAttribute("id",id),new XAttribute("fill",fill),new XAttribute("fill-rule",shape is PathGeometry pg&&pg.FillRule==FillRule.Nonzero?"nonzero":"evenodd"),new XAttribute("d",PathData(shape))));
        Layer("Basic-Cut",sheet.Fill,sheet.Cut);
        if(sheet.Pen!=null){
            Layer("Pen-Outlines","#20242C",sheet.Pen);
            if(Credit().Length>0)root.Add(new XElement(ns+"metadata",Credit()));
        }
        return new XDocument(root);
    }
    static Viewbox DisplayKit(List<Sheet> set,int p,int focus=-1){
        var scene=new Canvas{Width=400,Height=400,Background=Paint("#EFE5D7")};
        double tall=set[0].Cut.Bounds.Height;
        bool folded=Folded(p);
        var region=focus>=0?set[focus].Cut.Bounds:new Rect(0,folded?tall/2:0,100,folded?tall/2:tall);
        double factor=325/Math.Max(region.Width,region.Height);
        var panel=new Canvas{Width=region.Width,Height=region.Height,ClipToBounds=folded&&focus<0,RenderTransform=new ScaleTransform(factor,factor)};
        Canvas.SetLeft(panel,200-region.Width*factor/2);Canvas.SetTop(panel,200-region.Height*factor/2);scene.Children.Add(panel);
        void Draw(Geometry data,string fill,bool pen){
            var path=new ShapePath{Data=data,Fill=pen?null:Paint(fill),Stroke=pen?Paint("#20242C"):null,StrokeThickness=pen?.95/factor:0};
            if(!pen)path.Effect=new DropShadowEffect{BlurRadius=p>=20?1.4:4,Opacity=.28,ShadowDepth=p>=20?.65:1.6,Direction=290};
            Canvas.SetLeft(path,-region.X);Canvas.SetTop(path,-region.Y);panel.Children.Add(path);
        }
        foreach(var s in focus<0?set:new List<Sheet>{set[focus]}){
            Draw(s.Cut,s.Fill,false);
            if(s.Pen!=null)Draw(s.Pen,"",true);
        }
        return new Viewbox{Child=scene};
    }
    void SaveKit(){
        var dlg=new OpenFolderDialog{Title="Choose a folder for the numbered cut files"};
        if(dlg.ShowDialog(this)!=true)return;
        string dir=Path.Combine(dlg.FolderName,items[product].Name+" "+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(dir);
        for(int i=0;i<layers.Count;i++)SheetFile(layers[i],Millimeters()).Save(Path.Combine(dir,$"{i+1:00} {layers[i].Name}.svg"));
        File.WriteAllText(Path.Combine(dir,"Design.opencut"),System.Text.Json.JsonSerializer.Serialize(Portable(Current())));
        if(product>=20)File.WriteAllText(Path.Combine(dir,"Assembly.html"),AssemblyGuide());
        File.WriteAllText(Path.Combine(dir,"Read first.txt"),(product>=20?"Open Assembly.html for illustrated placement steps. ":"")+"Open Design.opencut in OpenCut and choose Make this. Import one SVG at a time in number order. For each pen layer choose Draw > Pen for the dark artwork and Attach it to the Basic Cut layer. Check every size before cutting.");
        MessageBox.Show(this,"Your files are in "+dir+"\n\nUse Make this to follow each sheet in order.","Project saved");
    }
}









