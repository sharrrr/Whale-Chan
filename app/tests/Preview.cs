using System.Windows.Controls.Primitives;
namespace Whale;
internal sealed partial class Pet {
 public void RunClipTest(){
  opt=new(){Ai=false,Gaze=false};work=new Rect(90,80,950,760);
  Opacity=.01;IsHitTestVisible=false;
  new WindowInteropHelper(this).EnsureHandle();
  DshFocus.SetWindowLongW(handle,-20,DshFocus.GetWindowLongW(handle,-20)|0x20);
  ArrangePet();SetImage("idle");Show();
  long first=Now;int seen=0,prev=-1,last=-1;
  var pump=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(8)};
  pump.Tick+=(s,e)=>{
   if(!InClip||Now-first>15500){
    pump.Stop();StopMotion();
    Console.WriteLine($"Tail displayed {seen} distinct frames. Last {last}. Wall time {Now-first} ms.");
    Application.Current.Shutdown(last>=590&&!InClip?0:3);return;
   }
   if(frame>=0&&frame!=prev){last=prev=frame;seen++;}
  };
  Dispatcher.BeginInvoke(new Action(()=>{Play("tail");pump.Start();}));
 }
 public void TestFrames(string folder){
  if(!Directory.Exists(folder))throw new ArgumentException();
  opt=new();work=new Rect(80,60,1300,860);testingMenu=true;ArrangePet();
  void Shot(FrameworkElement view,string name,int w,int h){
   view.Measure(new Size(w,h));view.Arrange(new Rect(0,0,w,h));view.UpdateLayout();
   var frame=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);frame.Render(view);
   var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(frame));
   using var stream=File.Create(Path.Combine(folder,name+".png")); encoder.Save(stream);
  }
  var box=(Grid)Content;box.Background=Brush("#0E1522");
  void Snap(string n)=>Shot(box,n,(int)Math.Ceiling(Width),(int)Math.Ceiling(Height));
  for(int j=1;j<=10;j++){Touch(false);if(pose!=pokes[j]||!current.EndsWith(pose+".png"))throw new Exception("poke");Snap("poke"+j);}
  for(int j=1;j<=4;j++){Touch(true);Snap("recover"+j);}
  if(count!=0||comforts!=0)throw new Exception("recovery");
  for(int j=0;j<24;j++){Touch(true);if(speech.Text!=patLoop[j%12].Line)throw new Exception("pat");}
  FishFlood();UpdateFish(Now+3000,"surprised",true);Snap("crowd");StopClip();
  for(int day=21;day<=27;day++)
    for(int m=0;m<1440;m++){
      var time=new DateTimeOffset(2026,12,day,m/60,m%60,0,TimeSpan.FromHours(8));
      bool expected=day<=25&&((540<=m&&m<720)||(840<=m&&m<1080));
      if(Peak(time.ToUniversalTime())!=expected)throw new Exception(time.ToString());
    }
  Shot(StatusCard("¥28.50",new DateTimeOffset(2026,12,21,9,0,0,TimeSpan.FromHours(8))),"peak",220,84);
  Shot(StatusCard("¥28.50",new DateTimeOffset(2026,12,27,9,0,0,TimeSpan.FromHours(8))),"valley",220,84);
  Shot(MenuPanel(),"menu",258,538);Shot(MenuPanel(true),"clips",258,538);
  Settings(true);var page=(DockPanel)settings!.Content;page.Background=Brush("#152133");
  for(int i=0;i<4;i++){
   ((Button)((UniformGrid)page.Children[0]).Children[i]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Shot(page,"settings"+i,405,615);
  }
  foreach(var m in moves){
    var atlas=LoadPage(m.id,m.frames/30-1);
    movie.Source=new CroppedBitmap(atlas,new Int32Rect(5*480,4*270,480,270));
    movie.Visibility=Visibility.Visible;sprite.Visibility=Visibility.Hidden;HideBubble();
    Snap(m.id);
  }
  CheckEdges(folder);
  Console.WriteLine("PASS clicks, 2 loops, 10080 tariff minutes, menus, 14 sheets");
 }
}
