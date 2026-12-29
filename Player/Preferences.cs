using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using Microsoft.Win32;
namespace Silvernight {
internal sealed class Preferences {
    const string Key=@"Software\MoonwatchShimmer179";
    public static readonly string[] Codes={"en","zh","ja","ko"};
    public string Lang="en";
    public int Theme;
    public bool Quiet;
    public static bool Valid(string code){return Array.IndexOf(Codes,code)>=0;}
    public static Preferences Load(){
        var p=new Preferences();
        try{using(var k=Registry.CurrentUser.OpenSubKey(Key)){
            if(k!=null){
                var code=k.GetValue("Language") as string;
                if(Valid(code))p.Lang=code;
                var theme=k.GetValue("Theme");
                if(theme is int&&(int)theme>=0&&(int)theme<=2)p.Theme=(int)theme;
                p.Quiet=Object.Equals(k.GetValue("Muted"),1);
            }
        }}catch(UnauthorizedAccessException){}catch(System.IO.IOException){}catch(System.Security.SecurityException){}
        return p;
    }
    public bool Paper(){
        if(Theme!=0)return Theme==2;
        try{return Object.Equals(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1),1);}
        catch{return false;}
    }
    public static int ShowOptions(){
        var p=Load();
        var w=new Window {Title="月泊星河  ·  微闪",Width=482,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.CanMinimize,
            WindowStartupLocation=WindowStartupLocation.CenterScreen,FontFamily=new FontFamily("Microsoft YaHei UI"),FontSize=14,
            Background=new SolidColorBrush(Color.FromRgb(246,247,253)),Foreground=new SolidColorBrush(Color.FromRgb(36,40,68))};
        var panel=new StackPanel{Margin=new Thickness(32,23,32,29)};
        w.Content=panel;
        panel.Children.Add(new TextBlock{Text="MOONWATCH    /    17.9",FontSize=12,Foreground=Brushes.SlateBlue});
        panel.Children.Add(new TextBlock{Text="月泊星河 · 微闪",FontWeight=FontWeights.SemiBold,FontSize=25,Margin=new Thickness(0,7,0,5)});
        panel.Children.Add(new TextBlock{Text="选择开屏的配音、字幕和画面。",Foreground=Brushes.SlateGray});
        var controls=new ComboBox[2];
        for(int i=0;i<2;i++){
            panel.Children.Add(new TextBlock{Text=i==0?"语言":"主题",Margin=new Thickness(0,18,0,6)});
            var c=new ComboBox{ItemsSource=i==0?new[]{"English  ·  美式英语","中文  ·  普通话","日本語  ·  日语","한국어  ·  韩语"}:new[]{"跟随 Windows","深色","浅色"},
                SelectedIndex=i==0?Array.IndexOf(Codes,p.Lang):p.Theme,Padding=new Thickness(9,6,9,6)};
            System.Windows.Automation.AutomationProperties.SetName(c,i==0?"语言":"主题");
            controls[i]=c;panel.Children.Add(c);
        }
        var quiet=new CheckBox{Content="静音播放",IsChecked=p.Quiet,Margin=new Thickness(0,18,0,18)};
        panel.Children.Add(quiet);
        panel.Children.Add(new TextBlock{Text="试播只播放动画。桌面入口会在检测到反重力时一同启动它。",FontSize=12,Foreground=Brushes.SlateGray,TextWrapping=TextWrapping.Wrap});
        var bar=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,24,0,0)};
        panel.Children.Add(bar);
        foreach(string label in new[]{"取消","保存","保存并试播"}){
            bool play=label=="保存并试播";
            var btn=new Button{Content=label,MinWidth=83,Padding=new Thickness(13,7,13,7),Margin=new Thickness(10,0,0,0),IsCancel=label=="取消",IsDefault=play};
            bar.Children.Add(btn);
            if(label=="取消")continue;
            if(play){btn.Background=Brushes.SlateBlue;btn.Foreground=Brushes.White;btn.BorderBrush=Brushes.SlateBlue;}
            btn.Click+=(s,e)=>{
                try{
                    using(var k=Registry.CurrentUser.CreateSubKey(Key)){
                        k.SetValue("Language",Codes[controls[0].SelectedIndex]);
                        k.SetValue("Theme",controls[1].SelectedIndex);
                        k.SetValue("Muted",quiet.IsChecked==true?1:0);
                    }
                    if(play)Process.Start(new ProcessStartInfo(typeof(Preferences).Assembly.Location,"--preview"){UseShellExecute=false,WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory});
                    w.Close();
                }catch{MessageBox.Show(w,"无法保存或启动，请检查当前账户的本地权限。","月泊星河");}
            };
        }
        w.ShowDialog();return 0;
    }
}
}
