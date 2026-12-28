namespace Whale;
internal sealed partial class Pet {
 void CheckEdges(string dir){
   var box=(Grid)Content;
   void Shot(string key){
    int w=(int)Math.Ceiling(baseWidth),h=(int)Math.Ceiling(baseHeight);
    box.Measure(new Size(w,h));box.Arrange(new Rect(0,0,w,h));box.UpdateLayout();
    var frame=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);frame.Render(box);
    var output=new PngBitmapEncoder();output.Frames.Add(BitmapFrame.Create(frame));
    using var stream=File.Create(Path.Combine(dir,"edge-"+key+".png"));output.Save(stream);
   }
   static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
   movie.Visibility=Visibility.Hidden;sprite.Visibility=Visibility.Visible;
   Check(ThoughtFrame(0)==0&&ThoughtFrame(QuietThoughtFrames-1)==119,"thought endpoints");
   for(int i=0;i<QuietThoughtFrames;i++){
    int frameId=ThoughtFrame(i);
    Check(frameId is >=0 and <=26 or >=107 and <=119,"baked-in bubble frame");
   }
   opt=new Options{Size=120,Bubble=110,Ai=false,Gaze=false,X=.5,Y=1};
   work=new Rect(0,0,960,760);ArrangePet();poseUntil=0;HideBubble();
   movie.Visibility=Visibility.Visible;sprite.Visibility=Visibility.Hidden;
   foreach(var n in new[]{0,22,42,48,59}){
    int index=ThoughtFrame(n);
    movie.Source=new CroppedBitmap(LoadPage("mutter",index/30),new Int32Rect(index%6*480,index%30/6*270,480,270));
    Shot("thought"+n);
   }
   movie.Visibility=Visibility.Hidden;sprite.Visibility=Visibility.Visible;
   foreach(var side in new[]{-1,1}){
     foreach(double fraction in new[]{.99,.45,0}){
       BeginGrip();
       double target=side<0?Radius*fraction:ViewWidth-Radius*fraction;
       DragTo(target-grabX,0,Now+150);SetImage("surprised");Paint();
       if(fraction==0)Shot("drag"+side);
       ReleaseGrip(0,Now);Settle(Now+520);
       Check(opt.Dock==side&&!bouncing,"edge release");
       Check(Math.Abs(center-(side<0?size*.27:ViewWidth-size*.27))<.01,"lean distance");
     }
     SetImage(EdgeLook("idle",Now+2000));Paint();Shot("lean"+side);
     Say("拖到边缘松手，或快速甩向另一边。");cloud.Opacity=1;Shot("speech"+side);HideBubble();
     BeginGrip();DragTo(ViewWidth/2-grabX,0,Now+140);ReleaseGrip(0,Now);
     Check(opt.Dock==0&&!bouncing,"undock");
     BeginGrip();double x=side*ViewWidth/2;DragTo(x,0,Now+50);
     long t=Now;ReleaseGrip(side*1530,t);SetImage(pose);
     Check(opt.Dock==0&&bouncing,"fast release");
     Settle(t+155);Paint();Shot("bounce"+side);
     Check(edgeHop>0,"rebound arc");
     Settle(t+620);Paint();Check(center>Radius&&center<ViewWidth-Radius&&edgeHop==0,"bounce completion");
   }
   samples.Clear();Velocity(100,0);Check(Velocity(150,95)>FlingSpeed,"sample velocity");
   Check(Velocity(300,95)==0,"held release");
   foreach(double factor in new[]{1,1.25,1.5,2}){
    dpi=factor;work=new Rect(0,0,640,570);opt.Size=160;opt.Bubble=140;
    opt.Dock=-1;ArrangePet();Check(center>0&&center<ViewWidth/2,"scaled docking");
    opt.Motion="减少动效";BeginGrip();DragTo(ViewWidth,0,Now);ReleaseGrip(1550,Now);
    Check(opt.Dock==0&&settleAt==0&&center<ViewWidth-Radius,"reduced motion");
   }
   Console.WriteLine("PASS: both edges, shallow/deep overlap, release speed, rebound, DPI and reduced motion");
 }
}
