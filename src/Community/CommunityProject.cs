using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Text.RegularExpressions;

partial class Studio {
    // Fixed raw pixels keep gallery browsing independent of document size and image codecs.
    const int ThumbWidth=128,ThumbHeight=96,ThumbStride=ThumbWidth*4;
    byte[] ProjectThumbnail(Design d){
        var drawing=new DrawingVisual();
        using(var dc=drawing.RenderOpen()){
            var box=new Rect(0,0,ThumbWidth,ThumbHeight);
            dc.DrawRectangle(Brushes.White,null,box);
            if(d.Product>=0||d.BackgroundId!=null){
                dc.DrawImage(ThumbnailBitmap(ThumbHeight),new Rect((ThumbWidth-ThumbHeight)/2,0,ThumbHeight,ThumbHeight));
            }else{
                var bounds=cutShape!.Bounds;
                var scale=Math.Min(120/Math.Max(.01,bounds.Width),88/Math.Max(.01,bounds.Height));
                dc.PushTransform(new MatrixTransform(scale,0,0,scale,64-scale*(bounds.X+bounds.Width/2),48-scale*(bounds.Y+bounds.Height/2)));
                dc.DrawGeometry(Paint(d.Color),null,cutShape);
                dc.Pop();
            }
        }
        var bitmap=new RenderTargetBitmap(ThumbWidth,ThumbHeight,96,96,PixelFormats.Pbgra32);
        bitmap.Render(drawing);
        var bytes=new byte[ThumbStride*ThumbHeight];
        bitmap.CopyPixels(bytes,ThumbStride,0);
        return bytes;
    }
    static Image ProjectPreview(byte[] bytes,double height){
        if(bytes.Length!=ThumbStride*ThumbHeight)throw new FormatException();
        return new Image{Height=height,Stretch=Stretch.Uniform,
            Source=BitmapSource.Create(ThumbWidth,ThumbHeight,96,96,PixelFormats.Bgr32,null,bytes,ThumbStride)};
    }
    Design CheckedProject(Design d){
        static bool Ink(string s)=>s!=null&&Regex.IsMatch(s,@"\A#[a-fA-F0-9]{6}\z");
        static void CheckPhoto(Photo? image){
            if(image!=null&&(image.Width is <1 or >1536||image.Height is <1 or >1536||
               image.Pixels?.Length!=image.Width*image.Height*4))throw new FormatException();
        }
        static void CheckPiece(Piece p){
            if(p==null||p.Path==null||p.Name==null||p.Source==null||p.Ink!=null&&!Ink(p.Ink)||
               !double.IsFinite(p.X+p.Y+p.Width+p.Rotation)||p.Width<=0)throw new FormatException();
            Geometry.Parse(p.Path);
            if(p.Trace is TraceSource trace){
                if(trace.Image==null||trace.Strokes==null)throw new FormatException();
                CheckPhoto(trace.Image);
                foreach(var stroke in trace.Strokes)
                    if(stroke?.Points==null||!double.IsFinite(stroke.Diameter)||stroke.Diameter<=0)throw new FormatException();
            }
        }
        if(d.ArtPose?.Ink is string artInk&&!Ink(artInk)||d.TextPose?.Ink is string textInk&&!Ink(textInk))throw new FormatException();
        if(d.Words==null||d.Font==null||d.Tag==null||!Ink(d.Color)||d.Product< -1||d.Product>=items.Length||
           d.BackgroundId is int photo&&(photo<0||photo>=backgrounds.Length)||
           d.Millimeters is <1 or >2000||d.Pieces?.Length>4096||
           !double.IsFinite(d.Millimeters+d.Size+d.Threshold+d.Bend+d.MatWidth+d.MatHeight+d.LastScale))throw new FormatException();
        CheckPhoto(d.Image);
        if(d.Assets is ProjectAssets assets){
            if(assets.Art==null||d.Icon==null||d.Icon.Length>0&&!assets.Art.ContainsKey(d.Icon))throw new FormatException();
            foreach(var asset in assets.Art.Values){
                if(asset?.Credit==null||string.IsNullOrEmpty(asset.Path))throw new FormatException();
                Geometry.Parse(asset.Path);
            }
            if(assets.Lettering is Outline outline)Geometry.Parse(outline.Path);
        }
        if(d.Vector!=null)CheckPiece(d.Vector);
        foreach(var piece in d.Pieces??Array.Empty<Piece>())CheckPiece(piece);
        return d;
    }
}
