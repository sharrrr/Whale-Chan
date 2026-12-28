using System.Windows.Controls.Primitives;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Automation;
using System.Runtime.InteropServices;
namespace Whale;
internal sealed partial class Pet {
 bool testingMenu;
 const string Mint="#89E9D3", White="#F0F5FC", Muted="#A1B4C7";
 static readonly FontFamily Symbols=new("Segoe MDL2 Assets");
 static TextBlock Symbol(string glyph,string color,int sz=15){
  var t=Label(glyph,sz,color);t.FontFamily=Symbols;t.TextAlignment=TextAlignment.Center;return t;
 }
 static Style Resource(string name)=>(Style)Application.Current.FindResource(name);
 static Button Flat(string caption, Action action){
   var b=new Button{Style=Resource("FlyButton"),Height=34,HorizontalContentAlignment=HorizontalAlignment.Stretch};
   AutomationProperties.SetName(b,caption);
   b.Click+=(s,e)=>action();return b;
 }
 static TextBlock Caption(string text,string color=White)=>Label(text,13,color);
 static Border Divider()=>new(){Height=1,Background=Brush("#364859"),Margin=new Thickness(9,5,9,5)};
 void CloseMenu(){
   var old=menu;if(old==null)return;menu=null;old.Close();
 }
 void Special(string key,string text){
  StopClip();CloseHud();HideBubble();pose=key;poseUntil=Now+3600;quietUntil=poseUntil;SetImage(pose);if(text!="")Say(text);
 }
 void Menu(){
   if(settings!=null){settings.Activate();return;}
   if(menu!=null){CloseMenu();return;}
   CloseHud();HideBubble();hoverAt=0;
   var m=menu=new Window{
     Title="大肥鱼快捷菜单",WindowStyle=WindowStyle.None,Background=Brushes.Transparent,
     AllowsTransparency=true,ShowInTaskbar=false,ShowActivated=true,ResizeMode=ResizeMode.NoResize,
     WindowStartupLocation=WindowStartupLocation.Manual,Width=258,Height=538,UseLayoutRounding=true,
     FontFamily=FontUI,Topmost=true,SnapsToDevicePixels=true
   };
   m.Content=MenuPanel();
   void ClampPanel(){
     if(!m.IsVisible)return;
     var mih=new WindowInteropHelper(m).Handle;
     var petBox=DshFocus.Bounds(handle);
     if(petBox.IsEmpty){CloseMenu();return;}
     petBox.Offset(bodyShift.X*dpi,0);
     double margin=4*dpi;
     int width=(int)Math.Min(258*dpi,work.Width-margin*2);
     int height=(int)Math.Min(538*dpi,work.Height-margin*2);
     var left=petBox.Left+(petBox.Width-size*dpi)/2-width+5*dpi;
     var right=petBox.Right-(petBox.Width-size*dpi)/2-5*dpi;
     double x=petBox.Left+petBox.Width/2>work.X+work.Width/2?left:right;
     x=Math.Clamp(x,work.X+margin,work.Right-margin-width);
     double y=Math.Clamp(petBox.Bottom-height+5*dpi,work.Y+margin,work.Bottom-margin-height);
     DshFocus.SetWindowPos(mih,0,(int)x,(int)y,width,height,0x14);
   }
   m.Deactivated+=(s,e)=>{if(menu==m)CloseMenu();};
   m.Closed+=(s,e)=>{if(menu==m)menu=null;};
   m.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){e.Handled=true;CloseMenu();}};
   m.PreviewMouseDown+=(s,e)=>{
     if(e.ChangedButton!=MouseButton.Left||InteractiveHit(e.OriginalSource as DependencyObject))return;
     e.Handled=true;CloseMenu();
   };
   m.Left=work.Left/dpi+10;m.Top=work.Top/dpi+10;
   m.Loaded+=(s,e)=>ClampPanel();m.Show();ClampPanel();if(m.IsVisible)m.Activate();
 }
 static bool InteractiveHit(DependencyObject? v){
   for(;v is Visual;v=VisualTreeHelper.GetParent(v))
     if(v is ButtonBase or Slider or Thumb or ScrollBar)return true;
   return false;
 }
 static bool ClickAway(Rect rect,Point at,bool down,bool captured)=>down&&!captured&&!rect.Contains(at);
 // An unactivated tool window may never get Deactivated. Check only the left
 // mouse button while the flyout is open; do not intercept the target's click.
 [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
 void CheckFlyout(){
   if(menu==null||!menu.IsVisible)return;
   var rect=DshFocus.Bounds(new WindowInteropHelper(menu).Handle);
   if(DshFocus.GetCursorPos(out var pt)&&ClickAway(rect,new Point(pt.x,pt.y),(GetAsyncKeyState(1)&0x8000)!=0,Mouse.Captured!=null))CloseMenu();
 }
 Border MenuPanel(bool clips=false){
   var stack=new StackPanel{Margin=new Thickness(6,7,6,7)};
   var scroller=new ScrollViewer{Content=stack,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
   var pane=new Border{
      CornerRadius=new CornerRadius(15),Background=Brush("#192638"),BorderThickness=new Thickness(1),
      BorderBrush=Brush("#40586D"),Child=scroller,Margin=new Thickness(7),ClipToBounds=true,
      Effect=new DropShadowEffect{Color=Colors.Black,Opacity=.32,BlurRadius=9,ShadowDepth=2}
   };
   void Row(string glyph,string tint,string title,Action action,string tag="",bool stay=false){
    var b=Flat(title,()=>{if(!stay)CloseMenu();action();});
    var line=new DockPanel{LastChildFill=true};
    var icon=Symbol(glyph,tint,15);icon.Width=18;icon.Margin=new Thickness(0,0,10,0);line.Children.Add(icon);
    if(tag.Length>0){
      var right=tag=="check"?Symbol("\uE73E",Mint,15):tag=="more"?Symbol("\uE76C",Muted,11):Caption(tag,Muted);
      DockPanel.SetDock(right,Dock.Right);line.Children.Add(right);
    }
    line.Children.Add(Caption(title));b.Content=line;stack.Children.Add(b);
   }
   void Adjust(string title,int lo,int hi,int initial,int standard,Action<int> apply){
    var labels=new DockPanel{Margin=new Thickness(11,1,3,0)};
    var bar=new Slider{Minimum=lo,Maximum=hi,SmallChange=5,LargeChange=10,TickFrequency=5,
      IsSnapToTickEnabled=true,Value=initial,Style=Resource("MintSlider"),Margin=new Thickness(12,0,12,2)};
    AutomationProperties.SetName(bar,title);
    var reset=Flat(title+"恢复默认",()=>bar.Value=standard);
    reset.Height=22;reset.Padding=new Thickness(6,0,6,0);reset.Content=Label("默认",12,Muted);
    DockPanel.SetDock(reset,Dock.Right);labels.Children.Add(reset);
    var number=Caption(initial+"%",Mint);number.FontWeight=FontWeights.SemiBold;number.Margin=new Thickness(0,0,7,0);
    DockPanel.SetDock(number,Dock.Right);labels.Children.Add(number);
    labels.Children.Add(Caption(title));stack.Children.Add(labels);stack.Children.Add(bar);
    bar.ValueChanged+=(s,e)=>{
      var v=(int)Math.Round(e.NewValue);number.Text=v+"%";apply(v);
      ArrangePet();Say(title=="气泡大小"?"字这么大，盾都挡不住啦。":"这个大小怎么样？",1400,true);
      if(!bar.IsMouseCaptureWithin&&!testingMenu)opt.Save();
    };
    bar.LostMouseCapture+=(s,e)=>{if(!testingMenu)opt.Save();};
   }
   if(clips){
    Row("\uE72B",Mint,"返回快捷菜单",()=>{if(menu!=null)menu.Content=MenuPanel();},"",true);
    stack.Children.Add(Divider());
    var grid=new UniformGrid{Columns=2};
    foreach(var item in moves){
      var move=item;
      var btn=Btn(move.title,()=>{CloseMenu();Play(move.id);},move.id=="tail");
      btn.Height=41;btn.Padding=new Thickness(1);grid.Children.Add(btn);
    }
    stack.Children.Add(grid);
    Row("\uE7C1","#FFD48A","发动智障危机！",()=>Special("angry",""));
    Row("\uE8BB",Muted,"停止动作",()=>{StopClip();HideBubble();poseUntil=0;});
    return pane;
   }
   Row("\uE8BD","#D3C3FF","说点什么",()=>Say(quips[Random.Shared.Next(quips.Length)],3500,true));
   Row("\uEB51","#FFB4CF","摸摸头",()=>Touch(true));
   Row("\uE9D2","#FFD48A","余额和峰谷价",()=>OpenHud(true));
   stack.Children.Add(Divider());
   Adjust("桌宠大小",55,160,opt.Size,95,v=>opt.Size=v);
   Adjust("气泡大小",65,140,opt.Bubble,100,v=>opt.Bubble=v);
   stack.Children.Add(Divider());
   Row("\uE790","#CDB8FF","动作图鉴",()=>{if(menu!=null)menu.Content=MenuPanel(true);},"more",true);
   Row("\uE735","#8DE1FA","甩尾拍地",()=>{Play("tail");});
   Row("\uE7C1","#B6C5FF","闹鱼灾",FishFlood);
   Row("\uE74F","#FFB48F","不要说话",()=>{opt.Silent=!opt.Silent;Refresh();},opt.Silent?"check":"");
   Row("\uE735",Mint,"AI 吐槽 · API",()=>{opt.Ai=!opt.Ai;Refresh();Say(opt.Ai?"Flash 已开启，会消耗 API 余额。":"Deep～本地台词管够。",3400,true);},opt.Ai?"check":"");
   Row("\uE744","#A5D6FF","回到右下角",()=>{settleAt=0;opt.Dock=0;opt.X=1;opt.Y=-1;Refresh();});
   stack.Children.Add(Divider());
   Row("\uE713",Muted,"设置…",()=>Dispatcher.BeginInvoke(new Action(()=>Settings())));
   Row("\uE7E8",Muted,"退出大肥鱼",()=>Application.Current.Shutdown());
   return pane;
 }
}
