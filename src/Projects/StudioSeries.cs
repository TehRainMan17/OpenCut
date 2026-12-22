using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;

partial class Studio{
    record Form(string Name,double Width,string Method);
    static readonly Form[] forms={
        new("Square art print",8,"Align the square corners. Mount flat or add thin foam tabs behind the foreground."),
        new("Folded occasion card",5,"Keep every layer on the front and clear of the fold."),
        new("Round door sign",8,"Center the circles and attach a hanging loop to the back after drying."),
        new("Archway print",7,"Match the straight bottom edges before lining up the arch."),
        new("Scalloped keepsake",6,"Match the scallops. Add a ribbon loop to the reverse for hanging."),
        new("Luggage charm",4,"Align the punched holes. Use a short loop of cord to attach to a bag."),
        new("Corner pocket",4,"Glue just the bottom and right edges to the back. Slip a note inside."),
        new("Festival pennant",7,"Align both holes and thread a cord between them behind the flag."),
        new("Postage stamp card",5,"Center the perforated border on the folded front. Keep the hinge free."),
        new("Ribbon rosette",5,"Glue the medallion over the ribbon backing. Attach a pin back or tape it to a gift."),
        new("Record sleeve",5,"Glue the two sides and bottom only. Slide a note or small square photo in at the notch."),
        new("Standing desk plaque",5,"Fold the double panel into a tent. Decorate one face only and spread the feet to stand."),
        new("Instant photo magnet",4,"Center the picture above the caption. Add adhesive magnetic tape to the back."),
        new("Ticket invitation",5,"Write event details on the reverse. Keep the paired ticket notches aligned."),
        new("Twine ornament",4,"Match the tabs and thread twine through the opening after the glue dries."),
        new("Window greeting",5,"Mount the sky inside the border before adding the landscape and lettering."),
        new("Shield badge",6,"Center the crest. Attach it to a notebook or a team banner with double-sided tape."),
        new("Scallop note card",5,"Nest the scalloped insert inside the folded front. Write a note inside."),
        new("Gift envelope seal",3.75,"Attach with a foam dot across the envelope flap. Allow extra room for hand delivery."),
        new("Diamond wall tile",7,"Match the clipped corners and hang from a loop on the reverse."),
        new("Gift card wallet",5,"Glue the two sides and bottom edge of the front panel. Slide the gift card in from above."),
        new("Place marker",4,"Fold across the midpoint. Stand on a table with the name facing guests."),
        new("Cabinet label",4,"Use removable tape on the back to label a shelf or storage bin.")
    };
    record Scene(string Theme,int Form,string Title,string Spec,int Font,string Color);
    static readonly string[] lettering={"Righteous","Courgette","Berkshire Swash","Cookie","Lobster","Caveat Brush","Bangers","Cinzel Decorative","Pacifico"};
    const string chips="ngtscrpovwlhbkm";
    static readonly string[] swatches={"#18334A","#EFB84C","#167674","#95C9B5","#FFEFCE","#B63647","#E88B97","#EB713C","#655088","#FEFCF2","#A49CD1","#633C32","#75B9D5","#25212A","#365B39"};
    static string Chip(char c)=>swatches[chips.IndexOf(c)];
    static string[] StudioLines()=>File.ReadAllLines(Path.Combine(AppContext.BaseDirectory,"Assets","Studio.tsv"));
    readonly Dictionary<int,Scene> scenes=new();
    void AddSceneLibrary(){
        foreach(var line in StudioLines()){
            var fields=line.Split('\t');var scene=new Scene(fields[0],int.Parse(fields[1]),fields[2],fields[3],int.Parse(fields[4]),Chip(fields[3][0]));
            int code=int.Parse(fields[5]);scenes.Add(code,scene);
            var form=forms[scene.Form];
            ideas.Add(new(scene.Theme,new(11,scene.Title,"",lettering[scene.Font],form.Width*25.4,0,1,22,scene.Color,false,null,150,false,32+scene.Form,Edition:code)));
        }
    }
    string AssemblyText=>product<20?"Open Design.opencut in OpenCut and choose Make this for the full assembly sequence.":product<32?paperSeries[product-20].Instructions:forms[product-32].Method+" Follow the illustrated placements in Assembly.html. Keep all the separate shapes of each color together until positioned.";
    static Geometry CutShape(string s)=>s switch{
        "disc"=>Dot(50,50,50),"bar"=>Box(0,0,100,100,6),
        // Position the flat section under both feet, leaving the tail free below the fork.
        "bough"=>Geometry.Parse("M0 11 Q8 11 15 13 L8 3 10 2 21 13 Q38 13 49 12 L63 6 64 8 54 14 Q63 15 72 13 L72 15 Q45 19 21 18 L0 21Z"),
        "pasture"=>Geometry.Parse("M0 1 Q16 0 31 1 T64 1 Q85 2 100 0 V20 H0Z"),
        "reeds"=>Geometry.Parse("M0 30 Q3 22 0 12 Q6 16 7 25 Q9 11 6 0 Q13 7 11 24 Q14 14 20 12 Q15 20 14 30Z"),
        "shoal"=>Geometry.Parse("M0 8 Q4 3 12 4 Q18 -2 27 2 Q39 2 46 5 L60 7 Q54 11 31 10 T0 8Z"),
        "swell"=>Geometry.Parse("M0 2 Q16 -2 35 2 T70 2 T100 2 V14 H0Z"),
        "jetty"=>Geometry.Parse("M0 0 H80 V4 H74 V10 H70 V4 H42 V10 H38 V4 H10 V10 H6 V4 H0Z"),
        "dawn"=>Geometry.Parse("M0 100A50 50 0 0 1 100 100Z"),
        "hill"=>Geometry.Parse("M0 100V25Q34 -8 57 22T100 12V100Z"),
        "dune"=>Geometry.Parse("M0 100V12Q37 42 60 22T100 10V100Z"),
        "wave"=>Geometry.Parse("M0 100V12Q10 0 20 12T40 12T60 12T80 12T100 12V100Z"),
        "ridge"=>Geometry.Parse("M0 100V50L21 19 32 37 51 5 73 42 90 22 100 37V100Z"),
        "peak"=>Geometry.Parse("M0 100L50 0 100 100Z"),
        "moon"=>Minus(Dot(50,50,48),Dot(68,34,43)),
        "shine"=>Geometry.Parse("M50 0Q52 46 100 50Q52 54 50 100Q46 54 0 50Q46 46 50 0Z"),
        "star"=>Geometry.Parse("M50 0L62 35 100 36 70 59 81 96 50 74 19 96 30 59 0 36 38 35Z"),
        "heart"=>Geometry.Parse("M50 94C-55 20 32 -22 50 21C68 -22 155 20 50 94Z"),
        "drop"=>Geometry.Parse("M50 0C52 22 95 49 86 75C76 111 24 111 14 75C5 49 48 22 50 0Z"),
        "cloud"=>Join(Join(Dot(26,61,24),Dot(52,48,37)),Dot(79,64,21)),
        "tree"=>Geometry.Parse("M50 0L23 40H36L12 64H27L0 88H43V100H57V88H100L73 64H88L64 40H77Z"),
        "ring"=>Minus(Dot(50,50,50),Dot(50,50,44)),
        "petal"=>Geometry.Parse("M0 100Q-4 0 100 0Q102 100 0 100Z"),
        "bolt"=>Geometry.Parse("M45 0H94L60 40H83L11 100 33 55H5Z"),
        "kite"=>Geometry.Parse("M50 0L100 50 50 100 0 50Z"),
        "rays"=>Rosette(50,50,50,33,16),
        "bloom"=>Rosette(50,50,50,39,10),
        _=>throw new InvalidDataException(s)
    };
    static Geometry Rosette(double x,double y,double r,double inner,int n){
        var g=new StreamGeometry();
        using var ctx=g.Open();
        for(int i=0;i<n*2;i++){
            double a=i*Math.PI/n,rr=i%2==0?r:inner;
            var p=new Point(x+rr*Math.Cos(a),y+rr*Math.Sin(a));
            if(i==0)ctx.BeginFigure(p,true,true);else ctx.LineTo(p,true,false);
        }
        return g;
    }
    // Leave a continuous paper margin around fine illustrations so isolated lines
    // are drawn by the pen instead of becoming loose paper fragments.
    static Geometry PaperMargin(Geometry g){
        var expanded=Join(g,g.GetWidenedPathGeometry(new Pen(Brushes.Black,4){LineJoin=PenLineJoin.Round},.09,ToleranceType.Absolute));
        var rings=Rings(expanded);
        if(rings.Count>0&&SolidCount(rings)==1){
            var path=new StreamGeometry();
            using(var c=path.Open()){
                c.BeginFigure(rings[0].Points[0],true,true);
                c.PolyLineTo(rings[0].Points.Skip(1).ToArray(),true,false);
            }
            if(path.FillContainsWithDetail(g)==IntersectionDetail.FullyContains)return path;
        }
        var b=g.Bounds;b.Inflate(2,2);return new RectangleGeometry(b,4,4);
    }
    readonly Dictionary<string,(Geometry cut,Geometry? pen)> sceneCache=new();
    List<Sheet> SceneLayers(int index,Geometry words,string accent,ProjectAssets? assets=null){
        var scene=scenes[index];int f=scene.Form;
        var tokens=scene.Spec.Split(' ');var sheets=new List<Sheet>();
        bool fold=Folded(32+f);
        Geometry P(string s)=>Geometry.Parse(s);
        Geometry Punch(Geometry g)=>f switch{
            5=>Minus(g,Dot(50,9,2.6)),7=>Minus(Minus(g,Dot(9,8,2.6)),Dot(91,8,2.6)),
            14=>Minus(g,Dot(50,8,2.3)),_=>g};
        Geometry Scallop(){
            var g=Dot(50,50,46);
            for(int i=0;i<20;i++)g=Join(g,TurnShape(Dot(50,42-35,7),18*i,50,50));
            return g;
        }
        Geometry stamp=Box(0,0,100,100,2);
        if(f==8)for(int i=5;i<99;i+=6)foreach(var p in new[]{Dot(i,0,1.6),Dot(i,100,1.6),Dot(0,i,1.6),Dot(100,i,1.6)})stamp=Minus(stamp,p);
        Geometry face=f switch{
            2 or 18=>Dot(50,50,50),3=>P("M0 100V50A50 50 0 0 1 100 50V100Z"),
            4 or 17=>Scallop(),5=>P("M0 100V19L19 0H81L100 19V100Z"),
            7=>P("M0 0H100V82L50 100 0 82Z"),8=>stamp,
            9=>Rosette(50,42,42,38,24),10 or 20=>Minus(Box(0,0,100,100,3),Dot(50,0,12)),
            13=>Minus(Minus(Box(0,0,100,100,3),Dot(0,66,6)),Dot(100,66,6)),
            14=>Join(Dot(50,54,46),Box(38,0,24,16,4)),
            16=>P("M0 0H100V46Q100 81 50 100Q0 81 0 46Z"),
            19=>P("M24 0H76L100 24V76L76 100H24L0 76V24Z"),
            22=>P("M0 15Q15 15 15 0H85Q85 15 100 15V85Q85 85 85 100H15Q15 85 0 85Z"),
            _=>Box(0,0,100,100,3)
        };
        void Layer(string name,string fill,Geometry g,Geometry? pen=null){
            if(fold){g=MoveShape(g,0,100);if(pen!=null)pen=MoveShape(pen,0,100);}
            sheets.Add(new(name,fill,g,pen));
        }
        if(fold)sheets.Add(new("Folded base",accent,Box(0,0,100,200)));
        else if(f==9)sheets.Add(new("Ribbon tails",accent,Join(face,P("M0 100L34 29H66L100 100 72 89 60 100 50 74 40 100 28 89Z"))));
        else if(f is 6 or 10 or 20)sheets.Add(new("Back",accent,Box(0,0,100,100,3)));
        else Layer("Backing",accent,Punch(face));
        Geometry inner=Fit(face,4,4,92,f==9?76:92);
        if(f is 6 or 10 or 20)inner=face;
        if(f==6)inner=P("M0 100V39L100 5V100Z");
        if(f is 4 or 17 or 18){
            for(int i=0;i<20;i++)inner=Minus(inner,TurnShape(Dot(50,7,1.15),18*i,50,50));
        }
        if(f==13){
            for(int x=12;x<=88;x+=4)inner=Minus(inner,Dot(x,66,.8));
        }
        if(f==19){
            foreach(int x in new[]{29,71})foreach(int y in new[]{8,92})
                inner=Minus(inner,Fit(CutShape("kite"),x-2,y-2,4,4));
        }
        if(f==7){
            for(int x=21;x<85;x+=8)inner=Minus(inner,Box(x,7,4,1.7,.8));
        }
        if(f==16){
            foreach(int x in new[]{12,88})inner=Minus(inner,Dot(x,10,2));
        }
        Layer("Inset",Chip(tokens[0][1]),Punch(inner));
        int n=0;
        foreach(var token in tokens.Skip(1)){
            var a=token.Split(',');
            double x=int.Parse(a[1]),y=int.Parse(a[2]),w=int.Parse(a[3]),h=a.Length>4?int.Parse(a[4]):w;
            string key=a[0][1..];
            if(a[0][0]=='!'){
                if(key=="i"){
                    int at=sheets.FindIndex(s=>s.Name=="Inset");
                    var text=Fit(words,x-w*.44,y-h*.43,w*.88,h*.86);
                    if(fold)text=MoveShape(text,0,100);
                    sheets[at]=sheets[at] with{Pen=text};continue;
                }
                Geometry plate=key switch{
                    "o"=>new EllipseGeometry(new Rect(x-w/2,y-h/2,w,h)),
                    "b"=>Box(x-w/2,y-h/2,w,h,1),
                    "t"=>Minus(Minus(Box(x-w/2,y-h/2,w,h),Dot(x-w/2,y,h*.22)),Dot(x+w/2,y,h*.22)),
                    _=>Box(x-w/2,y-h/2,w,h,h/2)
                };
                if(key=="b"&&f is 0 or 3 or 12)foreach(int side in new[]{-1,1})
                    plate=Minus(plate,Dot(x+side*w*.44,y,1));
                var pen=Fit(words,x-w*.39,y-h*.36,w*.78,h*.72);
                if(key=="o")pen=Fit(words,x-w*.35,y-h*.31,w*.7,h*.62);
                Layer("Lettering",Chip(tokens[0][2]),plate,pen);continue;
            }
            bool stock=key.StartsWith("clip/");
            var raw=stock?ResolveArt(key,assets):CutShape(key);
            var b=raw.Bounds;
            if(stock&&a.Length==4){var k=w/Math.Max(b.Width,b.Height);w=b.Width*k;h=b.Height*k;}
            var placed=MapRect(raw,x-w/2,y-h/2,w,h);
            if(a.Length>5)placed=TurnShape(placed,int.Parse(a[5]),x,y);
            if(key is "hill" or "ridge" or "dune" or "wave" or "swell" or "pasture")placed=Bool(placed,inner,GeometryCombineMode.Intersect);
            var ink=Chip(a[0][0]);
            if(stock){
                if(assets!=null||!sceneCache.TryGetValue(token,out var detail)){
                    detail=SolidCount(Rings(placed))>1?(PaperMargin(placed),placed):(placed,null);
                    if(assets==null)sceneCache[token]=detail;
                }
                if(detail.pen==null){Layer($"Silhouette {++n}",ink,placed);continue;}
                var paper=a[0][0] switch{'n' or 'h' or 'k'=>'c','r' or 'v'=>'p','m' or 't'=>'s',_=>a[0][0]};
                Layer($"Illustration {++n}",Chip(paper),detail.cut,detail.pen);
            }else Layer($"{key} {++n}",ink,placed);
        }
        return sheets;
    }
    static Geometry MapRect(Geometry raw,double x,double y,double w,double h){
        var b=raw.Bounds;var m=Matrix.Identity;m.Translate(-b.X,-b.Y);m.Scale(w/b.Width,h/b.Height);m.Translate(x,y);
        var g=raw.Clone();g.Transform=new MatrixTransform(m);return g.GetFlattenedPathGeometry(.01,ToleranceType.Absolute);
    }
}



