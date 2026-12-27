using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;
using System.Windows;

namespace Whale;
internal record ScreenInfo(nint Handle, string Title, Rect Area, long Time, bool Running);
internal static class DshFocus {
 [DllImport("user32")] static extern bool ShowWindowAsync(nint hwnd,int command);
 [DllImport("user32")] static extern bool SetForegroundWindow(nint hwnd);
 internal static bool Visit(){
  foreach(var proc in Process.GetProcessesByName("DeepSeek Harness"))using(proc){
   try{
    var hwnd=proc.MainWindowHandle;
    if(hwnd==0||!DSHProcess(hwnd))continue;
    if(IsIconic(hwnd))ShowWindowAsync(hwnd,9);
    SetForegroundWindow(hwnd);return true;
   }catch{}
  }
  return false;
 }
 [DllImport("user32")] internal static extern nint GetForegroundWindow();
 [DllImport("user32")] internal static extern uint GetWindowThreadProcessId(nint window,out int pid);
 [DllImport("user32")] internal static extern bool IsIconic(nint hwnd);
 [DllImport("user32")] internal static extern bool IsWindowVisible(nint hwnd);
 [DllImport("user32")] internal static extern uint GetDpiForWindow(nint hwnd);
 [DllImport("user32")] internal static extern bool GetClientRect(nint hwnd,out Box box);
 [DllImport("user32")] internal static extern bool ClientToScreen(nint hwnd,ref Pt p);
 [DllImport("user32")] internal static extern bool GetCursorPos(out Pt p);
 [DllImport("user32")] internal static extern bool SetWindowPos(nint hwnd,nint after,int x,int y,int w,int h,uint flags);
 [DllImport("user32")] internal static extern int GetWindowLongW(nint h,int i);
 [DllImport("user32")] internal static extern int SetWindowLongW(nint h,int i,int v);
 internal struct Box{public int x,y,r,b;}
 internal struct Pt{public int x,y;}
 [DllImport("user32")] static extern nint GetWindow(nint h,uint cmd);
 [DllImport("user32")] static extern bool IsWindow(nint h);
 internal static nint Attached;
 internal static void KeepWithHost(nint pet,nint host){
  // Follow host z-order, never promote a background pet into the topmost band.
  var above=GetWindow(host,3);
  if(above==pet||Own(above))return;
  if(above!=0&&(GetWindowLongW(above,-20)&8)!=0)above=0;
  SetWindowPos(pet,above,0,0,0,0,0x0213);
 }
 internal static int ProcessId(nint h){GetWindowThreadProcessId(h,out var pid);return pid;}
 internal static bool ValidHost(nint h,int pid)=>h!=0&&IsWindow(h)&&ProcessId(h)==pid;
 internal static volatile ScreenInfo? Latest;
 internal static bool Own(nint h){GetWindowThreadProcessId(h,out int id);return id==Environment.ProcessId;}
 internal static Rect Bounds(nint h){
  var p=new Pt();
  if(h==0||IsIconic(h)||!IsWindowVisible(h)||!GetClientRect(h,out Box b)||!ClientToScreen(h,ref p))return Rect.Empty;
  return new Rect(p.x,p.y,b.r,b.b);
 }
 static bool DSHProcess(nint h){
  if(h==0)return false;
  try{
    using var p=Process.GetProcessById(ProcessId(h)); return Compatibility.Detect(p);
  }catch{return false;}
 }
 // Match only the unique visible session-toggle ID, never rely on a chat title.
 internal static ScreenInfo? Inspect(nint h,bool diagnostic=false){
  if(!DSHProcess(h))return null;
  var rect=Bounds(h);
  if(rect.IsEmpty&&!diagnostic)return null;
  if(!diagnostic&&GetForegroundWindow()!=h)return new ScreenInfo(h,"",rect,Environment.TickCount64,false);
  var root=AutomationElement.FromHandle(h);
  var cache=new CacheRequest{AutomationElementMode=AutomationElementMode.None};
  cache.Add(AutomationElement.AutomationIdProperty);cache.Add(AutomationElement.NameProperty);
  string id="";bool running=false;
  using(cache.Activate()){
   var q=new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),new PropertyCondition(AutomationElement.IsOffscreenProperty,false));
   const string prefix="dsh-session-panel-toggle-session-";
   foreach(AutomationElement e in root.FindAll(TreeScope.Descendants,q)){
    var key=e.Cached.AutomationId??"";
    if(key.StartsWith(prefix)&&Guid.TryParseExact(key.Substring(prefix.Length),"D",out var uuid)){
      if(id!=""&&id!=uuid.ToString())return null;
      id=uuid.ToString();
    }
    if(e.Cached.Name is "停止生成" or "停止当前轮次" or "Stop generating")running=true;
   }
  }
  if(!diagnostic&&GetForegroundWindow()!=h)return null;
  return new ScreenInfo(h,id,rect,Stopwatch.GetElapsedTime(0).Ticks/TimeSpan.TicksPerMillisecond,running);
 }
 internal static void Watch(){
  var thread=new Thread(()=>{
    while(true){
     try{
      var h=GetForegroundWindow();
      if(!Own(h)){
       if(DSHProcess(h)){
        var found=Inspect(h);
        if(found!=null)Attached=h;
        Latest=found;
       }else{
        Latest=null;
        if(Attached==0||!IsWindow(Attached)){
         Attached=0;
         foreach(var p in Process.GetProcessesByName("DeepSeek Harness"))using(p){
           var candidate=p.MainWindowHandle;
           if(candidate!=0&&DSHProcess(candidate)){Attached=candidate;break;}
         }
        }
       }
      }
     }
     catch{Latest=null;}
     Thread.Sleep(620);
    }
  }){IsBackground=true,Name="DSH focus"};
  thread.SetApartmentState(ApartmentState.MTA);thread.Start();
 }
}
