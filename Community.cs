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
        async Task<T> Send<T>(string path,object data){
            using var request=new HttpRequestMessage(HttpMethod.Post,new Uri(host,path)){
                Content=new StringContent(JsonSerializer.Serialize(data,wire),System.Text.Encoding.UTF8,"application/json")
            };
            if(session!=null)request.Headers.Authorization=new("Bearer",session);
            using var response=await hub.SendAsync(request);
            response.EnsureSuccessStatusCode();
            return JsonSerializer.Deserialize<T>(await response.Content.ReadAsStringAsync(),wire)!;
        }
        void ActionButton(string label,Func<Task> run){
            var button=new Button{Content=label,Margin=new Thickness(0,6,0,0),Padding=new Thickness(8)};
            panel.Children.Add(button);
            button.Click+=async (_,_)=>await Run(run);
        }
        async Task Run(Func<Task> run){
                panel.IsEnabled=false;status.Text="Connecting…";
                try{await run();}
                catch(HttpRequestException ex){
                    status.Text=(int?)ex.StatusCode switch{
                        401=>"Sign in again or check your credentials.",403=>"Check password, invitation or code.",503=>"Email is disabled on this server.",
                        409=>"Username taken.",429=>"Busy or quota reached. Try again later.",
                        400=>"Check your entries and design limits.",_=>"Could not reach the community server securely."};
                    if((int?)ex.StatusCode==401 && session!=null){session=null;SignIn();}
                }
                catch(Exception){status.Text="Could not complete this action. Check the server and project format.";}
                finally{panel.IsEnabled=true;status.BringIntoView();}
        }
        void Reset(){while(panel.Children.Count>3)panel.Children.RemoveAt(3);}
        void SignIn(){
            Reset();
            Note("Username • 3–24 lowercase letters, digits or underscores");
            var name=new TextBox{MaxLength=24};panel.Children.Add(name);
            Note("Password • 15–128 characters. Use a unique password.");
            var password=new PasswordBox{Padding=new Thickness(9,7,9,7),MaxLength=128};panel.Children.Add(password);
            Note("Invitation code • only needed to create an account");
            var code=new PasswordBox{Padding=new Thickness(9,7,9,7)};panel.Children.Add(code);
            async Task Authenticate(bool create){
                session=(await Send<Login>(create?"register":"login",new{name=name.Text.Trim(),password=password.Password,invite=create?code.Password:""})).token;
                password.Clear();code.Clear();
                await Browse();
            }
            ActionButton("Sign in",()=>Authenticate(false));
            ActionButton("Create account",()=>Authenticate(true));
            ActionButton("Forgot password? Send a code to my verified email",async ()=>{
                await Send<object>("recover",new{name=name.Text.Trim()});
                status.Text="If enrolled, check your email. Enter a new password above and paste your code below.";
            });
            Note("Password reset code");
            var reset=new PasswordBox{Padding=new Thickness(9,7,9,7)};panel.Children.Add(reset);
            ActionButton("Reset password",async ()=>{
                await Send<object>("reset",new{name=name.Text.Trim(),password=password.Password,code=reset.Password.Trim()});
                SignIn();status.Text="Password changed. Sign in with your new password.";
            });
        }
        async Task Browse(){
            Reset();
            var list=new ListBox{Height=200};panel.Children.Add(list);
            async Task Page(long before){
                var rows=await Send<Listing[]>("feed",new{before});
                if(rows.Length>0||before==0)list.ItemsSource=rows;
                status.Text=rows.Length==0?"No more approved projects.":"Select a project to open an editable copy.";
            }
            ActionButton("Latest projects",()=>Page(0));
            ActionButton("Older projects",()=>Page((list.ItemsSource as Listing[])?.LastOrDefault()?.id??0));
            ActionButton("Open selected project",()=>{
                status.Text="Select a project.";
                if(list.SelectedItem is Listing row){
                    var d=row.design;
                    if(d.Words.Length>80||d.Font.Length>64||d.Icon.Length>128||!Regex.IsMatch(d.Color,@"\A#[a-fA-F0-9]{6}\z")||
                       d.Millimeters is <1 or >600||d.Size is <15 or >110||d.Bend is <-60 or >60||
                       (d.Icon!=""&&!icons.ContainsKey(d.Icon)))throw new FormatException();
                    if(MessageBox.Show(dialog,"Replace the current canvas? Save any changes first.","Open project",MessageBoxButton.YesNo)==MessageBoxResult.Yes){
                        LoadDesign(new(11,d.Words,d.Icon,d.Font,d.Millimeters,1,d.Layout,d.Size,d.Color,d.Mirror,null,150,false,Bend:d.Bend));
                        dialog.DialogResult=true;EnterStudio();
                    }
                }
                return Task.CompletedTask;
            });
            Note("Share your current lettering and built-in icon • enter a project title");
            var title=new TextBox{MaxLength=60};panel.Children.Add(title);
            ActionButton("Submit for review",async ()=>{
                var d=Current();
                if(d.Image!=null||d.Vector!=null||d.Pieces?.Length>0||d.Blank||d.Product>=0||d.Tag!=""||artPose!=new Pose()||textPose!=new Pose()||d.Bridges){
                    status.Text="Use a standard lettering or icon project without extra layers, custom placement, templates or imports.";return;
                }
                var design=new Shared(d.Words,d.Icon,d.Font,d.Millimeters,d.Layout,d.Size,d.Color,d.Mirror,d.Bend);
                status.Text="";
                if(MessageBox.Show(dialog,$"Share “{title.Text}” with members after review?\nText: {d.Words}\nIcon: {d.Icon}\nIncludes font, color, width, layout, bend and mirror settings. Only share work you have rights to.","Submit project",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                await Send<object>("publish",new{title=title.Text,design});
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
