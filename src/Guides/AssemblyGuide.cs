using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Windows.Media;

partial class Studio{
    string AssemblyGuide(){
        var page=new StringBuilder();
        var project=items[product];
        double scale=Millimeters()/2540;
        double h=layers[0].Cut.Bounds.Height/(Folded(product)?2:1);
        string Html(string s)=>WebUtility.HtmlEncode(s);
        page.Append("""
<!doctype html><html lang="en"><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<style>
*{box-sizing:border-box}body{background:#faf6ef;color:#183f36;max-width:1060px;margin:auto;padding:4%;font:16px/1.5 system-ui}header{font-weight:700;letter-spacing:.13em;font-size:12px}h1{font:normal 36px Georgia;margin:.3em 0}p{max-width:72ch}main{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,260px),1fr));gap:18px}article{background:white;border:1px solid #e2dacd;padding:16px;border-radius:14px;break-inside:avoid}svg{display:block;width:100%;height:225px;background:#f2ece1;border-radius:6px;padding:10px}h2{font:normal 20px Georgia;margin:12px 0 4px}small{color:#495f57}b{color:#944226}i{display:inline-block;border-radius:50%;width:12px;height:12px;border:1px solid #0002;margin-right:5px} @media print{body{padding:0;font-size:12px}main{grid-template-columns:repeat(3,1fr);gap:8px}article{padding:9px}svg{height:150px}h2{font-size:16px}}
</style>
""");
        page.Append($"<title>{Html(words.Text+" • "+project.Name)}</title><header>OPENCUT &nbsp; / &nbsp; PAPER STUDIO</header><h1>{Html(words.Text+" • "+project.Name)}</h1>");
        page.Append($"<p>{layers.Count} numbered SVGs &nbsp; · &nbsp; {scale*100:0.##} × {scale*h:0.##} in finished. Each picture shows the next piece in place. Use these diagrams for placement only.</p>");
        if(Folded(product))page.Append($"<p>Crease the long base across the middle, {scale*100:0.##} inches from the short end. Fold with the hinge at the top. The pictures show the outside front.</p>");
        page.Append($"<p>{Html(AssemblyText)}</p><p>Dry-fit the stack first. Check the sizes below before cutting. For each file marked Pen + cut, set the dark art to Draw with a pen and attach it to the cut layer.</p><main>");
        var paths=new StringBuilder();
        for(int i=0;i<layers.Count;i++){
            var s=layers[i];var b=s.Cut.Bounds;
            string fill=((Color)ColorConverter.ConvertFromString(s.Fill)).ToString().Substring(3);
            var rule=s.Cut is PathGeometry pg&&pg.FillRule==FillRule.Nonzero?"nonzero":"evenodd";
            paths.Append($"<path d='{PathData(s.Cut)}' fill='#{fill}' fill-rule='{rule}' stroke='#2b302c' stroke-opacity='.16' stroke-width='.22'/>");
            if(s.Pen!=null)paths.Append($"<path d='{PathData(s.Pen)}' fill='none' stroke='#20242c' stroke-width='.32'/>");
            page.Append($"<article><svg viewBox='0 {(Folded(product)?100:0)} 100 {h.ToString(Inv)}' aria-label='{Html(s.Name)}'>{paths}</svg>");
            page.Append($"<h2>{i+1:00} &nbsp; {Html(s.Name)}</h2><i style='background:#{fill}'></i>{Html(ColorName(s.Fill))} · {(s.Pen==null?"Cut":"<b>Pen + cut</b>")}<br><small>{b.Width*scale:0.###} × {b.Height*scale:0.###} in</small></article>");
        }
        return page.Append("</main></html>").ToString();
    }
}




