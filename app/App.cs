global using System;
global using System.IO;
global using System.Linq;
global using System.Windows;
global using System.Windows.Controls;
global using System.Windows.Media;
global using System.Windows.Media.Imaging;
global using System.Windows.Input;
global using System.Windows.Interop;
global using System.Windows.Threading;
global using System.Diagnostics;
global using System.Text.Json;
using System.Threading;
using System.Text;
using System.Collections.Generic;
namespace Whale;
internal sealed class Options {
 public int Size{get;set;}=95;
 public int Bubble{get;set;}=100;
 public int Hover{get;set;}=650;
 public bool Gaze{get;set;}=true;
 public bool AutoMoves{get;set;}=true;
 public bool Silent{get;set;}
 public bool Balance{get;set;}=false; public bool Ai{get;set;}=false;
 public bool Excerpt{get;set;}=false;
 public int IntervalSeconds{get;set;}=120;
 public int Hour{get;set;}=30;
 public int Day{get;set;}=300;
 public int Tokens{get;set;}=200000;
 public string Motion{get;set;}="流畅";
 public string Talk{get;set;}="话痨";
 public int Rest{get;set;}=30;
 public string Theme{get;set;}="深色";
 public int Dock{get;set;}
 public double X{get;set;}=1;
 public double Y{get;set;}=-1;
 public static string Folder=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WhaleChan");
 static string FileName=>Path.Combine(Folder,"settings.json");
 public string Style()=>"classic";
 public void Save(){
  try{Directory.CreateDirectory(Folder);File.WriteAllText(FileName+".new",JsonSerializer.Serialize(this));File.Move(FileName+".new",FileName,true);}
  catch(IOException){Program.Note("settings unavailable");}catch(UnauthorizedAccessException){Program.Note("settings read-only");}
 }
 public static Options Load(){
  try{
   var c=JsonSerializer.Deserialize<Options>(File.ReadAllText(FileName))??new();
   c.Size=Math.Clamp(c.Size,55,160);c.Bubble=Math.Clamp(c.Bubble,65,140);
   c.Dock=Math.Clamp(c.Dock,-1,1);c.X=Math.Clamp(c.X,0,1);c.Y=Math.Clamp(c.Y,-1,1);c.Hover=Math.Clamp(c.Hover,0,10000);
   c.IntervalSeconds=Math.Clamp(c.IntervalSeconds,1,86400);c.Hour=Math.Clamp(c.Hour,0,360);
   c.Day=Math.Clamp(c.Day,0,3000);c.Tokens=Math.Clamp(c.Tokens,0,2000000);
   return c;
  }catch{return new();}
 }
 public Options Copy()=>(Options)MemberwiseClone();
}
internal static class Program{
 internal static bool PluginStart; internal static string Base=>AppContext.BaseDirectory;

