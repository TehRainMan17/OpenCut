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
    record Votes(int upvotes,int downvotes,int vote);
    record Listing(long id,string title,string author,Shared design,int upvotes,int downvotes,int vote,bool owned,string[] tags,byte[]? thumbnail=null){
        public override string ToString()=>$"{title}   ·   @{author}\n{design.Words}   {design.Icon}   ·   {design.Font}   ·   {design.Millimeters:0.#} mm";
    }
    record Login(string token,long expires=0);
    static readonly HttpClient hub=new(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){
        Timeout=TimeSpan.FromSeconds(90),MaxResponseContentBufferSize=32*1024*1024
    };
    static readonly JsonSerializerOptions wire=new(){MaxDepth=20};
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
    record Receipt(long id);
    async Task<T> CommunityRequest<T>(Uri host,string path,object data){
        using var request=new HttpRequestMessage(HttpMethod.Post,new Uri(host,path)){
            Content=new StringContent(JsonSerializer.Serialize(data,wire),System.Text.Encoding.UTF8,"application/json")
        };
        if(path=="feed")request.Headers.Add("X-OpenCut-Projects","1");
        if(session!=null)request.Headers.Authorization=new("Bearer",session);
        using var response=await hub.SendAsync(request).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        return JsonSerializer.Deserialize<T>(await response.Content.ReadAsStringAsync().ConfigureAwait(false),wire)!;
    }
    static string CleanCode(string value)=>Regex.Replace(value,@"[\s\u200B\uFEFF]","");
    Action? requestShare,refreshShare;
    void ShowCommunity(){
        var address=communityAddress;
        if(!Uri.TryCreate(address,UriKind.Absolute,out var host)||host.Scheme!="https"||
           host.UserInfo!=""||host.PathAndQuery!="/"||host.Fragment!=""){
            communityHost.Content=new TextBlock{Text="Set OPENCUT_COMMUNITY_URL to your trusted HTTPS server and restart OpenCut."};
            return;
        }
        communityHost.Content=CommunityPage(host);
    }
    DockPanel CommunityPage(Uri host){
        var store=host.Scheme==Uri.UriSchemeHttps?new SessionStore(host):null;
        session??=store?.Restore()?.token;
        var panel=new StackPanel{Margin=new Thickness(10,0,10,12),MaxWidth=540};
        var frame=new DockPanel();
        bool sharing=false,shareQueued=false;
        TextBlock Note(string text){
            var t=new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,4)};
            panel.Children.Add(t);return t;
        }
        var heading=Note("Community projects");heading.FontFamily=new System.Windows.Media.FontFamily("Georgia");heading.FontSize=28;
        var subtitle=Note(host.Authority);
        var errorInk=Paint("#A12F20");
        Control? focusAfter=null;
        var status=new TextBlock{TextWrapping=TextWrapping.Wrap,FontWeight=FontWeights.SemiBold,Padding=new Thickness(24,10,24,10),Background=Paint("#FFFFFF")};
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status,System.Windows.Automation.AutomationLiveSetting.Assertive);

        var statusStyle=new Style(typeof(TextBlock));
        var emptyStatus=new Trigger{Property=TextBlock.TextProperty,Value=""};
        emptyStatus.Setters.Add(new Setter(UIElement.VisibilityProperty,Visibility.Collapsed)); statusStyle.Triggers.Add(emptyStatus);status.Style=statusStyle;
        DockPanel.SetDock(status,Dock.Bottom);
        frame.Children.Add(status);
        var scroller=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        frame.Children.Add(scroller);
        Task<T> Send<T>(string path,object data)=>CommunityRequest<T>(host,path,data);
        Button ActionButton(string label,Func<Task> run,bool primary=false,Panel? parent=null){
            var button=new Button{Content=label,Margin=new Thickness(0,6,0,0),Padding=new Thickness(8)};
            if(primary){button.Background=Paint("#20594D");button.Foreground=System.Windows.Media.Brushes.White;}
            (parent??panel).Children.Add(button);
            button.Click+=async (_,_)=>await Run(run);
            return button;
        }
        async Task Run(Func<Task> run){
                focusAfter=null;status.Foreground=Foreground;panel.IsEnabled=false;status.Text="Connecting…";
                try{await run();}
                catch(HttpRequestException ex){
                    status.Foreground=errorInk;status.Text=(int?)ex.StatusCode switch{
                        401=>"Sign in again or check your credentials.",403=>"Check your password or request a fresh email code.",503=>"Email is unavailable. Please try again later.",
                        409=>"Username or email already registered.",429=>"Request limit reached. Please wait and try again.",
                        400=>"Check your entries and design limits.",_=>"Could not reach the community server securely."};
                    if((int?)ex.StatusCode==401 && session!=null){session=null;store?.Forget();SignIn();status.Text="Your session ended. Please sign in again.";}
                }
                catch(TaskCanceledException){status.Foreground=errorInk;status.Text="The server timed out. If you just registered, try signing in.";}
                catch(Exception){status.Foreground=errorInk;status.Text="Could not complete this action. Check the server and project format.";}
                finally{
                    if(status.Text=="Connecting…")status.Text="";
                    panel.IsEnabled=true;
                    if(shareQueued){shareQueued=false;requestShare?.Invoke();}
                    if(focusAfter is Control field){
                        field.Focus();
                        field.BringIntoView(new Rect(0,-32,field.ActualWidth,field.ActualHeight+100));
                    }
                }
        }
        void Reset(){refreshShare=null;heading.Visibility=subtitle.Visibility=Visibility.Visible;panel.MaxWidth=540;heading.Text="Community projects";subtitle.Text=host.Authority;while(panel.Children.Count>2)panel.Children.RemoveAt(2);scroller.ScrollToTop();}
        void SignIn(string mode="login",string username=""){
            Reset();
            if(sharing)subtitle.Text="Sign in to submit your current design. Your canvas stays open.";
            bool create=mode=="register",recover=mode=="recover";
            Note(create?"Create a free account":recover?"Reset your password":"Sign in to browse and share").FontSize=19;
            var errors=new System.Collections.Generic.Dictionary<Control,TextBlock>();
            void Field(string label,Control input){
                Note(label);
                panel.Children.Add(input);
                var hint=Note("");
                hint.Foreground=Paint("#A12F20");hint.FontWeight=FontWeights.SemiBold;
                hint.Visibility=Visibility.Collapsed;
                errors.Add(input,hint);
                System.Windows.Automation.AutomationProperties.SetName(input,label);
                void Clear(){
                    hint.Visibility=Visibility.Collapsed;
                    input.ClearValue(Control.BorderBrushProperty);
                    input.ClearValue(Control.BorderThicknessProperty);
                    System.Windows.Automation.AutomationProperties.SetHelpText(input,"");
                    if(errors.Values.All(t=>t.Visibility==Visibility.Collapsed)&&status.Foreground==errorInk){
                        status.Text="";status.Foreground=Foreground;
                    }
                }
                if(input is TextBox box)box.TextChanged+=(_,_)=>Clear();
                if(input is PasswordBox secret)secret.PasswordChanged+=(_,_)=>Clear();
            }
            void Invalid(Control input,string message){
                var hint=errors[input];
                hint.Text=message;hint.Visibility=Visibility.Visible;
                input.BorderBrush=errorInk;input.BorderThickness=new Thickness(2);
                System.Windows.Automation.AutomationProperties.SetHelpText(input,message);
                if(focusAfter==null){
                    focusAfter=input;
                    status.Text=message;
                    status.Foreground=errorInk;
                }
            }
            var name=new TextBox{Text=username,CharacterCasing=CharacterCasing.Lower};
            Field("Username • 3–24 letters, digits or underscores (saved lowercase)",name);
            var email=new TextBox();
            var password=new PasswordBox{Padding=new Thickness(9,7,9,7)};
            var code=new PasswordBox{Padding=new Thickness(9,7,9,7)};
            string? sentTo=null;
            string Address()=>email.Text.Trim().ToLowerInvariant();
            string User()=>name.Text.Trim().ToLowerInvariant();
            void CheckName(){
                if(!Regex.IsMatch(User(),@"\A[a-z0-9_]{3,24}\z"))
                    Invalid(name,"Use 3–24 letters (a–z), numbers or underscores. No spaces or email addresses.");
            }
            void CheckEmail(){
                var address=Address();
                if(address.Length>254||address.Contains("..")||address.StartsWith('.')||address.Contains(".@")||
                   !Regex.IsMatch(address,@"\A[a-z0-9._+\-]{1,64}@[a-z0-9.\-]+\.[a-z]{2,63}\z"))
                    Invalid(email,"Enter a valid email address, such as name@example.com.");
            }
            if(create){
                Field("Private email for verification and account recovery",email);
                ActionButton("Send signup code",async ()=>{
                    CheckEmail();
                    if(focusAfter!=null)return;
                    try{await Send<object>("signup-code",new{email=Address()});}
                    catch(HttpRequestException e)when((int?)e.StatusCode==400){
                        Invalid(email,"Check the spelling of your email address.");return;
                    }
                    sentTo=Address();
                    status.Text="Check your inbox and spam folder. Use the latest code within 15 minutes. Already registered? Sign in instead.";
                });
            }
            if(recover){
                ActionButton("Send a code to my verified email",async ()=>{
                    CheckName();
                    if(focusAfter!=null)return;
                    await Send<object>("recover",new{name=User()});
                    status.Text="If enrolled, check your email. Enter the code and a new password below.";
                });
            }
            Field(recover?"New password":"Password",password);
            if(create||recover){
                panel.Children.Add(PasswordChecklist(password));
                Field(create?"Signup code • paste all 43 characters":"Password reset code",code);
            }
            var remember=new CheckBox{Content="Keep me signed in on this PC for 30 days",IsChecked=true,Margin=new Thickness(0,10,0,6)};
            if(!recover)panel.Children.Add(remember);
            var submit=ActionButton(create?"Create account":recover?"Reset password":"Sign in",async ()=>{
                bool saved=true;
                CheckName();
                var user=User();
                if(create){
                    CheckEmail();
                    if(sentTo!=null&&sentTo!=Address())
                        Invalid(email,"Use the address that received this code or request a code for the new address.");
                }
                if(create||recover){
                    var missing=Array.IndexOf(PasswordChecks(password.Password),false);
                    if(missing>=0)Invalid(password,"Password requirement missing — "+PasswordLabels[missing]+".");
                }else if(password.Password.Length is 0 or >128)Invalid(password,"Enter your existing password.");
                var cleanCode=CleanCode(code.Password);
                if((create||recover)&&!Regex.IsMatch(cleanCode,@"\A[A-Za-z0-9_-]{43}\z"))
                    Invalid(code,"Paste the full 43-character code from your email, without the surrounding text.");
                if(focusAfter!=null)return;
                try{
                    if(recover){
                        await Send<object>("reset",new{name=user,password=password.Password,code=cleanCode});
                        SignIn("login",user);status.Text="Password changed. Sign in with your new password.";return;
                    }
                    var login=create
                        ?await Send<Login>("signup",new{name=user,password=password.Password,email=Address(),code=cleanCode,notify=false})
                        :await Send<Login>("login",new{name=user,password=password.Password,invite=""});
                    session=login.token;
                    if(store!=null)saved=remember.IsChecked==true?store.Save(login):store.Forget();
                }catch(HttpRequestException e)when((int?)e.StatusCode==403&&(create||recover)){
                    Invalid(code,"The code did not match or has expired. Use the newest code for this account within 15 minutes.");return;
                }catch(HttpRequestException e)when((int?)e.StatusCode==409&&create){
                    Invalid(name,"This username or email is already registered. Try a different username or sign in.");return;
                }catch(HttpRequestException e)when((int?)e.StatusCode==401){
                    Invalid(password,"The username and password did not match. Check both or reset your password.");return;
                }catch(HttpRequestException e)when((int?)e.StatusCode==400){
                    status.Foreground=errorInk;
                    status.Text="The server rejected the form. Check your entries and try again.";return;
                }
                password.Clear();code.Clear();
                try{
                    if(sharing)Share();else{
                    await Browse();
                        if(create)status.Text="Account created. "+status.Text;
                    }
                    if(!saved)status.Text="Signed in, but Windows could not update the saved session.";
                }catch(Exception)when(create){
                    status.Foreground=errorInk;
                    status.Text="Account created. Projects could not load. Try Latest projects or sign in again.";
                }
            },true);
            submit.IsDefault=!create&&!recover;
            void Link(string label,string target)=>ActionButton(label,()=>{
                SignIn(target,User());status.Text="";return Task.CompletedTask;
            });
            if(create||recover)Link("Back to sign in","login");
            else{
                Link("Create a free account","register");
                Link("Forgot password?","recover");
            }
        }
        FrameworkElement Preview(Design design,double height){
            var font=fonts.Items.Cast<TypefaceChoice>().FirstOrDefault(f=>f.Name==design.Font);
            var geometry=Compose(design,Artwork(design.Icon),(font??(TypefaceChoice)fonts.Items[0]).Family,out _);
            if(geometry==null)throw new FormatException();
            return new Border{Background=Paint("#F3F6EF"),CornerRadius=new CornerRadius(12),Padding=new Thickness(18),
                Height=height,ToolTip=font==null?"Preview uses a replacement font":design.Font,
                Child=new System.Windows.Shapes.Path{Data=geometry,Fill=Paint(design.Color),Stretch=System.Windows.Media.Stretch.Uniform}};
        }
        void VoteBar(Panel card,Listing row){
            var bar=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Margin=new Thickness(0,3,0,0)};
            card.Children.Add(bar);
            var state=new Votes(row.upvotes,row.downvotes,row.vote);
            Button up=null!,down=null!;
            up=ActionButton("",()=>Cast(1),false,bar);
            down=ActionButton("",()=>Cast(-1),false,bar);
            up.Margin=new Thickness(0,6,3,0);
            down.Margin=new Thickness(3,6,0,0);
            void Draw(Button button,int choice,int count,string label){
                bool selected=state.vote==choice;
                button.Content=(choice==1?"▲  ":"▼  ")+count;
                button.Background=Paint(selected?(choice==1?"#20594D":"#A12F20"):"#EBF1EC");
                button.Foreground=Paint(selected?"#FFFFFF":"#20483F");
                string action=selected?"Remove "+label.ToLowerInvariant():label;
                button.ToolTip=action;
                System.Windows.Automation.AutomationProperties.SetName(button,$"{action}, {count} total");
            }
            void DrawBoth(){
                Draw(up,1,state.upvotes,"Upvote");
                Draw(down,-1,state.downvotes,"Downvote");
            }
            async Task Cast(int direction){
                var vote=state.vote==direction?0:direction;
                try{state=await Send<Votes>("vote",new{row.id,vote});}
                catch(HttpRequestException e)when((int?)e.StatusCode==404){
                    status.Text="This project is unavailable. Refresh the gallery.";return;
                }
                DrawBoth();
                status.Text=(vote==0?"Vote removed.":"Vote saved.")+" Refresh to update the ranking.";
            }
            DrawBoth();
        }
        int view=0;
        Listing[] displayed=Array.Empty<Listing>();
        TextBox TagField(string[] tags){
            Note("Tags (optional) • Separate up to 8 tags with commas");
            var input=new TextBox{Text=string.Join(", ",tags),MaxLength=210};
            panel.Children.Add(input);
            return input;
        }
        bool Metadata(TextBox title,TextBox input,out string[] tags){
            tags=input.Text.Split(',',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            if(string.IsNullOrWhiteSpace(title.Text)){status.Text="Enter a project title first.";return false;}
            if(tags.Length>8||tags.Any(t=>t.Length>24||!Regex.IsMatch(t,@"\A[\p{L}\p{N}][\p{L}\p{M}\p{N} _-]*\z"))){
                status.Text="Use up to 8 tags of 24 characters each. Start with a letter or number. Spaces, hyphens and underscores are allowed.";return false;
            }
            return true;
        }
        Task Manage(Listing row){
            Reset();status.Text="";heading.Text="Edit project";subtitle.Text="Changes are visible to everyone in the community.";
            Note("Project title");
            var title=new TextBox{Text=row.title,MaxLength=60};panel.Children.Add(title);
            var input=TagField(row.tags);
            ActionButton("Save changes",async ()=>{
                if(!Metadata(title,input,out var tags))return;
                await Send<object>("edit-project",new{row.id,title=title.Text.Trim(),tags});
                view=2;await Browse();
            },true);
            ActionButton("Cancel",Browse);
            Note("Deleting removes this listing and its votes. Saved copies are unaffected.");
            ActionButton("Delete project",async ()=>{
                if(MessageBox.Show(this,$"Permanently delete “{row.title}” and its votes?","Delete community project",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes){
                    status.Text="";return;
                }
                await Send<object>("delete-project",new{row.id});
                view=2;await Browse();
            }).Foreground=errorInk;
            return Task.CompletedTask;
        }
        async Task Browse(){
            sharing=false;
            Reset();
            panel.MaxWidth=double.PositiveInfinity;
            heading.Visibility=subtitle.Visibility=Visibility.Collapsed;
            var toolbar=new DockPanel{Margin=new Thickness(0,0,0,14)};
            panel.Children.Add(toolbar);
            var actions=new StackPanel{Orientation=Orientation.Horizontal};
            DockPanel.SetDock(actions,Dock.Right);toolbar.Children.Add(actions);
            void Tool(string label,Func<Task> action,bool primary=false){
                var button=ActionButton(label,action,primary,actions);
                button.Margin=new Thickness(8,0,0,0);button.Padding=new Thickness(14,9,14,9);
            }
            var sorting=new ComboBox{ItemsSource=new[]{"Most upvoted","Newest","My projects"},SelectedIndex=view,Width=170,
                ToolTip="Most upvoted ranks by upvotes minus downvotes, then newest."};
            System.Windows.Automation.AutomationProperties.SetName(sorting,"Sort community projects");
            actions.Children.Add(sorting);
            Tool("Share project",()=>{Share();return Task.CompletedTask;},true);
            Tool("Account",Settings);
            Tool("Sign out",Logout);
            toolbar.Children.Add(new TextBlock{Text="From the community",FontFamily=new System.Windows.Media.FontFamily("Georgia"),FontSize=26,VerticalAlignment=VerticalAlignment.Center});
            var gallery=new System.Windows.Controls.Primitives.UniformGrid{Columns=4};
            var empty=new StackPanel{Margin=new Thickness(0,35,0,35),HorizontalAlignment=HorizontalAlignment.Center};
            empty.Children.Add(new TextBlock{Text="✿",FontSize=44,Foreground=Paint("#C85F44"),HorizontalAlignment=HorizontalAlignment.Center});
            var caption=new TextBlock{Text="Loading projects…",FontFamily=heading.FontFamily,FontSize=24,TextAlignment=TextAlignment.Center};
            empty.Children.Add(caption);
            var hint=new TextBlock{TextAlignment=TextAlignment.Center,Margin=new Thickness(0,8,0,12)};
            empty.Children.Add(hint);
            var start=ActionButton("Go to studio   →",ReturnToEditor,true,empty);
            start.HorizontalAlignment=HorizontalAlignment.Center;start.Visibility=Visibility.Collapsed;
            var placeholder=new Border{Background=Paint("#DFEBE1"),CornerRadius=new CornerRadius(16),Child=empty};
            panel.Children.Add(placeholder);
            panel.Children.Add(gallery);
            var paging=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
            panel.Children.Add(paging);
            long next=0; int nextScore=0;
            Button refresh=null!,older=null!;
            refresh=ActionButton("Refresh",()=>Page(0),false,paging);
            older=ActionButton("More projects   →",()=>Page(next),false,paging);
            older.Margin=new Thickness(10,6,0,0);older.Visibility=Visibility.Collapsed;
            async Task Page(long before){
                Listing[] rows;
                try{rows=await Send<Listing[]>("feed",new{before,sort=view switch{2=>"mine",1=>"newest",_=>"top"},score=before==0?0:nextScore});}
                catch{caption.Text="Couldn’t load projects";hint.Text="Check your connection and choose Refresh.";throw;}
                if(rows.Length==0&&before>0){
                    older.Visibility=Visibility.Collapsed;status.Text="No more projects.";return;
                }
                gallery.Children.Clear();
                displayed=rows;
                placeholder.Visibility=rows.Length==0?Visibility.Visible:Visibility.Collapsed;
                caption.Text=view==2?"You haven’t published any projects yet":"No published projects yet";
                hint.Text="Create a design in the studio, then choose Share project to publish it.";
                start.Visibility=Visibility.Visible;
                int unavailable=0;
                foreach(var row in rows){
                        var card=new StackPanel();
                        Design? design=null;
                        try{
                            if(row.thumbnail!=null)card.Children.Add(ProjectPreview(row.thumbnail,148));
                            else{
                                design=CommunityDesign(row.design);
                                card.Children.Add(Preview(design,148));
                            }
                        }catch(Exception){
                            unavailable++;design=null;
                            card.Children.Add(new TextBlock{Text="Preview unavailable",Height=148,TextAlignment=TextAlignment.Center,Padding=new Thickness(0,60,0,0)});
                        }
                        card.Children.Add(new TextBlock{Text=row.title,FontWeight=FontWeights.SemiBold,FontSize=16,Margin=new Thickness(0,10,0,4),TextTrimming=TextTrimming.CharacterEllipsis});
                        card.Children.Add(new TextBlock{Text=$"@{row.author}   ·   {row.design.Millimeters:0.#} mm",Foreground=Paint("#536E62"),TextTrimming=TextTrimming.CharacterEllipsis});
                        if(row.tags is {Length:>0})card.Children.Add(new TextBlock{Text=string.Join("  ·  ",row.tags),TextWrapping=TextWrapping.Wrap,Foreground=Paint("#20594D"),Margin=new Thickness(0,5,0,0)});
                        VoteBar(card,row);
                        var tile=new Border{Child=card,Padding=new Thickness(12),Margin=new Thickness(5),CornerRadius=new CornerRadius(16),Background=Paint("#FFFFFF"),ToolTip=row.title};
                        if(design!=null||row.thumbnail!=null)ActionButton("Open editable copy",async ()=>{
                            status.Text="";
                            if(MessageBox.Show(this,"Replace the current canvas? Save any changes first.","Open project",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes){
                                status.Text="Opening project…";
                                var copy=design??CheckedProject(await Send<Design>("project",new{row.id}));
                                var previous=Current();
                                try{LoadDesign(copy);}
                                catch{LoadDesign(previous);throw;}
                                status.Text="";EnterStudio();
                            }
                        },false,card);
                        if(row.owned)ActionButton("Edit or delete",()=>Manage(row),false,card);
                        else ActionButton("Report",async ()=>{
                            var reason=Microsoft.VisualBasic.Interaction.InputBox(
                                "Describe the issue, such as copied artwork or spam. Include the original source if available. Avoid personal details. Maximum 500 characters.",
                                "Report project "+row.id).Trim();
                            if(reason.Length==0){status.Text="";return;}
                            if(reason.Length>500){status.Text="Please limit the report to 500 characters.";return;}
                            await Send<object>("report",new{row.id,reason});
                            status.Text="Report received for review.";
                        },false,card);
                        gallery.Children.Add(tile);
                }
                next=rows.LastOrDefault()?.id??0;
                nextScore=rows.Length==0?0:rows[^1].upvotes-rows[^1].downvotes;
                refresh.Content=before==0?"Refresh":"First page";
                older.Visibility=rows.Length==30?Visibility.Visible:Visibility.Collapsed;
                status.Text=unavailable>0?$"Unavailable previews: {unavailable}.":rows.Length==0?"":rows.Length==1?"1 community project":$"{rows.Length} community projects";
                scroller.ScrollToTop();
            }
            gallery.Loaded+=async (_,_)=>{if(panel.IsEnabled&&panel.Children.Contains(gallery))await Run(()=>Page(0));};
            sorting.SelectionChanged+=async (_,_)=>{view=sorting.SelectedIndex;await Run(()=>Page(0));};
            await Page(0);
        }
        void Share(){
            sharing=true;
            Reset();status.Text="";
            refreshShare=Share;
            heading.Text="Share project";
            subtitle.Text="Your design will be visible to community members immediately.";
            var original=Portable(Current());
            if(cutShape==null){
                subtitle.Text="Add visible artwork or lettering before publishing.";
                ActionButton("Back to studio",ReturnToEditor,true);
                return;
            }
            var thumbnail=ProjectThumbnail(original);
            panel.Children.Add(ProjectPreview(thumbnail,155));
            Note("Members can open an editable copy of the entire project, including hidden layers, imported artwork and original trace images.");
            Note("Project title");
            var title=new TextBox{MaxLength=60};panel.Children.Add(title);
            var input=TagField(Array.Empty<string>());
            var termsPath=System.IO.Path.Combine(AppContext.BaseDirectory,"COMMUNITY.txt");
            if(!System.IO.File.Exists(termsPath)){
                Note("Community terms are missing. Reinstall the complete OpenCut release to publish.");
                ActionButton("Back to studio",ReturnToEditor);
                return;
            }
            var terms=new TextBlock{Text=System.IO.File.ReadAllText(termsPath),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(10)};
            panel.Children.Add(new Expander{Header="Read the community terms",Content=terms,Margin=new Thickness(0,10,0,6)});
            var agree=new CheckBox{Content="I agree to the community terms and want to publish this project."};
            panel.Children.Add(agree);
            ActionButton("Publish project",async ()=>{
                if(!Metadata(title,input,out var tags))return;
                if(agree.IsChecked!=true){status.Text="Review and accept the community terms before publishing.";return;}
                status.Text="Publishing…";
                Receipt result;
                try{result=await Send<Receipt>("publish-project",new{title=title.Text,project=original,thumbnail,tags});}
                catch(HttpRequestException e)when((int?)e.StatusCode==404){
                    status.Text="The community server needs the full-project update before it can publish this design.";return;
                }
                catch(HttpRequestException e)when((int?)e.StatusCode==413){
                    status.Text="The upload exceeds the server size limit (24 MB on updated servers).";return;
                }
                catch(HttpRequestException e)when((int?)e.StatusCode==422){
                    status.Text="The embedded artwork is incomplete. Reopen the original project and try again.";return;
                }
                catch(HttpRequestException e)when((int?)e.StatusCode==400){
                    status.Text="The server rejected the project. Check its title, tags and artwork.";return;
                }
                catch(HttpRequestException e)when((int?)e.StatusCode==409){
                    view=2;await Browse();
                    status.Text="Already published. Choose Edit or delete on the existing project.";return;
                }
                catch(HttpRequestException e)when((int?)e.StatusCode==429){
                    status.Text="Submission limit reached. Allow up to 3 per minute and 10 per day.";return;
                }
                view=2;
                await Browse();
                status.Text=displayed.Any(r=>r.owned&&r.id==result.id)
                    ?"Published. Your project is now visible to the community."
                    :"The server accepted your project but it isn’t in My projects yet. Choose Refresh to check again.";
            },true);
            ActionButton("Back to studio",ReturnToEditor);
            ActionButton("Browse community projects",Browse);
        }
        Task ReturnToEditor(){
            sharing=false;
            EnterStudio();
            libraryTabs.SelectedIndex=0;
            communityHost.Content=null;requestShare=refreshShare=null;
            return Task.CompletedTask;
        }
        async Task Logout(){
            var revoked=false;
            try{await Send<object>("logout",new{});revoked=true;}
            catch(HttpRequestException e){revoked=(int?)e.StatusCode==401;}
            catch(TaskCanceledException){}
            session=null;
            var cleared=store?.Forget()??true;
            SignIn();
            status.Text=!cleared?"Could not remove the saved session from this computer.":
                revoked?"Signed out.":"Signed out on this PC. The server could not confirm revocation.";
        }
        Task Settings(){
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
                ActionButton("Verify email",async ()=>{
                    await Send<object>("verify",new{code=verify.Password.Trim(),notify=false});
                    status.Text="Recovery email verified.";
                });
                ActionButton("Back to projects",Browse);
                status.Text="";return Task.CompletedTask;
        }
        requestShare=()=>{
            sharing=true;
            if(!panel.IsEnabled){shareQueued=true;return;}
            status.Text="";
            if(session==null)SignIn();else Share();
        };
        if(session==null)SignIn();
        else frame.Loaded+=Start;
        async void Start(object sender,RoutedEventArgs e){
            frame.Loaded-=Start;
            if(!sharing)await Run(Browse);
        }
        return frame;
    }
}
