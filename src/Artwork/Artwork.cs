using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.IO;
using System.IO.Compression;
using System.Text;

partial class Studio{
    record Drawing(string Key,string Name,string Author,string Url,string License,string[] Tags,string Search,int Rank,long Offset,int Length,int Score=0,int RawLength=0){
        public int Detail=>Score<50?1:Score<150?2:3;
        public string Level=>Detail==1?"Simple":Detail==2?"Detailed":"Intricate";
    }
    readonly Dictionary<string,Geometry> artCache=new();
    readonly Dictionary<string,Drawing> drawings=new();
    Drawing[] matches=Array.Empty<Drawing>();
    bool expanded;
    int firstVisible=-1,lastVisible=-1,lastCols;
    readonly Dictionary<int,Button> visibleArt=new();
    readonly HashSet<string> artLikes=new();
    string LikesPath=>Path.Combine(Path.GetDirectoryName(favoritesFile)!,"art.txt");
    string[] Themes={"Studio picks","New illustrations","Flowers","Botanicals","Ornaments","Frames & borders","Mandala & lace","Wildlife","Birds","Butterflies & bees","Christmas","Pets","Coastal","Celebrations","Scenery","Fantasy","Vintage"};
    static string Words(string text)=>text.ToLowerInvariant().Replace('-',' ').Replace('_',' ');
    static string Synonyms(string text){
        var more=new StringBuilder();
        void Match(string terms,string synonyms){
            if(terms.Split(' ').Any(t=>text.Contains(t,StringComparison.OrdinalIgnoreCase)))more.Append(' ').Append(synonyms);
        }
        Match("flower floral rose blossom tulip lily daisy orchid dandelion lotus bouquet sunflower","flowers floral garden botanical bloom");
        Match("butterfly butterflies dragonfly bee insect","garden butterflies bugs nature");
        Match("botanical leaves leaf vines tree fern acorn","nature plant woodland foliage garden botanical");
        Match("christmas xmas snowflake reindeer snowman holly mistletoe santa nativity sleigh","christmas xmas winter holiday festive");
        Match("frame border flourish ornament lace wreath swirl scroll","decorative ornamental decoration vintage");
        Match("knitting crochet quilting textiles embroidery sew yarn","needlework fabric crafts");
        Match("baking cooking bakery bread kitchen utensils", "kitchen baking food chef");
        Match("camping camper caravan outdoor", "adventure hiking travel outdoors");
        Match("mushroom forest woodland acorn", "forest woodland nature fall");
        Match("canine puppy dog", "dogs puppy pet");
        Match("feline kitten cat ", "cats kitten pet");
        Match("heart valentine wedding bride","love romantic wedding valentine");
        Match("bird wildlife feather pet deer dog cat fox horse","nature animals");
        Match("ocean dolphin seahorse starfish coastal beach seashell","beach ocean nautical sea");
        return more.ToString();
    }
    void InitArt(){
        foreach(string line in File.ReadLines(Path.Combine(folder,"Graphics.tsv"))){
            var a=line.Split('\t');
            string tags=Words(a[1]+" "+a[5]+" "+a[6]);
            drawings[a[0]]=new(a[0],a[1],a[2],a[3],a[4],a[5].Split('|'),tags+" "+Words(a[2])+Synonyms(tags),int.Parse(a[7]),long.Parse(a[8]),int.Parse(a[9]),a.Length>10?int.Parse(a[10]):0,a.Length>11?int.Parse(a[11]):0);
        }
        foreach(var pair in icons){
            string name=Words(pair.Key);
            var labels=groups.Where(kv=>kv.Value.Split(' ').Contains(pair.Key)).Select(kv=>kv.Key).ToArray();
            var tags=name+" "+string.Join(" ",labels).ToLowerInvariant();
            drawings[pair.Key]=new(pair.Key,name,"Fonticons, Inc.","https://fontawesome.com/","CC BY 4.0",labels,tags+Synonyms(tags),400,0,0);
        }
        ReadVectors();
        if(File.Exists(LikesPath))Attempt(()=>artLikes.UnionWith(File.ReadAllLines(LikesPath)));
        category.ItemsSource=new[]{"All artwork","Saved hearts","Illustrations","Simple shapes",Mine,PublicArt}.Concat(Themes).Concat(drawings.Values.SelectMany(d=>d.Tags).Except(Themes).Where(t=>t!=Mine&&t!="More designs"&&t!="Favorites").Distinct().Order());
        category.SelectedIndex=0;
        search.TextChanged+=(_,_)=>Gallery();
        category.SelectionChanged+=(_,_)=>Gallery();
        detailFilter.SelectionChanged+=(_,_)=>Gallery();
        sortArt.SelectionChanged+=(_,_)=>Gallery();
        galleryScroll.ScrollChanged+=(_,_)=>Viewport();
        galleryScroll.SizeChanged+=(_,_)=>Viewport();
        expandArt.Click+=(_,_)=>Expand(!expanded);
        cancelSearch.Click+=(_,_)=>{category.SelectedIndex=0;detailFilter.SelectedIndex=0;search.Clear();};
        editor.SizeChanged+=(_,_)=>{if(expanded)artPanel.Width=Math.Max(274,editor.ActualWidth);};
        library.Click+=(_,_)=>{if(expanded)Expand(false);};
        Gallery();
    }
    void Expand(bool wide){
        visibleArt.Clear();tiles.Children.Clear();
        int anchor=(int)(galleryScroll.VerticalOffset/(expanded?201:105))*Math.Max(1,lastCols);
        expanded=wide;
        artPanel.Width=wide?Math.Max(274,editor.ActualWidth):274;
        designPanel.Visibility=settingsPanel.Visibility=wide?Visibility.Collapsed:Visibility.Visible;
        expandArt.Content=wide?"←   Back to my design":"Enlarge   ↗";
        extraSort.Visibility=wide?Visibility.Visible:Visibility.Collapsed;
        traceSection.Visibility=wide?Visibility.Collapsed:Visibility.Visible;
        firstVisible=-1;
        artPanel.UpdateLayout();Viewport();
        galleryScroll.ScrollToVerticalOffset((anchor/Math.Max(1,lastCols))*(wide?201:105));
    }
    Geometry Artwork(string key){
        if(key.Length==0)return Geometry.Empty;
        if(icons.TryGetValue(key,out var basic))return Geometry.Parse("F1 "+basic);
        if(artCache.TryGetValue(key,out var cached))return cached;
        var d=drawings[key];
        using var file=File.OpenRead(Path.Combine(folder,"Graphics.bin"));
        file.Position=d.Offset;
        byte[] data=new byte[d.Length];file.ReadExactly(data);
        if(d.RawLength>0){
            using var inflater=new DeflateStream(new MemoryStream(data),CompressionMode.Decompress);
            data=new byte[d.RawLength];inflater.ReadExactly(data);
        }
        var g=Geometry.Parse(Encoding.ASCII.GetString(data));g.Freeze();
        if(artCache.Count>=80&&artCache.Keys.FirstOrDefault(k=>!Personal(k)) is string old)artCache.Remove(old);
        artCache[key]=g;return g;
    }
    string ArtCredit(string key){
        if(Personal(key)||!drawings.TryGetValue(key,out var d))return "";
        string link=d.License=="CC0"?"https://creativecommons.org/publicdomain/zero/1.0/":"https://creativecommons.org/licenses/by/"+(d.License=="CC BY 3.0"?"3.0":"4.0")+"/";
        return $"Adapted {d.Name}. Icons made by {d.Author}. {d.Url} {d.License} {link}";
    }
    string Credit()=>string.Join("\n",ArtKeys(Current()).Select(k=>projectAssets?.Art.GetValueOrDefault(k)?.Credit??ArtCredit(k)).Where(c=>c.Length>0).Distinct());
    void Gallery(bool preserveScroll=false){
        watermark.Visibility=search.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
        var query=Words(search.Text).Trim();
        var terms=query.Split(' ',StringSplitOptions.RemoveEmptyEntries);
        string group=category.SelectedItem as string??"All artwork";
        int level=detailFilter.SelectedIndex;
        var list=drawings.Values.Where(d=>(d.Rank<990||group=="Saved hearts")&&(level<=0||d.Detail==level)&&terms.All(t=>d.Search.Contains(t))&&(group switch{
            "All artwork"=>true,"Saved hearts"=>artLikes.Contains(d.Key),"Illustrations"=>d.Length>0,"Simple shapes"=>d.Length==0&&!Personal(d.Key),_=>d.Tags.Contains(group)}));
        matches=(sortArt.SelectedIndex switch{
            1=>list.OrderBy(d=>d.Name),
            2=>list.OrderByDescending(d=>d.Score),
            3=>list.OrderBy(d=>d.Score),
            _=>list.OrderBy(d=>d.Length==0?2:d.Rank<19||query.Length>0&&Words(d.Name).Contains(query)?0:1).ThenBy(d=>d.Rank).ThenBy(d=>d.Name)
        }).ToArray();
        count.Text=matches.Length==0?"No matches • clear filters":$"{matches.Length:N0} matches";
        firstVisible=-1;visibleArt.Clear();tiles.Children.Clear();if(!preserveScroll)galleryScroll.ScrollToTop();Viewport();
    }
    void Viewport(){
        double widthPx=galleryScroll.ViewportWidth;
        if(widthPx<1||galleryScroll.ViewportHeight<1)return;
        int cols=expanded?Math.Max(2,(int)(widthPx/176)):2;
        double cell=widthPx/cols;
        int row=expanded?201:105;
        int start=Math.Max(0,(int)(galleryScroll.VerticalOffset/row)-1)*cols;
        int stop=Math.Min(matches.Length,((int)((galleryScroll.VerticalOffset+galleryScroll.ViewportHeight)/row)+2)*cols);
        tiles.Height=((matches.Length+cols-1)/cols)*row;
        if(start==firstVisible&&stop==lastVisible&&lastCols==cols&&Math.Abs(tiles.Width-widthPx)<.5)return;
        firstVisible=start;lastVisible=stop;lastCols=cols;tiles.Width=widthPx;
        foreach(int i in visibleArt.Keys.Where(i=>i<start||i>=stop).ToArray()){
            tiles.Children.Remove(visibleArt[i]);visibleArt.Remove(i);
        }
        for(int i=start;i<stop;i++){
            if(!visibleArt.TryGetValue(i,out var button)){
                var d=matches[i];
                var path=new System.Windows.Shapes.Path{Data=Artwork(d.Key),Fill=Paint("#173E37"),Stretch=Stretch.Uniform,Margin=new Thickness(expanded?14:7)};
                var label=new TextBlock{Text=d.Name,FontSize=expanded?14:11,TextAlignment=TextAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,Margin=new Thickness(5,1,5,6)};
                var body=new DockPanel();
                DockPanel.SetDock(label,Dock.Bottom);body.Children.Add(label);
                var grid=new Grid();grid.Children.Add(path);body.Children.Add(grid);
                button=new Button{Background=Paint(i%3==0?"#F5F1E8":"#F0F5F0"),Content=body,Padding=new Thickness(0),
                    ToolTip=d.Name+"   •   "+d.Author+"\n"+d.Level+"   •   "+(CommunityVector(d.Key)?PublicArt:Personal(d.Key)?"Saved locally":d.Key.StartsWith("clip/")?"OpenClipart":d.Length>0?"Game-icons":"Font Awesome")+"\n"+string.Join("  ·  ",d.Tags.Take(4))+"\nRight-click to save or remove a heart"};
                var heart=new TextBlock{Text=artLikes.Contains(d.Key)?"♥":"",Foreground=Paint("#AE4436"),HorizontalAlignment=HorizontalAlignment.Right,FontSize=16,Margin=new Thickness(2,0,7,0)};
                grid.Children.Add(heart);
                button.PreviewMouseRightButtonUp+=(_,e)=>{
                    e.Handled=true;
                    if(!artLikes.Add(d.Key))artLikes.Remove(d.Key);
                    heart.Text=artLikes.Contains(d.Key)?"♥":"";
                    Attempt(()=>{Directory.CreateDirectory(Path.GetDirectoryName(LikesPath)!);File.WriteAllLines(LikesPath,artLikes);});
                    if(category.SelectedIndex==1)Gallery();
                };
                EnableArtworkDrag(button,d.Key);button.Click+=(_,_)=>{if(expanded)Expand(false);if(free)InsertGraphic(d.Key,d.Name,null);else Pick(d.Key);};
                visibleArt[i]=button;tiles.Children.Add(button);
            }
            var content=(DockPanel)button.Content;
            button.Width=content.Width=Math.Max(1,cell-8);button.Height=content.Height=row-8;
            Canvas.SetLeft(button,i%cols*cell+3);Canvas.SetTop(button,i/cols*row+3);
        }
    }
}
