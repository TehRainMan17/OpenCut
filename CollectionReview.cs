using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Text.Json;
using System.Globalization;

partial class Studio{
    void ProofCollection(bool tags,bool recent=false){
        var list=ideas.Where(i=>recent?i.Design.Product>=20||i.Design.Edition>=2:!tags||i.Design.Product==8).ToArray();
        int side=recent?272:tags?350:240,columns=recent?4:tags?4:5;
        var paper=new DrawingVisual();
        using(var dc=paper.RenderOpen()){
            dc.DrawRectangle(Paint("#FAF6EF"),null,new Rect(0,0,columns*side,(side+27)*Math.Ceiling(list.Length/(double)columns)));
            for(int i=0;i<list.Length;i++){
                var d=list[i].Design;
                var family=fonts.Items.Cast<TypefaceChoice>().First(f=>f.Name==d.Font).Family;
                var shape=Compose(d,Artwork(d.Icon),family,out _)!;
                var picture=Picture(d.Product,shape,d.Color,d.Tag,d.Edition);
                int x=i%columns*side,y=i/columns*(side+27);
                picture.Measure(new Size(side-8,side-8));picture.Arrange(new Rect(0,0,side-8,side-8));picture.UpdateLayout();
                dc.DrawRoundedRectangle(new VisualBrush(picture),null,new Rect(x+4,y+4,side-8,side-8),10,10);
                var text=new FormattedText(d.Words,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface("Georgia"),15,Paint("#204E44"),1);
                dc.DrawText(text,new Point(x+side/2-text.Width/2,y+side));
            }
        }
        var bitmap=new RenderTargetBitmap(columns*side,(side+27)*((list.Length+columns-1)/columns),96,96,PixelFormats.Pbgra32);
        bitmap.Render(paper);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream=File.Create(recent?"new-projects.png":tags?"gift-tags.png":"collection.png");enc.Save(stream);
    }
    void ProjectPack(){
        using var file=new System.IO.Compression.ZipArchive(File.Create("OpenCut-Project-Pack.zip"),System.IO.Compression.ZipArchiveMode.Create);
        void Write(string name,string text){
            using var stream=file.CreateEntry(name).Open();
            using var writer=new StreamWriter(stream);
            writer.Write(text);
        }
        foreach(var idea in ideas.Where(i=>i.Design.Product>=20||i.Design.Edition>=2)){
            LoadDesign(idea.Design);
            if(!Inside())throw new Exception("Project too large: "+idea.Key);
            var folder=idea.Theme+"/"+idea.Design.Words.TrimEnd('!')+"/";
            Write(folder+"Design.opencut",JsonSerializer.Serialize(Current()));
            if(Kit){
                for(int i=0;i<layers.Count;i++)Write(folder+$"{i+1:00} {layers[i].Name}.svg",SheetFile(layers[i],Millimeters()).ToString());
                Write(folder+"Assembly.html",AssemblyGuide());
            }else{
                Write(folder+"Design.svg",svg!.ToString());
                Write(folder+"Read first.txt",items[product].Name+" • "+items[product].Hint+"\n"+(product is 0 or 4?"Iron-on. This file reads normally. Mirror once in Design Space.":"Adhesive vinyl. Keep Mirror off.")+"\nOpen Design.opencut and choose Make this for sizing, materials and placement.\n"+Credit());
            }
        }
        Write("Start here.txt","Open the folder for your project. Open Design.opencut in OpenCut to edit the words and size or choose Make this for the full guide. For the paper projects, open Assembly.html in a browser and import the numbered SVGs separately. Only the lettering SVG needs a pen. The included files use the default sizes. If you edit a design, export fresh files before making it.");
    }
    void CheckTag(){
        var paths=svg!.Root!.Elements().Where(e=>e.Name.LocalName=="path").ToArray();
        var edge=Geometry.Parse(paths[0].Attribute("d")!.Value);
        var pen=Geometry.Parse(paths[1].Attribute("d")!.Value);
        if(Rings(edge).Count()!=2||SolidCount(Rings(edge))!=1||Math.Abs(edge.Bounds.Width-Millimeters())>.01||
            !edge.Bounds.Contains(pen.Bounds)||JsonSerializer.Deserialize<Design>(JsonSerializer.Serialize(Current()))!.Tag!=tagStyle)
            throw new Exception("Tag construction "+tagStyle);
        foreach(var figure in pen.GetFlattenedPathGeometry().Figures){
            if(!edge.FillContains(figure.StartPoint))throw new Exception("Outside "+tagStyle+" "+figure.StartPoint);
            foreach(var seg in figure.Segments.OfType<PolyLineSegment>())
                foreach(var p in seg.Points)if(!edge.FillContains(p))throw new Exception("Pen outside "+tagStyle+" "+p);
        }
    }
}







