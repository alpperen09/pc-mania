using System;
using System.Linq;
using System.Collections.Generic;
using System.Management;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

static class Smart {
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern SafeFileHandle CreateFile(string name,uint access,int share,IntPtr sa,int mode,uint flags,IntPtr template);
 [DllImport("kernel32.dll",SetLastError=true)]
 static extern bool DeviceIoControl(SafeFileHandle h,uint code,byte[] input,int inputLength,[Out] byte[] output,int size,out int count,IntPtr overlapped);
 static byte[] Nvme(int index){
  using(var h=CreateFile(@"\\.\PhysicalDrive"+index,0,3,IntPtr.Zero,3,0,IntPtr.Zero)){
   if(h.IsInvalid)return null;
   foreach(int property in new[]{50,49}){
    var query=new byte[560];var result=new byte[560];int count;
    Buffer.BlockCopy(new int[]{property,0,3,2,2,0,40,512},0,query,0,32);
    if(!DeviceIoControl(h,0x2D1400,query,query.Length,result,result.Length,out count,IntPtr.Zero)||count<560)continue;
    if(BitConverter.ToInt32(result,24)!=40||BitConverter.ToInt32(result,28)<512||BitConverter.ToInt32(result,8)!=3)continue;
    var page=result.Skip(48).ToArray();
    if(page.Any(v=>v!=0)&&page.Any(v=>v!=255))return page;
   }
  }return null;
 }
 public static string DecodeNvme(byte[] data,ref bool warning){
  if(data==null||data.Length<512)throw new ArgumentException();
  Func<int,ulong> val=i=>BitConverter.ToUInt64(data,i);
  int c=BitConverter.ToUInt16(data,1)-273;
  if(data[0]!=0||data[5]>=100||val(160)>0||data[3]<data[4])warning=true;
  return String.Format("NVMe SMART   ·   {0}Aşınma %{1}   ·   Yedek %{2}   ·   Kritik uyarı 0x{3:X2}\n{4:N0} saat   ·   {5:N1} TB yazma   ·   {6:N1} TB okuma   ·   {7} medya hatası   ·   {8} beklenmeyen kapanma",
   c>0&&c<150?c+" °C   ·   ":"",data[5],data[3],data[0],val(128),val(48)*0.000000512,val(32)*0.000000512,val(160),val(144));
 }
 static byte[] AtaFallback(int index,ref bool warning,ref bool denied){
  using(var h=CreateFile(@"\\.\PhysicalDrive"+index,0x80000000,3,IntPtr.Zero,3,0,IntPtr.Zero)){
   int count;var page=new byte[516];
   if(h.IsInvalid||!DeviceIoControl(h,0x2D1100,null,0,page,page.Length,out count,IntPtr.Zero)){
    denied|=Marshal.GetLastWin32Error()==5;return null;
   }
   if(count<516)return null;
   if(BitConverter.ToInt32(page,0)!=0)warning=true;
   return page.Skip(4).ToArray();
  }
 }
 public static string DecodeAta(byte[] data,ref bool warning){
  if(data==null||data.Length<362)return "";
  var labels=new Dictionary<int,string>{{5,"Yeniden eşlenen sektör"},{9,"Çalışma saati"},{12,"Açılış"},{187,"Bildirilen hata"},{194,"Sıcaklık °C"},{197,"Bekleyen sektör"},{198,"Düzeltilemeyen sektör"},{199,"CRC hatası"}};
  var lines=new List<string>();
  for(int i=2;i<362;i+=12){
   int id=data[i];if(!labels.ContainsKey(id))continue;
   long number=0;for(int k=5;k>=0;k--)number=number*256+data[i+5+k];
   if(id==194)number=data[i+5];
   if((id==5||id==187||id==197||id==198)&&number>0)warning=true;
   lines.Add(labels[id]+" "+number);
  }return lines.Count==0?"":"ATA SMART (ham)   ·   "+String.Join("   ·   ",lines);
 }
 public static string Read(ref bool warning){bool denied;return Read(ref warning,out denied);}
 public static string Read(ref bool warning,out bool denied){
  denied=false;bool wmiDenied=false;
  var output=new List<string>();var ata=new Dictionary<string,byte[]>(StringComparer.OrdinalIgnoreCase);
  try{using(var q=new ManagementObjectSearcher(@"root\wmi","SELECT InstanceName,VendorSpecific FROM MSStorageDriver_FailurePredictData")){
   q.Options.Timeout=TimeSpan.FromSeconds(3);
   foreach(ManagementObject d in q.Get())ata[d["InstanceName"].ToString()]=(byte[])d["VendorSpecific"];
  }}catch(UnauthorizedAccessException){wmiDenied=true;}
  catch(ManagementException e){wmiDenied=e.ErrorCode==ManagementStatus.AccessDenied;}
  catch(System.Runtime.InteropServices.COMException e){wmiDenied=e.ErrorCode==unchecked((int)0x80070005);}
  catch{}
  try{using(var q=new ManagementObjectSearcher("SELECT Index,Model,PNPDeviceID,InterfaceType FROM Win32_DiskDrive")){
   q.Options.Timeout=TimeSpan.FromSeconds(3);
   foreach(ManagementObject d in q.Get()){
    int n=Convert.ToInt32(d["Index"]);string result="";
    try{
     var bytes=Nvme(n);
     if(bytes!=null)result=DecodeNvme(bytes,ref warning);
     else{
      string id=Convert.ToString(d["PNPDeviceID"]);
      var page=ata.FirstOrDefault(k=>k.Key.StartsWith(id+"_",StringComparison.OrdinalIgnoreCase)).Value;
      if(page==null&&Convert.ToString(d["InterfaceType"])=="IDE")page=AtaFallback(n,ref warning,ref denied);
      result=DecodeAta(page,ref warning);
      if(result==""&&wmiDenied&&Convert.ToString(d["InterfaceType"])=="IDE")denied=true;
     }
    }catch{}
    output.Add("Disk "+n+" · "+d["Model"]+"   ·   "+(result==""?"SMART verisi alınamadı.":result));
   }
  }}catch{}
  return output.Count>0?String.Join("\n",output):"SMART bilgisi okunamadı.";
 }
}
