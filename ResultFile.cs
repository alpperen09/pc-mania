using System;
using System.Linq;
using System.IO;
using System.Globalization;
using System.Text.RegularExpressions;

sealed class ResultFile {
 public string Title,Stamp,Mode,Notes,Version;
 public string[] Device=new string[4],Speed=new string[4];
 public int[] Scores=new int[4];
 public int Total {get{return (int)Math.Round(Scores.Average());}}
 public static ResultFile Load(string path){
  using(var file=File.OpenRead(path)){
   if(file.Length>131072)throw new InvalidDataException("Rapor boyutu 128 KiB sınırını aşıyor.");
   using(var reader=new StreamReader(file))return Parse(reader.ReadToEnd(),Path.GetFileNameWithoutExtension(path));
  }
 }
 public static ResultFile Parse(string text,string name){
  const string header="PC Mania  •  ";
  var bad=new InvalidDataException("Dört bileşen puanı bulunan bir PC Mania metin raporu seç.");
  var lines=text.Replace("\r","").Split('\n');
  if(lines.Length<12||!lines[0].StartsWith(header,StringComparison.Ordinal))throw bad;
  DateTime date;
  string stamp=lines[0].Substring(header.Length);
  if(!DateTime.TryParseExact(stamp,"dd.MM.yyyy HH:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out date))throw bad;
  int end=Array.FindIndex(lines,l=>Regex.IsMatch(l,@"^PC Mania v(?:[1-5]|1\.0\.0)  •  Puanlama$"));
  if(end<10)throw bad;
  var r=new ResultFile{Title=name,Stamp=stamp,Version=lines[end].Split(' ')[2]};
  int pos=2;
  for(int i=0;i<4;i++){
   string prefix=Bench.All[i].Name+"  ·  ";
   while(pos<end&&!lines[pos].StartsWith(prefix,StringComparison.Ordinal))pos++;
   if(pos+1>=end)throw bad;
   if(i==0)r.Notes=String.Join("\n",lines.Skip(2).Take(pos-2)).Trim();
   r.Device[i]=lines[pos].Substring(prefix.Length).Trim();
   if(r.Device[i].Length==0||r.Device[i].Length>240)throw bad;
   var parts=lines[pos+1].Split(new[]{"  ·  "},StringSplitOptions.None);
   int score;
   if(parts.Length<3||!parts[0].EndsWith("/100")||!int.TryParse(parts[0].Split('/')[0],NumberStyles.None,CultureInfo.InvariantCulture,out score)||score>100)throw bad;
   string unit=Bench.All[i].Unit;
   if(!Regex.IsMatch(parts[1],@"^[0-9.,]+ "+Regex.Escape(unit)+"$")||parts[1].Length>40)throw bad;
   r.Scores[i]=score;r.Speed[i]=parts[1];pos+=2;
  }
  if(lines[1]!="Genel puan "+r.Total+"/100")throw bad;
  var duration=Regex.Match(r.Notes,@"(?m)^(\d+) sn (CPU \+ GPU yükü|birlikte yük)");
  r.Mode=duration.Success?duration.Groups[1].Value+" sn yük":r.Notes.Contains("seçilmedi")?"Hızlı test":"Yük doğrulanamadı";
  if(r.Notes.Contains("durduruldu")||r.Notes.Contains("başarısız"))r.Mode="Kesinti veya hata";
  if(r.Notes.Contains("Kontrol gereken sonuçlar var"))r.Mode+=" · Uyarı";
  return r;
 }
 public static string Delta(int a,int b){
  return a==b?"Eşit":(b>a?"B":"A")+" +"+Math.Abs(b-a);
 }
}
