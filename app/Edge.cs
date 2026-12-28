using Host=Whale.DshFocus;
namespace Whale;
internal sealed partial class Pet {
 // The window holds captions and effects. Only the character touches the wall.
 readonly TranslateTransform bodyShift=new(),captionShift=new();
 readonly TranslateTransform movieShift=new();
 double ViewWidth=>work.Width/dpi;
 double Radius=>size*(.455);
 double Travel=>Math.Max(0,ViewWidth-2*Radius);
 double VerticalTravel=>Math.Max(0,work.Height/dpi-baseHeight-2);
 double RestX=>opt.Dock switch{
   -1=>size*.27,1=>ViewWidth-size*.27,_=>Radius+Travel*opt.X
 };
 double RestY=>opt.Y<0?Math.Max(0,VerticalTravel-134):VerticalTravel*opt.Y;
 double center,grabX,grabY,rawX,dragY;
 double edgeTilt,edgeHop;
 long settleAt;
 double releaseX,hitX;
 int approachMs;
 bool bouncing;
 readonly System.Collections.Generic.Queue<(long t,double x)> samples=new();
 double Velocity(long t,double x){
   while(samples.TryPeek(out var old)&&t-old.t>95)samples.Dequeue();
   double v=samples.TryPeek(out var first)?(x-first.x)*1000/Math.Max(22,t-first.t):0;
   samples.Enqueue((t,x));
   return v;
 }
 double FlingSpeed=>Math.Max(660,size*4.1);
 void BeginGrip(){
   grabX=center;grabY=RestY;
   samples.Clear();Velocity(Now,0);
 }
 double DragTo(double mx,double my,long t){
   drag=true;settleAt=0;edgeTilt=edgeHop=0;
   rawX=Math.Clamp(grabX+mx,0,ViewWidth);
   dragY=Math.Clamp(grabY+my,0,VerticalTravel);
   double vx=Velocity(t,mx);
   // Keep a fast impact on the surface. A slow push can hide up to half the sprite.
   double x=vx<=-FlingSpeed?Math.Max(Radius,rawX):
            vx>=FlingSpeed?Math.Min(ViewWidth-Radius,rawX):rawX;
   Place(x,dragY);
   pose="surprised";poseUntil=t+260;
   return vx;
 }
 void ReleaseGrip(double vx,long t){
   drag=false;
   double width=ViewWidth,r=Radius;
   int side=rawX<r?-1:rawX>width-r?1:0;
   int direction=Math.Sign(vx);
   hitX=direction<0?r:width-r;
   double gap=(hitX-rawX)*direction;
   bouncing=Math.Abs(vx)>=FlingSpeed&&gap<=Math.Min(size*1.25,Math.Abs(vx)*.105);
   opt.Y=dragY/Math.Max(1,VerticalTravel);
   opt.Dock=bouncing?0:side;
   double dest=rawX;
   if(bouncing){
     double distance=Math.Min(Travel*.60,Math.Clamp(Math.Abs(vx)*.089,size*.46,size*1.13));
     dest=hitX-direction*distance;
     approachMs=(int)Math.Clamp(gap/Math.Abs(vx)*1000,0,105);
     pose="dizzy";poseUntil=t+1150;
   }else{
     approachMs=0;
     if(side!=0){pose="idle-2";poseUntil=t+1600;}
   }
   opt.X=Math.Clamp((dest-r)/Math.Max(1,Travel),0,1);
   releaseX=center;
   settleAt=(bouncing||side!=0)&&opt.Motion!="减少动效"?t:0;
   hoverAt=0;quietUntil=Math.Max(quietUntil,t+700);
   Position();WakeMotion();
 }
 void Position(){
   if(work.IsEmpty||work.Width<=0||size<=0)return;
   if(drag){Place(Math.Clamp(rawX,0,ViewWidth),Math.Min(dragY,VerticalTravel));return;}
   if(settleAt!=0&&opt.Motion!="减少动效"){Settle(Now);return;}
   settleAt=0;edgeHop=0;edgeTilt=-opt.Dock*11;
   Place(RestX,RestY);
 }
 void Settle(long now){
   double age=Math.Max(0,now-settleAt);
   if(opt.Motion=="减少动效"||age>=approachMs+(bouncing?510:320)){
     settleAt=0;Position();return;
   }
   if(age<approachMs){
     Place(releaseX+(hitX-releaseX)*age/approachMs,RestY);return;
   }
   double x;
   if(bouncing){
     double u=(age-approachMs)/510;
     double arc=Math.Max(0,1-Math.Pow(2*u/.76-1,2));
     edgeHop=size*.103*arc;
     edgeTilt=Math.Sign(RestX-hitX)*Math.Sin(2*Math.PI*u)*12*(1-u);
     x=RestX+(hitX-RestX)*Math.Exp(-5.6*u)*Math.Cos(6.6*u);
   }else{
     double u=age/320,k=1-Math.Exp(-6*u)*Math.Cos(5.6*u);
     edgeTilt=-opt.Dock*11*k;
     x=releaseX+(RestX-releaseX)*k;
   }
   Place(x,RestY);
 }
 // Mirror the resting pose only, so the face turns into the room on both walls.
 double Facing=>!drag&&opt.Dock<0&&(current.EndsWith("idle-2.png",StringComparison.Ordinal)||current.EndsWith("idle-blink.png",StringComparison.Ordinal))?-1:1;
 void AlignCaption(){
   double room=Math.Max(0,(baseWidth-cloud.ActualWidth)/2-3);
   captionShift.X=Math.Clamp(bodyShift.X,-room,room);
 }
 void Place(double x,double y){
   center=Math.Clamp(x,0,ViewWidth);
   double left=Math.Clamp(center-baseWidth/2,0,Math.Max(0,ViewWidth-baseWidth));
   bodyShift.X=center-left-baseWidth/2;
   if(clip=="tail")bodyShift.X=0;
   movieShift.X=bodyShift.X;
   AlignCaption();
   if(handle==0)return;
   Host.SetWindowPos(handle,0,(int)Math.Round(work.X+left*dpi),(int)Math.Round(work.Y+y*dpi),
     (int)Math.Round(baseWidth*dpi),(int)Math.Round(baseHeight*dpi),0x14);
 }
 string EdgeLook(string look,long now){
   if(drag)return "surprised";
   if(opt.Dock!=0&&now>=poseUntil&&Array.IndexOf(idle,look)>=0)return "idle-2";
   return look;
 }
}
