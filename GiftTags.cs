using System;
using System.Windows;
using System.Windows.Media;

partial class Studio{
    string tagStyle="";
    record TagPlan(string Edge,Rect Panel,string Detail,string Paper);
    static TagPlan Plan(string style)=>style switch{
        "cup"=>new(
            "M0 4 Q0 0 4 0 H74 Q78 0 78 4 V9 C108 -1 108 43 74 44 Q71 55 60 60 L61 64 Q61 66 58 66 H20 Q17 66 17 64 L18 60 Q2 52 0 4Z M78 16 Q77 28 75 37 C98 35 98 9 78 16Z",
            new Rect(12,13,54,38),
            "M5 6H73 M6 9H72 M20 59H58 M24 62H54 M14 20Q19 15 24 20Q19 25 14 20Z M54 20Q59 15 64 20Q59 25 54 20Z",
            "#F5F4DF"),
        "mitten"=>new(
            "M24 101 Q16 95 4 69 C-8 43 11 39 20 59 L21 34 C22 -11 96 -12 96 35 Q99 71 88 101 Q94 103 94 108 V121 Q94 126 89 126 H25 Q20 126 20 121 V108 Q20 103 24 101Z M54 12 A4 4 0 1 0 62 12 A4 4 0 1 0 54 12Z",
            new Rect(28,22,59,60),
            "M26 103H87 M26 108H87 M28 111V122 M36 111V122 M44 111V122 M52 111V122 M60 111V122 M68 111V122 M76 111V122 M84 111V122 M27 90L34 96 41 90 48 96 55 90 62 96 69 90 76 96 83 90",
            "#FFE9DC"),
        "cottage"=>new(
            "M1 40 L47 1 Q50 -1 53 1 L70 15 V7 H83 V26 L99 40 Q102 44 97 44 H91 V94 Q91 98 87 98 H13 Q9 98 9 94 V44 H3 Q-2 44 1 40Z M46 15 A4 4 0 1 0 54 15 A4 4 0 1 0 46 15Z",
            new Rect(16,36,68,31),
            "M9 40L50 6 91 40 M16 41L37 24 M63 24L84 41 M18 92H82 M42 92V78Q50 68 58 78V92 M20 73H33V85H20Z M26.5 73V85 M20 79H33 M67 73H80V85H67Z M73.5 73V85 M67 79H80",
            "#FFF2D2"),
        "whale"=>new(
            "M0 4 Q13 2 18 14 Q23 2 35 3 Q35 15 24 20 Q27 36 39 21 C62 -11 100 -1 100 31 C100 69 18 71 14 21 Q2 19 0 4Z M8 11 A2.7 2.7 0 1 0 13.4 11 A2.7 2.7 0 1 0 8 11Z",
            new Rect(43,11,36,33),
            "M84 25 Q88 20 92 25 M81 34 Q88 41 96 34 M28 42 Q51 62 80 48 M41 48L39 51 M48 50L47 54 M55 52V55 M62 52V55 M69 51L70 54",
            "#DBF1F0"),
        _=>new("",new Rect(20,8.5,70,43),"","#FFF8E9")
    };
    static (Geometry Cut,Geometry Pen) TagArt(string style,double width,Geometry artwork){
        var plan=Plan(style);
        if(plan.Edge=="")return(TagShape(width),Fit(artwork,width*.2,width*.085,width*.7,width*.43));
        var edge=Geometry.Parse("F0 "+plan.Edge);
        var b=edge.Bounds;
        double k=width/b.Width;
        var r=plan.Panel;
        var detail=new GeometryGroup{Children={Geometry.Parse(plan.Detail),Fit(artwork,r.X,r.Y,r.Width,r.Height)}};
        return(MapCut(edge,k,-b.X*k,-b.Y*k),MapCut(detail,k,-b.X*k,-b.Y*k));
    }
}
