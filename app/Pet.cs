using System.Collections.Generic;
using System.Windows.Shapes;
using Path=System.IO.Path;
namespace Whale;
internal sealed partial class Pet : Window {
 Options opt=Options.Load();
 readonly Bridge link=new();
 readonly bool offline;
 readonly DispatcherTimer timer=new();
 readonly Image sprite=new(){Stretch=Stretch.Uniform,RenderTransformOrigin=new Point(.5,.99),VerticalAlignment=VerticalAlignment.Bottom};
 readonly Grid body=new(){Background=Brushes.Transparent,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom};
 readonly Canvas sparkles=new(){IsHitTestVisible=false,ClipToBounds=false};
 readonly Border cloud=new(){CornerRadius=new CornerRadius(14),BorderThickness=new Thickness(1.6),Padding=new Thickness(12,7,12,7),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Top,Visibility=Visibility.Hidden};
 readonly TextBlock speech=new(){TextWrapping=TextWrapping.Wrap,TextAlignment=TextAlignment.Center,FontFamily=new FontFamily("Microsoft YaHei UI")};
 readonly ScaleTransform scale=new();
 readonly RotateTransform turn=new();
 readonly TranslateTransform slide=new();
 static readonly string[] idle={"idle","idle-2","idle-3","drink","stretch","yawn","idle","idle-2","sleeping"};
 static readonly string[] pokes={"idle","surprised","asking","eat","puffed","feast","angry","basin","basin","coaxed","basin"};
 static readonly string[] lines={"","Deep？","Deep Deep？","你要干嘛……","饭是我的。","我今天还没吃多少。","","铛！本鱼已进入低功耗模式。","……","走了吗？","DEEP！！"};
 static long Now=>Stopwatch.GetElapsedTime(0).Ticks/TimeSpan.TicksPerMillisecond;
 nint handle,attached; int hostPid;
 long nextPoll,nextHost,quietUntil,bubbleUntil,poseUntil,lastPoke,lastPat,hoverAt,nextBlink,blinkEnd,nextIdle,restAt,hostMissing,lastWork;
 bool greeted,matched,drag,pressed,head,previousWorking;
 string pose="idle",task="",current="",thread="",reason="",outfit="",idleKey="idle";
 int count,patCount;
 Rect work;
 double dpi=1,size,baseWidth,baseHeight,bodyHeight;
 DshFocus.Pt start,origin;
 long pressedAt;
 double sign=1;
 public Pet(bool offline){
  this.offline=offline;
  WindowStyle=WindowStyle.None;AllowsTransparency=true;ShowActivated=false;ShowInTaskbar=false;Topmost=false;
  ResizeMode=ResizeMode.NoResize;Focusable=false;Background=null;Title="大肥鱼 · DSH";
  var layer=new Grid{ClipToBounds=true};
  var transforms=new TransformGroup();transforms.Children.Add(scale);transforms.Children.Add(turn);transforms.Children.Add(slide);
  sprite.RenderTransform=transforms;
  RenderOptions.SetBitmapScalingMode(sprite,BitmapScalingMode.Linear);
  PrepareParticles();
  layer.Children.Add(movie);body.Children.Add(sprite);body.Children.Add(sparkles);layer.Children.Add(body);layer.Children.Add(school);cloud.Child=speech;layer.Children.Add(cloud);Content=layer;
  body.MouseLeftButtonDown+=(s,e)=>{CloseHud();if(menu!=null){CloseMenu();e.Handled=true;}else Down(s,e);};body.MouseLeftButtonUp+=Up;body.MouseMove+=MovePet;
  body.MouseRightButtonUp+=(s,e)=>{if(!pressed)Menu();e.Handled=true;};
  body.MouseEnter+=(s,e)=>{if(!showingHud)hoverAt=Now;};
  body.MouseLeave+=(s,e)=>{hoverAt=0;if(!showManual)CloseHud();};
  body.LostMouseCapture+=(s,e)=>{pressed=drag=false;};
  body.MouseWheel+=(s,e)=>{if(Keyboard.Modifiers.HasFlag(ModifierKeys.Control)){
    opt.Size=Math.Clamp(opt.Size+Math.Sign(e.Delta)*5,55,160);Refresh();e.Handled=true;}};
  cloud.MouseLeftButtonUp+=(s,e)=>HideBubble();
  SourceInitialized+=(s,e)=>{handle=new WindowInteropHelper(this).Handle;DshFocus.SetWindowLongW(handle,-20,DshFocus.GetWindowLongW(handle,-20)|0x08000000|0x80);};
 }
 public void Begin(){
  new WindowInteropHelper(this).EnsureHandle();
  EnableArtCache();
  DshFocus.Watch();link.Reply+=Receive;
  try{link.Start();}catch{Compatibility.ReaderState="需 Node.js 24+";reason="未找到 Node，当前仅本地动作";}
  timer.Tick+=(s,e)=>Tick();timer.Interval=TimeSpan.FromMilliseconds(33);timer.Start();
  nextIdle=Now+15000;restAt=Now;nextBlink=Now+3500;
  Note("ready");
 }
 public void End(){StopMotion();timer.Stop();link.Dispose();Note("exit");}
 static void Note(string s)=>Program.Note(s);
 void Receive(JsonElement v){
  if(!v.TryGetProperty("type",out var t))return;
  switch(t.GetString()){
   case "ready": Compatibility.ReaderState="读取器就绪"; Note("event reader ready");if(!v.GetProperty("available").GetBoolean())reason="未连接 DSH 事件";break;
   case "focus": Compatibility.SessionReady=matched=v.GetProperty("ok").GetBoolean();if(matched)Note("thread matched");break;
   case "hud":
    if(!showingHud||v.GetProperty("ticket").GetInt64()!=hudTicket)break;
    BalanceReply(v);
    break;
   case "pose":
    if(!IsVisible||thread==""||v.GetProperty("session").GetString()!=thread||DshFocus.Latest?.Title!=thread)break;
    task=v.GetProperty("pose").GetString()??"";lastWork=Now;OnWork(task);
    if(task=="idle")task="";
    break;
   case "remark":
    if(v.GetProperty("session").GetString()==thread&&IsVisible&&matched&&Now>quietUntil&&opt.Ai&&!opt.Silent&&DshFocus.Latest?.Title==thread&&DshFocus.GetForegroundWindow()==DshFocus.Latest?.Handle){
      reason="";Say("✦ "+v.GetProperty("text").GetString(),6100);
    }break;
   case "reason":reason=v.GetProperty("value").GetString()??"";break;
  }
 }
 static readonly int LocalSession=Process.GetCurrentProcess().SessionId;
 void ChangeThread(string next){
  if(thread==next)return;
  Compatibility.SessionReady=matched=false;thread=next;task="";previousWorking=false;reason="";
  nextPoll=0;if(!manualClip)StopClip();if(Now>quietUntil)HideBubble();
 }
 void Absent(){
  CloseHud();StopClip();StopMotion();
  if(IsVisible){body.ReleaseMouseCapture();HideBubble();Hide();Note("hidden");}
  if(thread!=""){ChangeThread("");link.Pulse("",opt,false);}
  CloseMenu();
 }
 void Tick(){
  var now=Now;
  if(Program.Wake.WaitOne(0)){
    greeted=false;opt.X=1;opt.Y=-1;size=0;nextPoll=0;
    if(DshFocus.Latest==null&&!IsVisible)Note("waiting for DSH");
  }
  if(now>=nextHost&&!DshFocus.ValidHost(attached,hostPid)){
    nextHost=now+4000;
    var ps=Process.GetProcessesByName("DeepSeek Harness");
    bool found=ps.Any(p=>{try{return p.SessionId==LocalSession;}catch{return false;}});
    foreach(var p in ps)p.Dispose();
    if(found)hostMissing=0;else if(hostMissing==0)hostMissing=now;else if(now-hostMissing>8000){Application.Current.Shutdown();return;}
  }
  CheckFlyout();
  var h=DshFocus.GetForegroundWindow();
  var info=DshFocus.Latest;
  var target=DshFocus.Attached;
  if(target!=attached){
   attached=target;hostPid=DshFocus.ProcessId(target);CloseMenu();
  }
  if(!DshFocus.ValidHost(attached,hostPid)){
   if(attached!=0)DshFocus.Attached=0;
   Absent();return;
  }
  var area=DshFocus.Bounds(attached);
  if(area.IsEmpty||area.Width<240||area.Height<285){Absent();return;}
  var active=info!=null&&info.Handle==attached&&h==attached&&now-info.Time<=2300;
  var controls=menu!=null||settings!=null;
  if(!active&&!controls&&thread!=""){ChangeThread("");link.Pulse("",opt,false);}
  if(active)ChangeThread(info!.Title);
  var factor=Math.Max(1,DshFocus.GetDpiForWindow(attached)/96d);
  if(work!=area||dpi!=factor||size==0){
    if(work!=area||dpi!=factor)CloseMenu();
    dpi=factor;work=area;ArrangePet();
  }
  if(!IsVisible){
   SetImage("idle");Show();Position();Note("visible "+(offline?"local":"normal"));
   if(!greeted){Say("Deep Deep～带盆来上班啦！",4200);greeted=true;}
  }
  DshFocus.KeepWithHost(handle,attached);
  if(now>=nextPoll){
    link.Pulse(active&&!controls?thread:"",opt,!offline&&active&&!controls,showingHud&&opt.Balance&&!offline,hudTicket);
    nextPoll=now+480;
  }
  bool running=active&&(info!.Running||task!=""&&task!="happy"&&task!="oops"&&now-lastWork<9000);
  if(active&&running!=previousWorking){previousWorking=running;if(!running&&task!="oops"){task="happy";lastWork=now;}}
  if(now>nextIdle){idleKey=idle[Random.Shared.Next(idle.Length)];nextIdle=now+(idleKey=="sleeping"?8800:4800);}
  if(now>nextBlink){nextBlink=now+Random.Shared.Next(3100,6600);blinkEnd=now+130;}
  if(opt.Rest>0&&now-restAt>opt.Rest*60000L&&now>quietUntil&&!pressed&&now>bubbleUntil){
    restAt=now;Say("休息二十秒吧。本鱼先去淘个米。",5200);
  }
  if(now>quietUntil&&now>bubbleUntil&&now-lastWork<500&&(task=="happy"||task=="oops")&&opt.Talk!="安静"&&!opt.Ai){
    if(opt.Talk=="话痨"||Random.Shared.Next(3)==0)
      Say(task=="happy"?"做完啦！开饭！":"这锅我背，锅里的饭也归我。",2300);
    quietUntil=now+520;
  }
  if(hoverAt>0&&now-hoverAt>=opt.Hover&&!pressed&&!drag&&!controls&&body.IsMouseOver)OpenHud(false);
  if(showingHud)RefreshHud();
  if(now>bubbleUntil&&cloud.IsVisible)HideBubble();
  string look=now<poseUntil?pose:
    task!=""&&now-lastWork<(task is "happy" or "oops"?2500:7000)?task:
    running?"thinking":now<blinkEnd?"idle-blink":idleKey;
  UpdateFish(now,look,active);IdleFrame();
 }
 void ArrangePet(){
   double w=work.Width/dpi,h=work.Height/dpi;
   size=Math.Max(62,Math.Min(170*Math.Clamp(opt.Size,55,160)/100d,Math.Min(w*.41,(h-110)*.68)));
   bodyHeight=size*1.22;
   baseWidth=Math.Min(w-4,Math.Max(254*Math.Clamp(opt.Bubble,65,140)/100d,size*2.36));
   baseHeight=Math.Min(h-6,bodyHeight+106*Math.Clamp(opt.Bubble,65,140)/100d);
   Width=baseWidth;Height=baseHeight;
   body.Height=bodyHeight;body.Width=Math.Min(baseWidth,size*1.10);body.Margin=new Thickness(0,0,0,5);
   sprite.Height=size;sprite.Width=Math.Min(size*1.04,body.Width);
   movie.Width=size*2.34;movie.Height=movie.Width*270/480;movie.Margin=new Thickness(0,0,0,-size*.076+5);
   school.Width=baseWidth;school.Height=bodyHeight;
   speech.FontSize=13*Math.Clamp(opt.Bubble,65,140)/100d;
   cloud.MaxWidth=Math.Min(baseWidth-6,254*opt.Bubble/100d);cloud.MaxHeight=baseHeight-size-18;
   cloud.VerticalAlignment=VerticalAlignment.Bottom;cloud.Margin=new Thickness(0,0,0,size*1.24+8);
   cloud.Background=Brush(opt.Theme=="浅色"?"#FFF9FF":"#F41A2B3F");speech.Foreground=Brush(opt.Theme=="浅色"?"#39274D":"#F2F7FF");
   cloud.BorderBrush=Brush("#81C8BE");
   Position();
 }
 static SolidColorBrush Brush(string hex)=>new((Color)ColorConverter.ConvertFromString(hex));
 (double x,double y,double dx,double dy) Limits(){
   double x=work.X+2*dpi,y=work.Y+Math.Min(66*dpi,Math.Max(0,work.Height-baseHeight*dpi-6*dpi));
   double dx=Math.Max(0,work.Width-(baseWidth+4)*dpi);
   double dy=Math.Max(0,work.Bottom-y-(baseHeight+5)*dpi);
   return(x,y,dx,dy);
 }
 void Position(){
   if(handle==0||work.IsEmpty||work.Width<=0)return;
   var (x,y,dx,dy)=Limits();
   if(opt.Y<0) y+=Math.Max(0,dy-134*dpi);
   DshFocus.SetWindowPos(handle,0,(int)Math.Round(x+dx*Math.Clamp(opt.X,0,1)),(int)Math.Round(y+dy*Math.Clamp(opt.Y,0,1)),(int)Math.Round(baseWidth*dpi),(int)Math.Round(baseHeight*dpi),0x14);
 }
 void Say(string msg,int ms=3200,bool manual=false){
   if(showingHud||opt.Silent&&!manual||(!manual&&pose=="angry"&&Now<poseUntil))return;
   speech.Text=msg;bubbleUntil=Now+ms;
  speech.FontSize=(manual?11.5:13)*Math.Clamp(opt.Bubble,65,140)/100d;
   bool entering=cloud.Visibility!=Visibility.Visible;
   cloud.Visibility=Visibility.Visible;
   if(entering&&IsVisible&&opt.Motion!="减少动效"){
    bubbleStart=Now;cloud.Opacity=.45;WakeMotion();
   }else{bubbleStart=0;cloud.Opacity=1;}
 }
 void HideBubble(){cloud.Visibility=Visibility.Hidden;bubbleUntil=0;}
 void Refresh(){
   opt.Save();size=0;nextPoll=0;current="";if(opt.Silent)HideBubble();
 }
}
