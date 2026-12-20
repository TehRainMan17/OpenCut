using System;
using System.Linq;
using System.Net.Http;

using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

partial class Studio {
    record Shared(string Words,string Icon,string Font,double Millimeters,int Layout,double Size,string Color,bool Mirror,double Bend);
    record Listing(long id,string title,string author,Shared design){
        public override string ToString()=>$"{title}   ·   @{author}\n{design.Words}   {design.Icon}   ·   {design.Font}   ·   {design.Millimeters:0.#} mm";
    }
    record Login(string token);
    static readonly HttpClient hub=new(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){
        Timeout=TimeSpan.FromSeconds(15),MaxResponseContentBufferSize=262144
    };
    static readonly JsonSerializerOptions wire=new(){MaxDepth=6};
    const string DefaultCommunity="https://opencut.realtimeray.com";
    static readonly string communityAddress=Environment.GetEnvironmentVariable("OPENCUT_COMMUNITY_URL") is string value && !string.IsNullOrWhiteSpace(value)?value.Trim():DefaultCommunity;
    string? session;
    Design CommunityDesign(Shared d){
        if(d.Words.Length>80||d.Font.Length is 0 or >64||d.Icon.Length>128||
           !Regex.IsMatch(d.Color,@"\A#[a-fA-F0-9]{6}\z")||d.Layout is <0 or >2||
           !double.IsFinite(d.Millimeters+d.Size+d.Bend)||d.Millimeters is <1 or >600||
           d.Size is <15 or >110||d.Bend is <-60 or >60||
           (d.Icon!=""&&!icons.ContainsKey(d.Icon))||
           (string.IsNullOrWhiteSpace(d.Words)&&d.Icon==""))throw new FormatException();
        return new(11,d.Words,d.Icon,d.Font,d.Millimeters,1,d.Layout,d.Size,d.Color,d.Mirror,null,150,false,Bend:d.Bend);
    }
    Shared Shareable(Design d){
        if(d.Image!=null||d.Vector!=null||d.Pieces?.Length>0||d.Blank||d.Product>=0||
           d.Tag!=""||d.Edition!=0||(d.ArtPose??new Pose())!=new Pose()||
           (d.TextPose??new Pose())!=new Pose()||d.Bridges||d.Finish!=0)
            throw new InvalidOperationException();
        var shared=new Shared(d.Words,d.Icon,d.Font,d.Millimeters,d.Layout,d.Size,d.Color,d.Mirror,d.Bend);
        CommunityDesign(shared);
        return shared;
    }
    async Task<T> CommunityRequest<T>(Uri host,string path,object data){
        using var request=new HttpRequestMessage(HttpMethod.Post,new Uri(host,path)){
            Content=new StringContent(JsonSerializer.Serialize(data,wire),System.Text.Encoding.UTF8,"application/json")
        };
        if(session!=null)request.Headers.Authorization=new("Bearer",session);
        using var response=await hub.SendAsync(request).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        return JsonSerializer.Deserialize<T>(await response.Content.ReadAsStringAsync().ConfigureAwait(false),wire)!;
    }
    void ShowCommunity(){
        var address=communityAddress;
        if(!Uri.TryCreate(address,UriKind.Absolute,out var host)||host.Scheme!="https"||
           host.UserInfo!=""||host.PathAndQuery!="/"||host.Fragment!=""){
            MessageBox.Show(this,"Set OPENCUT_COMMUNITY_URL to your trusted server’s HTTPS origin and restart OpenCut.","Community projects");
            return;
        }
        var panel=new StackPanel{Margin=new Thickness(24),Resources=Resources};
        var dialog=new Window{Owner=this,Title="Community projects",Width=620,Height=720,MinWidth=460,MinHeight=480,Background=Background,Foreground=Foreground,FontFamily=FontFamily,FontSize=14,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=new ScrollViewer{Content=panel}};
        TextBlock Note(string text){
            var t=new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,4)};
            panel.Children.Add(t);return t;
        }
        var heading=Note("Community projects");heading.FontFamily=new System.Windows.Media.FontFamily("Georgia");heading.FontSize=28;
        Note(host.Authority);
        var status=Note("");
        dialog.Closing+=(_,e)=>e.Cancel=!panel.IsEnabled && dialog.DialogResult!=true;
        Task<T> Send<T>(string path,object data)=>CommunityRequest<T>(host,path,data);
        void ActionButton(string label,Func<Task> run,bool primary=false){
            var button=new Button{Content=label,Margin=new Thickness(0,6,0,0),Padding=new Thickness(8)};
            if(primary){button.Background=Paint("#20594D");button.Foreground=System.Windows.Media.Brushes.White;}
            panel.Children.Add(button);
            button.Click+=async (_,_)=>await Run(run);
        }
        async Task Run(Func<Task> run){
                panel.IsEnabled=false;status.Text="Connecting…";
                try{await run();}
                catch(HttpRequestException ex){
                    status.Text=(int?)ex.StatusCode switch{
                        401=>"Sign in again or check your credentials.",403=>"Check your password or request a fresh email code.",503=>"Email is unavailable. Please try again later.",
                        409=>"Username or email already registered.",429=>"Request limit reached. Please wait and try again.",
                        400=>"Check your entries and design limits.",_=>"Could not reach the community server securely."};
                    if((int?)ex.StatusCode==401 && session!=null){session=null;SignIn();}
                }
                catch(Exception){status.Text="Could not complete this action. Check the server and project format.";}
                finally{panel.IsEnabled=true;status.BringIntoView();}
        }
        void Reset(){while(panel.Children.Count>3)panel.Children.RemoveAt(3);}
        void SignIn(string mode="login",string username=""){
            Reset();
            bool create=mode=="register",recover=mode=="recover";
            Note(create?"Create an account":recover?"Reset your password":"Sign in to browse and share").FontSize=19;
            Note("Username • 3–24 lowercase letters, digits or underscores");
            var name=new TextBox{MaxLength=24,Text=username};panel.Children.Add(name);
            var email=new TextBox{MaxLength=254};
            var notify=new CheckBox{Content="Email me when a project is approved",Margin=new Thickness(0,12,0,8)};
            if(create){
                Note("Private email for verification and account recovery");
                panel.Children.Add(email);
                ActionButton("Send signup code",async ()=>{
                    if(!email.Text.Contains('@')){status.Text="Enter your email address.";return;}
                    try{await Send<object>("signup-code",new{email=email.Text.Trim()});}
                    catch(HttpRequestException e)when((int?)e.StatusCode==400){
                        status.Text="Check the spelling of your email address.";return;
                    }
                    status.Text="Check your inbox and spam folder. Codes expire in 15 minutes. Already registered? Sign in instead.";
                });
            }
            if(recover){
                ActionButton("Send a code to my verified email",async ()=>{
                    await Send<object>("recover",new{name=name.Text.Trim()});
                    status.Text="If enrolled, check your email. Enter the code and a new password below.";
                });
            }
            Note((recover?"New password":"Password")+" • 15–128 characters");
            var password=new PasswordBox{Padding=new Thickness(9,7,9,7),MaxLength=128};panel.Children.Add(password);
            var code=new PasswordBox{Padding=new Thickness(9,7,9,7),MaxLength=128};
            if(create||recover){
                Note(create?"Paste the signup code from your email":"Password reset code");
                panel.Children.Add(code);
                if(create)panel.Children.Add(notify);
            }
            ActionButton(create?"Create account":recover?"Reset password":"Sign in",async ()=>{
                var user=name.Text.Trim();
                if(!Regex.IsMatch(user,@"\A[a-z0-9_]{3,24}\z")||password.Password.Length<15||
                   ((create||recover)&&string.IsNullOrWhiteSpace(code.Password))){
                    status.Text="Check the username, password length and any required code.";return;
                }
                if(recover){
                    await Send<object>("reset",new{name=user,password=password.Password,code=code.Password.Trim()});
                    SignIn("login",user);status.Text="Password changed. Sign in with your new password.";return;
                }
                var login=create
                    ?await Send<Login>("signup",new{name=user,password=password.Password,email=email.Text.Trim(),code=code.Password.Trim(),notify=notify.IsChecked==true})
                    :await Send<Login>("login",new{name=user,password=password.Password,invite=""});
                session=login.token;
                password.Clear();code.Clear();
                await Browse();
            },true);
            void Link(string label,string target)=>ActionButton(label,()=>{
                SignIn(target,name.Text.Trim());status.Text="";return Task.CompletedTask;
            });
            if(create||recover)Link("Back to sign in","login");
            else{
                Link("Create a free account","register");
                Link("Forgot password?","recover");
            }
        }
        async Task Browse(){
            Reset();
            var list=new ListBox{MinWidth=230,BorderThickness=new Thickness(0)};
            var split=new Grid{Height=225,Background=System.Windows.Media.Brushes.White};
            split.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(3,GridUnitType.Star)});
            split.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(2,GridUnitType.Star)});
            var art=new System.Windows.Shapes.Path{Stretch=System.Windows.Media.Stretch.Uniform,Margin=new Thickness(18)};
            Grid.SetColumn(art,1);split.Children.Add(list);split.Children.Add(art);panel.Children.Add(split);
            Design? selectedDesign=null;
            list.SelectionChanged+=(_,_)=>{
                selectedDesign=null;art.Data=null;
                if(list.SelectedItem is not Listing row)return;
                try{
                    var d=CommunityDesign(row.design);
                    var face=fonts.Items.Cast<TypefaceChoice>().FirstOrDefault(f=>f.Name==d.Font);
                    var geometry=Compose(d,Artwork(d.Icon),(face??(TypefaceChoice)fonts.Items[0]).Family,out _);
                    if(geometry==null)throw new FormatException();
                    art.Fill=Paint(d.Color);art.Data=geometry;selectedDesign=d;
                    status.Text=face==null?"Font unavailable. Preview uses a replacement.":$"{row.title}   ·   @{row.author}";
                }catch(Exception){status.Text="This design cannot be previewed in this version.";}
            };
            async Task Page(long before){
                var rows=await Send<Listing[]>("feed",new{before});
                if(rows.Length==0){
                    if(before==0)list.ItemsSource=rows;
                    status.Text=before==0?"No approved projects yet. Share your first design below.":"No older projects.";
                    return;
                }
                list.ItemsSource=rows;list.SelectedIndex=0;
            }
            ActionButton("Open editable copy",()=>{
                if(selectedDesign==null)status.Text="Select a project with a preview.";
                else if(MessageBox.Show(dialog,"Replace the current canvas? Save any changes first.","Open project",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes){
                    LoadDesign(selectedDesign);dialog.DialogResult=true;EnterStudio();
                }else status.Text="";
                return Task.CompletedTask;
            },true);
            ActionButton("Latest projects",()=>Page(0));
            ActionButton("Older projects",()=>Page((list.ItemsSource as Listing[])?.LastOrDefault()?.id??0));
            Note("Share your current lettering and built-in icon • enter a project title");
            var title=new TextBox{MaxLength=60};panel.Children.Add(title);
            ActionButton("Submit for review",async ()=>{
                if(string.IsNullOrWhiteSpace(title.Text)){status.Text="Enter a project title first.";return;}
                Shared design;
                try{design=Shareable(Current());}
                catch(InvalidOperationException){status.Text="Use a standard lettering or icon project without layers, effects, custom placement or imports.";return;}
                catch(FormatException){status.Text="Use up to 80 characters, a basic icon and a width of 1–600 mm.";return;}
                var d=design;
                status.Text="";
                if(MessageBox.Show(dialog,$"Share “{title.Text}” with members after review?\nText: {d.Words}\nIcon: {d.Icon}\nIncludes font, color, width, layout, bend and mirror settings. Only share work you have rights to.","Submit project",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                try{await Send<object>("publish",new{title=title.Text,design});}
                catch(HttpRequestException e)when((int?)e.StatusCode==409){
                    status.Text="This design is already waiting for review.";return;
                }
                catch(HttpRequestException e)when((int?)e.StatusCode==429){
                    status.Text="Submission limit reached. Allow up to 3 per minute, 10 per day and 5 waiting for review.";return;
                }
                status.Text="Submitted for review.";title.Clear();
            });
            ActionButton("Sign out",async ()=>{
                try{await Send<object>("logout",new{});}
                finally{session=null;SignIn();status.Text="Signed out locally.";}
            });
            ActionButton("Recovery email and notifications",()=>{
                Reset();
                Note("Set or replace recovery email • your server and Resend will process this address.");
                var email=new TextBox{MaxLength=254};panel.Children.Add(email);
                Note("Confirm current password");
                var pass=new PasswordBox{Padding=new Thickness(9,7,9,7),MaxLength=128};panel.Children.Add(pass);
                ActionButton("Send verification code",async ()=>{
                    await Send<object>("email",new{email=email.Text.Trim(),password=pass.Password});
                    pass.Clear();status.Text="Check your email for a code. It expires in 15 minutes.";
                });
                Note("Verification code");
                var verify=new PasswordBox{Padding=new Thickness(9,7,9,7)};panel.Children.Add(verify);
                var notify=new CheckBox{Content="Email me when a project is approved",Margin=new Thickness(0,10,0,10)};
                panel.Children.Add(notify);
                ActionButton("Verify and save preferences",async ()=>{
                    await Send<object>("verify",new{code=verify.Password.Trim(),notify=notify.IsChecked==true});
                    status.Text="Recovery email verified and preferences saved.";
                });
                ActionButton("Back to projects",Browse);
                status.Text="";return Task.CompletedTask;
            });
            await Page(0);
        }
        if(session==null)SignIn();
        else dialog.Loaded+=async (_,_)=>await Run(Browse);
        dialog.ShowDialog();
    }
}
