using System;
using System.IO;
using System.Linq;
using System.Management;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Text;
using System.Globalization;

class LoadSample {
 public readonly int Duration;
 public LoadSample(int seconds=60){Duration=seconds*1000;}
 double time,work;
 public List<double> Rates=new List<double>();
 public bool Add(double now,double total){
 if(now-time<2.95)return false;
 lock(Rates)Rates.Add((total-work)/(now-time));time=now;work=total;return true;
 }
 public string Describe(int index,out bool drop){
 drop=false;
 if(Rates.Count<6)return "Yeterli örnek alınamadı.";
 double first=Rates.Take(3).Average(),last=Rates.Skip(Rates.Count-3).Average();
 double change=(last/first-1)*100;
 drop=change<=-15;
 return String.Format("{0}   {1:N0} → {2:N0} {3}   ({4:+0.0;-0.0;0}%)",Bench.All[index].Name,first,last,Bench.All[index].Unit,change);
 }
}

class Inspection {
 public int Seconds=60;
 public Sensors Monitor=null;
 public string SceneInfo="",SmartInfo="",Throttle="";
 public async Task SceneTest(CancellationToken token,IProgress<string> progress){
  GraphicsTest.Progress=progress;
  try{
   await Task.Run(()=>GraphicsTest.Run(token,null,false,true));
   SceneInfo=GraphicsTest.SceneResult;
  }catch(OperationCanceledException){SceneInfo="3B sahne durduruldu.";}
  catch(Exception e){SceneInfo="3B sahne ölçülemedi. "+e.Message;Warning=true;}
  finally{GraphicsTest.Progress=null;}
 }
 public LoadSample[] Samples;
 public string RamCheck="",TextureCheck="",StorageDetails="";
 public bool Completed;
 public async Task CheckMemory(CancellationToken token,IProgress<string> progress){
  RamCheck="RAM deseni kontrolü tamamlanmadı.";
  TextureCheck="GPU doku kontrolü yapılmadı.";
  try{RamCheck=await Task.Run(()=>MemoryChecks.Ram(token,progress));}
  catch(OperationCanceledException){return;}
  catch(Exception e){RamCheck="RAM kontrolü başarısız. "+e.Message;Warning=true;}
  if(token.IsCancellationRequested||Bench.All[1].Rate<=0)return;
  progress.Report("GPU belleği hazırlanıyor…");
  GraphicsTest.Progress=progress;
  GraphicsTest.FreeMemory=Monitor==null?0:Monitor.Free;
  try{
   await Task.Run(()=>GraphicsTest.Run(token,null,true));
   TextureCheck="GPU   ·   "+GraphicsTest.MemoryResult;
  }catch(OperationCanceledException){}
  catch(Exception e){TextureCheck="GPU bellek kontrolü başarısız. "+e.Message;Warning=true;}finally{GraphicsTest.Progress=null;}
 }
 public DateTime Started=DateTime.UtcNow;
 public string Strong="—",Weak="—",Gap="—",Advice="",Load="Birleşik yük testi seçilmedi.",Temp="GPU sıcaklığı okunamadı.",Events="",Battery="";
 public bool Warning;
 public List<string> Disks=new List<string>();
 public string Health {get{return String.Join("\n",new[]{SceneInfo,Bench.RandomIO,RamCheck,TextureCheck,Load,Temp,Throttle,Events,Battery}.Concat(Disks).Concat(new[]{SmartInfo,StorageDetails}).Where(x=>x!=""));}}
 public string Text {get{return "En yüksek    "+Strong+"\nEn düşük    "+Weak+"\nPuan farkı    "+Gap+"\n"+Advice+"\n\n"+Health;}}
 public void Analyze(){
 var a=Bench.All;
 if(a.Any(b=>b.Rate<=0)){Advice="Eksik ölçüm var. Karşılaştırma için dört testi de tamamla.";return;}
 int lo=a.Min(b=>b.Score),hi=a.Max(b=>b.Score);
 Func<int,string> names=n=>String.Join(" + ",a.Where(b=>b.Score==n).Select(b=>b.Name))+" · "+n;
 Gap=(hi-lo)+" puan";
 if(hi==lo){Strong=Weak="Tümü eşit · "+hi;Advice="Puanlar eşit. Gerçek darboğazı belirlemek için kullanacağın uygulamayı dene.";return;}
 Strong=names(hi);Weak=names(lo);
 if(hi-lo<6)Advice="Puanlar birbirine yakın. Bu ölçümlerde belirgin bir zayıf halka görünmüyor.";
 else if(a.Count(b=>b.Score==lo)>1)Advice="En düşük puanı paylaşan parçaları kullanacağın programlarda birlikte kontrol et.";
 else if(a[0].Score==lo)Advice="İşlemci yoğun işlerde ve yüksek kare hızı hedefinde CPU kullanımını kontrol et.";
 else if(a[1].Score==lo)Advice="Oyun ve 3B işlerde ekran kartı sınırlayabilir. Test edilen GPU’nun ilandaki modelle eşleştiğini kontrol et.";
 else if(a[2].Score==lo)Advice=Bench.Modules==1?"Bellek kopyalama hızı geride. Tek modül algılandı. İkinci modül desteğini ve boş yuva olup olmadığını sor.":"Bellek kopyalama hızı geride. Modül yerleşimini ve yapılandırılmış hızı kontrol et.";
 else Advice="Dosya aktarımı ve yükleme süreleri sınırlayıcı olabilir. Test edilen sürücünün ilandaki diskle eşleştiğini kontrol et.";
 Advice+=" Gerçek darboğaz kullanımına bağlıdır.";
 }
 void ReadDisks(){
 try{using(var q=new ManagementObjectSearcher(@"root\Microsoft\Windows\Storage","SELECT DeviceId,FriendlyName,Size,HealthStatus FROM MSFT_PhysicalDisk")){
 q.Options.Timeout=TimeSpan.FromSeconds(4);
 foreach(ManagementObject d in q.Get()){
 int n=d["HealthStatus"]==null?-1:Convert.ToInt32(d["HealthStatus"]);
 if(n==1||n==2)Warning=true;
 Disks.Add("Disk "+d["DeviceId"]+"   ·   "+d["FriendlyName"]+"   ·   "+(Convert.ToDouble(d["Size"])/1e9).ToString("N0")+" GB   ·   Windows durumu "+(n==0?"sağlıklı":n==1?"uyarı":n==2?"sağlıksız":"bilinmiyor"));
 }}}catch{}
 if(Disks.Count==0)Disks.Add("Windows disk sağlığı bilgisi alınamadı.");
 }
 void ReadBattery(){
 try{
 using(var q=new ManagementObjectSearcher("SELECT Name FROM Win32_Battery"))if(q.Get().Count==0)return;
 Battery="Pil kapasite bilgisi okunamadı.";
 var design=new Dictionary<string,double>();
 using(var q=new ManagementObjectSearcher(@"root\wmi","SELECT * FROM BatteryStaticData"))
 foreach(ManagementObject b in q.Get())design[Convert.ToString(b["InstanceName"])]=Convert.ToDouble(b["DesignedCapacity"]);
 var parts=new List<string>();
 using(var q=new ManagementObjectSearcher(@"root\wmi","SELECT * FROM BatteryFullChargedCapacity"))
 foreach(ManagementObject b in q.Get()){
 double max,full=Convert.ToDouble(b["FullChargedCapacity"]);
 if(design.TryGetValue(Convert.ToString(b["InstanceName"]),out max)&&max>0&&full>0&&full<max*1.5&&max<uint.MaxValue)
 parts.Add("Pil   ·   Tam dolum kapasitesi tasarım değerinin %"+(100*full/max).ToString("N0")+"’i");
 }
 if(parts.Count>0)Battery=String.Join("\n",parts);
 }catch{Battery="Pil bilgisi alınamadı.";}
 }
 void ReadEvents(){
 try{
 string start=Started.ToString("yyyy-MM-ddTHH:mm:ss.fffZ",CultureInfo.InvariantCulture);
 string filter="*[System[TimeCreated[@SystemTime >= '"+start+"'] and ((Provider[@Name='Microsoft-Windows-WHEA-Logger'] and (Level=1 or Level=2 or Level=3)) or (Provider[@Name='Display'] and EventID=4101))]]";
 int hardware=0,display=0;
 using(var reader=new EventLogReader(new EventLogQuery("System",PathType.LogName,filter))){
 EventRecord item;while((item=reader.ReadEvent())!=null)using(item){if(item.ProviderName=="Display")display++;else hardware++;}
 }
 Events="Test sırasında Windows kayıtları   ·   "+hardware+" WHEA uyarısı/hatası   ·   "+display+" ekran sürücüsü sıfırlaması";
 if(hardware+display>0){Warning=true;Events+=". Olay Görüntüleyicisi’ni incele.";}
 }catch{Events="Windows donanım olayları okunamadı.";}
 }
 void ReadStorageDetails(){
  var lines=new List<string>();
  try{using(var q=new ManagementObjectSearcher(@"root\Microsoft\Windows\Storage","SELECT * FROM MSFT_StorageReliabilityCounter")){
   q.Options.Timeout=TimeSpan.FromSeconds(3);
   foreach(ManagementObject d in q.Get()){
    var fields=new List<string>();
    string[] keys={"Temperature","PowerOnHours","Wear","ReadErrorsUncorrected","WriteErrorsUncorrected"};
    string[] labels={"Sıcaklık ","Çalışma saati ","Aşınma %","Düzeltilemeyen okuma ","Düzeltilemeyen yazma "};
    for(int i=0;i<keys.Length;i++){
     if(d[keys[i]]==null)continue;
     var v=Convert.ToUInt64(d[keys[i]]);
     if(i==0&&v==0)continue;
     if(i>=3&&v>0)Warning=true;
     fields.Add(labels[i]+v+(i==0?" °C":""));
    }
    if(fields.Count>0)lines.Add("Disk "+d["DeviceId"]+"   ·   "+String.Join("   ·   ",fields));
   }
  }}catch{}
  StorageDetails=String.Join("\n",lines);
 }
 public void HealthCheck(){ReadDisks();SmartInfo=Smart.Read(ref Warning);ReadStorageDetails();ReadBattery();ReadEvents();}
 public async Task Stress(CancellationToken t,Action<string> show){
 var samples=Samples=new[]{new LoadSample(Seconds),new LoadSample(Seconds)};
 Load="Birleşik yük testi durduruldu.";
 using(var link=CancellationTokenSource.CreateLinkedTokenSource(t))
 using(var sensor=new NvidiaSensor()){
 var token=link.Token;
 int usageCount=0;double usageSum=0;
 Throttle="Doğrudan ısıl kısıtlama bilgisi alınamadı.";
 var sw=Stopwatch.StartNew();
 var work=Enumerable.Range(0,2).Select(i=>Task.Factory.StartNew(()=>{
 try{if(i==0)Bench.Cpu(token,samples[i]);else GraphicsTest.Run(token,samples[i]);}
 catch{link.Cancel();throw;}
 },token,TaskCreationOptions.LongRunning,TaskScheduler.Default)).ToArray();
 var both=Task.WhenAll(work);
 while(!both.IsCompleted){
 int temp=sensor.Read();sensor.SampleUsage();
 sensor.CheckThermal();
 if(Monitor!=null){
  await Task.Run(()=>Monitor.Poll());
  if(temp>0&&Monitor.Gpu==0)Monitor.Gpu=temp;
  Monitor.Record();Temp=Monitor.Summary;
  if(Monitor.Usage>=0){usageSum+=Monitor.Usage;usageCount++;}
  if(Monitor.AtLimit||Monitor.Thermal||sensor.Thermal){
   Warning=true;Throttle=Monitor.AtLimit?"CPU termal sınıra ulaştı.":sensor.Thermal?"NVIDIA sürücüsü ısıl hız kısıtlaması bildirdi.":"Isıl hız kısıtlaması bildirildi.";
   Load="Isıl uyarı nedeniyle birleşik yük durduruldu.";link.Cancel();
  }else if(sensor.HasReasons)Throttle="GPU sürücüsü örneklerde ısıl kısıtlama bildirmedi. CPU kısıtlaması doğrulanamadı.";
 }
 show("CPU + GPU   ·   "+Math.Min(Seconds,(int)sw.Elapsed.TotalSeconds)+" / "+Seconds+" sn"+(temp>0?"   ·   GPU "+temp+" °C":""));
 if(Monitor==null&&sensor.Peak>0)Temp="Ölçülen en yüksek GPU sıcaklığı "+sensor.Peak+" °C.";
 if(sensor.Limit>0 && temp>=sensor.Limit){Throttle="GPU termal sınırı algılandı.";link.Cancel();Warning=true;Load="GPU sürücüsünün yavaşlama sıcaklığına ulaşıldı. Test durduruldu.";}
 await Task.WhenAny(both,Task.Delay(800));
 }
 try{await both;t.ThrowIfCancellationRequested();}
 catch(OperationCanceledException){return;}
 catch(Exception e){Warning=true;Load="Birleşik yük testi başarısız. "+e.Message;return;}
 bool cpu,gpu;
 Completed=true;Load=Seconds+" sn CPU + GPU yükü   ·   İlk ve son 9 sn ortalamaları\n"+samples[0].Describe(0,out cpu)+"      "+samples[1].Describe(1,out gpu);
 int utilization=sensor.Count>0?sensor.Usage:usageCount>0?(int)(usageSum/usageCount):-1;
 if(utilization<0)Load+="\nGPU kullanım verisi alınamadı.";
 if(utilization>=0){
 Load+="\nOrtalama GPU kullanımı %"+utilization+" (sistem genelinde).";
 if(utilization<80){Warning=true;Load+=" GPU yükü sınırlı kaldı. Tam yükte kararlılık değerlendirilmedi.";}
 }
 if(cpu&&Monitor!=null&&Monitor.PeakCpu>0)Throttle+="\nCPU hızı geriledi. Isıl veya güç kaynaklı kısıtlama olası, nedeni doğrulanmadı.";
 if(gpu&&!sensor.HasReasons&&Monitor!=null&&Monitor.PeakGpu>0)Throttle+="\nGPU hızı geriledi. Isıl veya güç kaynaklı kısıtlama olası, nedeni doğrulanmadı.";
 if(cpu||gpu){Warning=true;Load+="\nEn az %15 hız kaybı var. Güç ayarlarını, soğutmayı ve arka plan yükünü kontrol edip testi tekrarla.";}
 }
 }
}
class NvidiaSensor:IDisposable {
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 [DllImport("nvml.dll")]static extern int nvmlInit_v2();
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 [DllImport("nvml.dll")]static extern int nvmlShutdown();
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 [DllImport("nvml.dll")]static extern int nvmlDeviceGetCount_v2(out int n);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 [DllImport("nvml.dll")]static extern int nvmlDeviceGetHandleByIndex_v2(int i,out IntPtr h);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 [DllImport("nvml.dll")]static extern int nvmlDeviceGetName(IntPtr h,StringBuilder s,int n);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 [DllImport("nvml.dll")]static extern int nvmlDeviceGetTemperature(IntPtr h,int type,out int value);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 [DllImport("nvml.dll")]static extern int nvmlDeviceGetTemperatureThreshold(IntPtr h,int type,out int value);
 IntPtr device;bool ready;public int Peak,Limit,Count,Sum;
 [StructLayout(LayoutKind.Sequential)]struct Util{public uint gpu,memory;}
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 [DllImport("nvml.dll")]static extern int nvmlDeviceGetUtilizationRates(IntPtr h,out Util value);
 public void SampleUsage(){
 try{Util u;if(device!=IntPtr.Zero&&nvmlDeviceGetUtilizationRates(device,out u)==0&&u.gpu<=100){Sum+=(int)u.gpu;Count++;}}catch{}
 }
 public int Usage {get{return Count>0?Sum/Count:-1;}}
 public NvidiaSensor(){
 try{
 if(nvmlInit_v2()!=0)return;ready=true;int n;
 if(nvmlDeviceGetCount_v2(out n)!=0)return;
 for(int i=0;i<n;i++){
 IntPtr h;var name=new StringBuilder(128);
 if(nvmlDeviceGetHandleByIndex_v2(i,out h)==0&&nvmlDeviceGetName(h,name,128)==0&&Bench.All[1].Device.Equals(name.ToString(),StringComparison.OrdinalIgnoreCase)){
 if(device!=IntPtr.Zero){device=IntPtr.Zero;return;}device=h;
 }}
 int limit;if(device!=IntPtr.Zero&&nvmlDeviceGetTemperatureThreshold(device,1,out limit)==0)Limit=limit;
 }catch{}
 }
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 [DllImport("nvml.dll")]static extern int nvmlDeviceGetCurrentClocksThrottleReasons(IntPtr h,out ulong flags);
 public bool Thermal,HasReasons;
 public void CheckThermal(){
  try{ulong flags;if(device!=IntPtr.Zero&&nvmlDeviceGetCurrentClocksThrottleReasons(device,out flags)==0){
   HasReasons=true;Thermal|=(flags&0x60UL)!=0;
  }}catch{}
 }
 public int Read(){try{int v;if(device!=IntPtr.Zero&&nvmlDeviceGetTemperature(device,0,out v)==0){Peak=Math.Max(v,Peak);return v;}}catch{}return 0;}
 public void Dispose(){try{if(ready)nvmlShutdown();}catch{}}
}

