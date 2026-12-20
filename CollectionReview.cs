using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Text.Json;
using System.Globalization;

partial class Studio{
    void ProofCollection(bool tags){
        var list=ideas.Where(i=>!tags||i.Design.Product==8).ToArray();
        int side=tags?350:204,columns=tags?4:6;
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
        using var stream=File.Create(tags?"gift-tags.png":"collection.png");enc.Save(stream);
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