 internal static string Asset(string file){
  if(file is "basin.png" or "angry.png"){
    var custom=Path.Combine(Options.Folder,"overrides",file);
    try{var meta=new FileInfo(custom);if(meta.Exists&&meta.Length is >0 and <=8388608)return custom;}catch{}
  }
  return Path.Combine(Base,"assets",file);
 }
 internal static EventWaitHandle Wake=new(false,EventResetMode.AutoReset,@"Local\WhaleChan.Open.01");
 internal static void Note(string msg){
  try{Directory.CreateDirectory(Options.Folder);var log=Path.Combine(Options.Folder,"status.log");if(File.Exists(log)&&new FileInfo(log).Length>65536)File.Delete(log);File.AppendAllText(log,DateTime.Now.ToString("s")+" "+msg+Environment.NewLine);}catch{}
 }
 [STAThread] public static int Main(string[] args){
  if(args.Contains("--clip-test")){
   var testApp=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
   var sample=new Pet(true);sample.RunClipTest();return testApp.Run();
  }
  if(args.Contains("--doctor")){Compatibility.Check();return 0;}
  if(args.Contains("--inspect")){
   foreach(var p in Process.GetProcessesByName("DeepSeek Harness"))using(p)if(p.MainWindowHandle!=0){
    var h=p.MainWindowHandle;var info=DshFocus.Inspect(h,true);
    Console.WriteLine(JsonSerializer.Serialize(new {ok=info!=null,foreground=h==DshFocus.GetForegroundWindow(),matched=info?.Title.Length>0,working=info?.Running}));
   }return 0;
  }
  if(args.Contains("--preview-test")){
    var demo=new Application();
    demo.Resources.MergedDictionaries.Add(new ResourceDictionary{Source=new Uri("/WhaleChan;component/Theme.xaml",UriKind.Relative)});
    var pet=new Pet(true);pet.TestFrames(args.Last());return 0;
  }
  if(args.Contains("--visit")&&!DshFocus.Visit()){
    MessageBox.Show("请先打开 DeepSeek Harness，再召唤大肥鱼。","Deep？");return 0;
  }
  using var mutex=new Mutex(true,@"Local\WhaleChan.DSH.01",out bool first);
  PluginStart=args.Contains("--plugin-start");if(!first){if(!PluginStart)Wake.Set();return 0;} Compatibility.Configure();
  try{
   var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
   app.Resources.MergedDictionaries.Add(new ResourceDictionary{Source=new Uri("/WhaleChan;component/Theme.xaml",UriKind.Relative)});
   app.DispatcherUnhandledException+=(s,e)=>{Note(e.Exception.GetType().Name+" "+e.Exception.StackTrace?.Split('\n').FirstOrDefault());};
   var pet=new Pet(args.Contains("--offline"));
   app.MainWindow=pet;pet.Begin();app.Exit+=(s,e)=>pet.End();
   return app.Run();
  }catch(Exception e){Note(e.GetType().Name+" "+e.StackTrace);return 1;}
 }
}
internal sealed class Bridge:IDisposable{
 Process? proc;
 public event Action<JsonElement>? Reply;
 public bool Alive=>proc!=null&&!proc.HasExited;
 readonly Dispatcher dispatcher=Dispatcher.CurrentDispatcher;
 public void Start(){
  var node=Compatibility.Node();
  var psi=new ProcessStartInfo(node){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Program.Base,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardInputEncoding=new UTF8Encoding(false),StandardOutputEncoding=Encoding.UTF8};
  psi.ArgumentList.Add("--no-warnings");psi.ArgumentList.Add(Path.Combine(Program.Base,"host","watch.cjs"));
  psi.Environment.Remove("NODE_OPTIONS");psi.Environment.Remove("NODE_PATH");psi.Environment.Remove("GITHUB_TOKEN");psi.Environment.Remove("GH_TOKEN");psi.Environment.Remove("OPENAI_API_KEY");psi.Environment.Remove("CODEX_API_KEY");
  proc=Process.Start(psi)!;
  proc.EnableRaisingEvents=true;
  proc.Exited+=(s,e)=>{Compatibility.ReaderState="读取器已退出";if(proc.ExitCode!=0)Program.Note("event reader exit "+proc.ExitCode);};
  proc.OutputDataReceived+=(s,e)=>{if(e.Data is not string line)return;
   try{var value=JsonSerializer.Deserialize<JsonElement>(line);dispatcher.BeginInvoke(new Action(()=>Reply?.Invoke(value)));}catch{}
  };
  proc.BeginOutputReadLine();proc.BeginErrorReadLine();
 }
 public void Pulse(string title,Options o,bool allow,bool hud=false,long ticket=0){
  if(!Alive)return;
  var json=JsonSerializer.Serialize(new {title,hud,ticket,balance=o.Balance,ai=allow&&o.Ai,silent=o.Silent,excerpt=o.Excerpt,
   intervalSeconds=Math.Max(1,o.IntervalSeconds),hour=o.Hour,day=o.Day,tokens=o.Tokens});
  try{proc!.StandardInput.WriteLine(json);proc.StandardInput.Flush();}catch(IOException){}
 }
 public void Dispose(){try{if(Alive){proc!.StandardInput.Close();if(!proc.WaitForExit(1400))proc.Kill(true);}proc?.Dispose();}catch{}}
}
