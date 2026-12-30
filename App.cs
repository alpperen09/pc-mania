using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Shapes;
using System.Threading;
using System.Threading.Tasks;
using System.Reflection;
using System.Text;
using System.Globalization;
using System.IO;
using Path=System.Windows.Shapes.Path;
partial class App {
 static Window w;
 static T Get<T>(string s)where T:class{return w.FindName(s) as T;}
 static Brush Ink(string s){return (Brush)new BrushConverter().ConvertFromString(s);}
 static string[] colors={"#72C1FF","#BEA3FF","#59E3BB","#FFB166"};
 static Card[] cards=new Card[4];
 static CancellationTokenSource cancel;
 static string summary,stamp,verdictText;static Inspection info;
 static string Methods(){
 return "PC Mania v"+Release.Version+"  •  Puanlama\n\nHer puan = 100 × ölçülen hız / (ölçülen hız + referans hız). Sonuç en yakın tam sayıya yuvarlanır. Genel puan dört puanın eşit ağırlıklı ortalamasıdır. Eksik test varsa genel puan verilmez.\n\nReferanslar uygulamaya özgü sabitlerdir. 50 puan referans hıza eşittir. Puanlar pazar yüzdeliği veya sağlık göstergesi değildir.\n\n"+String.Join("\n\n",Bench.All.Select(b=>b.Name+"  ·  "+b.Reference+" "+b.Unit+"\n"+b.Method))+"\n\nPuanlar kısa ölçümlere dayanır. Satın alma testi ayrıca CPU ve GPU’yu seçilen süre boyunca birlikte çalıştırır. İlk ve son üç hız örneği karşılaştırılır. %15 düşüş uygulamanın uyarı eşiğidir. Windows disk durumu tam SMART taraması değildir. Sensör kapsamı donanıma bağlıdır. Ek testler puanı değiştirmez.";
 }
 static string Report(){
 return "PC Mania  •  "+stamp+"\r\n"+summary+"\r\n"+verdictText+"\r\n\r\n"+info.Text.Replace("\n","\r\n")+"\r\n\r\n"+String.Join("\r\n\r\n",Bench.All.Select(b=>b.Name+"  ·  "+b.Device+"\r\n"+(b.Rate>0?b.Score+"/100  ·  "+b.Rate.ToString("N2")+" "+b.Unit+"  ·  ":"")+b.Detail))+"\r\n\r\n"+Methods().Replace("\n","\r\n");
 }
 static void Save(){
 var d=new Microsoft.Win32.SaveFileDialog{FileName="PC-Mania-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"),Filter="Metin dosyası|*.txt"};
 if(d.ShowDialog(w)==true)try{File.WriteAllText(d.FileName,Report(),Encoding.UTF8);Get<TextBlock>("Status").Text="Rapor kaydedildi";}catch(Exception e){Sheet("Kayıt başarısız",e.Message);}
 }
 static int minutes=1;
 static void Group(string label,params string[] lines){
  var body=String.Join("\n",lines.Where(v=>!String.IsNullOrWhiteSpace(v)));
  if(body.Length==0)return;
  var panel=new StackPanel();
  Get<StackPanel>("HealthGroups").Children.Add(new Border{Child=panel,Style=(Style)w.FindResource("Surface"),Margin=new Thickness(0,10,0,0)});
  var title=CopyLine(label,"#F0F4FF",18,true);
  title.Margin=new Thickness(0,0,0,10);panel.Children.Add(title);
  foreach(var line in body.Split('\n')){
   bool alert=new[]{"alınamadı","başarısız","durduruldu","sağlıksız","uyarı.","geriledi","ölçülemedi","hız kaybı","sınırlı kaldı","ulaşıldı","kısıtlaması bildirdi"}.Any(v=>line.Contains(v));
   var text=CopyLine(line,alert?"#FFC48D":"#BACBDD",14);
   text.LineHeight=23;panel.Children.Add(text);
  }
 }
 static void Plot(){
  if(info.Samples==null)return;
  Get<Border>("PlotPanel").Visibility=Visibility.Visible;
  Get<TextBlock>("PlotCaption").Text="Yaklaşık 3 sn aralıklarla   ·   Her grafik 0 ile kendi zirvesi arasında";
  for(int i=0;i<2;i++){
   string key=i==0?"Cpu":"Gpu";
   var rates=info.Samples[i].Rates;double[] values;
   lock(rates)values=rates.ToArray();
   var label=Get<TextBlock>(key+"Rate");
   var line=Get<Polyline>(key+"Line");line.Points=new PointCollection();
   label.Text=Bench.All[i].Name+"   ·   İlk örnek bekleniyor…";
   var fill=Get<Polygon>(key+"Fill");fill.Points.Clear();
   if(values.Length==0)continue;
   double max=values.Max();
   label.Text=String.Format("{0}   ·   Son {1:N0}   ·   Zirve {2:N0} {3}",Bench.All[i].Name,values.Last(),max,Bench.All[i].Unit);
   for(int k=0;k<values.Length;k++)line.Points.Add(new Point(2+416.0*k/Math.Max(1,values.Length-1),71-67*values[k]/max));
   fill.Points=new PointCollection(line.Points);fill.Points.Add(new Point(418,74));fill.Points.Add(new Point(2,74));
  }
 }
 static async Task Run(bool full=true){
 var start=Get<Button>("Start");var action=Get<TextBlock>("Action");
 if(cancel!=null){cancel.Cancel();start.IsEnabled=false;action.Text="Durduruluyor…";return;}
 Get<Button>("Compare").IsEnabled=Get<Button>("Pixel").IsEnabled=false;
 info=new Inspection{Seconds=minutes*60};
 Get<Border>("PlotPanel").Visibility=Visibility.Collapsed;
 Get<Button>("Up").Visibility=Get<Button>("SummaryLink").Visibility=Visibility.Collapsed;
 Get<StackPanel>("Options").Visibility=Visibility.Collapsed;Get<StackPanel>("Results").Visibility=Visibility.Collapsed;
 Get<ScrollViewer>("Scroll").ScrollToTop();Get<Button>("Quick").Visibility=Visibility.Collapsed;
 Bench.RandomIO="";info.Temp="Yük sıcaklıkları ölçülmedi.";
 if(full)info.Load="Birleşik yük testi çalıştırılamadı.";
 cancel=new CancellationTokenSource();var t=cancel.Token;
 Get<Button>("Save").IsEnabled=false;action.Text="Testi durdur";Get<Path>("Play").Data=Geometry.Parse("M0,0 H12 V12 H0 Z");
 Get<TextBlock>("Tip").Text="Testi istediğin zaman durdurabilirsin. Tamamlanan ölçümler raporda kalır.";
 Get<Ellipse>("Dot").Fill=Ink("#6ABFFF");Get<TextBlock>("Phase").Foreground=Ink("#A6D9FF");
 Ring(-1);int done=0;
 for(int i=0;i<4;i++){Bench.All[i].Rate=0;Bench.All[i].Detail="Sırada";cards[i].Refresh(i);}
 for(int i=0;i<4;i++){
 var b=Bench.All[i];if(t.IsCancellationRequested){b.Detail="Atlandı";cards[i].Refresh(i);continue;}
 Phase(full?"Satın alma testi":"Hızlı test",i,full?8:5);
 Get<TextBlock>("Headline").Text=b.Name+" test ediliyor";
 Get<TextBlock>("Sub").Text="Test sürerken diğer uygulamaları kullanma.";
 Get<TextBlock>("Status").Text=(i+1)+" / 4   •   "+b.Name;
 b.Detail="Ölçülüyor…";cards[i].Refresh(i);
 try{int idx=i;double v=await Task.Run(()=>Bench.Run(idx,t));t.ThrowIfCancellationRequested();b.Rate=v;done++;}
 catch(OperationCanceledException){b.Detail="Durduruldu";}
 catch(Exception e){b.Detail="Ölçülemedi · "+e.Message;}
 cards[i].Refresh(i);
 }
 if(full&&!t.IsCancellationRequested){
  Phase("Sensörler ve bellek",4,8);
  Get<TextBlock>("Headline").Text="Sensörler hazırlanıyor";
  Get<TextBlock>("Sub").Text="CPU ve GPU algılanıyor…";
  info.Monitor=new Sensors();await Task.Run(()=>info.Monitor.Open());
  Get<TextBlock>("Headline").Text="Bellek kontrolü";
  Get<TextBlock>("Status").Text="RAM ve GPU bellek doğrulaması";
  var progress=new Progress<string>(msg=>Get<TextBlock>("Sub").Text=msg);
  await info.CheckMemory(t,progress);
  if(!t.IsCancellationRequested&&Bench.All[1].Rate>0){
   Phase("Grafik performansı",5,8);
   Get<TextBlock>("Headline").Text="3B şehir testi";
   Get<TextBlock>("Sub").Text="Gerçek zamanlı çizim hızı ölçülüyor…";
   await info.SceneTest(t,progress);
  }
 }
 if(full&&!t.IsCancellationRequested&&Bench.All[0].Rate>0&&Bench.All[1].Rate>0){
 Get<TextBlock>("Headline").Text="Birleşik yük testi";
 Get<TextBlock>("Status").Text=minutes+" dk birlikte yük   ·   Canlı sensörler";
 info.Temp="GPU sıcaklığı okunamadı.";
 var elapsed=System.Diagnostics.Stopwatch.StartNew();
 await info.Stress(t,msg=>{Phase("Kararlılık",6,8,Math.Min(1,elapsed.Elapsed.TotalSeconds/info.Seconds));Get<TextBlock>("Sub").Text=msg;Get<TextBlock>("SensorTitle").Text="Canlı sensörler";Get<TextBlock>("Telemetry").Text=info.Monitor.Present;Plot();});Plot();
 Get<TextBlock>("SensorTitle").Text="En yüksek değerler";Get<TextBlock>("Telemetry").Text=info.Monitor.Summary.Split('\n')[0].Replace("Zirve   ·   ","");
 }
 if(info.Monitor!=null)await Task.Run(()=>info.Monitor.Dispose());
 start.IsEnabled=false;
 if(!t.IsCancellationRequested)Phase("Son kontroller",full?7:4,full?8:5);
 Get<TextBlock>("Headline").Text="Sistem kontrol ediliyor";
 Get<TextBlock>("Sub").Text="Disk, pil ve Windows olay kayıtları";
 await Task.Run(()=>info.HealthCheck());
 info.Analyze();
 if(t.IsCancellationRequested)info.Load="Test durduruldu. "+info.Load;
 Get<TextBlock>("Strong").Text=info.Strong;Get<TextBlock>("Weak").Text=info.Weak;
 Get<TextBlock>("Gap").Text=info.Gap;Get<TextBlock>("Advice").Text=info.Advice;
 Get<StackPanel>("HealthGroups").Children.Clear();
 Group("Bellek ve 3B performans",info.SceneInfo,info.RamCheck,info.TextureCheck);
 Group("Kararlılık ve sıcaklık",info.Load,info.Temp,info.Throttle,info.Events,info.Battery);
 Group("Depolama ve SMART",Bench.RandomIO,String.Join("\n",info.Disks),info.SmartInfo,info.StorageDetails);
 var verdict=Get<TextBlock>("Verdict");
 bool attention=info.Warning||done<4||t.IsCancellationRequested||(full&&!info.Completed);
 verdict.Text=attention?"Kontrol gereken sonuçlar var":full?info.Seconds+" sn yük testi tamamlandı":"Hızlı test · Birleşik yük uygulanmadı";
 Get<TextBlock>("Phase").Text=full?"Satın alma testi":"Hızlı test";
 Get<TextBlock>("Phase").Foreground=Get<Ellipse>("Dot").Fill=Ink(attention?"#FFBE80":"#77EDC2");
 Get<TextBlock>("Tip").Text="Puanlar kısa hız ölçümlerine dayanır. Yüksek puan, donanımın arızasız olduğunu garanti etmez.";
 verdictText=verdict.Text;
 Get<Button>("Compare").IsEnabled=Get<Button>("Pixel").IsEnabled=true;
 verdict.Foreground=Ink(attention?"#FFB672":"#5AF2BA");
 Get<StackPanel>("Results").Visibility=Visibility.Visible;
 Get<Button>("Up").Visibility=Get<Button>("SummaryLink").Visibility=Visibility.Visible;
 Get<Button>("Quick").Visibility=Visibility.Visible;Get<StackPanel>("Options").Visibility=Visibility.Visible;
 int avg=done==4?(int)Math.Round(Bench.All.Average(b=>b.Score)):-1;
 Ring(avg);stamp=DateTime.Now.ToString("dd.MM.yyyy HH:mm");
 summary=avg<0?"Genel puan hesaplanamadı":"Genel puan "+avg+"/100";
 Get<TextBlock>("Headline").Text=t.IsCancellationRequested?"Test durduruldu":attention?"Sonuçları kontrol et":"Test tamamlandı";
 Get<TextBlock>("Sub").Text=done==4?"Dört bileşenin ortalaması  "+avg+" / 100":summary;
 Get<TextBlock>("Status").Text=stamp+"   •   "+done+" / 4 tamamlandı";
 cancel.Dispose();cancel=null;start.IsEnabled=true;action.Text="Satın alma testi";Get<Path>("Play").Data=Geometry.Parse("M0,0 V14 L12,7 Z");Get<Button>("Save").IsEnabled=true;
 }
 static void Snapshot(string name){
 var page=Get<StackPanel>("Page");page.UpdateLayout();
 var bmp=new RenderTargetBitmap((int)Math.Ceiling(page.ActualWidth),(int)Math.Ceiling(page.ActualHeight),96,96,PixelFormats.Pbgra32);var frame=new DrawingVisual();
 using(var ctx=frame.RenderOpen()){
  var rect=new Rect(0,0,page.ActualWidth,page.ActualHeight);
  ctx.DrawRectangle(new VisualBrush(page){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=rect},null,rect);
 }
 bmp.Render(frame);
 var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using(var file=File.Create(name))png.Save(file);
 }
 [STAThread]static void Main(string[] args){
 Embedded.Init();
 bool test=args.Contains("--verify");
 GraphicsTest.Silent=test;MotionProbe=test&&args.Contains("--motion-check");
 try{
 CultureInfo.CurrentCulture.ClearCachedData();
 Thread.CurrentThread.CurrentCulture=new CultureInfo("tr-TR");
 bool admin=StartupAccess.IsAdmin();
 string access=admin?"Yönetici erişimi":"Standart erişim";
 string reason="";
 if(StartupAccess.ShouldProbe(admin,args)){
  reason=StartupAccess.Reason();
  if(StartupAccess.Request(reason,StartupAccess.Restart,out access))return;
 }
 var app=new Application();w=(Window)XamlReader.Load(Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"));
 w.Title="PC Mania "+Release.Version+"  •  "+access+(reason==""?"":"  •  "+reason+" sınırlı olabilir");
 Draw();for(int i=0;i<4;i++)cards[i]=new Card(i);
 Get<Button>("Compare").Click+=(s,e)=>Comparison(Get<StackPanel>("ComparePage").Visibility!=Visibility.Visible);
 Get<Button>("Pixel").Click+=(s,e)=>Pixels();
 Get<Button>("Export").Click+=(s,e)=>ExportTable();
 Get<Button>("Clear").Click+=(s,e)=>{machines=new ResultFile[2];local=new bool[2];RenderComparison();};

 Get<Button>("Help").Click+=(s,e)=>Sheet("Puanlama ve testler",Methods().Substring(Methods().IndexOf("\n\n")+2));
 Get<Button>("Save").Click+=(s,e)=>Save();
 Get<Button>("Quick").Click+=async(s,e)=>await Run(false);
 Get<Button>("Start").Click+=async(s,e)=>await Run();
 w.Closing+=(s,e)=>{if(cancel!=null)cancel.Cancel();};
 w.Loaded+=async(s,e)=>{
 await Task.Run(()=>Bench.Identify());
 for(int i=0;i<4;i++)cards[i].Refresh(i);
 Get<Button>("Start").IsEnabled=true;Get<Button>("Quick").IsEnabled=true;Get<TextBlock>("Action").Text="Satın alma testi";Get<TextBlock>("Status").Text="Ayrıntılar için bir bileşen seç";
 Get<TextBlock>("Phase").Text="Teste hazır";
 if(test){Snapshot("home.png");
 if(args.Contains("--ui-check"))await CheckUi();
 if(args.Contains("--ui-only")){w.Close();return;}
 await Run(!args.Contains("--quick"));Snapshot("preview.png");File.WriteAllText("verify.txt",Report(),Encoding.UTF8);
 if(args.Contains("--compare-test")){
  PixelWindow(true).Close();
  machines[0]=ResultFile.Load("sample.txt");machines[0].Title="Önceki test";machines[1]=ResultFile.Parse(Report(),"Bu bilgisayar");
  Comparison(true);Snapshot("comparison.png");Comparison(false);
 }
 w.Close();}
 };
 if(test){w.Opacity=0;w.ShowInTaskbar=false;}
 app.Run(w);
 }catch(Exception ex){if(test)File.WriteAllText("verify-error.txt",ex.ToString());else MessageBox.Show(ex.Message,"PC Mania");}
 }
}
