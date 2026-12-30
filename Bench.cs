using System;
using System.Management;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using System.Linq;

class Bench {
 public string Name,Device="Bilgi alınamadı",Detail="Bekliyor",Unit,Method;
 public double Reference,Rate;
 public int Score {get{return (int)Math.Round(100*Rate/(Reference+Rate));}}
 public Bench(string n,string u,double r,string m){Name=n;Unit=u;Reference=r;Method=m;}
 public static Bench[] All={
 new Bench("İşlemci","M adım/sn",1000,"Tüm mantıksal çekirdeklerde çift duyarlıklı karmaşık sayı hesabı yapar. Bir adım, z² + c işlemini temsil eder."),
 new Bench("Ekran kartı","MP/sn",500,"OpenGL ile 512 × 512 piksel üzerinde, piksel başına 96 adımlık bir gölgelendirici çalıştırır. Etkin grafik işlemcisini ölçer."),
 new Bench("Bellek","GB/sn",8,"128 MiB boyutunda iki alan arasında tek iş parçacığıyla veri kopyalar ve içeriği doğrular. Hız, kopyalanan bayt sayısına dayanır."),
 new Bench("Depolama","MB/sn",800,"Geçici klasörde 128 MiB veri yazar, sıralı okur ve doğrular. Windows dosya önbelleğini atlar. Puan iki hızın harmonik ortalamasına dayanır.")};
 static string Query(string cls,string prop){
 using(var s=new ManagementObjectSearcher("SELECT "+prop+" FROM "+cls)){
 s.Options.Timeout=TimeSpan.FromSeconds(4);
 foreach(ManagementObject m in s.Get())return Convert.ToString(m[prop]).Trim();
 }return "";
 }
 public static int Modules;
 static string Root=Path.GetPathRoot(Path.GetTempPath());
 public static void Identify(){
 try{All[0].Device=Query("Win32_Processor","Name");}catch{}
 try{All[1].Device=Query("Win32_VideoController","Name");}catch{}
 try{long size=0;int count=0;string speed="";
 using(var s=new ManagementObjectSearcher("SELECT Capacity,ConfiguredClockSpeed FROM Win32_PhysicalMemory"))
 foreach(ManagementObject m in s.Get()){size+=Convert.ToInt64(m["Capacity"]);count++;speed=Convert.ToString(m["ConfiguredClockSpeed"]);}
 Modules=count;if(size>0)All[2].Device=String.Format("{0:0.#} GB  ·  {1} modül",size/1073741824.0,count)+(speed!=""&&speed!="0"?"  ·  "+speed+" MT/sn":"");
 }catch{}
 All[3].Device=Root;
 try{using(var d=new ManagementObject("Win32_LogicalDisk.DeviceID='"+Root.Substring(0,2)+"'"))
 foreach(ManagementObject p in d.GetRelated("Win32_DiskPartition"))
 foreach(ManagementObject disk in p.GetRelated("Win32_DiskDrive")) All[3].Device=Root.Substring(0,2)+"  ·  "+disk["Model"];}catch{}
 }
 public static double Run(int i,CancellationToken t){
 switch(i){case 0:return Cpu(t);case 1:return GraphicsTest.Run(t);case 2:return Ram(t);default:return Disk(t);}
 }
 public static double Cpu(CancellationToken t,LoadSample sample=null){
 int n=Environment.ProcessorCount;if(sample!=null && n>2)n--;long total=0;double[] check=new double[n];
 var sw=Stopwatch.StartNew();
 do{
 Parallel.For(0,n,i=>{
 double x=0.01+i*0.00001,y=0.12;
 for(int k=0;k<2000000;k++){
 double a=x*x-y*y-0.21;
 y=2*x*y+0.4;x=a;
 }check[i]=x+y;
 });
 if(check.Any(v=>Double.IsNaN(v)||Math.Abs(v-0.04218996716418849)>1e-9))throw new Exception("İşlemci sonucu doğrulanamadı");
 total+=n*2000000L;
 if(sample!=null)sample.Add(sw.Elapsed.TotalSeconds,total/1e6);t.ThrowIfCancellationRequested();
 }while(sw.ElapsedMilliseconds<(sample==null?3000:sample.Duration));
 
 if(sample==null)All[0].Detail=n+" mantıksal işlemci";
 return total/1e6/sw.Elapsed.TotalSeconds;
 }
 const int Size=128*1024*1024;
 static double Ram(CancellationToken t){
 var a=new byte[Size];var b=new byte[Size];new Random(42).NextBytes(a);
 Buffer.BlockCopy(a,0,b,0,Size);long bytes=0;var sw=Stopwatch.StartNew();
 do{Buffer.BlockCopy(a,0,b,0,Size);bytes+=Size;t.ThrowIfCancellationRequested();}while(sw.ElapsedMilliseconds<2200);
 sw.Stop();for(int j=0;j<Size;j++)if(a[j]!=b[j])throw new Exception("Kopya doğrulanamadı");
 All[2].Detail="Kopya doğrulandı";return bytes/1e9/sw.Elapsed.TotalSeconds;
 }
 [DllImport("kernel32",CharSet=CharSet.Unicode)]static extern SafeFileHandle CreateFile(string path,uint access,int share,IntPtr sec,int mode,uint flags,IntPtr template);
 [DllImport("kernel32")]static extern IntPtr VirtualAlloc(IntPtr addr,int size,int type,int protect);
 [DllImport("kernel32")]static extern bool VirtualFree(IntPtr addr,int size,int type);
 [DllImport("kernel32")]static extern bool WriteFile(SafeFileHandle h,IntPtr p,int n,out int count,IntPtr o);
 [DllImport("kernel32")]static extern bool ReadFile(SafeFileHandle h,IntPtr p,int n,out int count,IntPtr o);
 [DllImport("kernel32")]static extern bool SetFilePointerEx(SafeFileHandle h,long pos,out long result,int method);
 public static string RandomIO="";
 static string Random4K(SafeFileHandle h,IntPtr p,CancellationToken t){
  var speeds=new string[2];var rng=new Random(16);

  for(int pass=0;pass<2;pass++){
   int ops=0;var watch=Stopwatch.StartNew();
   do{
    t.ThrowIfCancellationRequested();
    int offset=rng.Next(Size/4096)*4096;long pos;int len;
    if(!SetFilePointerEx(h,offset,out pos,0))throw new IOException();
    bool ok=pass==0?ReadFile(h,p+offset,4096,out len,IntPtr.Zero):WriteFile(h,p+offset,4096,out len,IntPtr.Zero);
    if(!ok||len!=4096)throw new IOException();
    ops++;
   }while(watch.ElapsedMilliseconds<1200&&ops<8192);
   double iops=ops/watch.Elapsed.TotalSeconds;
   speeds[pass]=String.Format("{0:N2} MB/sn ({1:N0} IOPS)",iops*0.004096,iops);
  }
  return "4 KiB rastgele QD1   ·   Okuma "+speeds[0]+"   ·   Yazma "+speeds[1];
 }
 static double Disk(CancellationToken t){
 RandomIO="";
 if(new DriveInfo(Root).AvailableFreeSpace<512L*1024*1024)throw new Exception("512 MiB boş alan gerekli");
 const int block=4*1024*1024;
 var p=VirtualAlloc(IntPtr.Zero,Size,0x3000,4);if(p==IntPtr.Zero)throw new OutOfMemoryException();
 try{
 var data=new byte[Size];new Random(7).NextBytes(data);Marshal.Copy(data,0,p,Size);
 using(var h=CreateFile(Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".tmp"),0xC0000000,0,IntPtr.Zero,1,0xA4000000,IntPtr.Zero)){
 if(h.IsInvalid)throw new Exception("Geçici dosya açılamadı");
 var sw=Stopwatch.StartNew();int len;
 for(int j=0;j<Size;j+=block){t.ThrowIfCancellationRequested();if(!WriteFile(h,p+j,block,out len,IntPtr.Zero)||len!=block)throw new IOException();}
 double w=Size/1e6/sw.Elapsed.TotalSeconds;long pos;
 if(!SetFilePointerEx(h,0,out pos,0))throw new IOException();
 Marshal.Copy(new byte[Size],0,p,Size);sw.Restart();
 for(int j=0;j<Size;j+=block){t.ThrowIfCancellationRequested();if(!ReadFile(h,p+j,block,out len,IntPtr.Zero)||len!=block)throw new IOException();}
 double r=Size/1e6/sw.Elapsed.TotalSeconds;
 var buf=new byte[block];for(int j=0;j<Size;j+=block){Marshal.Copy(p+j,buf,0,block);for(int k=0;k<block;k++)if(buf[k]!=data[j+k])throw new Exception("Veri doğrulanamadı");}
 RandomIO=Random4K(h,p,t);
 All[3].Detail=String.Format("Okuma {0:N0} · Yazma {1:N0} MB/sn",r,w);
 return 2/(1/r+1/w);
 }}finally{VirtualFree(p,0,0x8000);}
 }
}

