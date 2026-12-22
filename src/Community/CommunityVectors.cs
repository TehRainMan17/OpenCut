using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

partial class Studio {
    const string PublicArt="Community vectors";
    record PublicVector(long id,string title,string author,string[] tags,string path);
    static bool CommunityVector(string key)=>key.StartsWith("community/",StringComparison.Ordinal);
    static Uri VectorHost(){
        if(!Uri.TryCreate(communityAddress,UriKind.Absolute,out var host)||host.Scheme!="https"||
           host.UserInfo!=""||host.PathAndQuery!="/"||host.Fragment!="")
            throw new InvalidOperationException("Configure a trusted HTTPS community server.");
        return host;
    }
    bool AddPublicVector(PublicVector row){
        string key="community/"+row.id;
        if(drawings.ContainsKey(key))return false;
        var geometry=Geometry.Parse(row.path);
        var b=geometry.Bounds;
        if(!(b.Width>0&&b.Height>0&&double.IsFinite(b.X+b.Y+b.Width+b.Height)))return false;
        geometry.Freeze();
        var words=Words(row.title+" "+string.Join(" ",row.tags));
        drawings[key]=new(key,row.title,"@"+row.author,"",PublicArt,new[]{PublicArt}.Concat(row.tags).ToArray(),
            words+Synonyms(words),-1,0,0,row.path.Length/100);
        artCache[key]=geometry;
        return true;
    }
    void StartVectorFeed(){
        long after=0;
        bool busy=false;
        var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(20)};
        async void RefreshVectors(object? sender,EventArgs args){
            if(busy||!galleryScroll.IsVisible)return;
            busy=true;
            try{
                await System.Windows.Threading.Dispatcher.Yield(DispatcherPriority.Background);
                var rows=await CommunityRequest<PublicVector[]>(VectorHost(),"vectors",new{after});
                bool changed=false;
                foreach(var row in rows){
                    if(row.id<=after)continue;
                    after=row.id;
                    try{changed|=AddPublicVector(row);}
                    catch(Exception ex) when(ex is FormatException or ArgumentException or InvalidOperationException or OverflowException){continue;}
                }
                if(changed)Gallery(true);
                timer.Interval=TimeSpan.FromSeconds(rows.Length==8?1:20);
                count.ToolTip=null;
            }catch(Exception){
                timer.Interval=TimeSpan.FromSeconds(60);
                count.ToolTip="Community artwork unavailable. Retrying automatically.";
            }finally{busy=false;}
        }
        timer.Tick+=RefreshVectors;
        galleryScroll.IsVisibleChanged+=(_,_)=>RefreshVectors(null,EventArgs.Empty);
        Closed+=(_,_)=>timer.Stop();
        timer.Start();
        RefreshVectors(null,EventArgs.Empty);
    }
    internal bool VectorDestination(Window owner,string initial,string path,bool publishOnly=false){
        var panel=new StackPanel{Margin=new Thickness(20)};
        var dialog=new Window{Owner=owner,Title="Add vector",Width=430,SizeToContent=SizeToContent.Height,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=panel,Resources=Resources};
        var destination=new ComboBox{ItemsSource=new[]{"This project only","This project and My artwork","This project and the community"},
            SelectedIndex=publishOnly?2:0,IsEnabled=!publishOnly};
        panel.Children.Add(destination);
        panel.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(path),Height=105,Stretch=Stretch.Uniform,Fill=Paint("#20594D"),Margin=new Thickness(10)});
        if(!publishOnly&&free)panel.Children.Add(new TextBlock{Text="The project keeps its layers. Library copies use one color.",TextWrapping=TextWrapping.Wrap});
        var details=new StackPanel();
        panel.Children.Add(details);
        details.Children.Add(new TextBlock{Text="Vector name"});
        var title=new TextBox{Text=initial,MaxLength=60};
        details.Children.Add(title);
        var sharing=new StackPanel();
        details.Children.Add(sharing);
        sharing.Children.Add(new TextBlock{Text="Tags (1–8, separated by commas)"});
        var tags=new TextBox{MaxLength=210};
        sharing.Children.Add(tags);
        var terms=Path.Combine(AppContext.BaseDirectory,"COMMUNITY.txt");
        var agreement=new CheckBox{Content="I agree to publish under the community terms."};
        sharing.Children.Add(new Expander{Header="Read community terms",Content=new ScrollViewer{Height=120,
            Content=new TextBlock{Text=File.Exists(terms)?File.ReadAllText(terms):"Terms unavailable",TextWrapping=TextWrapping.Wrap}}});
        sharing.Children.Add(agreement);
        var status=new TextBlock{TextWrapping=TextWrapping.Wrap,Foreground=Paint("#A12F20"),Margin=new Thickness(0,8,0,8)};
        panel.Children.Add(status);
        var submit=new Button();
        panel.Children.Add(submit);
        void Update(){
            status.Text="";
            details.Visibility=destination.SelectedIndex==0?Visibility.Collapsed:Visibility.Visible;
            sharing.Visibility=destination.SelectedIndex==2?Visibility.Visible:Visibility.Collapsed;
            submit.Content=destination.SelectedIndex==2?"Publish vector":"Add vector";
        }
        destination.SelectionChanged+=(_,_)=>Update();
        Update();
        bool sending=false;
        dialog.Closing+=(_,e)=>e.Cancel=sending;
        submit.Click+=async (_,_)=>{
            var name=title.Text.Trim();
            try{
                if(destination.SelectedIndex==1){
                    StoreVector(name,path);
                    search.Clear();detailFilter.SelectedIndex=0;category.SelectedItem=Mine;Gallery();
                }
                if(destination.SelectedIndex==2){
                    var labels=tags.Text.Split(',',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
                    if(name.Length is 0 or >60||labels.Length is 0 or >8||labels.Any(t=>t.Length>24))
                        throw new Exception("Enter a name up to 60 characters and 1–8 tags up to 24 characters each.");
                    if(!File.Exists(terms)||agreement.IsChecked!=true)throw new Exception("Review and accept the community terms first.");
                    if(path.Length>500000)throw new Exception("Simplify this vector before publishing.");
                    var host=VectorHost();
                    session??=new SessionStore(host).Restore()?.token;
                    if(session==null)throw new Exception("Sign in under Community projects before publishing.");
                    sending=true;panel.IsEnabled=false;status.Text="Publishing…";
                    var row=await CommunityRequest<PublicVector>(host,"publish-vector",new{title=name,tags=labels,path});
                    AddPublicVector(row);
                    search.Clear();detailFilter.SelectedIndex=0;category.SelectedItem=PublicArt;Gallery();
                }
                sending=false;
                dialog.DialogResult=true;
            }catch(HttpRequestException ex){
                status.Text=(int?)ex.StatusCode switch{
                    401=>"Sign in again under Community projects.",
                    400=>"Check the vector and tags. Start tags with a letter or number and use letters, numbers, spaces, underscores or hyphens.",
                    429=>"Please wait before publishing again.",
                    _=>"Could not publish. Check your connection and server version."};
            }catch(Exception ex){status.Text=ex.Message;}
            finally{sending=false;panel.IsEnabled=true;}
        };
        return dialog.ShowDialog()==true;
    }
}
