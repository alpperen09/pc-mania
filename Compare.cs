using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Linq;
using System.Windows.Shapes;
using System.Windows.Controls.Primitives;

partial class App {
 static bool[] local=new bool[2];
 static ResultFile[] machines=new ResultFile[2];

 static string[] accents={"#70C1FF","#B59BFF"};
 static ResultFile Current(){
  if(info==null||cancel!=null||Bench.All.Any(b=>b.Rate<=0))return null;
  try{return ResultFile.Parse(Report(),"Bu bilgisayar");}catch(System.IO.InvalidDataException){return null;}
 }
 static void Comparison(bool open){
  Get<StackPanel>("Dashboard").Visibility=open?Visibility.Collapsed:Visibility.Visible;
  Get<StackPanel>("ComparePage").Visibility=open?Visibility.Visible:Visibility.Collapsed;
  Get<TextBlock>("CompareText").Text=open?"Teste dön":"Karşılaştır";
  Get<Path>("CompareIcon").Data=Geometry.Parse(open?"M9,2 L1,10 9,18 M1,10 H20":"M1,5 H19 L15,1 M19,15 H1 L5,19");
  Get<Button>("Save").Visibility=open?Visibility.Collapsed:Visibility.Visible;
  Get<ScrollViewer>("Scroll").ScrollToTop();
  if(open){
   for(int i=0;i<2;i++)if(local[i])machines[i]=Current();
   if(machines[0]==null){machines[0]=Current();local[0]=machines[0]!=null;}
   RenderComparison();
  }
 }
 static void Pick(int side){
  var picker=new Microsoft.Win32.OpenFileDialog{Title=(side==0?"A":"B")+" için PC Mania raporu seç",Filter="PC Mania raporu|*.txt"};
  if(picker.ShowDialog(w)!=true)return;
  try{
   var next=ResultFile.Load(picker.FileName);
   machines[side]=next;local[side]=false;RenderComparison();
  }catch(Exception e){Sheet("Rapor açılamadı",e.Message);}
 }
 static TextBlock CopyLine(string text,string color,int size=14,bool bold=false){
  return new TextBlock{Text=text,Foreground=Ink(color),FontSize=size,TextWrapping=TextWrapping.Wrap,
    VerticalAlignment=VerticalAlignment.Center,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal};
 }
 static Button ControlButton(string text,Action click){
  var button=new Button{Content=text,Padding=new Thickness(10,7,10,7),Margin=new Thickness(0,0,5,3)};
  button.Click+=(s,e)=>click();return button;
 }
 static void Row(params FrameworkElement[] items){
  var g=new Grid();

  for(int j=0;j<4;j++){
   g.ColumnDefinitions.Add(new ColumnDefinition{Width=j==1||j==2?new GridLength(1,GridUnitType.Star):new GridLength(j==0?112:90)});
   Grid.SetColumn(items[j],j);items[j].Margin=new Thickness(0,0,12,0);g.Children.Add(items[j]);
  }
  Get<StackPanel>("Rows").Children.Add(new Border{Background=Ink("#191B22"),CornerRadius=new CornerRadius(17),
    Margin=new Thickness(0,0,0,6),Padding=new Thickness(18,13,18,13),Child=g});
 }
 static StackPanel Machine(int i){
  var m=machines[i];var stack=new StackPanel();
  stack.Children.Add(CopyLine((i==0?"A   ":"B   ")+(m==null?"Rapor seçilmedi":m.Title),accents[i],17,true));
  stack.Children.Add(CopyLine(m==null?"PC Mania metin raporu":m.Stamp+"   ·   "+m.Version+"   ·   "+m.Mode,"#B3C1D0",13));
  var buttons=new WrapPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,10,0,0)};
  buttons.Children.Add(ControlButton(m==null?"Rapor aç":"Değiştir",()=>Pick(i)));
  if(Current()!=null)buttons.Children.Add(ControlButton("Son test",()=>{machines[i]=Current();local[i]=true;RenderComparison();}));
  if(m!=null)buttons.Children.Add(ControlButton("Özet",()=>Details(m)));
  stack.Children.Add(buttons);return stack;
 }
 static void Details(ResultFile m){
  Sheet(m.Title+"  ·  "+m.Stamp,String.IsNullOrEmpty(m.Notes)?"Bu raporda ek bilgi yok.":m.Notes);
 }
 static StackPanel Meter(int side,int part){
  var m=machines[side];var stack=new StackPanel();
  if(m==null){stack.Children.Add(CopyLine("—","#8797AA"));return stack;}
  int score=part<0?m.Total:m.Scores[part];
  stack.Children.Add(CopyLine(score+" / 100"+(part<0?"":"     "+m.Speed[part]),accents[side],part<0?24:16,true));
  if(part>=0)stack.Children.Add(CopyLine(m.Device[part],"#CAD3DF",13));
  stack.Children.Add(new Border{Height=5,Margin=new Thickness(0,9,10,0),Background=Ink("#2A3541"),CornerRadius=new CornerRadius(3),
    Child=new Border{Background=Ink(accents[side]),RenderTransform=new ScaleTransform(score/100.0,1),CornerRadius=new CornerRadius(3)}});
  return stack;
 }
 static void ExportTable(){
  var dialog=new Microsoft.Win32.SaveFileDialog{FileName="PC-Mania-Karsilastirma-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"),Filter="PNG görseli|*.png"};
  if(dialog.ShowDialog(w)!=true)return;
  try{Keyboard.ClearFocus();Snapshot(dialog.FileName);}
  catch(Exception e){Sheet("Görsel kaydedilemedi",e.Message);}
 }
 static void EmptyComparison(){
  var row=new UniformGrid{Columns=2};
  for(int k=0;k<2;k++){
   int side=k;
   var stack=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center};
   var mark=CopyLine(k==0?"A":"B",accents[k],32,true);
   mark.HorizontalAlignment=HorizontalAlignment.Center;
   stack.Children.Add(new Border{Width=74,Height=74,Background=Ink(k==0?"#19314B":"#352950"),CornerRadius=new CornerRadius(24),Child=mark,HorizontalAlignment=HorizontalAlignment.Center});
   var title=CopyLine(k==0?"İlk bilgisayar":"İkinci bilgisayar","#F4F7FF",20,true);
   title.Margin=new Thickness(0,20,0,13);title.HorizontalAlignment=HorizontalAlignment.Center;stack.Children.Add(title);
   var open=ControlButton("Rapor seç",()=>Pick(side));open.HorizontalAlignment=HorizontalAlignment.Center;
   open.Padding=new Thickness(26,11,26,11);open.Foreground=Ink(accents[k]);stack.Children.Add(open);
   if(Current()!=null){var reuse=ControlButton("Son testi kullan",()=>{machines[side]=Current();local[side]=true;RenderComparison();});reuse.Margin=new Thickness(0,8,0,0);stack.Children.Add(reuse);}
   row.Children.Add(new Border{Style=(Style)w.FindResource("Surface"),Padding=new Thickness(20,49,20,49),Margin=new Thickness(k==0?0:8,0,k==0?8:0,0),Child=stack});
  }
  Get<StackPanel>("Rows").Children.Add(row);
 }
 static void RenderComparison(){
  Get<StackPanel>("Rows").Children.Clear();
  var a=machines[0];var b=machines[1];bool ready=a!=null&&b!=null;Get<Button>("Export").IsEnabled=ready;
  Get<Button>("Clear").IsEnabled=a!=null||b!=null;
  if(a==null&&b==null){
   Get<TextBlock>("CompareHint").Text="Her bilgisayar için dört bileşen puanını da içeren bir PC Mania metin raporu seç.";
   EmptyComparison();return;
  }
  Row(CopyLine("Bilgisayar","#AFBFD0",14,true),Machine(0),Machine(1),CopyLine("Puan farkı","#AFBFD0",13));
  for(int i=-1;i<4;i++){
   int x=ready?(i<0?a.Total:a.Scores[i]):0,y=ready?(i<0?b.Total:b.Scores[i]):0;
   var part=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
   if(i>=0){
    var icon=new Image{Source=Asset("part"+i),Width=61,Height=44,HorizontalAlignment=HorizontalAlignment.Left};
    RenderOptions.SetBitmapScalingMode(icon,BitmapScalingMode.HighQuality);part.Children.Add(icon);
   }
   part.Children.Add(CopyLine(i<0?"Genel puan":Bench.All[i].Name,"#E3EBF6",15,true));
   Row(part,Meter(0,i),Meter(1,i),
    CopyLine(ready?ResultFile.Delta(x,y):"—",x==y?"#A9B9CA":accents[x>y?0:1],16,true));
  }

  Get<TextBlock>("CompareHint").Text=!ready?"İki rapor aç veya son testini kayıtlı bir raporla karşılaştır.":
   (a.Mode!=b.Mode||a.Version!=b.Version?"Test kapsamı veya sürümü farklı. ":"")+
   "Farklar puan cinsinden. Sağlık uyarıları için her iki özeti de kontrol et.";
 }
 static Window PixelWindow(bool verify=false){
  Brush[] fills={Brushes.Black,Brushes.White,Brushes.Red,Brushes.Lime,Brushes.Blue,Brushes.Gray};
  var window=new Window{Owner=w,WindowStartupLocation=WindowStartupLocation.CenterOwner,WindowStyle=WindowStyle.None,
    ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,Cursor=Cursors.None,Background=fills[0]};
  int index=0;
  Action<int> change=d=>{index=(index+d+fills.Length)%fills.Length;window.Background=fills[index];};
  window.SourceInitialized+=(s,e)=>window.WindowState=WindowState.Maximized;
  window.MouseLeftButtonDown+=(s,e)=>change(1);
  window.MouseRightButtonDown+=(s,e)=>window.Close();
  window.KeyDown+=(s,e)=>{
   if(e.IsRepeat)return;
   if(e.Key==Key.Escape)window.Close();
   else if(e.Key==Key.Left)change(-1);
   else if(e.Key==Key.Space||e.Key==Key.Right)change(1);
  };
  if(verify){
   for(int i=0;i<fills.Length;i++){
    if(window.Background!=fills[i])throw new Exception("Pixel sequence failed");
    change(1);
   }
   change(-1);if(window.Background!=Brushes.Gray)throw new Exception("Pixel reverse failed");
  }
  return window;
 }
 static void Pixels(){
  Sheet("Piksel kontrolü","Siyah, beyaz, kırmızı, yeşil, mavi ve gri ekranlarda sabit kalan açık veya koyu noktaları kontrol et.\n\nRenk değiştir    ·    Sol tık, boşluk veya ok tuşları\nTam ekrandan çık    ·    Esc veya sağ tık",true);
 }
}
