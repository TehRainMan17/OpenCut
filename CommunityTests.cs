using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Windows.Controls;

partial class Studio {
    void TestCommunity(){
        for(int i=0;i<recipes.Length;i++){
            projects.SelectedIndex=i;
            Preset();
            var source=Shareable(Current());
            var copy=CommunityDesign(JsonSerializer.Deserialize<Shared>(JsonSerializer.Serialize(source,wire),wire)!);
            LoadDesign(copy);
            if(Shareable(Current())!=source||preview.Data==null)throw new Exception("Community copy changed "+recipes[i].title);
        }
        var example=Shareable(Current());
        foreach(var invalid in new[]{example with{Color="Red"},example with{Icon="../outside"},example with{Words=new string('a',81)},example with{Layout=3},example with{Millimeters=double.NaN}}){
            try{CommunityDesign(invalid);throw new Exception("Invalid shared design accepted");}
            catch(FormatException){}
        }
        foreach(var local in new[]{Current() with{Blank=true},Current() with{Image=new Photo(1,1,new byte[4])},Current() with{ArtPose=new Pose(1)},Current() with{Product=1}}){
            try{Shareable(local);throw new Exception("Unsupported design accepted");}
            catch(InvalidOperationException){}
        }
        projects.SelectedIndex=0;Preset();
    }
#if DEBUG
    // Only a disposable, loopback test service receives these generated credentials.
    void TestCommunityService(){
        var host=new Uri("http://127.0.0.1:19284/");
        T Call<T>(string path,object body)=>CommunityRequest<T>(host,path,body).GetAwaiter().GetResult();
        var credentials=new{name="desktop_test",password=Guid.NewGuid().ToString("N"),invite=""};
        const string email="desktop@example.com";
        Call<object>("signup-code",new{email});
        Console.WriteLine("Waiting for signup code");
        var code=Console.ReadLine()!.Trim();
        session=Call<Login>("signup",new{credentials.name,credentials.password,email,code,notify=false}).token;
        projects.SelectedIndex=0;Preset();
        var design=Shareable(Current());
        Call<object>("publish",new{title="Desktop sample",design});
        if(Call<Listing[]>("feed",new{before=0}).Length!=0)throw new Exception("Review queue bypassed");
        Console.WriteLine("Ready for review");
        if(Console.ReadLine()!="approved")throw new Exception("Missing approval");
        var row=Call<Listing[]>("feed",new{before=0}).Single();
        LoadDesign(CommunityDesign(row.design));
        if(row.author!=credentials.name||Shareable(Current())!=design||preview.Data==null)throw new Exception("Project mismatch");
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
