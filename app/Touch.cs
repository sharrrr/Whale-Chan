namespace Whale;
internal sealed partial class Pet {
 struct Spring {
   public double x,v;
   public void Step(double target,double freq,double damp,double dt){
    v+=((target-x)*freq*freq-2*damp*freq*v)*dt;x+=v*dt;
   }
 }
 Spring press,lean,rock;
 double lift,speed,jump,torque,freq=28,damping=.34;
 long lastTap;int combo;
 static readonly (string Image,string Line)[] patLoop={
   ("pat","Deep～"),("happy","嘿嘿……"),("asking","这个不要钱吧？"),("coaxed","那就好。"),
   ("pat","Deep Deep～"),("proud","摸头不消耗 Toekn。"),("thinking","性价比很高。"),("eat","你要不要吃一口？"),
   ("pout","……"),("feast","给你吃两口吧。"),("asking","你吃饱了吗？"),("forgiven","嘿嘿，Deep～")
 };
 int comforts;
 long motionUntil,stamp,bubbleStart;
 double compressionLeft,launchBoost;
 int launchLevel;
 bool rendering;
 TimeSpan previousRender;
 void WakeMotion(){
  if(!IsVisible||opt.Motion=="减少动效")return;
  motionUntil=Now+1350;
  if(rendering)return;
  stamp=Stopwatch.GetTimestamp();previousRender=TimeSpan.MinValue;
  CompositionTarget.Rendering+=OnAnimationFrame;rendering=true;
 }
 void StopMotion(){
  if(!rendering)return;
  CompositionTarget.Rendering-=OnAnimationFrame;
  rendering=false;stamp=0;
 }
 void OnAnimationFrame(object? sender,EventArgs e){
  if(!rendering||e is not RenderingEventArgs a||a.RenderingTime==previousRender)return;
  previousRender=a.RenderingTime;
  Frame();
  if(!IsVisible||opt.Motion=="减少动效"||(!pressed&&Now>=motionUntil&&!InClip))StopMotion();
 }
 void IdleFrame(){if(!rendering)Frame();}
 static readonly (double h,double torque,double freq,double damp)[] bounce={
   (0,0,28,.36),(.081,3.9,28,.36),(.037,5.5,34,.25),(.047,3.4,24,.29),
   (.052,6.2,32,.31),(.034,4.9,37,.22),(.058,3,23,.23),(.012,1.8,19,.41),(.021,2.8,20,.43),(.039,3.6,22,.37)
 };
 void Down(object sender,MouseButtonEventArgs e){
  if(e.ChangedButton!=MouseButton.Left)return;
  var hit=e.GetPosition(body);head=hit.Y<bodyHeight-size*.66;
  sign=hit.X<body.ActualWidth*.46?1:hit.X>body.ActualWidth*.54?-1:-sign;
  StopClip();pressed=true;drag=false;pressedAt=Now;hoverAt=0;HideBubble();
  DshFocus.GetCursorPos(out start);BeginGrip();
  compressionLeft=0;
  WakeMotion();
  press.v=Math.Clamp(press.v*.5+(head?5:11),-3,17);speed=Math.Min(0,speed);
  body.CaptureMouse();e.Handled=true;
 }
 void MovePet(object sender,MouseEventArgs e){
  if(!pressed||!DshFocus.GetCursorPos(out var p))return;
  double mx=p.x-start.x,my=p.y-start.y;
  if(!drag&&mx*mx+my*my<36*dpi*dpi)return;
  DragTo(mx/dpi,my/dpi,Now);
 }
 void Up(object sender,MouseButtonEventArgs e){
  if(!pressed)return;
  double vx=0;
  if(DshFocus.GetCursorPos(out var p)){
    double mx=(p.x-start.x)/dpi,my=(p.y-start.y)/dpi;
    if(drag||mx*mx+my*my>=36){
      vx=DragTo(mx,my,Now);
    }
  }
  bool moved=drag;
  pressed=drag=false;body.ReleaseMouseCapture();e.Handled=true;
  if(moved){ReleaseGrip(vx,Now);opt.Save();return;}
  Touch(head,Math.Clamp((Now-pressedAt)/520d,0,1));
 }
 void Touch(bool pat,double charge=0){
  var now=Now;hoverAt=0;
  StopClip();
  if(now-lastPoke>14000){count=0;comforts=0;}
  int level;string text;
  if(!pat){
    lastPoke=now;patCount=0;comforts=0;count=count>=10?7:count+1;
    text=lines[count];pose=pokes[count];level=Math.Min(count,7);
  }else{
    if(now-lastPat>7000){patCount=0;comforts=0;}
    lastPat=now;
    if(count>=7){
      var seq=new (string image,string text)[]{("basin","铛……"),("coaxed","是摸摸吗？"),("asking","那我出来了哦？"),("pat","Deep～")};
      level=8;(pose,text)=seq[comforts++];
      if(comforts==seq.Length){count=comforts=patCount=0;}
    }else{
      level=9;(pose,text)=patLoop[patCount];patCount=(patCount+1)%patLoop.Length;count=0;
    }
  }
  poseUntil=now+(!pat&&count>=7?6200:3100);quietUntil=now+3600;
  SetImage(pose);if(string.IsNullOrEmpty(text))HideBubble();else Say(text,3300);
  combo=now-lastTap<330?Math.Min(3,combo+1):0;lastTap=now;
  (jump,torque,freq,damping)=bounce[level];
  if(opt.Motion=="减少动效")return;
  WakeMotion();
  launchBoost=1+charge*.32+combo*.08;
  launchLevel=level;
  // For taps faster than one paint, finish the compression over a few
  // milliseconds rather than snapping straight to a squashed pose.
  double target=pat?.44:.91;
  compressionLeft=.042*Math.Clamp(1-press.x/target,0,1);
  if(compressionLeft<=.001){compressionLeft=0;Launch();}
  Burst(level);
 }
 void Launch(){
  int level=launchLevel;
  double boost=launchBoost;
  bool pat=level>=8;
  press.v=Math.Clamp(press.v*.24-(pat?7:13)*boost,-21,0);
  lean.v=Math.Clamp(lean.v*.52+sign*torque*44*boost,-370,370);
  rock.v=Math.Clamp(rock.v*.5-sign*(level==5?385:level==2?280:90),-460,460);
  speed=Math.Clamp(Math.Sqrt(23.2*Math.Max(0,Math.Min(.105-lift,jump*boost)))+speed*.16,0,1.56);
 }
 void Frame(){
  DrawClip();
  var tick=Stopwatch.GetTimestamp();
  double dt=stamp==0?0:Math.Min((tick-stamp)/(double)Stopwatch.Frequency,.055);
  stamp=tick;
  long now=Now;
  if(settleAt!=0)Settle(now);
  if(bubbleStart!=0){
    double progress=Math.Clamp((now-bubbleStart)/95d,0,1);
    cloud.Opacity=1-.55*(1-progress)*(1-progress);
    if(progress>=1)bubbleStart=0;
  }
  if(opt.Motion=="减少动效"){
   compressionLeft=lift=speed=0;press=lean=rock=default;
   scale.ScaleX=Facing;scale.ScaleY=1;slide.X=0;slide.Y=-size*.0028*Math.Abs(edgeTilt);turn.Angle=edgeTilt;
   UpdateParticles(long.MaxValue);return;
  }
  double gaze=0;
  if(opt.Gaze&&now-lastTap>900&&!pressed&&DshFocus.GetCursorPos(out var cursor)){
    var area=DshFocus.Bounds(handle);
    if(!area.IsEmpty)gaze=Math.Clamp((cursor.x-area.X-area.Width*.5-bodyShift.X*dpi)/(size*dpi),-1,1)*1.8;
  }
  while(dt>0){
    double h=Math.Min(dt,1d/240);
    bool charging=compressionLeft>0;
    if(charging)h=Math.Min(h,compressionLeft);
    dt-=h;
    if(lift>0||speed>0){
     speed-=(11.6+(pressed?19:0))*h;lift+=speed*h;
     if(lift<=0){press.v+=Math.Min(18,-speed*11);speed=lift=0;}
    }
    if(charging){
     press.Step(launchLevel>=8?.48:1,53,.66,h);
     compressionLeft-=h;
     if(compressionLeft<=0)Launch();
    }else press.Step(pressed?(drag?.1:head?.48:1):0,pressed?42:freq,pressed?.68:damping,h);
    lean.Step(pressed?sign*(head?-3:2.4):gaze,pressed?26:freq*.81,pressed?.70:damping+.05,h);
    rock.Step(0,count==5?44:34,count==6?.18:.27,h);
  }
  Paint();
  UpdateParticles(now);
 }
 void Paint(){
  double c=Math.Clamp(press.x,-.43,1.23);
  double breath=(!pressed&&Now-lastTap>1200)?Math.Sin(Now*.0036)*.007:0;
  scale.ScaleY=1-.098*c+breath;scale.ScaleX=Facing*(1+.054*c-breath*.4);
  turn.Angle=edgeTilt+Math.Clamp(lean.x+rock.x,-9,9);slide.X=size*(lean.x*.0025-rock.x*.001);
  slide.Y=-edgeHop-size*(lift+.0028*Math.Abs(turn.Angle));
 }
}
