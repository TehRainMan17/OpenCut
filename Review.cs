using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;

partial class Studio{
    void ReviewSheet(string file,string filter,int offset=0){
        var chosen=drawings.Values.Where(d=>d.Key.StartsWith("clip/")&&d.Rank<990&&d.Tags.Contains("New illustrations")&&
            (filter=="all"||filter.Split('|').Any(t=>d.Tags.Contains(t)))).OrderBy(d=>ulong.Parse(d.Key[5..])*2654435761UL%4294967296UL).Skip(offset).Take(60).ToList();
        var sheet=new DrawingVisual();
        using(var dc=sheet.RenderOpen()){
            dc.DrawRectangle(Brushes.White,null,new Rect(0,0,1100,720));
            int n=0;
            foreach(var item in chosen){
                int x=n%10*110,y=n/10*120;n++;
                var g=Artwork(item.Key);var b=g.Bounds;
                double f=94/Math.Max(b.Width,b.Height);
                dc.PushTransform(new MatrixTransform(f,0,0,f,x+55-(b.X+b.Width/2)*f,y+50-(b.Y+b.Height/2)*f));
                dc.DrawGeometry(Paint("#19453F"),null,g);dc.Pop();
                var label=new FormattedText(item.Key[5..],CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),12,Brushes.Black,1);
                dc.DrawText(label,new Point(x+55-label.Width/2,y+100));
            }
        }
        var bmp=new RenderTargetBitmap(1100,720,96,96,PixelFormats.Pbgra32);bmp.Render(sheet);
        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
        using var output=File.Create("Sources/Review/"+file+".png");enc.Save(output);
    }
    void ReviewAll(){
        ReviewSheet("nature","Flowers|Botanicals|Wildlife|Birds");
        ReviewSheet("ornate","Mandala & lace|Ornaments|Flourishes & patterns|Frames & borders");
        ReviewSheet("holidays","Christmas|Holiday & seasons|Celebrations");
        ReviewSheet("other","all");
        ReviewSheet("fresh","Kitchen & baking|Music & dance|Books & crafts|Family & nursery|Farm & garden");
        ReviewSheet("vintage","Vintage|Line art|Architecture|Scenery");
    }
}

