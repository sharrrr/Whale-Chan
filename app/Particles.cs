namespace Whale;
internal sealed partial class Pet {
 // Reuse both visuals and frozen paths. A click does not add controls,
 // measure fonts, or schedule independent animation clocks on the UI thread.
 sealed class Particle {
  internal readonly TranslateTransform Position=new();
  internal readonly Image View;
  internal double x,y,dx,dy;
  internal long start;
  internal int duration;
  internal bool active;
  internal Particle(Canvas layer){
   View=new Image{RenderTransform=Position,IsHitTestVisible=false,Opacity=0};
   layer.Children.Add(View);
  }
 }
 readonly Particle[] pool=new Particle[20];
 int nextParticle;
 readonly DrawingImage[] icons={
   ParticleIcon("M12 22 C9 19 1 13 1 7.5 C1 2 8 0 12 5 C16 0 23 2 23 7.5 C23 13 15 19 12 22Z","#FFB5D5"),
   ParticleIcon("M12 0 Q13 10 24 12 Q14 13 12 24 Q10 14 0 12 Q10 10 12 0Z","#FFE099"),
   ParticleIcon("M12 0 Q13 10 24 12 Q14 13 12 24 Q10 14 0 12 Q10 10 12 0Z","#EEE1FF"),
   ParticleIcon("M3 4H21V8L10 18H21V22H3V18L14 8H3Z","#D4CAFF")
 };
 static DrawingImage ParticleIcon(string path,string color){
  var img=new DrawingImage(new GeometryDrawing(Brush(color),null,Geometry.Parse(path)));
  img.Freeze();return img;
 }
 void PrepareParticles(){
  for(int i=0;i<pool.Length;i++)pool[i]=new Particle(sparkles);
 }
 void Burst(int level){
  bool love=level>=8,metal=level==4||level==5;
  int n=love?5:metal?6:level==7?1:3;
  for(int i=0;i<n;i++){
   var particle=pool[nextParticle];
   nextParticle=(nextParticle+1)%pool.Length;
   var image=particle.View;
   image.Source=icons[love?0:level==7?3:metal?1:2];
   double width=size*(.067+.013*(i%3));
   image.Width=image.Height=width;image.Opacity=0;
   double side=love?(i%2==0?1:-1):-sign;
   particle.x=body.Width*.5+size*side*(love?.21+i*.03:.28)-width*.5;
   particle.y=bodyHeight-size*(level==4?.43:love?.8:.72)+size*.048*(i-n*.5);
   particle.dx=side*size*(.1+.023*(i%3));
   particle.dy=size*(love?-.24:(i-n*.7)*.053);
   particle.duration=love?810:410;
   particle.start=Now+i*(love?55:14);
   particle.active=true;
  }
 }
 void UpdateParticles(long now){
  foreach(var p in pool){
   if(!p.active||now<p.start)continue;
   double t=(now-p.start)/(double)p.duration;
   if(t>=1){p.View.Opacity=0;p.active=false;continue;}
   double progress=t*(2-t);
   p.Position.X=p.x+p.dx*progress;p.Position.Y=p.y+p.dy*progress;
   p.View.Opacity=Math.Min(1,Math.Min(t*9,(1-t)*2));
  }
 }
}
