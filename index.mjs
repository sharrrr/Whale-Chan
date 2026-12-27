import {spawn} from 'node:child_process';
import {existsSync,readdirSync} from 'node:fs';
import {join} from 'node:path';
import {fileURLToPath} from 'node:url';
export const name='whale-chan';
const cwd=fileURLToPath(new URL('./runtime/',import.meta.url));
export function apply(ctx){
 if(process.platform!=='win32'||typeof ctx?.effect!=='function')return;
 // Keep the logic scoped to this component. An existing manually started pet is not owned here.
 ctx.effect(function*(){
  let proc;
  const warn=msg=>{try{ctx.logger?.warn?.(msg)}catch{}};
  try{
   const exe=join(cwd,'WhaleChan.exe');
   const dot=join(process.env.ProgramFiles||'C:\\Program Files','dotnet/shared/Microsoft.WindowsDesktop.App');
   if(![exe,join(cwd,'WhaleChan.dll'),join(cwd,'assets/idle.png')].every(existsSync))return warn('Whale Chan 缺少文件，请重新安装完整发布包。');
   if(!existsSync(dot)||!readdirSync(dot).some(v=>parseInt(v)>=8))return warn('Whale Chan 需要 .NET 8 或更新的 Windows 桌面运行时。');
   const env={};
   for(const key of ['USERPROFILE','HOMEDRIVE','HOMEPATH','APPDATA','LOCALAPPDATA','TEMP','TMP','ProgramFiles','SystemRoot','WINDIR','PATH','DSH_HOME','DEEPSEEK_API_KEY','COMSPEC','ProgramData'])if(process.env[key])env[key]=process.env[key];
   proc=spawn(exe,['--plugin-start'],{cwd,stdio:'ignore',windowsHide:true,env});
   proc.on('error',()=>warn('Whale Chan 启动失败，宿主仍可使用。'));
   proc.unref();
  }catch{return warn('Whale Chan 本次未能启动。')}
  yield ()=>{try{if(proc?.pid&&proc.exitCode===null&&!proc.killed)proc.kill()}catch{}};
 });
}
