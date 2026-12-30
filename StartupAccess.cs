using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Security.Principal;
using Microsoft.Win32;

static class StartupAccess {
 public static bool IsAdmin(){
  using(var id=WindowsIdentity.GetCurrent())
   return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
 }
 public static bool ShouldProbe(bool admin,string[] args){
  return !admin&&!args.Contains("--access-checked")&&!args.Contains("--verify")&&!args.Contains("--standard");
 }
 public static string Reason(){
  bool denied=false,warning=false;
  try{Smart.Read(ref warning,out denied);}catch{}
  if(denied)return "Disk SMART erişimi";
  try{
   using(var key=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\PawnIO")){
    if(key!=null&&Convert.ToInt32(key.GetValue("Start",4))!=4){
     using(var sensor=new Sensors()){
      sensor.Open();
      if(sensor.Cpu<=0)return "CPU sensör erişimi";
     }
    }
   }
  }catch{}
  return "";
 }
 public static bool Request(string reason,Func<bool> start,out string status){
  status="Standart erişim";
  if(String.IsNullOrEmpty(reason))return false;
  try{if(start())return true;}
  catch(Win32Exception e){
   if(e.NativeErrorCode==1223){status="Standart erişim · İzin verilmedi";return false;}
  }catch(Exception){}
  status="Standart erişim · Yetki alınamadı";
  return false;
 }
 public static bool Restart(){
  var path=Assembly.GetExecutingAssembly().Location;
  var launch=new ProcessStartInfo(path,"--access-checked"){
   UseShellExecute=true,Verb="runas",WorkingDirectory=System.IO.Path.GetDirectoryName(path)
  };
  using(var child=Process.Start(launch))return child!=null;
 }
}
