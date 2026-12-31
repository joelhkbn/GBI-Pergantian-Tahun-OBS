// SPDX-License-Identifier: MIT
using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Threading;

[assembly:AssemblyTitle("GBI Pergantian Tahun • Pemasang OBS Publik")]
[assembly:AssemblyVersion("1.1.0.0")]

// Pemasang publik source-only.
//  • TANPA berkas media jemaat dan TANPA DLL di dalam EXE/ZIP (termasuk
//    resource tersemat). Plugin gbi-gerak hanya tersedia sebagai sumber
//    GPL opsional (folder Sumber-Plugin, dengan COPYING) untuk OBS
//    32.1.2 x64; tidak ada biner yang dipasang, sehingga keempat
//    transisi selalu memakai Fade bawaan OBS berdurasi senada dan
//    struktur koleksi tetap utuh.
//  • Sumber berkas media yang belum disediakan diganti image_source yang
//    sah (id/versioned_id/settings.file); uuid dan nama sumber dipertahankan
//    sehingga seluruh item scene/referensi tetap menunjuk sumber sama.
//    Logo hilang (browser) memakai PNG transparan.
//  • Salinan media eksternal hanya nama dalam whitelist, tanpa menimpa
//    berkas inti; semua path di JSON terkunci di folder Media tujuan.
//  • --check hanya memeriksa root portabel dan folder media opsional;
//    tidak pernah membaca AppData.
class Pemasang{
 const string Judul="GBI Pergantian Tahun 2026–2027",NamaKoleksi="GBI_Pergantian_Tahun_2026_2027.json";
 const string Cadangan=@"Media\placeholder.png",Transparan=@"Media\transparent.png",Selubung=@"Media\lower.html";
 static readonly string[] Pemutihan={
  "Ibadah-Tutup-Tahun-2026.mp4","Ibadah-Tahun-Baru-2027.mp4",
  "standby.mp4","Selamat-Tahun-Baru-2027.mp4",
  "firman.mp4","hybrid.html","hybrid.webp"};
 static string Def=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"obs-studio");
 static Assembly Diri=Assembly.GetExecutingAssembly();
 static string Pangkal=Path.GetDirectoryName(Diri.Location);
 static string CatatanBerkas=Path.Combine(Pangkal,"pasang-publik.log");
 static bool Hening;
 static List<string> Log=new List<string>();
 static Dictionary<string,string[]> Berkas=new Dictionary<string,string[]>();
 static JavaScriptSerializer Json=new JavaScriptSerializer{MaxJsonLength=32000000,RecursionLimit=512};

 static void Catat(string baris){Log.Add(string.Format("[{0:yyyy-MM-dd HH:mm:ss}] {1}",DateTime.Now,baris));}
 static void SimpanCatatan(){try{File.AppendAllLines(CatatanBerkas,Log,Encoding.UTF8);}catch{}Log.Clear();}
 static void Cek(bool sah,string pesan){if(!sah)throw new IOException(pesan);}
 static string Hash(string file){
  using(var f=File.OpenRead(file))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(f)).Replace("-","");}
 static void Salin(string nama,string path){
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  using(Stream sumber=Diri.GetManifestResourceStream(Berkas[nama][1])??File.OpenRead(Path.Combine(Pangkal,nama)))
  using(var keluar=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))sumber.CopyTo(keluar);
  Cek(Hash(path)==Berkas[nama][0],"Berkas rusak atau berbeda. Ekstrak ulang seluruh paket.\n"+nama);}
 static byte[] Muat(string nama){
  using(Stream s=Diri.GetManifestResourceStream(Berkas[nama][1])??File.OpenRead(Path.Combine(Pangkal,nama)))
  using(var m=new MemoryStream()){s.CopyTo(m);return m.ToArray();}}

 // ---- pemeriksaan struktur PE x64 (tanpa pustaka luar, tanpa eksekusi) ----
 static bool X64(byte[] b){
  try{
   if(b.Length<0x40)return false;
   int pe=BitConverter.ToInt32(b,0x3C);
   if(pe<0||pe+6>b.Length)return false;
   if(b[pe]!=0x50||b[pe+1]!=0x45||b[pe+2]!=0||b[pe+3]!=0)return false;
   return BitConverter.ToUInt16(b,pe+4)==0x8664;
  }catch{return false;}}
 static bool X64Berkas(string file){
  try{using(var f=File.OpenRead(file)){var b=new byte[4096];int n=f.Read(b,0,b.Length);
   return X64(b);}}catch{return false;}}
 // OBS Windows x64 dengan struktur folder standar, apa pun nomor versinya.
 static void IntiOBS(string root){
  string exe=Path.Combine(root,@"bin\64bit\obs64.exe");
  Cek(File.Exists(exe)&&X64Berkas(exe),"OBS Studio Windows x64 tidak ditemukan (obs64.exe hilang atau bukan PE x64). Periksa lokasi OBS di PANDUAN-PUBLIK.txt.");
  string dll=Path.Combine(root,@"bin\64bit","obs.dll");
  if(!File.Exists(dll))dll=Path.Combine(root,@"bin\64bit","libobs.dll");
  Cek(File.Exists(dll)&&X64Berkas(dll),"Pustaka inti OBS (obs.dll) tidak ditemukan atau bukan x64 di "+Path.Combine(root,@"bin\64bit")+".");
  Cek(Directory.Exists(Path.Combine(root,@"obs-plugins\64bit")),"Struktur folder OBS tidak lengkap (obs-plugins\\64bit hilang). Periksa lokasi OBS di PANDUAN-PUBLIK.txt.");
  Catat("OBS: "+(FileVersionInfo.GetVersionInfo(Path.Combine(root,@"bin\64bit\obs64.exe")).FileVersion??"?")+" — struktur sah, tanpa syarat nomor versi.");}

 static void Tutup(){Cek(Process.GetProcessesByName("obs64").Length==0,"Tutup OBS dahulu, termasuk ikonnya di area notifikasi.");}
 static string AmbilNama(string path){
  int g=path.LastIndexOf('/');
  return g>=0?path.Substring(g+1):Path.GetFileName(path);}

 // Sumber berkas hilang -> image_source sah; uuid & nama sumber dipertahankan.
 static int GantiMediaHilang(Dictionary<string,object> dok,string periksa,string mediaJson){
  int n=0;
  string cadangan=Path.Combine(mediaJson,"placeholder.png").Replace('\\','/');
  string kosong=Path.Combine(mediaJson,"transparent.png").Replace('\\','/');
  foreach(string k in new[]{"sources","groups"}){
   object o;dok.TryGetValue(k,out o);
   var daftar=o as System.Collections.IEnumerable;
   if(daftar==null)continue;
   foreach(var x in daftar){
    var s=x as Dictionary<string,object>;if(s==null)continue;
    object sv;s.TryGetValue("settings",out sv);
    var set=sv as Dictionary<string,object>;if(set==null)continue;
    object lv;set.TryGetValue("local_file",out lv);
    string path=lv as string;if(path==null||path.Length==0)continue;
    if(File.Exists(Path.Combine(periksa,AmbilNama(path))))continue;
    object asal;s.TryGetValue("id",out asal);
    string id=asal as string??"";
    string gambar=id=="browser_source"?kosong:cadangan;
    s["id"]="image_source";s["versioned_id"]="image_source";
    s["settings"]=new Dictionary<string,object>{{"file",gambar},{"unload",false}};
    object nm;s.TryGetValue("name",out nm);
    Catat("  placeholder: "+(nm??"?")+" ("+id+") -> image_source "+Path.GetFileName(gambar));
    n++;
   }
  }
  return n;}
 // Transisi plugin (gbi_*) tidak ada di paket publik -> Fade berdurasi senada.
 static int GantiTransisi(Dictionary<string,object> dok){
  object o;dok.TryGetValue("transitions",out o);
  var daftar=o as System.Collections.IEnumerable;
  if(daftar==null)return 0;
  var durasi=new Dictionary<string,string>{
   {"Geser","650"},{"Lengkung","820"},{"Pita Emas","920"},{"Iris","860"}};
  int n=0;
  foreach(var x in daftar){
   var s=x as Dictionary<string,object>;if(s==null)continue;
   object iv;s.TryGetValue("id",out iv);
   string id=iv as string;if(id==null)continue;
   if(!id.StartsWith("gbi_",StringComparison.OrdinalIgnoreCase))continue;
   object nv;s.TryGetValue("name",out nv);
   string nama=nv as string??"";
   string ms;durasi.TryGetValue(nama,out ms);
   if(ms==null)ms="650";
   s["id"]="fade_transition";
   s["settings"]=new Dictionary<string,object>{{"duration",ms}};
   Catat("  transisi '"+nama+"': "+id+" -> fade_transition "+ms+" ms");
   n++;}
  return n;}

 // Salin hanya nama dalam whitelist, tanpa menimpa berkas yang sudah ada.
 static int SalinMediaLuar(string sumber,string media){
  if(sumber==null)return -1;
  Cek(Directory.Exists(sumber),"Folder media tidak ditemukan: "+sumber);
  Directory.CreateDirectory(media);
  int n=0;
  foreach(string nama in Pemutihan){
   string asal=Path.Combine(sumber,nama);
   if(!File.Exists(asal))continue;
   string tujuan=Path.Combine(media,nama);
   if(File.Exists(tujuan)){Catat("  lewati (sudah ada): "+nama);continue;}
   File.Copy(asal,tujuan);
   Catat("  media: "+nama);
   n++;}
  return n;}

 static void CekKoleksi(string scenes,string dest){
  Cek(Directory.Exists(scenes),"Buka OBS sekali dengan akun operator, lalu tutup sebelum memasang.");
  Cek(!File.Exists(dest)&&!File.Exists(dest+".bak"),"Berkas koleksi atau cadangannya sudah ada. Tidak ditimpa.");
  foreach(string f in Directory.GetFiles(scenes,"*.json")){
   object nama;
   var dok=Json.Deserialize<Dictionary<string,object>>(File.ReadAllText(f));
   Cek(dok!=null,"Tidak bisa memeriksa koleksi "+Path.GetFileName(f));
   if(dok.TryGetValue("name",out nama))Cek(!String.Equals(nama as string,Judul,StringComparison.OrdinalIgnoreCase),"Nama koleksi sudah ada di "+Path.GetFileName(f)+". Tidak ditimpa.");}}

 static string Pasang(string root,bool portabel,string lokal,string mediaLuar){
  Tutup();IntiOBS(root);
  bool bendera=File.Exists(Path.Combine(root,"portable_mode.txt"))||File.Exists(Path.Combine(root,"portable_mode"));
  Cek(portabel||!bendera,"Untuk OBS portabel gunakan Pasang.cmd --portable --obs-root sesuai panduan.");
  string config=portabel?Path.Combine(root,@"config\obs-studio"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"obs-studio");
  string scenes=Path.Combine(config,@"basic\scenes"),dest=Path.Combine(scenes,NamaKoleksi);
  CekKoleksi(scenes,dest);
  string final=lokal??Path.Combine(portabel?root:Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"GBI\Pergantian-Tahun-2026-2027");
  string token=Guid.NewGuid().ToString("N").Substring(0,10),stage=final+".tmp-"+token,tmp=dest+"."+token+".tmp";
  bool ada=Directory.Exists(final);
  Cek(!Directory.Exists(stage),"Lokasi sementara sudah ada.");
  try{
   if(!ada)Directory.CreateDirectory(stage);
   foreach(string s in Berkas.Keys){
    if(!ada)Salin(s,Path.Combine(stage,s));
    else Cek(File.Exists(Path.Combine(final,s))&&Hash(Path.Combine(final,s))==Berkas[s][0],"Folder media sudah ada dengan isi berbeda. Tidak ditimpa.\n"+final);}
   string media=Path.Combine(final,"Media"),target=ada?media:Path.Combine(stage,"Media");
   int nMedia=SalinMediaLuar(mediaLuar,target);
   if(nMedia<0)Catat("Tanpa folder media tambahan; video jemaat ditampilkan placeholder.png.");
   else Catat("Media pengguna tersalin: "+nMedia+" berkas dari "+mediaLuar);
   string templat=File.ReadAllText(Path.Combine(ada?final:stage,"Koleksi.template"));
   string json=templat.Replace("__GBI_MEDIA__",media.Replace('\\','/'));
   Cek(!json.Contains("__GBI_MEDIA__"),"Token media masih tersisa di templat.");
   var dok=Json.Deserialize<Dictionary<string,object>>(json);
   Cek(dok!=null&&(string)dok["name"]==Judul,"Templat tidak cocok.");
   int hilang=GantiMediaHilang(dok,target,media);
   Catat("Sumber diganti placeholder: "+hilang+".");
   Catat("Transisi plugin diganti Fade: "+GantiTransisi(dok)+".");
   string keluar=Json.Serialize(dok);
   using(var f=new FileStream(tmp,FileMode.CreateNew))using(var w=new StreamWriter(f,new UTF8Encoding(false)))w.Write(keluar);
   if(!ada)Directory.Move(stage,final);
   File.Move(tmp,dest);
   Catat("SUKSES: koleksi "+Judul+" terpasang di "+dest);
   string pesan="Koleksi berhasil ditambahkan.\nBuka OBS → Scene Collection → "+Judul+".\nAktifkan Studio Mode. Pilih 01A untuk 2026 atau 01B untuk 2027.";
   if(hilang>0)pesan+="\n\nVideo jemaat yang belum disediakan tampil placeholder.png\n(logo memakai gambar transparan). Nama berkas ada di PANDUAN-PUBLIK.txt.";
   pesan+="\n\nKeempat transisi memakai Fade bawaan OBS (Geser 650, Lengkung 820,\nPita Emas 920, Iris 860 ms). Plugin Gerak tidak disertakan dalam paket\npublik; sumber GPL-nya tersedia di Sumber-Plugin untuk dibangun manual\noleh OBS 32.1.2 x64 bila diinginkan (lihat COPYING dan SUMBER.md).";
   pesan+="\n\nMedia lokal dan panduan\n"+media;
   return pesan;
  }finally{
   if(File.Exists(tmp))File.Delete(tmp);
   if(!ada&&Directory.Exists(stage)){
    foreach(string s in Berkas.Keys){string f=Path.Combine(stage,s);if(File.Exists(f))File.Delete(f);}
    var dirs=Directory.GetDirectories(stage,"*",SearchOption.AllDirectories);
    Array.Sort(dirs);Array.Reverse(dirs);foreach(var dir in dirs)Directory.Delete(dir,false);Directory.Delete(stage,false);}}}

 static string BacaTemplat(){
  using(var r=new StreamReader(new MemoryStream(Muat("Koleksi.template")),Encoding.UTF8))return r.ReadToEnd();}
 static void KumpulkanMedia(Dictionary<string,object> dok,List<string> hasil){
  foreach(string k in new[]{"sources","groups"}){
   object o;dok.TryGetValue(k,out o);
   var daftar=o as System.Collections.IEnumerable;
   if(daftar==null)continue;
   foreach(var x in daftar){
    var s=x as Dictionary<string,object>;if(s==null)continue;
    object sv;s.TryGetValue("settings",out sv);
    var set=sv as Dictionary<string,object>;if(set==null)continue;
    var akuan=new List<string>();
    foreach(string kunci in new[]{"local_file"}){object lv;if(set.TryGetValue(kunci,out lv)){string p=lv as string;if(p!=null&&p.Length>0)akuan.Add(p);}}
    foreach(string p in akuan){
     string nama=AmbilNama(p);
     if(nama=="placeholder.png"||nama=="transparent.png"||nama=="lower.html")continue;
     if(!hasil.Contains(nama))hasil.Add(nama);}}}}

 static int Periksa(string root,string mediaLuar){
  var l=new List<string>();bool masalah=false;
  l.Add("PASANG-PUBLIK — PERIKSA (tanpa perubahan, tanpa AppData)");
  l.Add("Lokasi OBS : "+root);
  string exe=Path.Combine(root,@"bin\64bit\obs64.exe");
  if(File.Exists(exe))l.Add("Versi OBS  : "+(FileVersionInfo.GetVersionInfo(exe).FileVersion??"tidak terbaca"));
  bool sah=false;
  try{IntiOBS(root);sah=true;l.Add("Struktur   : OK (obs64.exe PE x64, pustaka inti x64, obs-plugins\\64bit ada)");}
  catch(Exception e){masalah=true;l.Add("Struktur   : GAGAL — "+e.Message);}
  bool portabel=File.Exists(Path.Combine(root,"portable_mode.txt"))||File.Exists(Path.Combine(root,"portable_mode"));
  l.Add("Mode portabel: "+(portabel?"YA":"tidak (pemasangan biasa; AppData tidak dibaca dalam mode periksa)"));
  if(sah&&portabel){
   string dest=Path.Combine(root,@"config\obs-studio\basic\scenes",NamaKoleksi);
   l.Add("Koleksi tujuan: "+dest);
   if(File.Exists(dest)||File.Exists(dest+".bak")){masalah=true;l.Add("  SUDAH ADA — tidak akan ditimpa.");}
  }else l.Add("Koleksi tujuan: tidak diperiksa ("+(sah?"pemasangan biasa":"struktur OBS tidak sah")+")");
  string media=mediaLuar??Path.Combine(Pangkal,"Media");
  l.Add("Media (opsional) dari: "+media);
  string kosong="";
  try{
   var dok=Json.Deserialize<Dictionary<string,object>>(BacaTemplat());
   var acuan=new List<string>();KumpulkanMedia(dok,acuan);
   foreach(string b in acuan){
    bool ada=File.Exists(Path.Combine(media,b));
    l.Add("  "+b+" — "+(ada?"ditemukan":"TIDAK ADA (nanti placeholder)"));
    if(!ada)kosong+=(kosong==""?"":", ")+b;}
   l.Add("Media terpasang nanti di: "+(portabel&&sah?Path.Combine(root,@"GBI\Pergantian-Tahun-2026-2027","Media"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"GBI\Pergantian-Tahun-2026-2027","Media")));
  }catch(Exception e){masalah=true;l.Add("Templat     : GAGAL — "+e.Message);}
  l.Add("Plugin Gerak: tidak disertakan dalam paket publik; sumber GPL di Sumber-Plugin\\ (bangun manual untuk OBS 32.1.2 x64).");
  l.Add("OBS berjalan: "+(Process.GetProcessesByName("obs64").Length>0?"YA — tutup dulu":"tidak"));
  if(kosong!="")l.Add("Media belum disiapkan (opsional): "+kosong);
  l.Add("Hasil: "+(masalah?"ADA MASALAH (lihat baris GAGAL/TIDAK COCOK)":"SIAP"));
  Catat("== periksa ("+(masalah?"bermasalah":"lulus")+") root=\""+root+"\"");
  foreach(string s in l)Catat("  "+s);
  SimpanCatatan();
  if(!Hening)MessageBox.Show(string.Join(Environment.NewLine,l),Judul+" — Pemeriksaan",MessageBoxButtons.OK,masalah?MessageBoxIcon.Warning:MessageBoxIcon.Information);
  return masalah?1:0;}

 [STAThread] static int Main(string[] args){
  try{
   Application.EnableVisualStyles();
   using(var baca=new StreamReader(Diri.GetManifestResourceStream("manifest"))){
    string baris;while((baris=baca.ReadLine())!=null){string[] p=baris.Split('|');Berkas.Add(p[2],p);}}
   bool periksa=false,portabel=false;
   string root=Def,lokal=null,mediaLuar=null;
   for(int i=0;i<args.Length;i++){
    switch(args[i]){
     case "--quiet":Hening=true;break;
     case "--portable":portabel=true;break;
     case "--check":periksa=true;break;
     case "--obs-root":
      if(i+1>=args.Length)throw new ArgumentException("Argumen --obs-root butuh lokasi OBS.");
      root=Path.GetFullPath(args[++i]);break;
     case "--media-root":
      if(i+1>=args.Length)throw new ArgumentException("Argumen --media-root butuh lokasi folder media.");
      mediaLuar=Path.GetFullPath(args[++i]);break;
     default:throw new ArgumentException("Periksa argumen pemasangan. Lihat PANDUAN-PUBLIK.txt.");}}
   Catat("Mulai — mode="+(periksa?"periksa":"pasang")+" root=\""+root+"\""+(mediaLuar!=null?" media=\""+mediaLuar+"\"":"")+(portabel?" portabel":"")+(Hening?" senyap":""));
   if(periksa){
    int kode=Periksa(root,mediaLuar);
    SimpanCatatan();return kode;}
   using(var mutex=new Mutex(false,@"Local\GBI-Pergantian-Tahun-Pemasang")){
    Cek(mutex.WaitOne(0),"Pemasangan lain sedang berlangsung.");
    try{
     if(!Hening&&MessageBox.Show("Tambahkan delapan scene sebagai satu koleksi baru di OBS?\n\nTutup OBS terlebih dahulu. Media jemaat tidak disertakan; video yang belum disiapkan tampil placeholder.png (lihat PANDUAN-PUBLIK.txt).\n\nLokasi OBS\n"+root,Judul,MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK){Catat("Dibatalkan pengguna.");SimpanCatatan();return 2;}
     string pesan=Pasang(root,portabel,lokal,mediaLuar);
     Catat("Selesai.");SimpanCatatan();
     if(!Hening)MessageBox.Show(pesan,Judul,MessageBoxButtons.OK,MessageBoxIcon.Information);
     return 0;
    }finally{mutex.ReleaseMutex();}}
  }catch(Exception e){
   Catat("GAGAL: "+e.Message);SimpanCatatan();
   if(!Hening)MessageBox.Show(e.Message,Judul,MessageBoxButtons.OK,MessageBoxIcon.Warning);
   else Console.Error.WriteLine(e.Message);
   return 1;}}
}
