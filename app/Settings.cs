using System.Windows.Controls.Primitives;
namespace Whale;
internal sealed partial class Pet {
 Window? menu;
 Window? settings;
 static FontFamily FontUI=new("Microsoft YaHei UI");

 static TextBlock Label(string t,int size=14,string color="#EEF4FA")=>new(){Text=t,FontFamily=FontUI,FontSize=size,Foreground=Brush(color),VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap};
 static Button Btn(string s,Action action,bool on=false){
  var b=new Button{Content=s,FontSize=13,FontFamily=FontUI,Padding=new Thickness(10,6,10,6),Margin=new Thickness(3),
   Background=Brush(on?"#89E9D3":"#293C51"),BorderBrush=Brush(on?"#ABEEDC":"#415970"),Foreground=Brush(on?"#122937":"#E3F0F9"),Cursor=Cursors.Hand};
  b.Click+=(o,e)=>action();return b;
 }
 void Settings(bool testing=false){
  if(settings!=null){settings.Activate();return;}
  var draft=opt.Copy();
  var w=settings=new Window{Title="Whale Chan 设置",Width=438,Height=690,MinWidth=365,MinHeight=330,
   ShowInTaskbar=false,Background=Brush("#152133"),FontFamily=FontUI,WindowStartupLocation=WindowStartupLocation.Manual,Topmost=true};
  w.Width=Math.Min(w.Width,work.Width/dpi-14);w.Height=Math.Min(w.Height,work.Height/dpi-16);
  w.Left=work.X/dpi+(work.Width/dpi-w.Width)/2;w.Top=work.Y/dpi+(work.Height/dpi-w.Height)/2;
  var layout=new DockPanel{Margin=new Thickness(17,12,17,14)};
  var tabs=new UniformGrid{Columns=4,Margin=new Thickness(0,0,0,12)};DockPanel.SetDock(tabs,Dock.Top);layout.Children.Add(tabs);
  var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
  actions.Children.Add(Btn("取消",w.Close));actions.Children.Add(Btn("保存设置",()=>{opt=draft;Refresh();w.Close();},true));
  DockPanel.SetDock(actions,Dock.Bottom);layout.Children.Add(actions);
  var fields=new StackPanel();
  var scroll=new ScrollViewer{Content=fields,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  layout.Children.Add(scroll);
  void Hint(string s){var l=Label(s,12,"#ABC1D3");l.Margin=new Thickness(4,6,5,9);fields.Children.Add(l);}
  void TitleText(string s){var l=Label(s,15,"#9AF1DA");l.FontWeight=FontWeights.SemiBold;l.Margin=new Thickness(4,8,4,7);fields.Children.Add(l);}
  void Row(string name,FrameworkElement input){
    var grid=new Grid{Margin=new Thickness(4,4,7,5),MinHeight=30};
    grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
    grid.Children.Add(Label(name,13));Grid.SetColumn(input,1);grid.Children.Add(input);fields.Children.Add(grid);
  }
  void Check(string n,bool init,Action<bool> save){
    var box=new CheckBox{IsChecked=init,VerticalAlignment=VerticalAlignment.Center,Cursor=Cursors.Hand};
    box.Click+=(s,e)=>save(box.IsChecked==true);Row(n,box);
  }
  void Pick(string n,string[] choices,int start,Action<int> save){
    var c=new ComboBox{ItemsSource=choices,SelectedIndex=Math.Max(start,0),MinWidth=144,VerticalContentAlignment=VerticalAlignment.Center,Padding=new Thickness(7,3,7,3),FontSize=13};
    c.SelectionChanged+=(s,e)=>save(c.SelectedIndex);Row(n,c);
  }
  void Number(string n,int init,int min,int max,Action<int> save){
    var box=new TextBox{Text=init.ToString(),Width=87,FontSize=14,Padding=new Thickness(6,3,6,3),Background=Brush("#203348"),Foreground=Brush("#EFF8FF"),CaretBrush=Brush("#FFFFFF"),BorderBrush=Brush("#486078")};
    box.TextChanged+=(s,e)=>{if(int.TryParse(box.Text,out int i))save(Math.Clamp(i,min,max));};
    box.LostFocus+=(s,e)=>{box.Text=(int.TryParse(box.Text,out int i)?Math.Clamp(i,min,max):init).ToString();};Row(n,box);
  }
  void Adjust(string n,int init,int lo,int hi,Action<int> save){
   var panel=new StackPanel{Orientation=Orientation.Horizontal};
   var scaleLabel=Label(init+"%",12,"#9FEBDA");scaleLabel.Width=42;
   var slider=new Slider{Style=(Style)Application.Current.FindResource("MintSlider"),Width=118,Minimum=lo,Maximum=hi,Value=init,TickFrequency=5,IsSnapToTickEnabled=true,VerticalAlignment=VerticalAlignment.Center};
   slider.ValueChanged+=(s,e)=>{save((int)slider.Value);scaleLabel.Text=(int)slider.Value+"%";};
   panel.Children.Add(scaleLabel);panel.Children.Add(slider);Row(n,panel);
  }
  void Page(int page){
   fields.Children.Clear();tabs.Children.Clear();scroll.ScrollToTop();
   string[] names={"宠物","AI","外观","关于"};
   for(int j=0;j<4;j++){int i=j;tabs.Children.Add(Btn(names[i],()=>Page(i),i==page));}
   if(page==0){
    TitleText("Whale Chan · 大肥鱼");
    Adjust("桌宠大小",draft.Size,55,160,i=>draft.Size=i);
    Adjust("气泡大小",draft.Bubble,65,140,i=>draft.Bubble=i);
    Hint("按住 Ctrl 滚动滚轮也能调整大小。拖动大肥鱼可以换位置。");
    Pick("动画",new[]{"流畅","减少动效"},draft.Motion=="流畅"?0:1,i=>draft.Motion=i==0?"流畅":"减少动效");
    Pick("话量",new[]{"安静","普通","话痨"},Array.IndexOf(new[]{"安静","普通","话痨"},draft.Talk),i=>draft.Talk=new[]{"安静","普通","话痨"}[i]);
    Check("跟着鼠标偏头",draft.Gaze,v=>draft.Gaze=v);
    Check("随任务切换动作",draft.AutoMoves,v=>draft.AutoMoves=v);
    Number("状态卡悬停延迟（毫秒）",draft.Hover,0,10000,i=>draft.Hover=i);
    Pick("护眼提醒",new[]{"关闭","每 20 分钟","每 30 分钟","每 60 分钟"},Array.IndexOf(new[]{0,20,30,60},draft.Rest),i=>draft.Rest=new[]{0,20,30,60}[i]);
    Check("不要说话",draft.Silent,v=>draft.Silent=v);
   }else if(page==1){
    Check("使用 AI 生成吐槽",draft.Ai,v=>draft.Ai=v);
    Check("查询 API 余额",draft.Balance,v=>draft.Balance=v);
    TitleText("DeepSeek Flash · API");
    Hint("仅使用当前用户自行设置的 DEEPSEEK_API_KEY 环境变量。吐槽将消耗余额，默认只提供发言事件。");
    Pick("她能看到什么",new[]{"仅发言事件","再加上简短摘录"},draft.Excerpt?1:0,i=>draft.Excerpt=i==1);
    Number("AI 吐槽最短间隔（秒）",draft.IntervalSeconds,1,86400,i=>draft.IntervalSeconds=i);
    Number("每小时上限",draft.Hour,0,360,i=>draft.Hour=i);
    Number("每日上限",draft.Day,0,3000,i=>draft.Day=i);
    Number("每日 Token 预算（估算）",draft.Tokens,0,2000000,i=>draft.Tokens=i);
    Hint("开启简短摘录后，当前前台会话的新发言会经过简单过滤再发送。处理敏感内容请关闭。启用吐槽会消耗 API 余额。");
    Hint(reason!=""?reason:matched?"已匹配当前会话":"切回 DSH 后重新匹配会话。");
   }else if(page==2){
    TitleText("只在 DSH 里出现");
    Pick("气泡配色",new[]{"深色","浅色"},draft.Theme=="深色"?0:1,i=>draft.Theme=i==0?"深色":"浅色");
    Hint("经典蓝毛女仆。右键可以点播甩尾拍地，或到动作图鉴里选 14 组动作。点按可以随时打断动作。");
    TitleText("北京时间");
    Hint("工作日 09:00–12:00 和 14:00–18:00 显示红色峰价，其余时间显示绿色谷价，周六周日全天谷价。");
    Hint("在 AI 页开启后，悬停时查询 DeepSeek 官方 API 余额，30 秒内复用同一结果。查询失败会标明旧值或暂不可用。");
   }else{
    TitleText("Whale Chan   0.1.1");
    Hint("摸头点上方，戳脸点下方。连戳七次，再摸四下。想看地裂，右键选「甩尾拍地」。");
    Hint("本地运行，不修改 DSH 配置，不保存对话。关闭 AI 吐槽仍可播放全部动作。");
    Hint("特别感谢上善无形、ZipZipPipe、CrossPet 贡献者、PC2005-cloud、hunmer 和大肥鱼社区。仅供个人非商业使用。");
    Hint(Compatibility.Summary);fields.Children.Add(Btn("查看素材许可",()=>Process.Start(new ProcessStartInfo("explorer.exe","/select,\""+Program.Asset("CREDITS.md")+"\""){UseShellExecute=true})));
   }
  }
  Page(0);w.Content=layout;w.Closed+=(s,e)=>{settings=null;nextPoll=0;};
  if(testing)return;
  w.Deactivated+=(s,e)=>Dispatcher.BeginInvoke(new Action(()=>{if(w.IsVisible&&!DshFocus.Own(DshFocus.GetForegroundWindow()))w.Close();}));
  w.Show();w.Activate();
 }
}
