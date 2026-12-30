using System;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;

partial class GraphicsTest {
 public static bool Silent=false;
 public static string MemoryResult="",SceneResult="";
 public static IProgress<string> Progress;
 public static double FreeMemory;
 [DllImport(GL)]static extern void glGetIntegerv(int name,out int value);
 [DllImport(GL,EntryPoint="glGetIntegerv")]static extern void GetInts(int name,[Out]int[] values);
 [DllImport("gdi32.dll")]static extern bool SwapBuffers(IntPtr dc);
 delegate void Allocate(int target,IntPtr size,IntPtr data,int usage);
 delegate void Triple(int a,int b,int c);
 delegate void Generate(int n,[Out]int[] values);
 delegate void GetData(int target,IntPtr offset,IntPtr size,[Out]int[] values);
 delegate int Uniform(int program,string name);
 delegate void FloatUniform(int index,float v);
 delegate int Interval(int value);
 static int Program(int type,string code){
  int shader=Fn<CreateShader>("CreateShader")(type);
  var source=Marshal.StringToHGlobalAnsi(code);
  try{Fn<ShaderSource>("ShaderSource")(shader,1,ref source,IntPtr.Zero);}finally{Marshal.FreeHGlobal(source);}
  Fn<SingleArg>("CompileShader")(shader);
  int prog=Fn<CreateProgram>("CreateProgram")();Fn<TwoArgs>("AttachShader")(prog,shader);
  Fn<SingleArg>("LinkProgram")(prog);int ok;Fn<Status>("GetProgramiv")(prog,0x8B82,out ok);
  if(ok!=1)throw new NotSupportedException("OpenGL gölgelendiricisi desteklenmiyor.");
  Fn<SingleArg>("UseProgram")(prog);return prog;
 }
 static double Vram(CancellationToken t){
  MemoryResult="";
  int prog;
  try{
   prog=Program(0x91B9,@"#version 430
layout(local_size_x=256) in;
layout(std430,binding=0) buffer Data {uint values[];};
layout(std430,binding=1) buffer Counter {uint errors;};
uniform int blockIndex,pattern,verifyMode;
void main(){
 uint i=gl_GlobalInvocationID.x;
 uint a=(i+uint(blockIndex)*8388608u)*2654435761u;
 uint v=pattern==0?0x55555555u:pattern==1?0xaaaaaaaau:pattern==2?a:pattern==3?~a:(1u<<(i%32u));
 if(verifyMode==0)values[i]=v;
 else if(values[i]!=v)atomicAdd(errors,1u);
}");
  }catch(NotSupportedException){
   glGetError();double fallback=Textures(t);
   MemoryResult="OpenGL 4.3 yok. "+fallback+" MiB doku geri okuması doğrulandı.";return fallback;
  }
  double available=FreeMemory;
  if(available<=0&&Bench.All[1].Device.Contains("NVIDIA")){
   int kb;glGetIntegerv(0x9049,out kb);if(glGetError()==0)available=kb/1024.0;
  }
  if(available<=0&&Bench.All[1].Device.ToUpperInvariant().Contains("RADEON")){
   var kb=new int[4];GetInts(0x87FB,kb);if(glGetError()==0&&kb[0]>0)available=kb[0]/1024.0;
  }
  int blocks=available>0?(int)Math.Min(511,Math.Floor(available*0.70/32)):8;
  if(blocks<1)throw new Exception("Boş grafik belleği yetersiz.");
  const int target=0x90D2;
  var ids=new int[blocks+1];Fn<Generate>("GenBuffers")(ids.Length,ids);
  var bind=Fn<TwoArgs>("BindBuffer");var alloc=Fn<Allocate>("BufferData");var attach=Fn<Triple>("BindBufferBase");
  var dispatch=Fn<Triple>("DispatchCompute");var barrier=Fn<SingleArg>("MemoryBarrier");var uniform=Fn<Uniform>("GetUniformLocation");
  int block=uniform(prog,"blockIndex"),pattern=uniform(prog,"pattern"),mode=uniform(prog,"verifyMode");
  var set=Fn<TwoArgs>("Uniform1i");var read=Fn<GetData>("GetBufferSubData");
  IntPtr zero=Marshal.AllocHGlobal(4);
  try{
   Marshal.WriteInt32(zero,0);bind(target,ids[blocks]);alloc(target,(IntPtr)4,zero,0x88E8);attach(target,1,ids[blocks]);
  }finally{Marshal.FreeHGlobal(zero);}
  for(int i=0;i<blocks;i++){
   t.ThrowIfCancellationRequested();
   bind(target,ids[i]);alloc(target,(IntPtr)(32*1024*1024),IntPtr.Zero,0x88EA);
   if(glGetError()!=0)throw new Exception("Grafik tamponu ayrılamadı.");
  }
  int[] result=new int[1];
  for(int pass=0;pass<5;pass++){
   set(pattern,pass);
   for(int op=0;op<2;op++){
    set(mode,op);
    if(Progress!=null)Progress.Report((blocks*32)+" MiB GPU belleği   ·   Desen "+(pass+1)+" / 5   ·   "+(op==0?"Yazılıyor":"Doğrulanıyor"));
    for(int j=0;j<blocks;j++){
     t.ThrowIfCancellationRequested();
     int index=op==0?j:blocks-j-1;
     attach(target,0,ids[index]);set(block,index);dispatch(32768,1,1);
     if(j%8==7)glFinish();
    }
    barrier(0x2200);glFinish();
    if(glGetError()!=0)throw new Exception("GPU hesaplama hatası.");
   }
   bind(target,ids[blocks]);read(target,IntPtr.Zero,(IntPtr)4,result);
   if(glGetError()!=0||result[0]!=0)throw new Exception("GPU bellek doğrulaması başarısız. Desen "+(pass+1)+", uyuşmazlık "+(uint)result[0]);
  }
  MemoryResult=(blocks*32)+" MiB GPU tamponunda beş desen doğrulandı. Fiziksel VRAM kapsamı sürücüye bağlı.";
  return blocks*32;
 }
 const string Scene=@"#version 130
uniform float seconds;
float hash(vec2 p){return fract(sin(dot(p,vec2(12.9898,78.233)))*43758.5453);}
float city(vec3 p){
 float cell=floor(p.z/4.);
 float tower=80.;
 for(int k=-1;k<=1;k++){
  float row=cell+float(k);
  vec2 id=vec2(sign(p.x),row);
  float h=2.6+hash(id)*8.;
  float side=abs(p.x)-4.8-hash(id+3.)*1.4;
  float wall=max(abs(side)-1.25,abs(p.z-4.*row-2.)-1.88);
  tower=min(tower,max(wall,p.y-h));
 }
 tower=min(tower,max(8.-abs(p.x),p.y-12.));
 vec2 arch=vec2(abs(length(p.xy-vec2(0,0))-3.6)-.065,abs(mod(p.z,12.)-6.)-.12);
 return min(p.y,min(tower,max(arch.x,arch.y)));
}
vec3 normalAt(vec3 p){
 vec2 e=vec2(.003,0);
 return normalize(vec3(city(p+e.xyy)-city(p-e.xyy),city(p+e.yxy)-city(p-e.yxy),city(p+e.yyx)-city(p-e.yyx)));
}
vec3 trace(vec3 ro,vec3 rd){
 float t=.01;bool hit=false;
 for(int i=0;i<110;i++){float d=city(ro+rd*t);if(t>74.)break;if(d<max(.0003,.0001*t)){hit=true;break;}t+=d*.98;}
 vec3 p=ro+t*rd;
 vec3 sky=mix(vec3(.98,.36,.23),vec3(.045,.035,.22),smoothstep(-.08,.45,rd.y));
 sky+=vec3(1.,.68,.27)*smoothstep(.989,.991,dot(rd,normalize(vec3(.06,.19,1.))));
 if(!hit)return sky;
 vec3 n=normalAt(p);
 vec3 c=vec3(.035,.055,.11)+vec3(.11,.09,.18)*max(0.,dot(n,normalize(vec3(-.7,.5,.4))));
 vec3 cyan=vec3(.08,.92,.93),pink=vec3(1.,.09,.42);
 if(p.y<.04){
  float x=abs(p.x);
  float stripe=abs(x-2.35);
  c+=cyan*(1.-smoothstep(.018,.055,stripe))+.035*cyan/(.1+stripe);
  c+=pink*(1.-smoothstep(.018,.042,abs(x-1.05)))*step(.44,fract(p.z*.22));
  c+=vec3(.13,.07,.16)*pow(1.-abs(rd.y),4.);
 }else if(abs(length(p.xy)-3.6)<.12&&abs(mod(p.z,12.)-6.)<.18){
  c=mix(cyan,pink,step(.5,fract(p.z/24.)));
 }else{
  vec2 uv=vec2(abs(n.x)>.6?p.z:p.x,p.y)*vec2(3.,2.5);
  float lit=step(.55,hash(floor(uv)));
  c+=mix(vec3(.93,.49,.13),cyan,hash(floor(p.xz)))*lit*step(.18,fract(uv.x))*step(.55,fract(uv.y))*.7;
 }
 return mix(c,sky,1.-exp(-t*.028));
}
void main(){
 vec3 sum=vec3(0.);
 for(int sx=0;sx<2;sx++)for(int sy=0;sy<2;sy++){
 vec2 uv=(gl_FragCoord.xy+vec2(float(sx),float(sy))*.5-.25-vec2(480.,270.))/540.;
 vec3 eye=vec3(.56*sin(seconds*.9),1.28+.12*sin(seconds*1.8),seconds*6.);
 vec3 ray=normalize(vec3(uv.x+.045*cos(seconds*.9),uv.y+.07,.88));
 vec3 col=trace(eye,ray);
 if(ray.y<-.025){
  vec3 floorPoint=eye-ray*eye.y/ray.y;
  if(abs(floorPoint.x)<2.9)col=mix(col,trace(floorPoint+vec3(0,.02,0),reflect(ray,vec3(0,1,0))),.24);
 }
 sum+=col;}gl_FragColor=vec4(pow(max(sum*.25,vec3(0)),vec3(.78)),1);
}";
 static double RenderScene(CancellationToken t,Form f,IntPtr dc){
  int prog=Program(0x8B30,Scene);var uniform=Fn<FloatUniform>("Uniform1f");int time=Fn<Uniform>("GetUniformLocation")(prog,"seconds");
  glViewport(0,0,960,540);
  bool stop=false;f.KeyPreview=true;f.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)stop=true;};
  f.FormClosing+=(s,e)=>{e.Cancel=true;stop=true;};
  if(!Silent){f.StartPosition=FormStartPosition.CenterScreen;f.Left=(Screen.PrimaryScreen.WorkingArea.Width-960)/2;f.Top=(Screen.PrimaryScreen.WorkingArea.Height-540)/2;f.Show();}
  bool uncapped=false;
  var addr=wglGetProcAddress("wglSwapIntervalEXT");
  if(addr.ToInt64()>3)uncapped=((Interval)Marshal.GetDelegateForFunctionPointer(addr,typeof(Interval)))(0)!=0;
  uniform(time,0);glRectf(-1,-1,1,1);glFinish();
  byte[] sample=new byte[4];glReadPixels(470,300,1,1,0x1908,0x1401,sample);
  if(glGetError()!=0||sample[0]+sample[1]+sample[2]==0)throw new Exception("3B çıktı doğrulanamadı.");
  if(Silent){
   var pixels=new byte[960*540*4];glReadPixels(0,0,960,540,0x80E1,0x1401,pixels);
   using(var bmp=new System.Drawing.Bitmap(960,540,System.Drawing.Imaging.PixelFormat.Format32bppRgb)){
    var data=bmp.LockBits(new System.Drawing.Rectangle(0,0,960,540),System.Drawing.Imaging.ImageLockMode.WriteOnly,bmp.PixelFormat);
    Marshal.Copy(pixels,0,data.Scan0,pixels.Length);bmp.UnlockBits(data);bmp.RotateFlip(System.Drawing.RotateFlipType.RotateNoneFlipY);
    bmp.Save("scene.png",System.Drawing.Imaging.ImageFormat.Png);
   }
  }
  var times=new List<double>();var sw=Stopwatch.StartNew();double last=0,next=0;
  while(sw.Elapsed.TotalSeconds<6){
   t.ThrowIfCancellationRequested();if(stop)throw new Exception("Sahne kapatıldı.");
   uniform(time,(float)sw.Elapsed.TotalSeconds);glRectf(-1,-1,1,1);glFinish();
   if(!SwapBuffers(dc)||glGetError()!=0)throw new Exception("Kare sunulamadı.");
   Application.DoEvents();
   double now=sw.Elapsed.TotalSeconds;times.Add(now-last);last=now;
   if(now>next&&Progress!=null){if(!Silent)f.Text="PC Mania   •   3B şehir   •   "+(times.Count/now).ToString("N1")+" FPS   •   Esc ile kapat";Progress.Report("960 × 540   ·   "+(times.Count/now).ToString("N1")+" FPS   ·   Esc ile sahneyi kapat");next=now+.25;}
  }
  double fps=times.Count/last;
  double low=1/times.OrderByDescending(v=>v).Take((int)Math.Ceiling(times.Count*.01)).Average();
  SceneResult=String.Format("3B şehir   ·   960 × 540 (4 örnek)   ·   {0:N1} FPS ortalama   ·   En yavaş %1 ortalaması {1:N1} FPS   ·   {2:N1} ms/kare",fps,low,1000/fps)+(uncapped?"":"   ·   VSync açık olabilir");
  return fps;
 }
}
