using System.Collections.Generic;
using System.Threading.Tasks;
namespace Whale;
internal sealed partial class Pet{
 readonly Image movie=new(){VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Center,Visibility=Visibility.Hidden,IsHitTestVisible=false,Stretch=Stretch.Fill};
 readonly Canvas school=new(){VerticalAlignment=VerticalAlignment.Bottom,IsHitTestVisible=false};
 static readonly (string id,string title,string quote,int frames)[] moves={
  ("tail","鲸尾拍地","地板这个事……这个我认。",600),
  ("rice","吃白饭","一口米，一口 Toekn。",120),
  ("empty","分文不剩","Deep……今天没有饭了吗？",120),
  ("count","数钱皱眉","这几粒米也得算进去。",120),
  ("rich","金袋叮当","开饭！不，先存一半。",120),
  ("startle","吓一跳","Deep？！",120),
  ("annoy","傲娇生气","你说谁吃白饭呢！",120),
  ("mutter","深度思考","这条我记下了……不对，又八股了。",120),
  ("peek","捂脸偷看","……走了吗？",180),
  ("hurt","心疼捂胸口","这么多 Toekn，够吃几天了。",180),
  ("facepalm","无语扶额","行，这锅我背。",180),
  ("stomp","鼓腮跺脚","Deep！Deep！",180),
  ("nervous","紧张搓手","要不……等谷价？",180),
  ("fidget","尴尬抠手","这条我认。别扣饭。",180)
 };
 static readonly string[] quips={"这个我认。","这条我记下了。","我记下了不再说「我记下了」。","Deep？你说的饭，包添吗？","不浪费一粒米，不多花一个 Toekn。","本鱼最喜欢的一句话……开饭啦！","穷怕了。隔夜饭也要放好。","你说得对，但那锅白饭呢？"};
 readonly Dictionary<int,BitmapSource> pages=new();
 readonly HashSet<int> reading=new();
 int generation,frame=-1,length,fps;
 long began,loadTime,fishUntil,lastAuto;
 string clip="";
 bool manualClip;
 bool InClip=>clip!="";
 static BitmapSource LoadPage(string key,int index){
  using var file=File.OpenRead(Program.Asset(key+"/"+index+".png"));
  var decoder=BitmapDecoder.Create(file,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
  var surface=new FormatConvertedBitmap(decoder.Frames[0],PixelFormats.Pbgra32,null,0);
  var data=new byte[2880*1350*4];
  if(surface.PixelWidth!=2880||surface.PixelHeight!=1350)throw new InvalidDataException();
  surface.CopyPixels(data,2880*4,0);
  var safe=BitmapSource.Create(2880,1350,96,96,PixelFormats.Pbgra32,null,data,2880*4);
  safe.Freeze();return safe;
 }
 async void Request(int i){
   if(i>=length/30||i<0||reading.Contains(i)||pages.ContainsKey(i))return;
   int ticket=generation;string key=clip;
   reading.Add(i);
   try{
    var img=await Task.Run(()=>LoadPage(key,i));
    if(ticket!=generation)return;
    pages[i]=img;
   }catch(Exception ex){if(ticket==generation){Note("sheet "+key+" "+ex.GetType().Name);StopClip();}}
   finally{if(ticket==generation)reading.Remove(i);}
 }
 void StopClip(){
  bool wasWide=clip=="tail";
  generation++;clip="";manualClip=false;frame=-1;began=0;
  reading.Clear();pages.Clear();movie.Source=null;movie.Visibility=Visibility.Hidden;sprite.Visibility=Visibility.Visible;
  fishUntil=0;school.Children.Clear();
  if(wasWide)Position();
 }
 void Play(string key,bool manual=true){
  StopClip();CloseHud();HideBubble();
  var item=moves.First(m=>m.id==key);
  if(opt.Motion=="减少动效"){
    pose=key switch{"rice"=>"feast","tail"=>"puffed","empty"=>"sulk","rich"=>"happy","peek"=>"coaxed",_=>"thinking"};
    poseUntil=Now+2800;Say(item.quote);return;
  }
  clip=key;length=item.frames;fps=key=="tail"?60:12;manualClip=manual;
  if(key=="tail")Position();
  poseUntil=0;pose="idle";loadTime=Now;
  if(manual){quietUntil=Now+3200;Say(item.quote);}
  Request(0);Request(key=="mutter"?3:1);WakeMotion();
 }
 // Frames 27..106 in the source sheet have baked-in speech balloons.
 // Play the chin-rest, ease out of it, then rejoin the clean closing gesture.
 const int QuietThoughtFrames=60;
 static int ThoughtFrame(int tick)=>tick switch{<=26=>tick,<47=>52-tick,_=>107+tick-47};
 void DrawClip(){
   if(!InClip)return;
   if(opt.Motion=="减少动效"||Now-loadTime>19000){StopClip();return;}
   if(began==0){if(!pages.ContainsKey(0))return;began=Now;}
   var elapsed=Now-began;
   int tick=(int)(elapsed*fps/1000);
   if(tick>=(clip=="mutter"?QuietThoughtFrames:length)){
     if(clip=="tail"&&elapsed<10750)return;
     StopClip();return;
   }
   int next=clip=="mutter"?ThoughtFrame(tick):tick;if(next==frame)return;
   int page=next/30;
   if(!pages.TryGetValue(page,out var atlas)){Request(page);return;}
   if(page!=frame/30||frame<0){
     foreach(var prev in pages.Keys.Where(x=>x<page).ToArray())pages.Remove(prev);
     if(clip!="mutter")Request(page+1);
   }
   var cell=new CroppedBitmap(atlas,new Int32Rect(next%6*480,next%30/6*270,480,270));cell.Freeze();
   movie.Source=cell;movie.Visibility=Visibility.Visible;sprite.Visibility=Visibility.Hidden;frame=next;
 }
 void FishFlood(){
  StopClip();CloseHud();pose="surprised";poseUntil=Now+6600;quietUntil=poseUntil;
  var atlas=DecodeArt("mini.png",148);
  int[] frames={15,7,6,11,8};
  string[] crowd={"Deep！","这个我认。","前排！","记下了。","饭呢？"};
  for(int i=0;i<5;i++){
   var member=new StackPanel{Width=size*.42};var text=Label(crowd[i],(int)Math.Clamp(size*.065,9,14),Mint);
   text.HorizontalAlignment=HorizontalAlignment.Center;
   var icon=new CroppedBitmap(atlas,new Int32Rect(frames[i]*136,0,136,148));
   member.Children.Add(new Border{Child=text,Background=Brush("#EE122941"),CornerRadius=new CornerRadius(6),Padding=new Thickness(1,2,1,2),Opacity=opt.Silent?0:1});
   var fish=new Image{Source=icon,Height=size*.31};
   RenderOptions.SetBitmapScalingMode(fish,BitmapScalingMode.HighQuality);
   member.Children.Add(fish);
   Canvas.SetLeft(member,school.Width/2+(i-2.5)*size*.423);Canvas.SetTop(member,bodyHeight-size*.48);
   school.Children.Add(member);
  }
  fishUntil=poseUntil;Say("谁把评论区搬进来了？！",5700);
 }
 bool? previousPeak;
 void UpdateFish(long now,string look,bool active){
  if(fishUntil>0){
    if(now>=fishUntil){school.Children.Clear();fishUntil=0;}
    else for(int j=0;j<school.Children.Count;j++){
     var fish=school.Children[j];
     double age=6600+now-fishUntil-175*j;
     fish.Opacity=Math.Clamp(Math.Min(age,fishUntil-now)/230.0,0,1);
     if(opt.Motion!="减少动效")fish.RenderTransform=new TranslateTransform(0,Math.Sin(now*.006+j*2)*3);
    }
  }
  bool peak=Peak(ChinaTime());
  if(active&&previousPeak.HasValue&&previousPeak!=peak&&now>quietUntil&&!showingHud)
    Say(peak?"……贵起来了。":ChinaTime().DayOfWeek==DayOfWeek.Friday?"两天半！整整两天半！":"Deep Deep！开饭！");
  previousPeak=peak;
  if(!InClip)SetImage(look);
 }
 void OnWork(string state){
  if(manualClip||pressed||Now<quietUntil||showingHud||menu!=null||settings!=null||!opt.AutoMoves)return;
  if(state=="oops"){Play("facepalm",false);return;}
  if(Now-lastAuto<26000)return;
  if(state is "eat" or "happy" or "thinking" or "delegating"){
    lastAuto=Now;
    if(state=="delegating"&&opt.Talk=="话痨"){FishFlood();return;}
    Play(state switch{"thinking"=>"mutter","delegating"=>"nervous",_=>"rice"},false);
  }
 }
}
