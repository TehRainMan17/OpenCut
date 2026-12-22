using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;

partial class Studio {
    record EmbeddedArt(string Path,string Credit);
    record Outline(string Text,string Face,string Path);
    record ProjectAssets(Dictionary<string,EmbeddedArt> Art,Outline? Lettering);
    ProjectAssets? projectAssets;

    static Geometry LetterGeometry(string text,FontFamily family)=>
        new FormattedText(text,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,
            new Typeface(family,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal),256,Brushes.Black,1).BuildGeometry(new Point());

    Geometry ResolveArt(string key,ProjectAssets? assets)=>
        assets?.Art.TryGetValue(key,out var embedded)==true?Geometry.Parse(embedded.Path):Artwork(key);
    Geometry ProjectArt(string key)=>ResolveArt(key,projectAssets);

    IEnumerable<string> ArtKeys(Design d){
        var keys=new HashSet<string>(StringComparer.Ordinal);
        if(d.Icon.Length>0)keys.Add(d.Icon);
        if(d.Product>=32&&scenes.TryGetValue(d.Edition,out var scene)){
            foreach(var token in scene.Spec.Split(' ').Skip(1)){
                var key=token.Split(',')[0][1..];
                if(key.StartsWith("clip/",StringComparison.Ordinal))keys.Add(key);
            }
        }
        foreach(var p in (d.Pieces??Array.Empty<Piece>()).Append(d.Vector)){
            if(p==null)continue;
            foreach(var key in (p.Credits??Array.Empty<string>()).Append(p.Source))
                if(!string.IsNullOrEmpty(key)&&(drawings.ContainsKey(key)||d.Assets?.Art.ContainsKey(key)==true))keys.Add(key);
        }
        return keys;
    }

    Design Portable(Design d){
        // Preserve original curves and attribution across edits and re-publication.
        var art=ArtKeys(d).ToDictionary(key=>key,key=>d.Assets?.Art.GetValueOrDefault(key)
            ??new EmbeddedArt(Artwork(key).ToString(Inv),ArtCredit(key)));
        var outline=d.Assets?.Lettering;
        if(string.IsNullOrWhiteSpace(d.Words))outline=null;
        else if(outline?.Text!=d.Words||outline.Face!=d.Font){
            var face=fonts.Items.Cast<TypefaceChoice>().First(f=>f.Name==d.Font);
            var geometry=PathGeometry.CreateFromGeometry(LetterGeometry(d.Words,face.Family));
            outline=new Outline(d.Words,d.Font,geometry.ToString(Inv));
        }
        return d with{Assets=new ProjectAssets(art,outline)};
    }
}
