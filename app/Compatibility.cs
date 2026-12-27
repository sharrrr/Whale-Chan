using System.Collections.Generic;
using System.Threading;
using System.Text.RegularExpressions;
namespace Whale;

// Probe each capability independently. Unknown builds can use local interactions
// even if the accessibility identifiers or session format have changed.
internal static class Compatibility {
 internal static readonly string[] Processes={"DeepSeek Harness"};
 internal static string HostVersion="未连接";
 internal static bool SessionReady;
 internal static string ReaderState="等待读取器";
 internal static string Summary=>"宿主 "+HostVersion+"  ·  "+ReaderState+"  ·  "+(SessionReady?"会话已匹配":"本地互动可用");
 internal static bool Supported(string name,string file){
  if(!Processes.Contains(name,StringComparer.OrdinalIgnoreCase)||!Path.IsPathFullyQualified(file)
     ||!Path.GetFileNameWithoutExtension(file).Equals(name,StringComparison.OrdinalIgnoreCase))return false;
  // Do not assume a drive or install folder. This marker is published by the desktop app.
  var root=Path.GetDirectoryName(file)!;
  return File.Exists(Path.Combine(root,"resources","app.asar"))&&
    (File.Exists(Path.Combine(root,"resources","runtime","cli","bin","dsh.cmd"))||
     FileVersionInfo.GetVersionInfo(file).ProductName?.Contains("DeepSeek Harness",StringComparison.OrdinalIgnoreCase)==true);
 }
 static int verifiedPid=-1;
 static DateTime verifiedStart;
 internal static bool Detect(Process process){
  try{
   var start=process.StartTime;
   if(verifiedPid==process.Id&&verifiedStart==start)return true;
   var file=process.MainModule?.FileName??"";
   if(!Supported(process.ProcessName,file))return false;
   verifiedPid=process.Id;verifiedStart=start;
   HostVersion=FileVersionInfo.GetVersionInfo(file).ProductVersion??"DSH";
   return true;
  }catch{return false;}
 }
 internal static string Node(){
   var roots=new[]{Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"nodejs"),
     Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","nodejs")};
   foreach(var entry in roots.Concat((Environment.GetEnvironmentVariable("PATH")??"").Split(';'))){
     try{
       var p=entry.Trim('"',' ');if(!Path.IsPathFullyQualified(p)||p.StartsWith(@"\\")||!Directory.Exists(p))continue;
       var f=Path.Combine(p,"node.exe"); if(!File.Exists(f))continue;
       var v=FileVersionInfo.GetVersionInfo(f);
       if(v.FileMajorPart>=24&&v.ProductName?.Contains("Node",StringComparison.OrdinalIgnoreCase)==true)return f;
     }catch{}
   }
   throw new FileNotFoundException("Node.js 24+");
 }
 internal static void Configure(){
   var folder=Options.Folder;
   try{Directory.CreateDirectory(folder);}catch{}
 }
 internal static void Check(){
   var node=false;try{node=File.Exists(Node());}catch{}
   Console.WriteLine(JsonSerializer.Serialize(new {desktop=Environment.Version.Major,node,assets=File.Exists(Program.Asset("idle.png")),reader=File.Exists(Path.Combine(Program.Base,"host","watch.cjs"))}));
 }
}
