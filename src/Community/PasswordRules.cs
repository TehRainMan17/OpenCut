using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

partial class Studio {
    static readonly Lazy<HashSet<string>> PasswordWords=new(()=>{
        using var data=new GZipStream(File.OpenRead(Path.Combine(AppContext.BaseDirectory,"Assets","password-words.gz")),CompressionMode.Decompress);
        using var reader=new StreamReader(data);
        return new HashSet<string>(reader.ReadToEnd().Split('\n'),StringComparer.Ordinal);
    });
    static bool ContainsWord(string value){
        foreach(Match match in Regex.Matches(value,"[A-Za-z]{4,}")){
            var letters=match.Value.ToLowerInvariant();
            for(int i=0;i<=letters.Length-4;i++)
                for(int len=4;len<=Math.Min(32,letters.Length-i);len++)
                    if(PasswordWords.Value.Contains(letters.Substring(i,len)))return true;
        }
        return false;
    }
    static readonly string[] PasswordLabels={
        "9–128 characters","Uppercase letter (A–Z)","Lowercase letter (a–z)",
        "Number (0–9)","Symbol (such as ! @ #)","No English words (4+ letters)"
    };
    static bool[] PasswordChecks(string value)=>new[]{
        value.Length is >=9 and <=128,
        value.Any(char.IsAsciiLetterUpper),value.Any(char.IsAsciiLetterLower),
        value.Any(char.IsAsciiDigit),value.Any(c=>c is >= '!' and <= '~' && !char.IsAsciiLetterOrDigit(c)),
        value.Length is >0 and <=128 && !ContainsWord(value)
    };
    static UniformGrid PasswordChecklist(PasswordBox box){
        var grid=new UniformGrid{Columns=2,Margin=new Thickness(0,5,0,2)};
        var items=PasswordLabels.Select(label=>new TextBlock{
            FontSize=13,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap,
            Margin=new Thickness(0,2,4,2)
        }).ToArray();
        foreach(var item in items)grid.Children.Add(item);
        var green=Paint("#176346");
        var red=Paint("#A12F20");
        void RefreshRules(){
            var checks=PasswordChecks(box.Password);
            for(int i=0;i<items.Length;i++){
                items[i].Text=(checks[i]?"✓  ":"✗  ")+PasswordLabels[i];
                items[i].Foreground=checks[i]?green:red;
                System.Windows.Automation.AutomationProperties.SetName(items[i],(checks[i]?"Met, ":"Required, ")+PasswordLabels[i]);
            }
        }
        box.PasswordChanged+=(_,_)=>RefreshRules();
        RefreshRules();
        return grid;
    }
}
