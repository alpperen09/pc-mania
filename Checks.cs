using System;
using System.Threading;
using System.Linq;
class Checks {
 static void Assert(bool b,string msg){if(!b)throw new Exception(msg);Console.WriteLine("OK "+msg);}
 static void Main(){
 Embedded.Init();
 Assert(!StartupAccess.ShouldProbe(true,new string[0]),"already elevated");
 foreach(var arg in new[]{"--verify","--access-checked","--standard"})Assert(!StartupAccess.ShouldProbe(false,new[]{arg}),"skip "+arg);
 Assert(StartupAccess.ShouldProbe(false,new string[0]),"normal start");
 int requests=0;string status;
 Assert(!StartupAccess.Request("",()=>{requests++;return true;},out status)&&requests==0,"no missing permissions");
 Assert(StartupAccess.Request("disk",()=>{requests++;return true;},out status)&&requests==1,"elevated handoff");
 Assert(!StartupAccess.Request("disk",()=>{throw new System.ComponentModel.Win32Exception(1223);},out status)&&status.Contains("İzin verilmedi"),"UAC declined");
 Assert(!StartupAccess.Request("disk",()=>{throw new System.ComponentModel.Win32Exception(5);},out status)&&status.Contains("Yetki alınamadı"),"UAC blocked");
 Console.WriteLine("Local access probe = "+StartupAccess.Reason());
 var a=Bench.All;var x=new Inspection();x.Analyze();
 Assert(x.Weak=="—","missing");
 foreach(var b in a)b.Rate=b.Reference;
 x=new Inspection();x.Analyze();Assert(x.Strong.Contains("eşit"),"equal");
 a[0].Rate*=2;a[1].Rate*=2;
 x=new Inspection();x.Analyze();Assert(x.Strong.Contains("+")&&x.Weak.Contains("+")&&x.Gap=="17 puan","tie");
 a[2].Rate/=2;Bench.Modules=1;
 x=new Inspection();x.Analyze();Assert(x.Advice.Contains("Tek modül"),"single module");
 var sample=new LoadSample();double work=0;bool drop;
 for(int i=1;i<=20;i++){work+=i<10?300:210;sample.Add(i*3,work);}
 sample.Describe(0,out drop);Assert(drop,"speed decrease");
 Assert(new LoadSample(180).Duration==180000&&new LoadSample(300).Duration==300000,"duration");
 Assert(MemoryChecks.Target(511)==0&&MemoryChecks.Target(512)==128&&MemoryChecks.Target(8192)==6144,"memory limits");
 var data=new int[64];
 for(int pass=0;pass<5;pass++){
  MemoryChecks.Verify(data,pass,1,true);
  MemoryChecks.Verify(data,pass,1,false);
  data[42]^=1;bool caught=false;
  try{MemoryChecks.Verify(data,pass,1,false);}catch(InvalidOperationException){caught=true;}
  Assert(caught,"corrupt pattern "+pass);
 }
 Assert(ResultFile.Delta(50,50)=="Eşit" && ResultFile.Delta(15,20)=="B +5" && ResultFile.Delta(22,20)=="A +2","score difference");

 var report="PC Mania  •  30.12.2026 19:09\nGenel puan 50/100\n\n"+String.Join("\n\n",a.Select(b=>b.Name+"  ·  Model\n50/100  ·  12,00 "+b.Unit+"  ·  Bilgi"))+"\nPC Mania v4  •  Puanlama";
 for(int n=1;n<=5;n++)Assert(ResultFile.Parse(report.Replace("v4","v"+n),"test").Total==50,"format v"+n);
 Assert(ResultFile.Parse(report.Replace("v4","v"+Release.Version),"release").Version=="v1.0.0","release report");
 foreach(string invalid in new[]{"",report.Replace("v4","v1x0x0"),report.Replace("50/100  ·","101/100  ·"),report.Replace("Genel puan 50","Genel puan 51"),report.Replace("Bellek","Eksik")}){
  bool rejected=false;try{ResultFile.Parse(invalid,"test");}catch(System.IO.InvalidDataException){rejected=true;}
  Assert(rejected,"invalid file");
 }
 bool warning=false;
 var nvme=new byte[512];nvme[1]=54;nvme[2]=1;nvme[3]=100;nvme[5]=11;
 Assert(Smart.DecodeNvme(nvme,ref warning).Contains("37 °C")&&!warning,"NVMe temperature");
 nvme[160]=1;Smart.DecodeNvme(nvme,ref warning);Assert(warning,"NVMe media error");
 var ata=new byte[512];ata[2]=197;ata[7]=3;warning=false;
 Assert(Smart.DecodeAta(ata,ref warning).Contains("Bekleyen sektör 3")&&warning,"ATA pending sectors");
 Assert(Sensors.Same("Intel(R) Arc(TM) A750 Graphics","Intel Arc A750 Graphics")&&!Sensors.Same("AMD Radeon RX 6600","AMD Radeon RX 6600 XT"),"GPU matching");
 var c=new CancellationTokenSource();c.Cancel();
 x.Stress(c.Token,s=>{}).GetAwaiter().GetResult();Assert(x.Load.Contains("durduruldu"),"cancel");
 }
}
