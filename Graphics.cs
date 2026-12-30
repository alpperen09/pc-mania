using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
partial class GraphicsTest {
 const string GL="opengl32";
 [DllImport("user32")]static extern IntPtr GetDC(IntPtr w);
 [DllImport("user32")]static extern int ReleaseDC(IntPtr w,IntPtr d);
 [DllImport("gdi32")]static extern int ChoosePixelFormat(IntPtr dc,byte[] p);
 [DllImport("gdi32")]static extern bool SetPixelFormat(IntPtr dc,int i,byte[] p);
 [DllImport(GL)]static extern IntPtr wglCreateContext(IntPtr dc);
 [DllImport(GL)]static extern bool wglMakeCurrent(IntPtr dc,IntPtr rc);
 [DllImport(GL)]static extern bool wglDeleteContext(IntPtr rc);
 [DllImport(GL)]static extern IntPtr wglGetProcAddress(string name);
 [DllImport(GL)]static extern IntPtr glGetString(int n);
 [DllImport(GL)]static extern void glViewport(int x,int y,int w,int h);
 [DllImport(GL)]static extern void glRectf(float a,float b,float c,float d);
 [DllImport(GL)]static extern void glFinish();
 [DllImport(GL)]static extern int glGetError();
 [DllImport(GL)]static extern void glReadPixels(int x,int y,int w,int h,int fmt,int type,byte[] pixel);
 delegate int CreateShader(int kind);
 delegate int CreateProgram();
 delegate void ShaderSource(int s,int count,ref IntPtr src,IntPtr len);
 delegate void SingleArg(int a);
 delegate void TwoArgs(int a,int b);
 delegate void Status(int a,int b,out int ok);
 static T Fn<T>(string name)where T:class{
 var p=wglGetProcAddress("gl"+name);
 if(p.ToInt64()<=3)throw new Exception("OpenGL 2.0 gerekli");
 return Marshal.GetDelegateForFunctionPointer(p,typeof(T)) as T;
 }
 [DllImport(GL)]static extern void glBindTexture(int target,int id);
 [DllImport(GL)]static extern void glGenTextures(int n,[Out]int[] ids);
 [DllImport(GL)]static extern void glTexImage2D(int target,int level,int format,int width,int height,int border,int type,int dataType,int[] pixels);
 [DllImport(GL)]static extern void glGetTexImage(int target,int level,int format,int type,[Out]int[] pixels);
 static double Textures(CancellationToken token){
  const int target=0x0DE1,rgba=0x1908,bytes=0x1401;
  var pixels=new int[2048*2048];var ids=new int[16];
  glGenTextures(ids.Length,ids);
  for(int i=0;i<ids.Length;i++){
   token.ThrowIfCancellationRequested();
   MemoryChecks.Verify(pixels,2,i,true);
   glBindTexture(target,ids[i]);
   glTexImage2D(target,0,0x8058,2048,2048,0,rgba,bytes,pixels);
   if(glGetError()!=0)throw new Exception("GPU doku alanı ayrılamadı.");
  }
  glFinish();
  for(int i=ids.Length-1;i>=0;i--){
   token.ThrowIfCancellationRequested();
   Array.Clear(pixels,0,pixels.Length);
   glBindTexture(target,ids[i]);
   glGetTexImage(target,0,rgba,bytes,pixels);
   if(glGetError()!=0)throw new Exception("GPU dokusu okunamadı.");
   MemoryChecks.Verify(pixels,2,i,false);
  }
  return ids.Length*16;
 }
 public static double Run(CancellationToken t,LoadSample sample=null,bool textures=false,bool scene=false){
 using(var f=new Form()){
 f.FormBorderStyle=scene?FormBorderStyle.FixedSingle:FormBorderStyle.None;f.MaximizeBox=false;f.ClientSize=scene?new System.Drawing.Size(960,540):new System.Drawing.Size(512,512);
 var win=f.Handle;var dc=GetDC(win);IntPtr rc=IntPtr.Zero;
 try{
 byte[] pf=new byte[40];pf[0]=40;pf[2]=1;pf[4]=37;pf[9]=32;
 if(!SetPixelFormat(dc,ChoosePixelFormat(dc,pf),pf)||!wglMakeCurrent(dc,rc=wglCreateContext(dc)))throw new Exception("OpenGL başlatılamadı");
 var gpu=Marshal.PtrToStringAnsi(glGetString(0x1F01));
 if(String.IsNullOrEmpty(gpu)||gpu.Contains("GDI Generic")||gpu.Contains("llvmpipe"))throw new Exception("GPU hızlandırması yok");
 Bench.All[1].Device=gpu.Replace("/PCIe/SSE2","");
 if(scene)return RenderScene(t,f,dc);
 if(textures)return Vram(t);
 int shader=Fn<CreateShader>("CreateShader")(0x8B30);
 var src=Marshal.StringToHGlobalAnsi(@"#version 110
 void main(){
 vec2 c=gl_FragCoord.xy/512.0-0.5;
 vec2 z=c;
 for(int i=0;i<96;i++){z=fract(vec2(z.x*z.x-z.y*z.y,2.0*z.x*z.y)+c);}
 gl_FragColor=vec4(z,0.6,1.0);}");
 try{Fn<ShaderSource>("ShaderSource")(shader,1,ref src,IntPtr.Zero);}finally{Marshal.FreeHGlobal(src);}
 Fn<SingleArg>("CompileShader")(shader);
 var prog=Fn<CreateProgram>("CreateProgram")();Fn<TwoArgs>("AttachShader")(prog,shader);
 Fn<SingleArg>("LinkProgram")(prog);int ok;Fn<Status>("GetProgramiv")(prog,0x8B82,out ok);
 if(ok!=1)throw new Exception("Gölgelendirici desteklenmiyor");
 Fn<SingleArg>("UseProgram")(prog);glViewport(0,0,512,512);
 glRectf(-1,-1,1,1);byte[] px=new byte[4];glReadPixels(128,128,1,1,0x1908,0x1401,px);
 if(glGetError()!=0||Math.Abs(px[2]-153)>5)throw new Exception("GPU çıktısı doğrulanamadı");
 var reference=new byte[64*64*4];var actual=new byte[reference.Length];
 if(sample!=null)glReadPixels(120,120,64,64,0x1908,0x1401,reference);
 int batch=8;long frames=0;var sw=Stopwatch.StartNew();
 do{double before=sw.Elapsed.TotalMilliseconds;for(int i=0;i<batch;i++)glRectf(-1,-1,1,1);glFinish();frames+=batch;
 if(sample!=null){
 double ms=sw.Elapsed.TotalMilliseconds-before;
 if(ms<12 && batch<512)batch*=2;
 if(ms>40 && batch>1)batch/=2;
 }t.ThrowIfCancellationRequested();
 if(sample!=null && sample.Add(sw.Elapsed.TotalSeconds,frames*0.262144)){
 glReadPixels(120,120,64,64,0x1908,0x1401,actual);
 for(int k=0;k<actual.Length;k++)if(Math.Abs(actual[k]-reference[k])>2)throw new Exception("GPU görüntüsü değişti");
 if(glGetError()!=0)throw new Exception("OpenGL hatası");
 }
 }while(sw.ElapsedMilliseconds<(sample==null?3000:sample.Duration));
 if(glGetError()!=0)throw new Exception("OpenGL hatası");
 Bench.All[1].Detail="OpenGL · 512 × 512";
 return frames*0.262144/sw.Elapsed.TotalSeconds;
 }finally{if(rc!=IntPtr.Zero){wglMakeCurrent(IntPtr.Zero,IntPtr.Zero);wglDeleteContext(rc);}ReleaseDC(win,dc);}
 }}
}
