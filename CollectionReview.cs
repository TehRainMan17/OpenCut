using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Text.Json;
using System.Globalization;

partial class Studio{
    void ProofCollection(bool tags,bool recent=false,bool fixes=false){
        var list=ideas.Where(i=>fixes?i.Design.Product is 20 or 22 or 24:recent?i.Design.Product>=20||i.Design.Edition>=2:!tags||i.Design.Product==8).ToArray();
        int side=fixes?396:recent?158:tags?350:156,columns=fixes?3:recent?12:tags?4:12;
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
                var text=new FormattedText(d.Words,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface("Georgia"),fixes?17:11,Paint("#204E44"),1);
                dc.DrawText(text,new Point(x+side/2-text.Width/2,y+side));
            }
        }
        var bitmap=new RenderTargetBitmap(columns*side,(side+27)*((list.Length+columns-1)/columns),96,96,PixelFormats.Pbgra32);
        bitmap.Render(paper);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream=File.Create(fixes?"redrawn.png":recent?"new-projects.png":tags?"gift-tags.png":"collection.png");enc.Save(stream);
    }
    void ProjectPack(){
        using var file=new System.IO.Compression.ZipArchive(File.Create("OpenCut-Project-Pack.zip"),System.IO.Compression.ZipArchiveMode.Create);
        void Write(string name,string text){
            using var stream=file.CreateEntry(name).Open();
            using var writer=new StreamWriter(stream);
            writer.Write(text);
        }
        var index=new System.Text.StringBuilder("""
<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>OpenCut project library</title>
<style>
body{background:#faf6ef;color:#163d37;font:16px/1.5 system-ui;margin:4%}h1{font:40px Georgia;margin-bottom:8px}main{display:grid;grid-template-columns:repeat(auto-fill,minmax(218px,1fr));gap:18px}article{border-radius:14px;background:white;padding:12px}img{border-radius:9px;width:100%}h2{font:21px Georgia;margin:7px 0}small{display:block;min-height:3em;color:#506560}a{color:#066258;font-weight:600}input{border:1px solid #a8c6bd;border-radius:8px;padding:12px;font-size:16px;margin-bottom:24px;width:min(480px,90%)}
</style>
<h1>OpenCut project library</h1>
<p>Extract the whole ZIP first. Choose a guide for assembly or open a design in OpenCut to customize it.</p>
<input type="search" aria-label="Filter projects" placeholder="Find a project, collection or craft…" oninput="for(let a of document.querySelectorAll('article'))a.hidden=!a.textContent.toLowerCase().includes(this.value.toLowerCase().trim())">
<main>
""");
        foreach(var idea in ideas){
            LoadDesign(idea.Design);
            if(!Inside())throw new Exception("Project too large: "+idea.Key);
            var folder=idea.Theme+"/"+idea.Design.Words.TrimEnd('!')+"/";
            string Link(string name)=>System.Net.WebUtility.HtmlEncode(folder+name);
            var view=Picture(product,cutShape!,color,tagStyle,edition);
            view.Measure(new Size(440,440));view.Arrange(new Rect(0,0,440,440));view.UpdateLayout();
            var bitmap=new RenderTargetBitmap(440,440,96,96,PixelFormats.Pbgra32);
            bitmap.Render(view);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using(var image=new MemoryStream()){
                encoder.Save(image);image.Position=0;
                using var preview=file.CreateEntry(folder+"Preview.png").Open();
                image.CopyTo(preview);
            }
            var guide=Kit?"Assembly.html":"Read first.txt";
            index.Append($"<article><a href='{Link(guide)}'><img loading='lazy' src='{Link("Preview.png")}' alt='Open guide'></a><h2>{System.Net.WebUtility.HtmlEncode(idea.Design.Words)}</h2><small>{System.Net.WebUtility.HtmlEncode(idea.Theme)} · {items[product].Name} {(Kit?$"· {layers.Count} layers":"")}</small><a href='{Link(guide)}'>Guide</a> &nbsp; <a href='{Link("Design.opencut")}'>Design</a></article>");
            Write(folder+"Design.opencut",JsonSerializer.Serialize(Current()));
            if(Kit){
                for(int i=0;i<layers.Count;i++)Write(folder+$"{i+1:00} {layers[i].Name}.svg",SheetFile(layers[i],Millimeters()).ToString());
                Write(folder+"Assembly.html",AssemblyGuide());
            }else{
                Write(folder+"Design.svg",svg!.ToString());
                Write(folder+"Read first.txt",items[product].Name+" • "+items[product].Hint+"\n"+(product==8?"Set the artwork to Pen, leave the tag on Basic Cut and attach both layers.":product is 0 or 4 or 7?"Iron-on. This file reads normally. Mirror once in Design Space.":"Adhesive vinyl. Keep Mirror off.")+"\nOpen Design.opencut and choose Make this for sizing, materials and placement.\n"+Credit());
            }
        }
        Write("Index.html",index.Append("</main></html>").ToString());
        Write("Start here.txt","Extract the ZIP and open Index.html in a browser. Open the folder for your project. Open Design.opencut in OpenCut to edit the words and size or choose Make this for the full guide. For the paper projects, open Assembly.html in a browser and import the numbered SVGs separately. Follow the Pen + cut labels in the guide. The included files use the default sizes. If you edit a design, export fresh files before making it.");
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
















