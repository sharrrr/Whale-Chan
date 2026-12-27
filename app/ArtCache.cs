using System.Collections.Generic;
using System.Threading.Tasks;
namespace Whale;
internal sealed partial class Pet {
 // Keep the decoded surfaces of one outfit. A new pose takes priority over
 // work not yet started, and stale completions cannot replace today's pose.
 readonly Dictionary<string,BitmapSource> pictures=new();
 readonly LinkedList<string> waiting=new();
 readonly HashSet<string> missing=new();
 string wanted="",loading="";
 bool asynchronous;
 int rasterHeight=336;
 static string ArtKey(string style,string pose)=>pose+".png";
 static BitmapSource DecodeArt(string rel,int height){
  using var stream=System.IO.File.OpenRead(Program.Asset(rel));
  var image=new BitmapImage();
  image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;
  image.StreamSource=stream;image.DecodePixelHeight=height;image.EndInit();
  // Materialise premultiplied pixels here, not on the first WPF render.
  var converted=new FormatConvertedBitmap(image,PixelFormats.Pbgra32,null,0);
  int stride=converted.PixelWidth*4;
  var bytes=new byte[stride*converted.PixelHeight];
  converted.CopyPixels(bytes,stride,0);
  var safe=BitmapSource.Create(converted.PixelWidth,converted.PixelHeight,96,96,
     PixelFormats.Pbgra32,null,bytes,stride);
  safe.Freeze();return safe;
 }
 void EnableArtCache(){
  asynchronous=true;
  Warm(opt.Style());
  // Prime WPF's CJK shaping and glyph caches while the bubble is hidden.
  if(!opt.Silent){
   speech.Text=lines[2];
   speech.Measure(new Size(220,100));
   speech.Text="";
  }
 }
 void Warm(string style){
  var height=(int)Math.Clamp(Math.Ceiling(336*dpi),336,600);
  if(style==outfit&&height==rasterHeight)return;
  outfit=style;rasterHeight=height;
  pictures.Clear();waiting.Clear();missing.Clear();current="";
  foreach(var key in new[]{"idle","surprised","puffed","pat","coaxed","basin","angry","eat","feast","happy","slack","pout","forgiven","sleeping","sulk","idle-blink","thinking","running","writing","reading","searching","drawing","listening","asking","oops","delegating","compact","idle-2","idle-3","drink","stretch","yawn","tired","annoyed","mini","dizzy","swim","roll_call","hum","deepthink","busy_left","proud"})
    waiting.AddLast(ArtKey(style,key));
  foreach(var item in patLoop){
    string rel=ArtKey(style,item.Image);
    if(!waiting.Contains(rel))waiting.AddLast(rel);
  }
  Dispatcher.InvokeAsync(PumpArt,DispatcherPriority.Background);
 }
 async void PumpArt(){
  if(loading.Length>0)return;
  while(waiting.First!=null){
   var key=loading=waiting.First.Value;waiting.RemoveFirst();
   string style=outfit;int pixels=rasterHeight;
   try{
    var ready=await Task.Run(()=>DecodeArt(key,pixels));
    if(style==outfit&&rasterHeight==pixels){
     pictures[key]=ready;
     if(wanted==key){sprite.Source=ready;current=key;}
    }
   }catch(OperationCanceledException){return;}
   catch(Exception ex){missing.Add(key);Note("art "+key+" "+ex.GetType().Name);}
   loading="";
  }
 }
 void SetImage(string key){
  var style=opt.Style();
  if(asynchronous)Warm(style);
  string rel=wanted=ArtKey(style,key);
  if(current==rel)return;
  if(!pictures.TryGetValue(rel,out var image)){
   if(asynchronous){
    if(loading!=rel&&waiting.First?.Value!=rel&&!missing.Contains(rel)){
      waiting.Remove(rel);waiting.AddFirst(rel);Dispatcher.InvokeAsync(PumpArt);
    }
    return;
   }
   image=pictures[rel]=DecodeArt(rel,rasterHeight);
  }
  current=rel;sprite.Source=image;
 }
}
