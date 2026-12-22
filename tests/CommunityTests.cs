using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Windows.Controls;
using System.Windows;
using System.Windows.Threading;

partial class Studio {
    static Shared LegacySummary(Design d)=>new(d.Words,d.Icon,d.Font,d.Millimeters,d.Layout,d.Size,d.Color,d.Mirror,d.Bend);
    void TestCommunity(){
        var testHost=new Uri("https://sessions.example.invalid");
        var page=CommunityPage(testHost);
        var signInPanel=(StackPanel)((ScrollViewer)page.Children[1]).Content;
        var defaultAction=signInPanel.Children.OfType<Button>().Single(b=>b.IsDefault);
        if(!Equals(defaultAction.Content,"Sign in"))throw new Exception("Enter must submit sign-in");
        var temp=System.IO.Directory.CreateTempSubdirectory("OpenCut-session-");
        try{
            var store=new SessionStore(testHost,temp.FullName);
            var first=new Login(new string('a',43),DateTimeOffset.UtcNow.AddDays(30).ToUnixTimeSeconds());
            if(!store.Save(first)||new SessionStore(testHost,temp.FullName).Restore()!=first)
                throw new Exception("Failed to restore protected session");
            if(new SessionStore(new Uri("https://other.example.invalid"),temp.FullName).Restore()!=null)
                throw new Exception("Wrong session origin");
            var second=first with{token=new string('b',43)};
            if(!store.Save(second)||store.Restore()!=second)throw new Exception("Session renewal");
            if(!store.Forget()||store.Restore()!=null)throw new Exception("Local logout");
            if(store.Save(first with{expires=1}))throw new Exception("Expired session stored");
        }finally{temp.Delete(true);}
        for(int i=0;i<recipes.Length;i++){
            projects.SelectedIndex=i;
            Preset();
            var source=LegacySummary(Current());
            var copy=CommunityDesign(JsonSerializer.Deserialize<Shared>(JsonSerializer.Serialize(source,wire),wire)!);
            LoadDesign(copy);
            if(LegacySummary(Current())!=source||preview.Data==null)throw new Exception("Community copy changed "+recipes[i].title);
        }
        var example=LegacySummary(Current());
        var prefab=ideas.First(i=>i.Design.Product==0).Design with{Words="Edited garden"};
        LoadDesign(prefab);
        var published=CheckedProject(JsonSerializer.Deserialize<Design>(JsonSerializer.Serialize(Current(),wire),wire)!);
        if(published.Words!="Edited garden"||published.Icon!=prefab.Icon||published.Product!=0||
           published.Edition!=prefab.Edition)throw new Exception("Edited prefab publication");
        foreach(var invalid in new[]{example with{Color="Red"},example with{Icon="../outside"},example with{Words=new string('a',81)},example with{Layout=3},example with{Millimeters=double.NaN}}){
            try{CommunityDesign(invalid);throw new Exception("Invalid shared design accepted");}
            catch(FormatException){}
        }
        projects.SelectedIndex=0;Preset();
    }
#if DEBUG
    // Only a disposable, loopback test service receives these generated credentials.
    void TestCommunityService(){
        var host=new Uri("http://127.0.0.1:19284/");
        T Call<T>(string path,object body)=>CommunityRequest<T>(host,path,body).GetAwaiter().GetResult();
        System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher));
        var frame=CommunityPage(host);
        communityHost.Content=frame;
        libraryTabs.SelectedItem=community;
        var status=(TextBlock)frame.Children[0];
        var form=(StackPanel)((ScrollViewer)frame.Children[1]).Content;
        void Click(string label){
            var button=form.Children.OfType<Button>().Single(b=>Equals(b.Content,label));
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            WaitForForm();
        }
        void WaitForForm(){
            var end=DateTime.UtcNow.AddSeconds(10);
            while(!form.IsEnabled && DateTime.UtcNow<end){
                Dispatcher.Invoke(DispatcherPriority.Background,new Action(()=>{}));
                System.Threading.Thread.Sleep(5);
            }
            if(!form.IsEnabled)throw new Exception("Form timed out");
        }
        EnterStudio();
        shareProject.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Click("Create a free account");
        var fields=form.Children.OfType<TextBox>().ToArray();
        var secrets=form.Children.OfType<PasswordBox>().ToArray();
        Click("Create account");
        if(!status.Text.Contains("3–24")||form.Children.OfType<TextBlock>().Count(t=>t.Visibility==Visibility.Visible&&t.FontWeight==FontWeights.SemiBold)<4)
            throw new Exception("Missing inline errors");
        var credentials=new{name="desktop_test",password="Qx7!"+System.Security.Cryptography.RandomNumberGenerator.GetInt32(10000,100000),invite=""};
        fields[0].Text="Desktop_Test";
        fields[1].Text="DESKTOP@example.com";
        secrets[0].Password="short";
        Click("Create account");
        if(!status.Text.Contains("9–128"))throw new Exception("Missing password feedback");
        var rules=form.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>().Single().Children.Cast<TextBlock>().ToArray();
        secrets[0].Password="MyPassword7!";
        if(!rules[5].Text.StartsWith("✗"))throw new Exception("Word check missing");
        secrets[0].Password=credentials.password;
        if(rules.Length!=6||rules.Any(r=>!r.Text.StartsWith("✓")))throw new Exception("Incomplete live checklist");
        secrets[0].Password=credentials.password.Replace("!"," ");
        if(!rules[4].Text.StartsWith("✗"))throw new Exception("Missing live symbol feedback");
        secrets[0].Password=credentials.password;
        Click("Send signup code");
        if(!status.Text.Contains("inbox"))throw new Exception(status.Text);
        Console.WriteLine("Waiting for signup code");
        var code=Console.ReadLine()!.Trim();
        secrets[1].Password=new string('x',43);
        Click("Create account");
        if(!status.Text.Contains("expired"))throw new Exception("Expected rejection. "+status.Text);
        secrets[1].Password=code.Insert(15," ");
        Click("Create account");
        if(session==null||!form.Children.OfType<Button>().Any(b=>Equals(b.Content,"Publish project")))throw new Exception("Sign-in lost share intent. "+status.Text);
        Click("Browse community projects");
        Console.WriteLine("Signup form validation and account creation passed");
        LoadDesign(ideas.First(i=>i.Design.Product==0).Design with{Words="Edited garden",TextPose=new Pose(2)});
        Snapshot(System.IO.Path.Combine(AppContext.BaseDirectory,"empty-community.png"));
        EnterStudio();
        shareProject.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(!community.IsSelected||!form.Children.OfType<Button>().Any(b=>Equals(b.Content,"Publish project")))
            throw new Exception("Editor share action did not open submission form");
        Snapshot(System.IO.Path.Combine(AppContext.BaseDirectory,"submission.png"));
        var design=Portable(Current());
        var publishFields=form.Children.OfType<TextBox>().ToArray();
        publishFields[0].Text="Desktop sample";
        publishFields[1].Text="Paper";
        Click("Publish project");
        if(!status.Text.Contains("accept"))throw new Exception("Missing terms confirmation");
        form.Children.OfType<CheckBox>().Single().IsChecked=true;
        Click("Publish project");
        if(!status.Text.StartsWith("Published."))throw new Exception(status.Text);
        if(Call<Listing[]>("feed",new{before=0}).Length!=1)throw new Exception("Project was not published immediately");
        Snapshot(System.IO.Path.Combine(AppContext.BaseDirectory,"community-gallery.png"));
        if(form.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>().Single().Children.Count!=1)
            throw new Exception("Published card missing from gallery");
        var gallery=form.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>().Single();
        var card=(StackPanel)((Border)gallery.Children[0]).Child;
        var votes=card.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>().Single();
        void Vote(int button,int expected){
            ((Button)votes.Children[button]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            WaitForForm();
            var updated=Call<Listing[]>("feed",new{before=0}).Single();
            if(updated.vote!=expected||updated.upvotes-updated.downvotes!=expected)throw new Exception("Vote mismatch");
        }
        Vote(0,1);Vote(1,-1);Vote(1,0);
        card.Children.OfType<Button>().Single(b=>Equals(b.Content,"Edit or delete")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        WaitForForm();
        var editFields=form.Children.OfType<TextBox>().ToArray();
        if(editFields[1].Text!="Paper")throw new Exception("Published tags missing");
        editFields[0].Text="Updated title";
        editFields[1].Text="Craft, Paper";
        Click("Save changes");
        var row=Call<Listing[]>("feed",new{before=0}).Single();
        if(!row.owned||row.title!="Updated title"||row.tags.Length!=2||form.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>().Single().Children.Count!=1)
            throw new Exception("Updated project missing");
        var downloaded=CheckedProject(Call<Design>("project",new{row.id}));
        if(row.thumbnail?.Length!=49152||JsonSerializer.Serialize(downloaded)!=JsonSerializer.Serialize(design))throw new Exception("Incomplete project");
        LoadDesign(downloaded);
        if(row.author!=credentials.name||Current().Product!=0||Current().Words!="Edited garden"||preview.Data==null)throw new Exception("Project mismatch");
        Call<object>("delete-project",new{row.id});
        if(Call<Listing[]>("feed",new{before=0}).Length!=0)throw new Exception("Deleted project still listed");
        var photo=new Photo(128,128,new byte[128*128*4]);
        var trace=new TraceSource(photo,120,false,false,1,new[]{new TraceStroke(false,4,new[]{new Point(1,2)})});
        var layer=new Piece("Imported","M0,0 L10,0 10,10 Z",0,0,40,0,false,Trace:trace);
        var layered=design with{Product=-1,Edition=0,Blank=true,Icon="",Words="",Pieces=new[]{layer,layer with{X=50,Hidden=true}},BackgroundId=1};
        layered=Portable(layered);
        LoadDesign(layered);
        var receipt=Call<Receipt>("publish-project",new{title="Layered",project=layered,thumbnail=ProjectThumbnail(layered),tags=Array.Empty<string>()});
        var restored=CheckedProject(Call<Design>("project",new{receipt.id}));
        if(JsonSerializer.Serialize(restored)!=JsonSerializer.Serialize(layered))throw new Exception("Layer or trace changed");
        LoadDesign(restored);
        if(parts.Length!=2||cutShape==null)throw new Exception("Missing layered artwork");
        Call<object>("delete-project",new{receipt.id});
        try{Call<Design>("project",new{receipt.id});throw new Exception("Deleted document accessible");}
        catch(HttpRequestException e)when(e.StatusCode==HttpStatusCode.NotFound){}
        var sample=Environment.GetEnvironmentVariable("OPENCUT_TEST_HISTORY");
        var art=sample==null?design with{Icon="clip/236767",Product=19}:
            JsonSerializer.Deserialize<Design[]>(System.IO.File.ReadAllText(sample))![^1];
        LoadDesign(art);
        var artwork=Portable(Current());
        var bounds=cutShape!.Bounds;
        var saved=Call<Receipt>("publish-project",new{title="Catalog art",project=artwork,thumbnail=ProjectThumbnail(artwork),tags=Array.Empty<string>()});
        var reopened=CheckedProject(Call<Design>("project",new{saved.id}));
        if(JsonSerializer.Serialize(artwork)!=JsonSerializer.Serialize(reopened))throw new Exception("Catalog artwork changed");
        if(reopened.Assets?.Art.ContainsKey(reopened.Icon)!=true)throw new Exception("Missing embedded illustration");
        var isolated="unavailable/on/recipient";
        reopened.Assets.Art[isolated]=reopened.Assets.Art[reopened.Icon];
        LoadDesign(reopened with{Icon=isolated});
        if(cutShape==null||Math.Abs(bounds.Width-cutShape.Bounds.Width)>.001||Math.Abs(bounds.Height-cutShape.Bounds.Height)>.001)throw new Exception($"Missing or changed embedded art {bounds} vs {cutShape?.Bounds}");
        Console.WriteLine("Catalog artwork round trip passed");
        Call<object>("logout",new{});
        try{Call<Listing[]>("feed",new{before=0});throw new Exception("Session still active");}
        catch(HttpRequestException e)when(e.StatusCode==HttpStatusCode.Unauthorized){}
        session=null;
        session=Call<Login>("login",credentials).token;
        Call<object>("logout",new{});
        Console.WriteLine("Desktop community integration passed");
    }
#endif
}
