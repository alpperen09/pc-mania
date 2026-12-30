using System;
using System.Threading;
using System.Runtime.InteropServices;

class MemoryChecks {
 [StructLayout(LayoutKind.Sequential)]
 struct MemoryStatus {
  public uint length,load;
  public ulong total,available,page,freePage,virtualSize,freeVirtual,extended;
 }
 [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
 public static int Target(ulong availableMiB){
  if(availableMiB<512)return 0;
  return (int)Math.Min(32768UL,(availableMiB>=2048?Math.Min(availableMiB-1536,availableMiB*3/4):availableMiB/4)/64*64);
 }
 public static void Verify(int[] data,int pass,int block,bool write){
  unchecked {
   int salt=block*16777619;
   for(int i=0;i<data.Length;i++){
    int expected=pass==0?0x55555555:pass==1?~0x55555555:pass==2?((i*1000003)^salt):pass==3?~((i*1000003)^salt):(1<<(i&31));
    if(write)data[i]=expected;
    else if(data[i]!=expected)throw new InvalidOperationException("Veri uyuşmazlığı. Blok "+(block+1)+", konum "+i+".");
   }
  }
 }
 public static string Ram(CancellationToken token,IProgress<string> progress){
  var m=new MemoryStatus();m.length=(uint)Marshal.SizeOf(m);
  int size=GlobalMemoryStatusEx(ref m)?Target(Math.Min(m.available,m.freePage)>>20):0;
  if(size==0)throw new Exception("Kullanılabilir bellek yetersiz veya ölçülemedi.");
  int[][] data=new int[size/4][];
  try{
  for(int pass=0;pass<5;pass++){
   for(int mode=0;mode<2;mode++){
    progress.Report(size+" MiB RAM   ·   Desen "+(pass+1)+" / 5   ·   "+(mode==0?"Yazılıyor":"Doğrulanıyor"));
    for(int j=0;j<data.Length;j++){
     token.ThrowIfCancellationRequested();
     if(data[j]==null){
      if(j>0&&j%32==0&&GlobalMemoryStatusEx(ref m)&&Math.Min(m.available,m.freePage)<768UL*1024*1024){
       Array.Resize(ref data,j);size=j*4;break;
      }
      data[j]=new int[1024*1024];
     }
     Verify(data[j],pass,j,mode==0);
    }
   }
  }
  return "RAM   ·   "+size+" MiB üzerinde beş desen doğrulandı. Toplam fiziksel bellek "+(m.total>>20)+" MiB.";
  }finally{Array.Clear(data,0,data.Length);GC.Collect();}
 }
}
