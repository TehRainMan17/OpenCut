using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

partial class Studio{
    record Make(string Product,string Title,string Icon,string Font,string Color,double Inches,string Instructions);
    static readonly Make[] paperSeries={
        new("Bouquet card","Picked for you","","Cookie","#20594D",5,"Center the folded flower wrap over the stems, point down. Glue the blooms from the two outside flowers inward. Nest the smaller petals on the middle bloom and place the greeting across the wrap."),
        new("Birthday cake card","Make a wish","","Pacifico","#943A59",5,"Set the cake on the stand. Line up the three icing peaks with the candles, then glue the three flames above the wicks. Center the message on the lower tier."),
        new("Swan wedding card","Always","","Berkshire Swash","#22475A",5,"Center the sunset disc. Glue the orange bills below the eye holes. Face the swans toward one another so the necks form a heart. Align the waves with the lake edge. Glue the greeting below the birds."),
        new("Rocket launch card","You did it","star","Righteous","#263456",5,"Place the plume at the foot of the sky. Center the fins over its tip, then add the rocket body and porthole. Align the greeting with the cloud at the bottom."),
        new("Poppy glass panel","California poppy","","Courgette","#222E3A",7,"Build the flower from the stems up. Match the broad orange petals to the leaf tips. Center the smaller petals and seed pod. Lay the dark window tracery over the colors, aligning the arch. Center the botanical label at the foot."),
        new("Desert travel poster","Painted desert","","Righteous","#873F3A",8,"Glue the sun high on the left. Align each ridge at the bottom corners, going from pale to dark. Place the cactus dunes last and center the title in the sand."),
        new("Woodland tunnel frame","Into the pines","","Courgette","#143D3B",7,"Place the moon above the far ridge. Stack the receding forest frames with the largest opening at the front. Use small foam strips around the uncut outer edges. Mount the title on the lower border."),
        new("Koi pond medallion","Still waters","","Cookie","#194E59",8,"Center the pond rings. Turn the two fish head to tail, with their eyes near opposite sides. Put the spots on the matching fish. Nest the lily above the pad, then add the small seal at the foot."),
        new("Peacock fan print","In full plume","","Berkshire Swash","#15394A",8,"Center each fan at the same bottom pivot. Keep the feather eyes concentric. Glue the bird over the middle spokes with its head facing right. Add the nameplate beneath its feet."),
        new("Coastal shadow print","Beacon point","","Righteous","#193C59",7,"Place the light beam behind the tower. Match the lantern room and stripes to the tower, then layer the cliffs and rolling sea against the bottom corners. Add the harbor title at the foot."),
        new("Art deco marquee","The Grand","","Cinzel Decorative","#252F43",8,"Align the cut rays over the metallic backing. Nest the stepped marquees from largest to smallest. Center the invitation on the cream panel. Use the editable words for a name or event."),
        new("Moon phase hanging","Night garden","","Courgette","#302E52",6,"Align the hanging holes in the pointed banners. Place the full moon between the two crescents, then glue the garden across the lower point. Add the title and thread ribbon through the top holes.")
    };
    static bool Folded(int p)=>p is 12 or 17 or >=20 and <=23 or 33 or 40 or 43 or 47 or 49 or 53;
    void AddPaperSeries(){
        var newIdeas=paperSeries.Select((m,i)=>new Idea(i<4?"Celebration cards":"Paper gallery",
            new Design(11,m.Title,m.Icon,m.Font,m.Inches*25.4,0,1,19,m.Color,false,null,150,false,20+i))).ToArray();
        foreach(int i in new[]{4,0,7,5,2,8,3,9,1,10,6,11}.Reverse())ideas.Insert(0,newIdeas[i]);
    }
    static Geometry TurnShape(Geometry source,double degrees,double x,double y){
        var g=source.GetFlattenedPathGeometry(.008,ToleranceType.Absolute).Clone();
        g.Transform=new RotateTransform(degrees,x,y);
        return g.GetFlattenedPathGeometry(.008,ToleranceType.Absolute);
    }
    static Geometry MoveShape(Geometry g,double x,double y)=>MapCut(g,1,x,y);
    List<Sheet> GalleryPattern(int id,Geometry art,string accent){
        var result=new List<Sheet>();
        const string cream="#FFF3DC",gold="#EFBD70",leaf="#387361",mint="#87BDAC",pink="#E99498",red="#BF4453",orange="#ED753E",navy="#223A56",sea="#327F92",sky="#A2D4D3",lilac="#988BC2";
        Geometry P(string d)=>Geometry.Parse(d);
        Geometry Oval(double x,double y,double a,double b)=>new EllipseGeometry(new Point(x,y),a,b);
        Geometry Union(params Geometry[] shapes)=>shapes.Aggregate(Join);
        Geometry Rim(Geometry g,double width)=>g.GetWidenedPathGeometry(new Pen(Brushes.Black,width){LineJoin=PenLineJoin.Round},.01,ToleranceType.Absolute);
        Geometry Flower(double x,double y,double r,int count){
            Geometry g=Dot(x,y,r*.46);
            for(int i=0;i<count;i++)g=Join(g,TurnShape(Oval(x,y-r*.5,r*.32,r*.5),i*360d/count,x,y));
            return g;
        }
        Geometry Spark(double x,double y,double r)=>Fit(P("M10 0Q11 9 20 10Q11 11 10 20Q9 11 0 10Q9 9 10 0Z"),x-r,y-r,2*r,2*r);
        Geometry Stars(Geometry g,params (int x,int y,int r)[] points){
            foreach(var a in points)g=Minus(g,Spark(a.x,a.y,a.r));
            return g;
        }
        void Put(string name,string color,Geometry g,Geometry? pen=null){
            if(Folded(id)){g=MoveShape(g,0,100);if(pen!=null)pen=MoveShape(pen,0,100);}
            result.Add(new(name,color,g,pen));
        }
        void Title(Geometry plaque,double x,double y,double w,double h){
            var pen=new GeometryGroup();
            pen.Children.Add(Fit(art,x,y,w,h));
            void Marks(params Geometry[] details){foreach(var g in details)pen.Children.Add(g);}
            if(id==20)Marks(Dot(18,69,.85),Dot(82,69,.85));
            if(id==22)Marks(Fit(P("M10 20C-12 6 4 -6 10 4C16 -6 32 6 10 20Z"),46,65,8,4));
            if(id==24){
                for(int i=0;i<4;i++)Marks(Dot(13,105+3*i,.55),Dot(87,105+3*i,.55));
            }
            if(id==25)Marks(Spark(16,108,3),Spark(84,108,3));
            if(id==26)Marks(Fit(P("M0 18L9 0 18 18Z"),17,98,9,9),Fit(P("M0 18L9 0 18 18Z"),74,98,9,9));
            if(id==28)Marks(TurnShape(Oval(22,95,2,4),-25,22,95),TurnShape(Oval(78,95,2,4),25,78,95));
            if(id==29)for(int i=0;i<3;i++)Marks(Dot(18+i*2,109,0.5),Dot(82-i*2,109,.5));
            if(id==30)Marks(Spark(50,37,3),Spark(50,63,3),Box(32,36,13,.65),Box(55,36,13,.65),Box(32,63,13,.65),Box(55,63,13,.65));
            if(id==31)Marks(Spark(21,121,3),Spark(79,121,3));
            Put("Lettering",cream,plaque,pen);
        }
        Geometry Arch()=>P("M0 125V50A50 50 0 0 1 100 50V125Z");
        Geometry Pines(Geometry land,params (int x,int y,int h)[] trees){
            foreach(var t in trees)land=Join(land,Fit(P("M10 0L3 16H7L1 26H5L0 36H8V40H12V36H20L15 26H19L13 16H17Z"),t.x-t.h*.25,t.y,t.h*.5,t.h));
            return land;
        }
        if(Folded(id))result.Add(new("Folded base",accent,Box(0,0,100,200)));
        switch(id){
            case 20:{
                Put("Blush inset", "#F7D6C4",Box(4,4,92,92,3));
                var stems=Rim(P("M23 32Q32 54 50 71 M77 32Q68 54 50 71 M49 22L50 74"),3.6);
                var spray=P("M44 66Q20 64 10 44Q32 45 44 66Z M47 68Q32 50 39 32Q49 43 47 68Z");
                Put("Eucalyptus",leaf,Union(stems,Box(39,60,22,8,3),spray,MapCut(spray,1,100,0,true)));
                Put("Left marigold",gold,Flower(24,33,15,9));
                Put("Right zinnia",red,Flower(76,32,15,8));
                Put("Peony",pink,Flower(49,24,20,8));Put("Peony heart",red,Flower(49,24,12,7));
                Put("Pollen",gold,Dot(49,24,5));
                Put("Paper wrap",accent,P("M19 52L50 61 81 52 50 94Z"));
                Title(P("M12 61H88L84 69 88 77H12L16 69Z"),20,63,60,12);break;
            }
            case 21:{
                Put("Party lights",gold,Box(4,4,92,92,2));
                Put("Confetti", "#F9D7C5",Stars(Box(7,7,86,86,2),(16,20,5),(79,17,4),(85,32,4),(16,42,4),(25,12,3),(78,84,4),(20,83,4)));
                Put("Cake stand",accent,P("M10 71H90V76H55L58 84H67V88H33V84H42L45 76H10Z"));
                Put("Two tiers",pink,Union(Box(16,50,68,21,2),Box(25,32,50,22,2),Box(33,21,4,15),Box(48,16,4,20),Box(63,21,4,15)));
                Put("Dripping icing",cream,P("M25 32H75V40Q70 48 65 40T55 40T45 40T35 40T25 40Z"));
                foreach(int x in new[]{35,50,65})Put("Flame "+x,orange,MoveShape(P("M0 0C-8 -1 0 -8 0 -10C1 -6 7 -2 0 0Z"),x,x==50?16:21));
                Title(Box(20,53,60,15,4),23,55,54,11);break;
            }
            case 22:{
                Put("Blush lake",pink,Dot(50,50,46));Put("Setting sun",gold,Dot(50,37,29));
                var bird=P("M7 43Q18 49 28 44C38 40 24 32 26 20C27 10 39 8 44 15Q48 24 39 23Q34 22 34 19C25 29 54 41 47 55Q42 66 21 62Q13 57 7 43Z");
                bird=Minus(bird,P("M15 49Q25 55 36 49Q29 61 15 49Z"));
                bird=Minus(bird,Dot(40,17,1.45));
                var beak=P("M44 18Q49 20 49.5 26L42 22Z");
                Put("Left swan",cream,bird);Put("Right swan",cream,MapCut(bird,1,100,0,true));
                Put("Left bill",orange,beak);Put("Right bill",orange,MapCut(beak,1,100,0,true));
                Put("Lake ripples",mint,P("M9 61Q20 56 30 61T50 61T70 61T91 61Q50 123 9 61Z"));
                Title(Oval(50,74,28,10),29,70,42,10);break;
            }
            case 23:{
                Put("Starlight",gold,Box(4,4,92,92));
                Put("Night sky",navy,Stars(Box(7,7,86,86),(17,23,4),(31,36,5),(80,18,4),(72,36,3),(85,50,4),(20,58,3),(31,14,3)));
                Put("Exhaust",orange,P("M40 50L60 50 55 65 70 83H30L45 65Z"));
                Put("Fins",red,P("M29 60Q28 39 50 34Q72 39 71 60Q50 45 29 60Z"));
                Put("Rocket",cream,P("M50 10Q67 24 60 52H40Q33 24 50 10Z"));
                Put("Nose cone",red,P("M50 10Q56 16 59 23H41Q44 16 50 10Z"));
                Put("Window",sea,Dot(50,35,7));
                Title(Union(Box(9,76,82,15,3),Dot(23,76,12),Dot(46,76,16),Dot(70,77,12)),18,73,64,14);break;
            }

            case 24:{
                var arch=Arch();Put("Skylight",sky,arch);
                var foliage=P("M47 104V71H53V104Q53 77 91 65Q89 92 57 104L50 112 43 104Q12 88 9 58Q40 68 47 104Z");
                var petals=P("M50 77C17 70 22 47 10 37Q24 29 33 36Q36 16 50 25Q66 15 69 36Q85 29 91 37C79 49 86 70 50 77Z");
                var heart=P("M50 77Q29 57 33 36Q42 39 50 33Q58 39 69 36Q69 60 50 77Z");
                var eye=P("M50 77Q38 67 38 56Q50 49 62 56Q61 67 50 77Z");
                Put("Leaves",leaf,foliage);Put("Corolla",orange,petals);Put("Inner petals",red,heart);Put("Stamens",gold,eye);
                var lead=Minus(arch,Fit(arch,3,3,94,119));
                lead=Join(lead,Minus(Rim(foliage,1.7),petals));foreach(var g in new[]{petals,heart,eye})lead=Join(lead,Rim(g,1.7));
                lead=Join(lead,Minus(Rim(P("M1 57L28 52 M98 57L72 52 M50 1V32 M11 16L36 39 M89 16L65 39 M1 96L38 83 M99 96L62 83 M50 103V124"),1.7),Join(foliage,petals)));
                Put("Window tracery",accent,Bool(lead,arch,GeometryCombineMode.Intersect));
                Title(Box(8,101,84,18,2),17,104,66,12);break;
            }
            case 25:{
                Put("Dawn", "#F7D6C4",Box(0,0,100,125));
                Put("Solar disc",orange,Dot(32,35,23));
                Put("Sandstone",gold,P("M0 54L21 44 34 55 46 48 58 49 68 31 73 32 76 20H85L88 40 100 46V125H0Z"));
                Put("Mesas","#CD6049",P("M0 65L26 55 32 40H45L48 52 57 58 70 57 100 69V125H0Z"));
                Put("Canyon",accent,P("M0 82Q25 59 51 71T100 64V125H0Z"));
                var dune=P("M0 78Q51 103 100 74V125H0Z");
                var cactus=P("M11 60V32Q14 26 17 32V43Q23 44 23 38V31Q26 27 28 31V39Q28 49 17 49V60Z M11 51Q0 51 0 41V35Q3 30 5 35V40Q5 46 11 45Z");
                cactus=Join(cactus,Box(8,46,6,4));
                Put("Saguaro ridge",navy,Union(dune,Fit(cactus,54,36,35,63),Fit(cactus,6,60,23,38)));
                Title(P("M8 98H92L88 108 92 118H8L12 108Z"),21,101,58,14);break;
            }
            case 26:{
                Put("Twilight",gold,Box(0,0,100,118));
                var skyFrame=Minus(Box(0,0,100,118),Dot(62,31,16));
                Put("Moonrise",lilac,Stars(skyFrame,(27,22,4),(40,12,3),(84,39,3),(35,34,2)));
                var frame=Box(0,0,100,118);
                Geometry Tunnel(int inset,Geometry ridge)=>Join(Minus(frame,Box(inset,inset,100-inset*2,104-inset,40)),ridge);
                Put("Far pass",sea,Tunnel(13,P("M0 70L35 34 58 61 84 38 100 56V118H0Z")));
                Put("Spruce forest",navy,Tunnel(8,Pines(P("M0 76Q36 56 71 74L100 60V118H0Z"),(25,31,44),(40,51,27),(71,45,34),(80,31,47))));
                Put("Near bank",accent,Tunnel(4,Pines(P("M0 72Q40 104 100 73V118H0Z"),(15,32,56),(30,61,34),(84,29,59),(72,58,43))));
                Title(Box(12,94,76,17,8),29,96,42,13);break;
            }
            case 27:{
                Put("Deep pool",accent,Dot(50,50,50));
                var pool=Dot(50,50,46);
                foreach(var (x,y,r) in new[]{(46,14,2),(54,16,3),(65,76,2),(71,73,1),(21,31,2),(38,72,3)})pool=Minus(pool,Dot(x,y,r));
                Put("Water",mint,pool);
                var fish=P("M25 69C3 38 37 9 42 28Q44 36 36 43L42 54Q35 54 31 49Q26 58 31 67Q43 65 45 78L32 74 24 81Q19 74 25 69Z");
                fish=Minus(fish,Dot(36,30,1.9));
                Put("Pearl koi",cream,fish);Put("Persimmon koi",orange,TurnShape(fish,180,50,50));
                var spot=P("M22 43Q25 31 33 38Q39 44 25 50Z");
                Put("Coral spot",red,spot);Put("Ivory spot",cream,TurnShape(spot,180,50,50));
                Put("Lily pad",leaf,Minus(Dot(51,53,13),P("M51 53L64 42 68 50Z")));
                Put("Lotus",pink,Flower(51,50,10,8));Put("Lotus heart",gold,Dot(51,50,4));
                Title(Box(29,82,42,11,5),32,83,36,9);break;
            }
            case 28:{
                Put("Portrait",accent,Box(0,0,100,111,6));
                Geometry Fan(double length,double radius,bool openings){
                    Geometry shape=Dot(50,61,8);
                    for(int i=-4;i<=4;i++){
                        double angle=i*20;
                        var plume=Union(P("M47 64L43 26H57L53 64Z"),Oval(50,61-length,radius,13));
                        if(openings)plume=Minus(plume,Oval(50,61-length,4.2,7));
                        shape=Join(shape,TurnShape(plume,angle,50,61));
                    }
                    return Fit(shape,openings?6:3,openings?11:8,openings?88:94,68);
                }
                Put("Gilt feathers",gold,Fan(42,9,false));
                Put("Eye feathers",sea,Fan(39,7.4,true));
                Put("Breast",mint,P("M47 81Q29 69 45 51V38Q45 24 57 32L63 37 54 38Q52 49 60 57Q72 74 47 81Z"));
                Put("Neck",navy,Minus(P("M48 78Q37 65 48 51V37Q47 29 55 33L60 36 52 37Q48 45 56 58Q63 73 48 78Z"),Dot(51,35,1.2)));
                Title(P("M12 95L22 87H78L88 95 78 104H22Z"),29,89,42,13);break;
            }
            case 29:{
                Put("Ocean sky",sky,Arch());
                Put("Beam",gold,P("M4 34L57 29V35L4 57Z"));
                Put("Tower",cream,P("M47 88L54 37H67L75 88Z"));
                Put("Lantern",accent,Minus(P("M46 39V35H51V26H46L60 15 75 26H70V35H75V39Z"),Box(55,27,11,7)));
                Put("Top stripe",red,P("M53 45H68L69 53H52Z"));
                Put("Lower stripe",red,P("M51 61H71L72 70H50Z"));
                Put("Headland",leaf,P("M0 96L28 79 56 80 72 73 100 68V125H0Z"));
                Put("Surf",sea,P("M0 83Q15 76 31 88T66 90T100 89V125H0Z"));
                Put("Tide",accent,P("M0 92Q14 82 28 92T56 92T84 92L100 86V125H0Z"));
                Title(Box(10,101,80,17,2),25,103,50,13);break;
            }
            case 30:{
                Put("Brass",gold,Box(0,0,100,100));
                var rays=Box(3,3,94,94);
                for(int i=0;i<24;i++)rays=Minus(rays,TurnShape(P("M49 32L46 6H54L51 32Z"),15*i,50,50));
                Put("Starburst",accent,rays);
                var sign=P("M6 37H17V32H28V27H72V32H83V37H94V63H83V68H72V73H28V68H17V63H6Z");
                Put("Stepped brass",gold,sign);
                Put("Velvet",red,Fit(sign,9,29,82,42));
                Title(Fit(sign,12,32,76,36),21,41,58,18);break;
            }
            case 31:{
                var flag=P("M0 0H100V130L50 170 0 130Z");
                Geometry Tie(Geometry g)=>Minus(Minus(g,Dot(10,9,3)),Dot(90,9,3));
                Put("Gold backing",gold,Tie(flag));
                var field=Tie(P("M4 4H96V128L50 165 4 128Z"));
                Put("Constellations",accent,Stars(field,(22,25,4),(48,17,5),(74,23,3),(17,61,3),(84,62,5),(48,71,3),(31,67,2)));
                var crescent=Minus(Dot(24,44,11),Dot(29,41,10));
                Put("Waxing moon",cream,crescent);Put("Full moon",cream,Dot(50,44,15));Put("Waning moon",cream,MapCut(crescent,1,100,0,true));
                Put("Evergreens",mint,Pines(P("M7 117Q43 92 93 117V126L50 159 7 126Z"),(19,78,40),(38,93,26),(75,75,46),(59,87,32)));
                Title(Box(14,113,72,16,8),26,115,48,12);break;
            }
            default:throw new ArgumentOutOfRangeException(nameof(id));
        }
        return result;
    }
}





