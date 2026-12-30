using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Reflection;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;

partial class App {
 static bool MotionProbe;
 static bool StaticUI {get{return (GraphicsTest.Silent&&!MotionProbe)||!SystemParameters.ClientAreaAnimation||SystemParameters.HighContrast;}}
 static Dictionary<string,BitmapSource> artwork=new Dictionary<string,BitmapSource>();
 static BitmapSource Asset(string name){
  if(artwork.ContainsKey(name))return artwork[name];
  using(var st=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)){
   var bmp=new BitmapImage();bmp.BeginInit();bmp.CacheOption=BitmapCacheOption.OnLoad;bmp.StreamSource=st;bmp.EndInit();bmp.Freeze();artwork[name]=bmp;return bmp;
  }
 }
 // Analytic critically damped motion. Keep the current velocity when the target changes.
 class Spring {
  public double value,goal,v,frequency;
  public Action<double> paint;
  public Spring(double x,Action<double> apply,double response=.34){
   value=goal=x;paint=apply;frequency=2*Math.PI/response;
  }
  static List<Spring> active=new List<Spring>();
  static Stopwatch timer=new Stopwatch();
  public void To(double n){
   goal=n;
   if(StaticUI){value=n;v=0;paint(n);return;}
   if(active.Contains(this))return;
   if(active.Count==0){timer.Restart();CompositionTarget.Rendering+=Step;}
   active.Add(this);
  }
  static void Step(object s,EventArgs e){
   double t=timer.Elapsed.TotalSeconds;timer.Restart();
   for(int i=active.Count-1;i>=0;i--){
    var a=active[i];double d=a.value-a.goal,k=a.v+a.frequency*d,m=Math.Exp(-a.frequency*t);
    a.value=a.goal+(d+k*t)*m;a.v=(a.v-a.frequency*k*t)*m;
    if(Math.Abs(a.value-a.goal)<.0004&&Math.Abs(a.v)<.02){a.value=a.goal;a.v=0;active.RemoveAt(i);}
    a.paint(a.value);
   }
   if(active.Count==0)CompositionTarget.Rendering-=Step;
  }
 }
 static Spring selector,dial;
 static void Choose(int n){
  minutes=n;selector.To(n==1?0:n==3?57:114);
  foreach(var id in new[]{"One","Three","Five"}){
   var item=Get<Button>(id);bool selected=id==(n==1?"One":n==3?"Three":"Five");
   item.Foreground=Ink(selected?"#FFFFFF":"#B3BFD6");
   System.Windows.Automation.AutomationProperties.SetItemStatus(item,selected?"Seçildi":"");
  }
 }
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
 static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
 static void Draw(){
  w.SourceInitialized+=(s,e)=>{
   try{int dark=1;DwmSetWindowAttribute(new System.Windows.Interop.WindowInteropHelper(w).Handle,20,ref dark,4);}catch{}
  };
  w.SizeChanged+=(s,e)=>{
   var compact=w.ActualWidth<950;
   Get<TextBlock>("PixelTitle").Visibility=Get<TextBlock>("HelpTitle").Visibility=compact?Visibility.Collapsed:Visibility.Visible;
  };
  Get<Button>("SummaryLink").Click+=(s,e)=>{
   var dest=Get<StackPanel>("Results").TranslatePoint(new Point(0,0),Get<StackPanel>("Page"));
   Get<ScrollViewer>("Scroll").ScrollToVerticalOffset(dest.Y);
  };
  Get<Button>("Up").Click+=(s,e)=>Get<ScrollViewer>("Scroll").ScrollToTop();

  Get<Border>("Hero").Background=SystemParameters.HighContrast?Brushes.Black:(Brush)new ImageBrush(Asset("silk")){Stretch=Stretch.Fill};
  var ticks=Get<Canvas>("Ticks");
  for(int i=0;i<60;i++){
   double a=Math.PI*i/30,dist=i%5==0?75:79;
   ticks.Children.Add(new Line{X1=108+83*Math.Sin(a),Y1=108-83*Math.Cos(a),X2=108+dist*Math.Sin(a),Y2=108-dist*Math.Cos(a),Stroke=Ink(i%5==0?"#CFDEFA":"#6782A5"),StrokeThickness=i%5==0?1.7:1});
  }
  dial=new Spring(0,f=>{
   double a=Math.Max(0,Math.Min(.99995,f))*Math.PI*2;
   var p=Get<Path>("Arc");
   if(a<.001){p.Data=null;return;}
   var segment=new ArcSegment(new Point(108+92.5*Math.Sin(a),108-92.5*Math.Cos(a)),new Size(92.5,92.5),0,a>Math.PI,SweepDirection.Clockwise,true);
   p.Data=new PathGeometry(new[]{new PathFigure(new Point(108,15.5),new PathSegment[]{segment},false)});
  },.5);
  selector=new Spring(0,x=>((TranslateTransform)Get<Border>("Slider").RenderTransform).X=x);
  Choose(1);
  Get<Button>("One").Click+=(s,e)=>Choose(1);
  Get<Button>("Three").Click+=(s,e)=>Choose(3);
  Get<Button>("Five").Click+=(s,e)=>Choose(5);
  Get<Button>("Dismiss").Click+=(s,e)=>HideSheet();
  Get<Button>("Confirm").Click+=(s,e)=>{HideSheet();PixelWindow().ShowDialog();};
  Get<Grid>("Overlay").MouseDown+=(s,e)=>{if(e.OriginalSource==s)HideSheet();};
  w.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape&&Get<Grid>("Overlay").IsVisible){e.Handled=true;HideSheet();}};

  EventManager.RegisterClassHandler(typeof(Button),FrameworkElement.LoadedEvent,new RoutedEventHandler(PreparePress));
 }
 static void PreparePress(object sender,RoutedEventArgs args){
  var button=(Button)sender;
  if(StaticUI||button.Template==null)return;
  var shell=button.Template.FindName("Surface",button) as Grid;
  if(shell==null||shell.Tag!=null)return;
  var scale=new ScaleTransform();shell.RenderTransform=scale;
  var spring=new Spring(1,x=>scale.ScaleX=scale.ScaleY=x,.17);shell.Tag=spring;
  button.PreviewMouseLeftButtonDown+=(s,e)=>spring.To(button.ActualWidth>300?.989:.962);
  button.LostMouseCapture+=(s,e)=>spring.To(1);
  button.PreviewMouseLeftButtonUp+=(s,e)=>spring.To(1);
  button.MouseLeave+=(s,e)=>spring.To(1);
 }
 static void Phase(string title,int step,int total,double within=0){
  Get<TextBlock>("Phase").Text=title;
  Get<TextBlock>("DialTitle").Text="Aşama";
  Get<TextBlock>("Total").FontSize=39;
  Get<TextBlock>("Total").Text=(step+1)+" / "+total;
  dial.To((step+within)/total);
 }
 static void Ring(int score){
  Get<TextBlock>("Total").Text=score<0?"—":score.ToString();
  Get<TextBlock>("Total").FontSize=53;
  Get<TextBlock>("DialTitle").Text="Genel puan";dial.To(Math.Max(0,score)/100.0);
 }
 static async System.Threading.Tasks.Task CheckUi(){
  var width=w.Width;
  if(!StaticUI){
   Choose(5);await System.Threading.Tasks.Task.Delay(75);
   Choose(3);await System.Threading.Tasks.Task.Delay(80);
   Choose(1);await System.Threading.Tasks.Task.Delay(650);
   if(Math.Abs(selector.value)>.1)throw new InvalidOperationException("Interrupted duration animation");
   Ring(86);await System.Threading.Tasks.Task.Delay(220);
   if(dial.value<=0)throw new InvalidOperationException("Dial failed to animate");
   Ring(-1);await System.Threading.Tasks.Task.Delay(700);
  }
  w.Width=835;await System.Threading.Tasks.Task.Delay(150);
  Get<Button>("Three").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  if(minutes!=3)throw new InvalidOperationException("Duration");
  Snapshot("compact.png");
  Get<Button>("One").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Get<Button>("Help").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  if(!Get<Grid>("Overlay").IsVisible)throw new InvalidOperationException("Overlay");
  Get<Button>("Dismiss").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  ((Button)Get<UniformGrid>("Cards").Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  if(Get<TextBlock>("SheetTitle").Text!=Bench.All[1].Name)throw new InvalidOperationException("Card");
  HideSheet();Pixels();HideSheet();Comparison(true);Snapshot("empty.png");Comparison(false);
  w.Width=width;await System.Threading.Tasks.Task.Delay(150);
 }
 static IInputElement oldFocus;
 static void HideSheet(){
  Get<Grid>("Overlay").Visibility=Visibility.Collapsed;
  Get<ScrollViewer>("Scroll").IsEnabled=true;
  if(oldFocus!=null)Keyboard.Focus(oldFocus);
 }
 static void Sheet(string title,string body,bool confirm=false){
  var area=Get<StackPanel>("SheetBody");area.Children.Clear();
  Get<TextBlock>("SheetTitle").Text=title;
  foreach(var line in body.Replace("\r","").Split('\n')){
   if(line==""){area.Children.Add(new Border{Height=12});continue;}
   var component=Bench.All.Any(b=>line.StartsWith(b.Name+"  ·  "));
   var l=CopyLine(line,component?"#8DCBFF":"#D3D9E8",component?16:15,component);l.LineHeight=24;l.Margin=new Thickness(0,0,12,4);area.Children.Add(l);
  }
  oldFocus=Keyboard.FocusedElement;
  Get<Button>("Confirm").Visibility=confirm?Visibility.Visible:Visibility.Collapsed;
  Get<ScrollViewer>("Scroll").IsEnabled=false;
  Get<Grid>("Overlay").Visibility=Visibility.Visible;Get<ScrollViewer>("SheetScroll").ScrollToTop();
  Get<Button>("Dismiss").Focus();
  if(GraphicsTest.Silent&&!MotionProbe){
   var sheet=(Grid)w.Content;sheet.UpdateLayout();
   var bmp=new RenderTargetBitmap((int)Math.Ceiling(sheet.ActualWidth),(int)Math.Ceiling(sheet.ActualHeight),96,96,PixelFormats.Pbgra32);
   bmp.Render(sheet);
   var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
   using(var outFile=System.IO.File.Create(confirm?"pixel-dialog.png":title.StartsWith("Puanlama")?"help.png":"detail.png"))png.Save(outFile);
  }
  if(!StaticUI){
   var scale=new ScaleTransform(.97,.97);Get<Border>("Sheet").RenderTransform=scale;
   new Spring(.97,x=>scale.ScaleX=scale.ScaleY=x,.25).To(1);
  }
 }
 class Card {
  TextBlock model,score,detail,rate;
  Border bar;Grid layout;
  Button button;
  Grid track;
  string tint;
  Spring meter;
  double progress;
  public Card(int index){
   var b=Bench.All[index];tint=colors[index];
   var g=layout=new Grid{Height=148};
   g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
   g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(154)});
   g.SizeChanged+=(sender,e)=>g.ColumnDefinitions[1].Width=new GridLength(Math.Max(92,Math.Min(160,g.ActualWidth*.30)));
   var picture=new Image{Source=Asset("part"+index),Margin=new Thickness(0,4,14,3),Stretch=Stretch.Uniform};
   RenderOptions.SetBitmapScalingMode(picture,BitmapScalingMode.HighQuality);
   Grid.SetColumn(picture,1);g.Children.Add(picture);
   var stack=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(21,0,0,0)};
   var title=new DockPanel();
   score=CopyLine("",tint,19,true);DockPanel.SetDock(score,Dock.Right);title.Children.Add(score);
   title.Children.Add(CopyLine(b.Name,"#F6F7FC",20,true));stack.Children.Add(title);
   model=CopyLine("", "#BCC4D5",14);model.TextTrimming=TextTrimming.CharacterEllipsis;model.TextWrapping=TextWrapping.NoWrap;
   model.Margin=new Thickness(0,4,0,0);stack.Children.Add(model);
   track=new Grid{Height=5,Margin=new Thickness(0,18,0,10)};
   track.Children.Add(new Border{CornerRadius=new CornerRadius(3),Background=Ink("#343844")});
   bar=new Border{Height=5,Width=0,HorizontalAlignment=HorizontalAlignment.Left,Background=Ink(tint),CornerRadius=new CornerRadius(3)};
   track.Children.Add(bar);stack.Children.Add(track);
   meter=new Spring(0,x=>{progress=x;bar.Width=track.ActualWidth*progress;},.38);
   track.SizeChanged+=(s,e)=>bar.Width=track.ActualWidth*progress;
   var bottom=new DockPanel();rate=CopyLine("",tint,13,true);DockPanel.SetDock(rate,Dock.Right);bottom.Children.Add(rate);
   detail=CopyLine("","#AAB4C9",13);detail.TextTrimming=TextTrimming.CharacterEllipsis;detail.TextWrapping=TextWrapping.NoWrap;detail.Margin=new Thickness(0,0,6,0);
   bottom.Children.Add(detail);stack.Children.Add(bottom);g.Children.Add(stack);
   g.SizeChanged+=(sender,e)=>{
    if(g.ActualWidth<445&&b.Rate>0)detail.Visibility=Visibility.Collapsed;
    else detail.Visibility=Visibility.Visible;
   };
   var gradient=new LinearGradientBrush{StartPoint=new Point(0,.5),EndPoint=new Point(1,.5)};
   gradient.GradientStops.Clear();gradient.GradientStops.Add(new GradientStop(Color.FromRgb(25,27,34),0));
   gradient.GradientStops.Add(new GradientStop(Color.FromRgb(25,27,34),.51));
   gradient.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(new[]{"#192C45","#2C2340","#162F30","#352720"}[index]),1));
   button=new Button{Content=g,Padding=new Thickness(0),Margin=new Thickness(8),Background=SystemParameters.HighContrast?Brushes.Black:(Brush)gradient,HorizontalContentAlignment=HorizontalAlignment.Stretch,FontWeight=FontWeights.Normal};
   button.Click+=(s,e)=>Sheet(b.Name,b.Device+"\n\n"+(b.Rate>0?b.Score+"/100    ·    "+b.Rate.ToString("N2")+" "+b.Unit+"\n":"")+b.Detail+"\n\n"+b.Method+"\n\n50 puan için referans hız    "+b.Reference+" "+b.Unit);
   Get<UniformGrid>("Cards").Children.Add(button);Refresh(index);
  }
  public void Refresh(int i){
   var b=Bench.All[i];model.Text=b.Device;model.ToolTip=b.Device;
   score.Text=b.Rate>0?b.Score.ToString():"";
   detail.Text=b.Detail=="Bekliyor"?"Test bekleniyor":b.Detail;detail.ToolTip=b.Detail;
   detail.Visibility=layout.ActualWidth<445&&b.Rate>0?Visibility.Collapsed:Visibility.Visible;
   rate.Text=b.Rate>0?b.Rate.ToString("N1")+" "+b.Unit:"";
   button.BorderBrush=Ink(b.Detail=="Ölçülüyor…"?tint:"#19FFFFFF");
   System.Windows.Automation.AutomationProperties.SetName(button,b.Name+" "+model.Text+" "+detail.Text+" "+score.Text);
   meter.To(b.Score/100.0);
  }
 }
}


