using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using PathShape=System.Windows.Shapes.Path;

partial class Studio {
    record Item(string Name,int Recipe,double Width,double X,double Y,double Area,string Hint);
    readonly Item[] items=new Item[]{
        new("Tote bag",6,8,50,61,51,"Measure a flat area below the handles. Use a heat-compatible cotton bag."),
        new("Mug",1,3,45,55,41,"Measure the smooth outside below the rim, away from the handle."),
        new("Ornament",0,2.5,50,54,47,"Measure the flat face of a smooth, sealed ornament."),
        new("Framed sign",5,8,52,48,49,"Measure inside the frame. Use a smooth, sealed panel."),
        new("T-shirt",6,8,50,43,49,"Check the chest width on a heat-compatible cotton shirt."),
        new("Pantry jar",2,3,50,64,41,"Measure the smooth front of the jar, away from food contact."),
        new("Notebook",11,4,52,46,48,"Use a smooth, hard cover. Measure between the spine and the edge."),
        new("Pillow",5,9,50,50,54,"Remove the insert. Use a heat-compatible cotton cover."),
        new("Gift tag",9,3.5,59,49,51,"The pen draws the outlines. The blade cuts the tag and string hole."),
        new("Mountain shadow box",11,7,0,0,0,"Mountain shadow box • Choose a base color and edit the pen artwork. Width sets the assembled piece."),
        new("Harbor shadow box",11,7,0,0,0,"Harbor shadow box • Choose a base color and edit the pen artwork. Width sets the assembled piece."),
        new("Skyline shadow box",11,7,0,0,0,"Skyline shadow box • Choose a base color and edit the pen artwork. Width sets the assembled piece."),
        new("Folded greeting card",11,5,0,0,0,"Folded greeting card • Choose a base color and edit the pen artwork. Width sets the assembled piece."),
        new("Hanging pennant",11,6,0,0,0,"Hanging pennant • Choose a base color and edit the pen artwork. Width sets the assembled piece."),
        new("Ribbon bookmark",11,2,0,0,0,"Ribbon bookmark • Choose a base color and edit the pen artwork. Width sets the assembled piece."),
        new("Paper bauble",11,4,0,0,0,"Paper bauble • Choose a base color and edit the pen artwork. Width sets the assembled piece."),
        new("Gift card pocket",11,3.5,0,0,0,"Gift card pocket • Choose a base color and edit the pen artwork. Width sets the assembled piece."),
        new("Table place card",11,4,0,0,0,"Table place card • Choose a base color and edit the pen artwork. Width sets the assembled piece."),
        new("Slide-in photo frame",11,6,0,0,0,"Slide-in photo frame • Choose a base color and edit the pen artwork. Width sets the assembled piece."),
        new("Door hanger",11,3.5,0,0,0,"Door hanger • Choose a base color and edit the pen artwork. Width sets the assembled piece.")
    }.Concat(paperSeries.Select(m=>new Item(m.Product,11,m.Inches,0,0,0,m.Product+" • Change the pen artwork and accent color. Width sets the assembled piece."))).Concat(forms.Select(f=>new Item(f.Name,11,f.Width,0,0,0,f.Method))).ToArray();
    record Idea(string Theme,Design Design){
        public string Key=>Design.Product+"-"+Design.Words;
    }
    readonly List<Idea> ideas=new();
    readonly BitmapSource[] backgrounds=new BitmapSource[9];
    readonly string favoritesFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OpenCut","favorites.txt");
    HashSet<string> favorites=new();
    bool onlyLiked;
    int product=-1;
    int PreviewPhoto=>sceneChoice.SelectedIndex-1;
    Viewbox Thumbnail(){
        if(MultiInk&&(PreviewPhoto>=0||product>=0)){
            int scene=PreviewPhoto>=0?PreviewPhoto:product;
            var view=Picture(scene,cutShape!,color,photoOnly:true);
            var canvas=(Canvas)view.Child;
            var drawing=new DrawingGroup();
            foreach(var u in UnitsForCut()){
                double s=Millimeters()/cutBounds.Width;
                var shape=MapCut(u.Shape,s,(Sign<0?cutBounds.Right:-cutBounds.Left)*s,-cutBounds.Top*s,Sign<0);
                drawing.Children.Add(new GeometryDrawing(Paint(u.Ink),null,shape));
            }
            ((PathShape)canvas.Children[0]).Fill=new DrawingBrush(drawing);
            return view;
        }
        if(PreviewPhoto<0)return Picture(product,cutShape!,color,tagStyle,edition);
        return Picture(PreviewPhoto,cutShape!,color,photoOnly:true);
    }
    BitmapSource ThumbnailBitmap(int pixels=1200){
        var view=Thumbnail();
        var size=new Size(pixels,pixels);
        view.Measure(size);
        view.Arrange(new Rect(size));
        view.UpdateLayout();
        var bitmap=new RenderTargetBitmap(pixels,pixels,96,96,PixelFormats.Pbgra32);
        bitmap.Render(view);
        return bitmap;
    }
    List<Idea> filtered=new();
    readonly Dictionary<int,Grid> shown=new();
    void InitLibrary(){
        productChoice.ItemsSource=items.Select(i=>i.Name).Prepend("Canvas only").ToArray();
        productChoice.SelectedIndex=product+1;
        productChoice.SelectionChanged+=(_,_)=>{
            int next=productChoice.SelectedIndex-1;
            if(busy||next==product||next< -1)return;
            var d=Current();
            LoadDesign(next<0?d with {Product=-1,Blank=true,Tag="",Edition=0}:
                d with {Product=next,Blank=false,Millimeters=items[next].Width*25.4,
                    Tag=next==8?"cup":"",Edition=1,Mirror=next<8&&d.Mirror,
                    Finish=next>=8?0:d.Finish});
            ShowMock(false);
        };
        var sheet=new BitmapImage(new Uri(Path.Combine(folder,"Products.png")));
        int side=sheet.PixelWidth/3;
        for(int i=0;i<9;i++)
            backgrounds[i]=new CroppedBitmap(sheet,new Int32Rect(i%3*side+2,i/3*side+2,side-4,side-4));
        sceneChoice.Items.Add("Project default");
        for(int i=0;i<backgrounds.Length;i++){
            var row=new StackPanel{Orientation=Orientation.Horizontal};
            row.Children.Add(new Image{Source=backgrounds[i],Width=44,Height=44});
            row.Children.Add(new TextBlock{Text=items[i].Name,Margin=new Thickness(8,0,0,0),VerticalAlignment=VerticalAlignment.Center});
            sceneChoice.Items.Add(row);
        }
        sceneChoice.SelectedIndex=0;
        sceneChoice.SelectionChanged+=(_,_)=>{
            if(busy)return;
            Refresh();
            ShowMock(cutShape!=null&&(PreviewPhoto>=0||product>=0));
        };
        saveThumbnail.Click+=(_,_)=>Attempt(()=>{
            var dialog=new Microsoft.Win32.SaveFileDialog{Filter="PNG image|*.png",FileName="My design.png"};
            if(dialog.ShowDialog(this)!=true)return;
            var encoder=new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(ThumbnailBitmap()));
            using var stream=dialog.OpenFile();
            encoder.Save(stream);
        });
        void Feature(int p,string theme,string words,string art,string font,string ink,int size,int layout=0,string tag="",double inches=0){
            var item=items[p];
            var design=new Design(item.Recipe,words,art,font,(inches>0?inches:item.Width)*25.4,0,
                layout,size,ink,false,null,150,false,p,Tag:tag,Edition:1);
            ideas.Add(new(theme,design));
        }
        Feature(9,"Paper landscapes","Alpine dawn","sun","Righteous","#234D46",24,1);
        Feature(0,"Garden studio","Wild at heart","clip/333563","Courgette","#853448",86);
        Feature(8,"Gifts from home","Tea for two","leaf","Cookie","#245D54",38,0,"cup",3.75);
        Feature(14,"Reading nook","One more page","feather","Berkshire Swash","#353855",95);
        Feature(6,"Garden studio","Field notes","clip/281294","Righteous","#20594D",94,2);
        Feature(12,"Garden studio","Thank you","clip/225194","Courgette","#894353",42,1);
        Feature(1,"Reading nook","After hours","clip/277645","Berkshire Swash","#243858",78);
        Feature(8,"Winter keepsakes","Warm wishes","snowflake","Courgette","#962D41",53,0,"mitten",2.75);
        Feature(10,"Paper landscapes","Safe harbor","anchor","Righteous","#20495E",25,1);
        Feature(4,"Garden studio","Grow wild","clip/333544","Pacifico","#80402D",80,inches:7);
        Feature(17,"Gather round","Olivia","seedling","Cookie","#345648",28,1);
        Feature(3,"Gather round","Gather","clip/281597","Lobster","#294938",85,inches:6.5);
        Feature(8,"Gifts from home","New keys","heart","Righteous","#923E2B",29,0,"cottage",3);
        Feature(2,"Winter keepsakes","Noel","clip/312880","Berkshire Swash","#853448",56);
        Feature(13,"Little explorers","Base camp","compass","Righteous","#254F45",78);
        Feature(5,"Gifts from home","Bread flour","clip/175472","Righteous","#443127",51,0);
        Feature(18,"Little explorers","Our adventure","camera","Courgette","#224D59",26,1);
        Feature(8,"Little explorers","Ahoy!","sailboat","Berkshire Swash","#234C70",49,0,"whale",4);
        Feature(7,"Winter keepsakes","Winter wishes","clip/287933","Berkshire Swash","#853448",76,inches:8);
        Feature(16,"Gifts from home","A little treat","cookie","Cookie","#823944",65);
        Feature(11,"Paper landscapes","City lights","star","Righteous","#303858",19,1);
        Feature(15,"Winter keepsakes","Peace","dove","Courgette","#335A48",62);
        Feature(19,"Reading nook","Quiet please","clip/320867","Courgette","#544161",92);
        AddPaperSeries();AddVinylSeries();AddSceneLibrary();
        if(File.Exists(favoritesFile))Attempt(()=>favorites=File.ReadAllLines(favoritesFile).ToHashSet());
        productFilter.ItemsSource=new[]{"All projects"}.Concat(items.Select(x=>x.Name));
        themeFilter.ItemsSource=new[]{"All collections"}.Concat(ideas.Select(x=>x.Theme).Distinct().Order());
        productFilter.SelectedIndex=themeFilter.SelectedIndex=0;
        library.Click+=(_,_)=>{editor.Visibility=Visibility.Collapsed;browse.Visibility=Visibility.Visible;resume.Content="Back to my design   →";};
        resume.Click+=(_,_)=>EnterStudio();
        browseOpen.Click+=(_,_)=>open.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        mock.MouseLeftButtonDown+=(_,_)=>ShowMock(false);
        toggleView.Click+=(_,_)=>ShowMock(flat.Visibility==Visibility.Visible);
        find.TextChanged+=(_,_)=>Filter();
        themeFilter.SelectionChanged+=(_,_)=>Filter();
        productFilter.SelectionChanged+=(_,_)=>Filter();
        resetFilters.Click+=(_,_)=>{find.Clear();onlyLiked=false;themeFilter.SelectedIndex=productFilter.SelectedIndex=0;Filter();};
        liked.Click+=(_,_)=>{onlyLiked=!onlyLiked;Filter();};
        scroll.ScrollChanged+=(_,_)=>ProjectRows();scroll.SizeChanged+=(_,_)=>ProjectRows();
        Filter(); InitGuide();kitSheets.SelectionChanged+=(_,_)=>{if(!busy&&Kit)KitPreview();};
    }
    void EnterStudio(){
        browse.Visibility=Visibility.Collapsed;editor.Visibility=Visibility.Visible;
        if(free)board.Focus();else{words.Focus();words.SelectAll();}
    }
    void ShowMock(bool show){
        toggleView.Visibility=product<0&&PreviewPhoto<0?Visibility.Collapsed:Visibility.Visible;
        projects.Visibility=product<0?Visibility.Visible:Visibility.Collapsed;
        toggleView.Content=show?"Edit artwork on canvas":"Show finished project";
        editBar.Visibility=show?Visibility.Collapsed:Visibility.Visible;
        kitSheets.Visibility=show&&Kit&&PreviewPhoto<0?Visibility.Visible:Visibility.Collapsed;
        negative.Visibility=product>=8?Visibility.Collapsed:Visibility.Visible;
        copyArt.Visibility=free?Visibility.Visible:Visibility.Collapsed;
        tip.Visibility=show?Visibility.Visible:Visibility.Collapsed;
        flat.Visibility=show?Visibility.Collapsed:Visibility.Visible;
        mock.Visibility=show?Visibility.Visible:Visibility.Collapsed;
        if(!show)DrawBoard();
    }
    Viewbox Picture(int p,Geometry outline,string ink,string style="",int edition=0,bool photoOnly=false){
        if(p>=9)return DisplayKit(Pattern(p,outline,ink,edition),p);
        var it=items[p];
        var canvas=new Canvas{Width=400,Height=400,Background=new ImageBrush(backgrounds[p])};
        void Center(UIElement element,double width,double height){
            Canvas.SetLeft(element,it.X*4-width/2);Canvas.SetTop(element,it.Y*4-height/2);
            canvas.Children.Add(element);
        }
        double area=it.Area*4;
        if(p==8&&!photoOnly){
            var (cut,lines)=TagArt(style,area,outline);
            var h=cut.Bounds.Height;
            if(h>210){area*=210/h;(cut,lines)=TagArt(style,area,outline);h=cut.Bounds.Height;}
            var tag=new PathShape{Data=cut,Fill=Paint(Plan(style).Paper),Stroke=Paint("#A67B56"),StrokeThickness=.7};
            tag.Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=6,ShadowDepth=3,Opacity=.28};
            Center(tag,area,h);
            Center(new PathShape{Data=lines,Stroke=Paint(ink),StrokeThickness=1.05,StrokeLineJoin=PenLineJoin.Round},area,h);
        }else Center(new PathShape{Data=outline,Stretch=Stretch.Uniform,Width=area,Height=area,Fill=Paint(ink),Opacity=.95},area,area);
        return new Viewbox{Child=canvas};
    }
    void Filter(bool reset=true){
        
        filtered=ideas.Where(i=>(!onlyLiked||favorites.Contains(i.Key))&&
            (productFilter.SelectedIndex==0||i.Design.Product==productFilter.SelectedIndex-1)&&
            (themeFilter.SelectedIndex==0||i.Theme==(string)themeFilter.SelectedItem)&&
            $"{i.Theme} {i.Design.Words} {i.Design.Icon} {i.Design.Tag} {drawings.GetValueOrDefault(i.Design.Icon)?.Search} {items[i.Design.Product].Name} {(i.Design.Product==8?"pen draw cut cardstock":"")}".Contains(find.Text.Trim(),StringComparison.OrdinalIgnoreCase)).ToList();
        liked.Content=onlyLiked?"♥  Favorites":"♡  Favorites";
        total.Text=filtered.Count==0?"No matches. Try clearing filters.":$"{filtered.Count} project{(filtered.Count==1?"":"s")}";
        cards.Children.Clear();shown.Clear();if(reset)scroll.ScrollToTop();ProjectRows();
    }
    void ProjectRows(){
        if(scroll.ViewportWidth<=0||scroll.ViewportHeight<=0)return;
        double cell=scroll.ViewportWidth/4;
        double row=cell+70;
        cards.Width=scroll.ViewportWidth;cards.Height=Math.Ceiling(filtered.Count/4d)*row;
        int begin=Math.Max(0,(int)(scroll.VerticalOffset/row)-1)*4;
        int end=Math.Min(filtered.Count,((int)((scroll.VerticalOffset+scroll.ViewportHeight)/row)+2)*4);
        foreach(var n in shown.Keys.Where(n=>n<begin||n>=end).ToArray()){
            cards.Children.Remove(shown[n]);shown.Remove(n);
        }
        for(int n=begin;n<end;n++){
            var idea=filtered[n];
            if(!shown.TryGetValue(n,out var card)){
            var d=idea.Design;
            var family=fonts.Items.Cast<TypefaceChoice>().First(f=>f.Name==d.Font).Family;
            var shape=Compose(d,Artwork(d.Icon),family,out _)!;
            var stack=new StackPanel();
            var holder=new Grid();
            var picture=Picture(d.Product,shape,d.Color,d.Tag,d.Edition);
            picture.Child.Clip=new RectangleGeometry(new Rect(0,0,400,400),18,18);
            stack.Children.Add(picture);
            stack.Children.Add(new TextBlock{Text=d.Words,FontFamily=new FontFamily("Georgia"),FontSize=19,Margin=new Thickness(12,9,6,0)});
            stack.Children.Add(new TextBlock{Text=items[d.Product].Name+"   ·   "+(d.Product==8?d.Tag+"  ·  Pen + cut":idea.Theme),Foreground=Paint("#516B62"),FontSize=13,Margin=new Thickness(12,3,3,12)});
            var pick=new Button{Content=stack,Padding=new Thickness(0),Background=Brushes.White,ToolTip="Make this "+items[d.Product].Name.ToLowerInvariant()};
            pick.Click+=(_,_)=>{LoadDesign(d);EnterStudio();};
            var heart=new Button{Content=favorites.Contains(idea.Key)?"♥":"♡",Background=Brushes.White,Foreground=Paint("#AF423B"),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,FontSize=20,Padding=new Thickness(8,2,8,3),Margin=new Thickness(10),ToolTip="Save to favorites"};
            heart.Click+=(_,_)=>{
                if(!favorites.Add(idea.Key))favorites.Remove(idea.Key);
                Attempt(()=>{Directory.CreateDirectory(Path.GetDirectoryName(favoritesFile)!);File.WriteAllLines(favoritesFile,favorites);});
                heart.Content=favorites.Contains(idea.Key)?"♥":"♡";if(onlyLiked)Filter(false);
            };
            holder.Children.Add(pick);holder.Children.Add(heart);holder.Margin=new Thickness(6);
            cards.Children.Add(holder);shown[n]=card=holder;
            }
            card.Width=Math.Max(1,cell-12);card.Height=Math.Max(1,row-12);
            Canvas.SetLeft(card,n%4*cell);Canvas.SetTop(card,n/4*row);
        }
    }
    void TestLibrary(){
        foreach(var idea in ideas){
            LoadDesign(idea.Design);
            if(!Inside())throw new Exception(idea.Key+" exceeds surface "+FitRatio());
            if(svg==null||tip.Text!=items[product].Hint)throw new Exception(idea.Key);
            if(product==8)CheckTag();
            if(product==8 && svg.Root!.Elements().Count(x=>x.Name.LocalName=="path")!=2)throw new Exception("Missing tag layer");
        }
        foreach(int p in new[]{0,1,8}){
            LoadDesign(ideas.First(i=>i.Design.Product==p).Design);StartGuide();
            if(steps.Count<9)throw new Exception("Guide "+p);
            width.Text="20";StartGuide();if(saveCut.IsEnabled)throw new Exception("Oversize");
        }
        LoadDesign(ideas.First(i=>i.Design.Product==8).Design);ExitGuide();
        editor.Visibility=Visibility.Collapsed;browse.Visibility=Visibility.Visible;
    }
}


















