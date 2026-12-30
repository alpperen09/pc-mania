using System;
using System.Reflection;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using LibreHardwareMonitor.Hardware;

static class Embedded {
 public static void Init(){
  AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{
   string key=new AssemblyName(e.Name).Name+".dll";
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(key)){
    if(stream==null)return null;
    using(var reader=new BinaryReader(stream))return Assembly.Load(reader.ReadBytes((int)stream.Length));
   }
  };
 }
}
sealed class Sensors:IDisposable {
 Computer computer;
 public double Cpu,Gpu,Hot,Junction,PeakCpu,PeakGpu,PeakHot,PeakJunction,Free,Usage=-1,Fan=-1,PeakFan=-1;
 public bool Thermal,AtLimit;
 public string Present {get{return "CPU "+Degrees(Cpu)+"   ·   GPU "+Degrees(Gpu)+"   ·   Hotspot "+Degrees(Hot)+"   ·   Fan "+(Fan<0?"—":Fan.ToString("N0")+" RPM");}}
 static string Degrees(double n){return n>0?n.ToString("0.#")+" °C":"—";}
 public string Summary {
  get{return "Zirve   ·   CPU "+Degrees(PeakCpu)+"   ·   GPU "+Degrees(PeakGpu)+"   ·   Hotspot "+Degrees(PeakHot)+"   ·   GPU belleği "+Degrees(PeakJunction)+"   ·   Fan "+(PeakFan<0?"—":PeakFan.ToString("N0")+" RPM")+
   (PeakCpu==0?"\nCPU sıcaklığı alınamadı. PawnIO ve donanım erişimi gerekebilir.":"");}
 }
 public void Open(){
  try{computer=new Computer{IsCpuEnabled=true,IsGpuEnabled=true};computer.Open();Poll();}catch{}
 }
 static string Key(string s){return Regex.Replace(s.ToLowerInvariant(),@"\(r\)|\(tm\)|[^a-z0-9]","");}
 public static bool Same(string a,string b){
  string x=Key(a),y=Key(b);return x.Length>4&&y.Length>4&&(x==y||x.StartsWith(y+"pcie")||y.StartsWith(x+"pcie"));
 }
 public void Poll(){
  Cpu=Gpu=Hot=Junction=0;Fan=Usage=-1;
  try{
   var hardware=computer.Hardware.ToArray();
   var cards=hardware.Where(h=>h.HardwareType.ToString().StartsWith("Gpu")).ToArray();
   var match=cards.Where(h=>Same(h.Name,Bench.All[1].Device)).ToArray();
   IHardware selected=match.Length==1?match[0]:null;
   foreach(var h in hardware){
    bool cpu=h.HardwareType==HardwareType.Cpu;
    if(!cpu&&h!=selected)continue;
    try{h.Update();
     foreach(var s in h.Sensors){
      if(!s.Value.HasValue)continue;
      double v=s.Value.Value;if(Double.IsNaN(v)||Double.IsInfinity(v))continue;
      string name=s.Name.ToLowerInvariant();
      if(s.SensorType==SensorType.Temperature){
       if(name.Contains("tjmax")||name.Contains("distance")){if(cpu&&v==0&&h.Sensors.Any(z=>z.SensorType==SensorType.Temperature&&z.Value>40&&!z.Name.ToLowerInvariant().Contains("tjmax")&&!z.Name.ToLowerInvariant().Contains("distance")))AtLimit=true;continue;}
       if(v<=0||v>150)continue;
       if(cpu){if(!name.Contains("average"))Cpu=Math.Max(Cpu,v);continue;}
       if(name.Contains("hot spot")||name.Contains("hotspot")||name.Contains("junction")&&!name.Contains("memory"))Hot=Math.Max(Hot,v);
       else if(name.Contains("memory")||name.Contains("vram"))Junction=Math.Max(Junction,v);
       else if(name.Contains("core")||name.Contains("edge")||name=="gpu"||name.Contains("package"))Gpu=Math.Max(Gpu,v);
      }
      if(name.Contains("thermal throttling")&&v>0)Thermal=true;
      if(cpu)continue;
      if(s.SensorType==SensorType.Fan&&v>=0)Fan=Math.Max(Fan,v);
      if(s.SensorType==SensorType.Load&&(name=="gpu core"||name.Contains("3d"))&&v>=0&&v<=100)Usage=Math.Max(Usage,v);
      if(s.SensorType==SensorType.SmallData&&name.Contains("memory free")&&!name.Contains("shared")&&v>0)Free=v;
     }
    }catch{}
   }
  }catch{}
  if(Gpu<=0||Fan<0)WindowsGpu.Read(this);
  Record();
 }
 public void Record(){
  PeakCpu=Math.Max(PeakCpu,Cpu);PeakGpu=Math.Max(PeakGpu,Gpu);PeakHot=Math.Max(PeakHot,Hot);
  PeakJunction=Math.Max(PeakJunction,Junction);PeakFan=Math.Max(PeakFan,Fan);
 }
 public void Dispose(){try{if(computer!=null)computer.Close();}catch{}}
}

static class WindowsGpu {
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Display {
  public int size;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string name;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string model;
  public int flags;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string id;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string key;
 }
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Adapter{
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string name;
  public int handle,low,high,source;
 }
 [StructLayout(LayoutKind.Sequential)]struct Query{public int handle,type;public IntPtr data;public int size;}
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool EnumDisplayDevices(string name,int index,ref Display d,int flags);
 [DllImport("gdi32.dll")]static extern int D3DKMTOpenAdapterFromGdiDisplayName(ref Adapter a);
 [DllImport("gdi32.dll")]static extern int D3DKMTQueryAdapterInfo(ref Query q);
 [DllImport("gdi32.dll")]static extern int D3DKMTCloseAdapter(ref int handle);
 public static void Read(Sensors s){
  try{
   var d=new Display{size=Marshal.SizeOf(typeof(Display))};
   for(int i=0;EnumDisplayDevices(null,i,ref d,0);i++){
    if((d.flags&1)==0||!Sensors.Same(d.model,Bench.All[1].Device))continue;
    var a=new Adapter{name=d.name};
    if(D3DKMTOpenAdapterFromGdiDisplayName(ref a)!=0)continue;
    var q=new Query{handle=a.handle,type=62,size=64,data=Marshal.AllocHGlobal(64)};
    try{
     Marshal.Copy(new byte[64],0,q.data,64);
     if(D3DKMTQueryAdapterInfo(ref q)!=0)continue;
     double temp=Marshal.ReadInt32(q.data,56)/10.0;int fan=Marshal.ReadInt32(q.data,48);
     if(temp>0&&temp<150&&s.Gpu==0)s.Gpu=temp;
     if(fan>0&&fan<30000&&s.Fan<0)s.Fan=fan;
     return;
    }finally{Marshal.FreeHGlobal(q.data);D3DKMTCloseAdapter(ref a.handle);}
   }
  }catch{}
 }
}
