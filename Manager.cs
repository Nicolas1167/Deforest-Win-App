using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Diagnostics;
using System.Web.Script.Serialization;
using System.Threading;
using D=System.Collections.Generic.Dictionary<string,object>;
[assembly:System.Reflection.AssemblyVersion("0.18.0.0")]
[assembly:System.Reflection.AssemblyProduct("Deforest a Planet - Save Manager")]
[assembly:System.Reflection.AssemblyCopyright("Copyright 2026 Nicolas1167")]
class Save {
 public string path,id,info,label,source;
 public List<Save> copies=new List<Save>();
 public bool recovery,paired;
 public Save parent;
 public Save AsRecovery(string title){var a=(Save)MemberwiseClone();a.label=title;a.paired=true;return a;}
 public byte[] data;
 public static string Duration(object value){
 try{
 if(value==null)return "Time unavailable";
 long t=checked((long)Convert.ToDouble(value,System.Globalization.CultureInfo.InvariantCulture));
 if(t<0)return "Time unavailable";
 return (t>=86400?t/86400+"d ":"")+(t>=3600?t/3600%24+"h ":"")+(t>=60?t/60%60+"m ":"")+t%60+"s";
 }catch{return "Time unavailable";}
 }
 public Save(string p){
 path=p;
 var f=new FileInfo(p);
 if(!f.Exists||f.Length<2||f.Length>52428800)throw new IOException("Missing, empty or oversized save (50 MB limit).");
 data=File.ReadAllBytes(p);
 using(var sha=SHA256.Create())id=BitConverter.ToString(sha.ComputeHash(data)).Replace("-","");
 try{
 var s=new JavaScriptSerializer{MaxJsonLength=52428800}.DeserializeObject(new UTF8Encoding(false,true).GetString(data).TrimStart('\ufeff')) as D;
 var m=(D)s["Meta"];
 if(!s.ContainsKey("WorldSignature")||!s.ContainsKey("Epoch")||!s.ContainsKey("Counter")||!(s["Run"] is D)||s["Version"]==null||!(m["PlanetIndex"] is int)||(int)m["PlanetIndex"]<0)throw new Exception();
 info="Planet "+checked((int)m["PlanetIndex"]+1)+"   /   v"+Convert.ToInt32(s["Version"])+"   /   "+Duration(m.ContainsKey("TotalPlaySeconds")?m["TotalPlaySeconds"]:null);
 }catch{throw new IOException("Unrecognized save structure in "+f.Name+". Check the game version and file. No incompatible save can be imported.");}
 }
 public override string ToString(){return label+"    /    "+info+(copies.Count>0?"     + .bak":recovery?"     .bak":"");}
}

// Ordered references to immutable archives. The first entry is the resume point.
class ProfileBook {
 public string Active {get;set;}
 public Dictionary<string,List<string>> Runs {get;set;}
 public ProfileBook(){
  Active="PC";
  Runs=new Dictionary<string,List<string>>{{Active,new List<string>()}};
 }
 public string Name(string input){
  string n=(input??"").Trim();
  if(n.Length==0||n.Length>32||n.Any(char.IsControl)||String.Equals(n,"All saves",StringComparison.OrdinalIgnoreCase))
   throw new IOException("Choose a profile name of 1 to 32 characters.");
  return Runs.Keys.FirstOrDefault(x=>String.Equals(x,n,StringComparison.OrdinalIgnoreCase))??n;
 }
 public void Record(string name,string id){
  if(!Runs.ContainsKey(name))Runs.Add(name,new List<string>());
  var history=Runs[name];history.Remove(id);history.Insert(0,id);
 }
 public string Owner(string id){
  if(Runs[Active].Contains(id))return Active;
  return Runs.Keys.FirstOrDefault(k=>Runs[k].Contains(id));
 }
 public List<Save> History(string name,List<Save> rows){
  if(name==null)return rows;
  var map=rows.ToDictionary(x=>x.id);
  return Runs[name].Where(map.ContainsKey).Select(id=>map[id]).ToList();
 }
 public Save Latest(string name,List<Save> rows){
  var id=Runs[name].FirstOrDefault();
  var save=rows.FirstOrDefault(x=>x.id==id);
  if(save==null)throw new IOException("The latest version is missing or unreadable. Choose a verified version in Save manager.");
  return save;
 }
}
class Vault {
 string bookFile {get{return Path.Combine(root,"profiles.json");}}
 public ProfileBook Profiles {get;private set;}
 ProfileBook ReadProfiles(){
  if(!File.Exists(bookFile))return new ProfileBook();
  var book=new JavaScriptSerializer().Deserialize<ProfileBook>(File.ReadAllText(bookFile));
  if(book==null||book.Runs==null||!book.Runs.ContainsKey(book.Active)||book.Runs.Values.Any(x=>x==null))
   throw new IOException("Invalid profile index. Check profiles.json and profiles.previous in Backups.");
  return book;
 }
 void Update(Action<ProfileBook> change){
  var json=new JavaScriptSerializer();
  var book=json.Deserialize<ProfileBook>(json.Serialize(Profiles));
  change(book);
  string tmp=bookFile+"."+Guid.NewGuid().ToString("N");
  try{
   File.WriteAllText(tmp,json.Serialize(book));
   if(File.Exists(bookFile))File.Replace(tmp,bookFile,Path.Combine(root,"profiles.previous"));
   else File.Move(tmp,bookFile);
   Profiles=book;
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 public void AddVersions(string input,IEnumerable<Save> versions){
  string name=Profiles.Name(input);
  var rows=versions.ToArray();
  if(rows.Length==0||rows.Any(x=>x.paired||!Same(x.path,x)))throw new IOException("Select verified main versions first.");
  Update(p=>{foreach(var x in rows.Reverse())p.Record(name,x.id);});
  Log("Added versions to profile "+rows.Length);
 }
 public void Unlink(string name,string[] ids){
  if(name==null||!Profiles.Runs.ContainsKey(name)||ids.Length==0)throw new IOException("Select a profile and at least one version.");
  Update(p=>{
   p.Runs[name].RemoveAll(id=>ids.Contains(id));
   if(p.Runs[name].Count==0&&name!=p.Active)p.Runs.Remove(name);
  });
  Log("Detached versions "+ids.Length);
 }
 public void RenameProfile(string input){
  string name=Profiles.Name(input);
  if(name==Profiles.Active)name=input.Trim();
  if(name==Profiles.Active)return;
  if(Profiles.Runs.ContainsKey(name))throw new IOException("That profile already exists.");
  Update(p=>{p.Runs.Add(name,p.Runs[p.Active]);p.Runs.Remove(p.Active);p.Active=name;});
 }
 void Remember(Save previous,Save target,string destination){
  Update(p=>{
   if(previous!=null)p.Record(p.Active,previous.id);
   p.Active=destination;
   p.Record(destination,target.id);
  });
 }

 public const string Name="deforest-save-11.json";
 public string main,root,log;
 public bool guard=true;
 public Vault(string parent){
 main=Path.Combine(parent,"Deforest a Planet",Name);
 root=Path.Combine(parent,"Deforest a Planet Backups");
 Directory.CreateDirectory(root);
 log=Path.Combine(root,"manager.log");Profiles=ReadProfiles();
 guard=!File.Exists(Path.Combine(root,"guard.off"));
 }
 public void Log(string s){File.AppendAllText(log,DateTime.Now.ToString("s")+"  "+s+Environment.NewLine);}
 public void DeleteSnapshot(Save s){
 var dir=Directory.GetParent(s.path);
 if(dir.Parent.FullName!=root||!List().Any(x=>x.path==s.path&&x.id==s.id)||
 (dir.Attributes&FileAttributes.ReparsePoint)!=0||(File.GetAttributes(s.path)&FileAttributes.ReparsePoint)!=0)
 throw new IOException("Backup changed. Reopen the manager before deleting.");
 if(Profiles.Owner(s.id)!=null)Update(p=>{foreach(var key in p.Runs.Keys.ToArray())if(p.Runs[key].Remove(s.id)&&p.Runs[key].Count==0&&key!=p.Active)p.Runs.Remove(key);});
 Log("Removing snapshot "+s.id);
 File.Delete(s.path);
 if(!Directory.EnumerateFileSystemEntries(dir.FullName).Any())Directory.Delete(dir.FullName);
 File.Delete(LabelPath(s));File.Delete(Links(s));Log("Removed snapshot "+s.id);
 }
 public static Save[] Nearby(string folder){
 var result=new List<Save>();
 foreach(string f in Directory.EnumerateFiles(folder)){
 if(!new[]{".json",".bak"}.Contains(Path.GetExtension(f),StringComparer.OrdinalIgnoreCase))continue;
 try{
 if((File.GetAttributes(f)&(FileAttributes.ReparsePoint|FileAttributes.Offline))!=0)continue;
 var a=new Save(f);a.label=Path.GetFileName(f);result.Add(a);
 }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 return result.ToArray();
 }
 public const string CycleLabel="Close game before import or restore, then launch via Steam";
 public void Guard(){
 if(guard && Process.GetProcessesByName("Deforest a Planet").Length>0)throw new IOException("Close Deforest a Planet before changing saves.\n\nOr open Settings and enable:\n\""+CycleLabel+"\"");
 }
 public string LabelPath(Save s){return Path.Combine(root,s.id+".txt");}
 public void Rename(Save s,string text){
 if(text.Trim().Length==0)File.Delete(LabelPath(s));else File.WriteAllText(LabelPath(s),text.Trim());
 Log("Label updated "+s.id);
 }
 public List<Save> List(){
 var a=new List<Save>();
 foreach(string dir in Directory.GetDirectories(root).OrderByDescending(x=>x)){
 string f=Path.Combine(dir,Name);
 if(!File.Exists(f))f+=".bak";
 if(!File.Exists(f))continue;
 try{
 var s=new Save(f);
 var origin=Path.GetFileName(dir).Split('_')[2];
 s.source=origin=="Imported"?"Import":origin=="AutoBackup"?"AutoBackup":origin=="Manual"?"Manual":"Backup";
 if(!Path.GetFileName(dir).EndsWith(s.id.Substring(0,12)))throw new IOException("Checksum mismatch");
 s.label=File.Exists(LabelPath(s))?File.ReadAllText(LabelPath(s)):Path.GetFileName(dir).Split('_')[0]+"  "+Path.GetFileName(dir).Split('_')[1].Replace('-',':');
 a.Add(s);
 }catch(Exception e){Log("Skipped "+Path.GetFileName(dir)+" "+e.Message);}
 }
 var order=new Dictionary<string,string>();
 var origins=new Dictionary<string,string>();
 var pending=new List<string>();
 int sequence=0;
 if(File.Exists(log))foreach(var line in File.ReadLines(log)){
 sequence++;
 var t=line.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
 if(t.Length<3||t[0].Length!=19){pending.Clear();continue;}
 var stamp=t[0].Replace("T","_").Replace(":","-");
 if(t[1]=="Archived"&&t.Length==4){
 var id=t[3];origins.Remove(id);
 order[id]=stamp+sequence.ToString("D10");
 if(t[2]=="Steam"||t[2]=="Recovery")pending.Add(id);
 continue;
 }
 if(t[1]=="Verified"&&t.Length==3)order[t[2]]=stamp+sequence.ToString("D10");
 if(t[1]=="Switch"&&t[2]=="started"){
 foreach(string id in pending)origins[id]="AutoBackup";
 }else if((t[1]=="Backup"&&t[2]=="checked")||(t.Length==5&&t[1]=="Live"&&t[2]=="backup"&&t[3]=="verified")){
 foreach(string id in pending)origins[id]="Manual";
 }
 pending.Clear();
 }
 foreach(var item in a)if(item.source=="Backup"&&origins.ContainsKey(item.id))item.source=origins[item.id];
 return a.OrderByDescending(x=>order.ContainsKey(x.id)?order[x.id]:Directory.GetParent(x.path).Name.Substring(0,19)+"0000000000",StringComparer.Ordinal).ThenByDescending(x=>x.source=="Import").ToList();
 }
 string Links(Save s){return Path.Combine(root,s.id+".pairs");}
 public void Pair(Save mainSave,Save fallback){
 if(mainSave==null)return;
 string file=Links(mainSave);
 string id=fallback==null?"-":fallback.id;
 if(!File.Exists(file)||!File.ReadLines(file).Contains(id))File.AppendAllText(file,id+Environment.NewLine);
 }
 public List<Save> Groups(List<Save> all){
 var pairs=new Dictionary<string,List<string>>();
 string last=null;
 if(File.Exists(log))foreach(string line in File.ReadLines(log)){
 string[] a=line.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
 if(a.Length==4&&a[1]=="Archived"&&a[2]=="Recovery"&&last!=null)pairs[last]=new List<string>{a[3]};
 if(a.Length==4&&a[1]=="Removed"&&a[2]=="snapshot"){
 pairs.Remove(a[3]);foreach(var group in pairs.Values)group.Remove(a[3]);
 }
 last=a.Length==4&&a[1]=="Archived"&&(a[2]=="Steam"||a[2]=="Manual"||a[2]=="AutoBackup")?a[3]:null;
 }
 foreach(var x in all){
 x.copies.Clear();x.recovery=Directory.GetParent(x.path).Name.Contains("_Recovery_");
 if(File.Exists(Links(x))){
 if(!pairs.ContainsKey(x.id))pairs[x.id]=new List<string>();
 pairs[x.id].AddRange(File.ReadLines(Links(x)).Reverse());
 x.recovery=false;
 }
 }
 var hidden=new HashSet<string>();
 foreach(var x in all.Where(t=>!t.recovery&&pairs.ContainsKey(t.id))){
 foreach(var key in pairs[x.id].Distinct()){
 var child=all.FirstOrDefault(y=>y.id==key);
 if(child==null)continue;
 var linked=child.AsRecovery(x.label);linked.parent=x;x.copies.Add(linked);
 if(child.recovery)hidden.Add(child.id);
 }
 }
 return all.Where(x=>!hidden.Contains(x.id)).ToList();
 }
 public Save Current(){return File.Exists(main)?new Save(main):null;}
 public void Archive(Save s,string source){
 if(s==null||List().Any(x=>x.id==s.id))return;
 var dir=Path.Combine(root,DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss")+"_"+source+"_"+s.info.Split('/')[0].Trim()+"_"+s.id.Substring(0,12));
 if(Directory.Exists(dir))throw new IOException("Existing backup failed verification. Check the log.");
 Directory.CreateDirectory(dir);
 string p=Path.Combine(dir,Name+(s.path.EndsWith(".bak",StringComparison.OrdinalIgnoreCase)?".bak":""));
 File.WriteAllBytes(p,s.data);
 if(new Save(p).id!=s.id)throw new IOException("Backup verification failed.");
 Log("Archived "+source+" "+s.id);
 }
 public bool Cycle {
 get{return File.Exists(Path.Combine(root,"cycle.on"));}
 set{string p=Path.Combine(root,"cycle.on");if(value)File.WriteAllText(p,"Steam");else File.Delete(p);}
 }
 public Save StablePair(out Save b,int pause){
 string bak=main+".bak";
 for(int n=0;n<8;n++){
 try{
 var c=Current();b=File.Exists(bak)?new Save(bak):null;
 Thread.Sleep(pause);
 if(Same(main,c)&&Same(bak,b))return c;
 }catch(IOException){Thread.Sleep(150);}
 }
 throw new IOException("Save files are busy or unreadable. Wait for autosave to finish and try again.");
 }
 public void Backup(){
 Save b;var c=StablePair(out b,180);
 if(c==null)throw new IOException("Wait for the game to save progress to disk first.");
 Archive(c,"Manual");Archive(b,"Recovery");Pair(c,b);
 Update(p=>p.Record(p.Active,c.id));Log("Live backup verified "+c.id);
 }
 static bool Same(string p,Save s){return s==null?!File.Exists(p):File.Exists(p)&&new Save(p).id==s.id;}
 static void Put(string p,Save s,Save expected){
 string tmp=p+"."+Guid.NewGuid().ToString("N")+".tmp";
 try{
 File.WriteAllBytes(tmp,s.data);
 if(new Save(tmp).id!=s.id||!Same(p,expected))throw new IOException("Save changed during transfer. Try again.");
 if(expected==null)File.Move(tmp,p);else File.Replace(tmp,p,null);
 }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 public void Switch(Save target,Save previous,string profile=null){
 string destination=Profiles.Name(profile??Profiles.Active);
 Guard();
 if(!Directory.Exists(Path.GetDirectoryName(main)))throw new IOException("Launch the Steam game once, then close it.");
 if(!Same(main,previous)||!Same(target.path,target))throw new IOException("Save changed. Try again.");
 if(previous!=null&&previous.id==target.id){Archive(target,"Imported");Pair(target,null);Remember(previous,target,destination);Log("Verified "+target.id);return;}
 string bak=main+".bak";
 Save b=File.Exists(bak)?new Save(bak):null;
 Archive(previous,"AutoBackup");Archive(b,"Recovery");Pair(previous,b);Archive(target,"Imported");Pair(target,null);
 Log("Switch started "+target.id+" guard="+guard);
 Guard();
 bool changed=false;
 try{
 Put(bak,target,b);changed=true;
 Guard();Put(main,target,previous);
 if(!Same(main,target)||!Same(bak,target))throw new IOException("Verification failed.");
 Remember(previous,target,destination);
 }catch{
 if(changed){
 if(Same(main,target)){if(previous==null)File.Delete(main);else Put(main,previous,target);}
 if(Same(bak,target)){if(b==null)File.Delete(bak);else Put(bak,b,target);}
 }
 throw;
 }
 Log("Verified "+target.id);
 }
}
class SaveGrid:DataGridView {
 public bool Expandable=true;
 bool CanOpen(int i){
 if(!Expandable||i<0||i>=Rows.Count)return false;
 var item=Rows[i].Tag as Save;
 return item!=null&&!item.paired&&item.copies.Count>0;
 }
 internal void ToggleCopies(int i){
 if(!CanOpen(i))return;
 var row=Rows[i];var item=(Save)row.Tag;
 ClearSelection();CurrentCell=row.Cells[5];row.Selected=true;
 if(i+1<Rows.Count&&((Save)Rows[i+1].Tag).parent==item){
 while(i+1<Rows.Count&&((Save)Rows[i+1].Tag).parent==item)Rows.RemoveAt(i+1);
 row.Cells[5].Value="+";row.Cells[5].ToolTipText="Show recovery copies";
 }else{
 int at=i;
 foreach(var child in item.copies)AddSave(child,++at);
 row.Cells[5].Value="\u2212";row.Cells[5].ToolTipText="Hide recovery copies";
 if(!Rows[i+1].Displayed)FirstDisplayedScrollingRowIndex=i;
 }
 }
 public SaveGrid(){
 CellClick+=(o,e)=>{if(e.ColumnIndex==5&&CanOpen(e.RowIndex)){
 var row=Rows[e.RowIndex];BeginInvoke((Action)(()=>{if(row.DataGridView==this)ToggleCopies(row.Index);}));}};
 CellMouseEnter+=(o,e)=>Cursor=e.ColumnIndex==5&&CanOpen(e.RowIndex)?Cursors.Hand:Cursors.Default;
 KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Space&&CurrentCell!=null&&CurrentCell.ColumnIndex==5&&CanOpen(CurrentCell.RowIndex)){ToggleCopies(CurrentCell.RowIndex);e.SuppressKeyPress=true;}};
 DoubleBuffered=true;ReadOnly=true;AllowUserToAddRows=false;AllowUserToDeleteRows=false;
 AllowUserToResizeRows=false;AllowUserToResizeColumns=false;RowHeadersVisible=false;
 SelectionMode=DataGridViewSelectionMode.FullRowSelect;MultiSelect=true;
 BorderStyle=BorderStyle.None;CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;
 ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;EnableHeadersVisualStyles=false;
 BackgroundColor=Color.FromArgb(24,40,33);GridColor=Color.FromArgb(50,72,60);
 Font=new Font("Segoe UI",9);RowTemplate.Height=27;
 ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
 ColumnHeadersHeight=29;
 var lime=Color.FromArgb(188,247,139);
 ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle{BackColor=Color.FromArgb(36,62,49),ForeColor=lime,SelectionBackColor=Color.FromArgb(36,62,49),SelectionForeColor=lime,Font=new Font("Segoe UI",9,FontStyle.Bold),Padding=new Padding(5,0,0,0)};
 DefaultCellStyle=new DataGridViewCellStyle{BackColor=BackgroundColor,ForeColor=Color.White,SelectionBackColor=Color.FromArgb(61,101,73),SelectionForeColor=Color.White,Padding=new Padding(5,0,0,0),WrapMode=DataGridViewTriState.False};
 AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(29,48,39);
 string[] titles={"Save name","Source","Planet","Version","Playtime","Recovery"};
 int[] widths={165,98,58,67,117,77};
 for(int i=0;i<titles.Length;i++){
 var col=new DataGridViewTextBoxColumn{HeaderText=titles[i],Width=widths[i],SortMode=DataGridViewColumnSortMode.NotSortable};
 if(i==0)col.AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill;
 if(i==2||i==3){col.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleCenter;col.HeaderCell.Style.Alignment=DataGridViewContentAlignment.MiddleCenter;}
 if(i==5){col.DefaultCellStyle.ForeColor=lime;col.DefaultCellStyle.SelectionForeColor=lime;col.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleCenter;col.HeaderCell.Style.Alignment=DataGridViewContentAlignment.MiddleCenter;}
 Columns.Add(col);
 }
 }
 public Save SelectedItem{get{return SelectedRows.Count==1?SelectedRows[0].Tag as Save:null;}}
 public void AddSave(Save x,int at=-1){
 var parts=x.info.Split('/');
 var child=x.paired;
 var same=child&&x.parent!=null&&x.parent.id==x.id;
 object[] values={child?"   >  "+x.label:x.label,child||x.recovery?"Recovery":x.source,parts[0].Replace("Planet","").Trim(),parts[1].Trim(),parts[2].Trim(),child||x.recovery?(same?"Same":".bak"):Expandable&&x.copies.Count>0?"+":""};
 if(at<0)at=Rows.Add(values);else Rows.Insert(at,values);
 var row=Rows[at];row.Tag=x;
 if(CanOpen(at)){row.Cells[5].Style.Font=ColumnHeadersDefaultCellStyle.Font;row.Cells[5].ToolTipText="Show recovery copies";}
 if(child||x.recovery){
 var style=row.DefaultCellStyle;
 style.BackColor=Color.FromArgb(48,39,69);style.ForeColor=Color.FromArgb(227,211,255);
 style.SelectionBackColor=Color.FromArgb(97,70,139);style.SelectionForeColor=Color.White;
 row.Cells[5].Style.ForeColor=Color.Plum;row.Cells[5].Style.SelectionForeColor=Color.White;
 row.Cells[5].ToolTipText=same?"Identical to main save":"Recovery file";
 }
 var tint=child||x.recovery?Color.Plum:x.source=="Import"?Color.FromArgb(126,216,255):x.source=="AutoBackup"?Color.FromArgb(255,201,108):x.source=="Manual"?Color.FromArgb(188,247,139):Color.LightGray;
 row.Cells[1].Style.ForeColor=tint;row.Cells[1].Style.SelectionForeColor=tint;row.Cells[0].ToolTipText=x.label+"   /   "+Directory.GetParent(x.path).Name.Substring(0,19);
 }
 public void LoadRows(IEnumerable<Save> saves,string id){
 Rows.Clear();int index=0;
 foreach(var x in saves){AddSave(x);if(x.id==id)index=Rows.Count-1;}
 ClearSelection();
 if(Rows.Count>0){CurrentCell=Rows[index].Cells[0];Rows[index].Selected=true;}
 }
}
static class BrowserExport {
 public const string Game="https://venusian-games.itch.io/deforest-a-planet";
 public static string Prepare(string parent){
 byte[] zip;
 using(var stream=typeof(BrowserExport).Assembly.GetManifestResourceStream("Exporter.zip"))
 using(var buffer=new MemoryStream()){stream.CopyTo(buffer);zip=buffer.ToArray();}
 using(var hash=SHA256.Create())if(BitConverter.ToString(hash.ComputeHash(zip)).Replace("-","")!="4656870B18AFF56A65D97EA61A04A6366F06446CF12222C378A42BDEA0262087")throw new IOException("Bundled exporter verification failed.");
 string folder=Path.Combine(parent,"Save Exporter 1.1.0");
 if(Directory.Exists(folder))folder+=" "+Guid.NewGuid().ToString("N").Substring(0,8);
 using(var archive=new System.IO.Compression.ZipArchive(new MemoryStream(zip))){
 foreach(var entry in archive.Entries){
 if(entry.Name.Length==0)continue;
 string dest=Path.Combine(folder,entry.FullName);
 Directory.CreateDirectory(Path.GetDirectoryName(dest));
 using(var src=entry.Open())using(var file=new FileStream(dest,FileMode.CreateNew,FileAccess.Write))src.CopyTo(file);
 }}
 return folder;
 }
 public static string Downloads(){
 return Environment.ExpandEnvironmentVariables((string)Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders","{374DE290-123F-4565-9164-39C4925E467B}",Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads")));
 }
 public static Save Latest(string folder){
 foreach(var file in new DirectoryInfo(folder).EnumerateFiles("deforest-save-11*.json").Where(f=>System.Text.RegularExpressions.Regex.IsMatch(f.Name,@"^deforest-save-11( \(\d+\))?\.json$",System.Text.RegularExpressions.RegexOptions.IgnoreCase)).OrderByDescending(f=>f.LastWriteTimeUtc)){
 if((file.Attributes&(FileAttributes.ReparsePoint|FileAttributes.Offline))!=0)continue;
 return new Save(file.FullName);
 }
 throw new IOException("No exported save in Downloads. Use Choose file if you saved it elsewhere.");
 }
}
class SetupGuide:Form {
 public Save SelectedSave;
 int step;
 bool edge;
 string folder="";
 Color dark=Color.FromArgb(16,27,22),panel=Color.FromArgb(35,55,45),lime=Color.FromArgb(188,247,139);
 Label title=new Label(),progress=new Label(),status=new Label();
 TextBox body=new TextBox(),value=new TextBox();
 Button primary,secondary,next,back,copyAll,skip;
 bool manualBrowser;
 string browser{get{return edge?"Edge":"Chrome";}}
 string address{get{return edge?"edge://extensions":"chrome://extensions";}}
 const string root="Save Exporter for Deforest a Planet";
 T Put<T>(T c,int x,int y,int w,int h)where T:Control{c.SetBounds(x,y,w,h);Controls.Add(c);return c;}
 Button Make(string text,int x,int y,int w,Action run,bool bright=false){
 var b=Put(new Button{Text=text,Cursor=Cursors.Hand,FlatStyle=FlatStyle.Flat,BackColor=bright?lime:panel,ForeColor=bright?dark:Color.White},x,y,w,38);
 b.FlatAppearance.BorderSize=0;b.Click+=(o,e)=>{try{run();}catch(Exception ex){MessageBox.Show(this,ex.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Information);}};return b;
 }
 internal Action<string> OpenDefault=url=>Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
 internal const string AndroidSite="https://deforest.ism-tools.com/";
 readonly bool mobile;
 public SetupGuide(bool android=false){
 mobile=android;
 Text="Deforest a Planet   /   itch.io";Font=new Font("Segoe UI",10);ForeColor=Color.White;BackColor=dark;
 ClientSize=new Size(586,435);StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;MinimizeBox=MaximizeBox=false;
 Put(progress,24,17,538,22).ForeColor=lime;
 Put(title,22,44,548,43).Font=new Font("Segoe UI",17,FontStyle.Bold);
 foreach(var t in new[]{body,value}){t.ReadOnly=true;t.Multiline=true;t.BorderStyle=BorderStyle.None;t.BackColor=dark;t.ForeColor=Color.White;t.ShortcutsEnabled=true;t.TabStop=true;}
 Put(body,24,94,538,89);Put(value,24,184,538,48);value.ForeColor=lime;value.Click+=(o,e)=>{if(step==1)primary.PerformClick();else if(manualBrowser)Copy(folder,"Folder path copied.");};
 primary=Make("",24,239,268,MainAction,true);
 secondary=Make("",302,239,260,Other);
 Put(status,24,288,538,46).ForeColor=lime;
 back=Make("Back",24,339,86,()=>ShowStep(manualBrowser?0:step-1));
 copyAll=Make("Copy all instructions",119,339,197,()=>Copy(Guide(),"All instructions copied."));
 next=Make("",325,339,237,()=>ShowStep(step+1),true);
 skip=Make("Already installed? Skip to the game",24,387,538,()=>{
 if(mobile){
  try{OpenDefault(AndroidSite);status.Text="WebUSB required. If unavailable, try Chrome or Edge.";}
  catch{Copy(AndroidSite,"Link copied. Paste it into a WebUSB browser.");}
  return;
 }
 if(step==0){
  if(folder=="")folder=BrowserExport.Prepare(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ISM Tools","Deforest"));
  Copy(folder,"Folder copied. Enable Developer mode > Load unpacked. After export, choose your file.");
  manualBrowser=true;ShowStep(4);progress.Text="ITCH.IO    /    OTHER CHROMIUM BROWSER";title.Text="Install and export manually";body.Text="1. In Extensions, enable Developer mode > Load unpacked.\r\n2. Paste the copied folder path. Keep that folder in place.\r\n3. Open your itch.io game and use Save Exporter > Download save.";value.Text=folder;status.Text="Folder copied. Choose the downloaded save below. Firefox is not supported by this package.";
  return;
 }
 ShowStep(3);});
 if(mobile)Text="Deforest a Planet   /   Android USB";
 ShowStep(0);
 ActiveControl=primary;
 Shown+=(o,e)=>{primary.Focus();body.DeselectAll();value.DeselectAll();};
 }
 string Guide(){
 if(manualBrowser)return "Enable Developer mode in Extensions. Load unpacked folder "+folder+". Keep it in place. Open "+BrowserExport.Game+" in the profile where you played. Use Save Exporter > Download save, then choose the downloaded file.";
 if(mobile)return "On your PC, open "+AndroidSite+" in a WebUSB browser (Chrome, Edge or Opera). Save and close the Android game. Use a USB data cable and follow the website instructions. Download deforest-save-11.json, disconnect and turn off USB debugging. Return to Save Manager, select the file and review the planet and date before importing.";
 return "Deforest a Planet - itch.io to Steam\r\n"+
 "Manual setup is temporary pending Chrome Web Store approval.\r\n\r\n1. Use the browser profile you played in. Paste chrome://extensions in Chrome or edge://extensions in Edge. Press Enter.\r\n"+
 "2. Turn on Developer mode. In Save Manager, click Prepare and copy folder. In the browser, click Load unpacked. Paste the path into the Folder field and click Select Folder. Keep that folder in place.\r\n"+
 (folder==""?"":"Extension folder: "+folder+"\r\n")+
 "3. Open "+BrowserExport.Game+" and let the game autosave. Open Extensions > "+root+" > Download save.\r\n"+
 "4. Click Find latest in Downloads. Check the date and planet before selecting the file. Confirm the import separately.";
 }
 void Copy(string text,string hint){WriteClipboard(text);status.Text=hint;}
 void ShowStep(int n){
 if(n==0)manualBrowser=false;step=n;progress.Text="ITCH.IO    /    "+(n==0?"BROWSER":browser.ToUpperInvariant()+"    /    STEP "+n+" OF 4");
 status.Text=value.Text="";value.Cursor=Cursors.IBeam;back.Enabled=n>0;next.Visible=n>0&&n<4;skip.Visible=n>0&&n<3;
 if(mobile){
 progress.Text=n==0?"ANDROID USB    /    STEP 1 OF 2":"ANDROID USB    /    STEP 2 OF 2";
 skip.Visible=n==0;skip.Text="Open in default browser";next.Visible=n==0;next.Text="I downloaded my save";
 if(n==0){
 title.Text="Export your Android save";
 body.Text="1. Save and close the game on your phone. Connect it by USB.\r\n2. Open the exporter below and follow the website instructions.\r\n3. Download deforest-save-11.json, then return here.\r\nDisconnect and turn off USB debugging when finished.";
 value.Text=AndroidSite;primary.Text="Open exporter in Chrome";secondary.Text="Open exporter in Edge";
 status.Text="WebUSB required. Use Chrome, Edge or Opera. Firefox lacks WebUSB.";
 }else{
 title.Text="Select your Android save";
 body.Text="Check the filename, date and planet. Downloads may also contain itch.io saves with the same name. Choose the file manually if you are unsure.\r\n\r\nYou will review the save before it replaces any Steam files.";
 value.Text=Vault.Name;primary.Text="Choose downloaded file...";secondary.Text="Find latest in Downloads";
 }
 return;
 }
 if(n==0){
 title.Text="Where did you play?";
 body.Text="Choose the browser you played in. You can review the setup steps before opening it.\r\n\r\nUse the profile that holds your game progress.";
 primary.Text="Google Chrome";secondary.Text="Microsoft Edge";status.Text="Manual setup is temporary while Google reviews the Chrome Web Store submission.";
 skip.Visible=true;skip.Text="Other Chromium browser (experimental) - copy unpacked folder";
 }else if(n==1){
 title.Text="Open Extensions in "+browser;
 body.Text="1. Click Open "+browser+" and copy address below.\r\n2. If a blank tab opens, press Ctrl + L, Ctrl + V, then Enter.\r\n3. Turn on Developer mode. Return here and click Next.";
 primary.Text="Open "+browser+" and copy address";secondary.Text="Use "+(edge?"Chrome":"Edge")+" instead";
 value.Text=address;value.Cursor=Cursors.Hand;next.Text="Next: Load the exporter";skip.Text="Already installed? Skip setup";
 }else if(n==2){
 title.Text="Load the exporter";
 body.Text="1. Click Prepare and copy folder to return to your browser.\r\n2. In "+browser+", turn on Developer mode, then click Load unpacked.\r\n3. Paste the path into the Folder field and click Select Folder.\r\nKeep the folder in place while the extension is installed.";
 value.Text=folder;primary.Text=folder==""?"Prepare and copy folder":"Copy folder path";
 secondary.Text="Show folder";next.Text="Next: Export my save";
 }else if(n==3){
 title.Text="Download your itch.io save";
 body.Text="Open the game in the profile where you played. Check your progress and let it autosave. Keep the game tab active.\r\n\r\nPuzzle icon > Save Exporter for Deforest a Planet > Download save.";
 value.Text=BrowserExport.Game;primary.Text="Open game in "+browser;secondary.Text="Copy game link";next.Text="I downloaded my save";
 }else{
 title.Text="Find your downloaded save";
 body.Text="Choose the latest download or browse for the file yourself. Check the planet and date.\r\n\r\nYou can review your choice before replacing any Steam files.";
 value.Text=Vault.Name;primary.Text="Find latest in Downloads";secondary.Text="Choose file...";
 }
 }
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr hwnd,int cmd);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
 internal Action<bool,string> OpenBrowser=LaunchBrowser;
 internal Action<string> WriteClipboard=Clipboard.SetText;
 internal static string BrowserPath(bool useEdge){
 string exe=useEdge?"msedge.exe":"chrome.exe";
 foreach(var hive in new[]{"HKEY_CURRENT_USER","HKEY_LOCAL_MACHINE"}){
 var path=Microsoft.Win32.Registry.GetValue(hive+@"\Software\Microsoft\Windows\CurrentVersion\App Paths\"+exe,"",null) as string;
 if(!String.IsNullOrEmpty(path)&&File.Exists(path.Trim('"')))return path.Trim('"');
 }
 foreach(var dir in new[]{Environment.SpecialFolder.ProgramFiles,Environment.SpecialFolder.ProgramFilesX86,Environment.SpecialFolder.LocalApplicationData}){
 var path=Path.Combine(Environment.GetFolderPath(dir),useEdge?@"Microsoft\Edge\Application":@"Google\Chrome\Application",exe);
 if(File.Exists(path))return path;
 }
 return null;
 }
 static void LaunchBrowser(bool useEdge,string url){
 if(url==null){
 foreach(var p in Process.GetProcessesByName(useEdge?"msedge":"chrome"))using(p){
 try{
 var hwnd=p.MainWindowHandle;
 if(hwnd==IntPtr.Zero)continue;
 if(IsIconic(hwnd))ShowWindowAsync(hwnd,9);
 if(!SetForegroundWindow(hwnd))throw new IOException("Folder path copied. Switch back to the Extensions tab with Alt + Tab.");
 return;
 }catch(InvalidOperationException){}
 }
 }
 string path=BrowserPath(useEdge);
 if(path==null)throw new IOException("Browser not found. Open "+(useEdge?"Edge":"Chrome")+" manually and follow the instructions.");
 Process.Start(new ProcessStartInfo(path,url??(useEdge?"edge://extensions":"chrome://extensions")){UseShellExecute=false});
 }
 void OpenExtensions(){
 ShowStep(1);
 try{Copy(address,"Address copied. If a new tab appears, press Ctrl + L, Ctrl + V, then Enter.");}
 catch(System.Runtime.InteropServices.ExternalException){status.Text="Clipboard busy. Select the address above and copy it manually.";}
 OpenBrowser(edge,address);
 }
 void MobileAction(bool second){
 if(step==0){
 try{OpenBrowser(second,AndroidSite);status.Text="After downloading, click I downloaded my save.";}
 catch{Copy(AndroidSite,"Website address copied. Paste it in Chrome or Edge on your PC.");}
 }else if(second)Review(BrowserExport.Latest(BrowserExport.Downloads()));
 else using(var picker=new OpenFileDialog{RestoreDirectory=true,InitialDirectory=BrowserExport.Downloads()})if(picker.ShowDialog(this)==DialogResult.OK)Review(new Save(picker.FileName));
 }
 void MainAction(){
 if(mobile){MobileAction(false);return;}
 if(step==0){edge=false;ShowStep(1);}
 else if(step==1)OpenExtensions();
 else if(step==2){
 if(folder=="")folder=BrowserExport.Prepare(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ISM Tools","Deforest"));
 value.Text=folder;primary.Text="Copy folder path";Copy(folder,"Folder copied. In "+browser+", click Load unpacked and paste the path.");OpenBrowser(edge,null);
 }else if(step==3){
 try{OpenBrowser(edge,BrowserExport.Game);}catch{Copy(BrowserExport.Game,"Game link copied. Paste it in your game profile.");}
 }else Review(BrowserExport.Latest(BrowserExport.Downloads()));
 }
 void Other(){
 if(mobile){MobileAction(true);return;}
 if(step<=1){edge=step==0||!edge;ShowStep(1);}
 else if(step==2){if(folder==""){status.Text="Prepare the folder first.";return;}Process.Start("explorer.exe","\""+folder+"\"");}
 else if(step==3)Copy(BrowserExport.Game,"Game link copied.");
 else using(var d=new OpenFileDialog{RestoreDirectory=true})if(d.ShowDialog(this)==DialogResult.OK)Review(new Save(d.FileName));
 }
 void Review(Save s){
 if(MessageBox.Show(this,s.path+"\r\n"+File.GetLastWriteTime(s.path).ToString("g")+"\r\n"+s.info+"\r\n\r\nSelect this file for review?","Check download",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes){SelectedSave=s;DialogResult=DialogResult.OK;}
 }
}
class Window:Form{
 ComboBox profiles;
 Label activeTitle;
 Button resume,addProfile,unlink;
 bool filling;
 string Preview {get{return profiles.SelectedIndex<=0?null:profiles.Text;}}
 void FillProfiles(string wanted){
  filling=true;
  try{
   profiles.Items.Clear();profiles.Items.Add("All saves");
   foreach(string key in v.Profiles.Runs.Keys)profiles.Items.Add(key);
   profiles.SelectedIndex=Math.Max(0,profiles.Items.IndexOf(wanted??"All saves"));
  }finally{filling=false;}
 }
 string PromptProfile(string title,string hint,string initial,bool renameOnly=false){
  using(var box=new Form{Text=title,Font=Font,BackColor=ink,ForeColor=Color.White,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,ClientSize=new Size(470,168)}){
   var help=new Label{Text=hint,ForeColor=green};help.SetBounds(18,14,434,48);
   var input=new ComboBox{MaxLength=32,BackColor=panel,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
   if(!renameOnly)foreach(string key in v.Profiles.Runs.Keys)input.Items.Add(key);
   input.Text=initial;input.SetBounds(18,65,434,30);
   var ok=new Button{Text=title,DialogResult=DialogResult.OK,FlatStyle=FlatStyle.Flat,BackColor=green,ForeColor=ink};
   var cancel=new Button{Text="Cancel",DialogResult=DialogResult.Cancel,FlatStyle=FlatStyle.Flat,BackColor=panel};
   ok.SetBounds(220,112,232,36);cancel.SetBounds(18,112,190,36);
   box.Controls.AddRange(new Control[]{help,input,cancel,ok});box.AcceptButton=ok;box.CancelButton=cancel;box.ActiveControl=input;
   return box.ShowDialog(this)==DialogResult.OK?v.Profiles.Name(input.Text):null;
  }
 }
 void AddProfile(){
  var rows=list.SelectedRows.Cast<DataGridViewRow>().OrderBy(x=>x.Index).Select(x=>(Save)x.Tag).ToArray();
  if(rows.Length==0||rows.Any(x=>x.paired))throw new IOException("Select main versions to add.");
  string first=File.Exists(v.LabelPath(rows[0]))?rows[0].label:"";
  string name=PromptProfile("Add to profile","Type a new name or choose a profile. The top selected version becomes its resume point. Steam stays unchanged.",first);
  if(name==null)return;
  v.AddVersions(name,rows);FillProfiles(name);Reload(rows[0].id);
  msg.Text=resume.Enabled?"History updated. Use Switch to play this profile.":"Active history updated. Steam files unchanged.";
 }
 void ResumeProfile(){
  string name=Preview;
  if(name==null||name==v.Profiles.Active)return;
  Apply(v.Profiles.Latest(name,v.Groups(v.List())),name);
 }

 Vault v; Save target; Label current,chosen,msg,caption;SaveGrid list; TextBox edit;Button toggle;CheckBox protect,cycle; ComboBox nearby; Label heading; Button import; bool busy;
 Color green=Color.FromArgb(188,247,139),ink=Color.FromArgb(16,27,22),panel=Color.FromArgb(35,55,45),muted=Color.FromArgb(180,201,188);
 T Add<T>(T c,int x,int y,int w,int h) where T:Control{
 c.SetBounds(x,y,w,h);Controls.Add(c);return c;
 }
 Label L(string t,int x,int y,int w,int h,float size,Color color){
 return Add(new Label{Text=t,ForeColor=color,Font=new Font("Segoe UI",size,size>=11?FontStyle.Bold:FontStyle.Regular),AutoEllipsis=true,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft},x,y,w,h);
 }
 Button B(string t,int x,int y,int w,Action a,bool bright=false){
 var b=Add(new Button{Text=t,FlatStyle=FlatStyle.Flat,BackColor=bright?green:panel,ForeColor=bright?ink:Color.White,Cursor=Cursors.Hand},x,y,w,34);
 b.FlatAppearance.BorderSize=0;b.Click+=(o,e)=>Run(a);return b;
 }
 void Run(Action a){
 try{a();}catch(Exception ex){try{v.Log("Error "+ex.Message);}catch{}msg.Text="Action stopped. Check the log for details.";MessageBox.Show(this,ex.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 }
 bool Ask(string t){return MessageBox.Show(this,t,Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;}
 public Window(Vault store){
 v=store;Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Text="Deforest a Planet   /   Save Manager";Font=new Font("Segoe UI",10);BackColor=ink;ForeColor=Color.White;
 FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.None;AutoScroll=true;
 ClientSize=new Size(644,316);
 Add(new PictureBox{Image=Icon.ToBitmap(),SizeMode=PictureBoxSizeMode.Zoom},22,10,48,48);
 L("Deforest a Planet",80,9,356,46,23,green);
 L("SAVE MANAGER   /   0.18",445,14,180,32,10,muted);
 activeTitle=L("CURRENT STEAM SAVE",24,62,326,20,9,muted);
 current=L("",24,82,320,29,11,Color.White);
 int start=Controls.Count;
 heading=L("IMPORT FROM FILE",24,121,590,20,9,muted);
 chosen=L("",24,141,595,28,10,Color.White);
 B("Choose file...",24,177,124,Pick);
 import=B("Import selected file",156,177,184,()=>Apply(target),true);
 B("itch.io",348,177,106,()=>BrowserGuide(false));
 B("Android / USB",462,177,158,()=>BrowserGuide(true));
 nearby=Add(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Visible=false,BackColor=panel,ForeColor=Color.White,FlatStyle=FlatStyle.Flat},24,143,596,29);
 nearby.SelectedIndexChanged+=(o,e)=>{if(nearby.Visible)target=nearby.SelectedItem as Save;};
 imports=Controls.Cast<Control>().Skip(start).ToArray();
 start=Controls.Count;
 cycle=Add(new CheckBox{Text=Vault.CycleLabel,ForeColor=green},24,250,592,28);
 
 Activated+=(o,e)=>{if(!busy && view==0 && Visible)Run(()=>Reload(null));};
 FormClosing+=(o,e)=>{if(busy)e.Cancel=true;};
 protect=Add(new CheckBox{Text="Block imports and restores while playing",Checked=v.guard,ForeColor=muted},24,219,590,31);
 cycle.Checked=v.Cycle;protect.Enabled=!cycle.Checked;
 cycle.CheckedChanged+=(o,e)=>Run(()=>{v.Cycle=cycle.Checked;protect.Enabled=!cycle.Checked;});
 protect.CheckedChanged+=(o,e)=>Run(()=>{
 if(!protect.Checked&&!Ask("Changing an open game can overwrite progress. Disable protection until you enable it again?")){protect.Checked=true;return;}
 string p=Path.Combine(v.root,"guard.off");
 try{if(protect.Checked)File.Delete(p);else File.WriteAllText(p,"Disabled by user");v.guard=protect.Checked;v.Log("Protection "+v.guard);}
 finally{if(protect.Checked!=v.guard)protect.Checked=v.guard;}
 });
 settings=Controls.Cast<Control>().Skip(start).ToArray();
 B("Back up now",24,121,596,()=>{v.Backup();FillProfiles(v.Profiles.Runs.Count>1?v.Profiles.Active:null);Reload(null);msg.Text="Backed up to "+v.Profiles.Active+". Identical saves reused.";},true);
 msg=L("",24,160,595,29,10,green);
 toggle=B("+   Save manager",24,195,216,()=>PanelView(1));
 files=B("+   Import",248,195,182,()=>PanelView(2));
 options=B("Settings",438,195,182,()=>PanelView(3));
 profiles=Add(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=panel,ForeColor=Color.White,DropDownWidth=280},350,80,173,28);
 L("VIEW HISTORY",350,57,260,20,9,muted);
 resume=B("Switch",530,76,90,ResumeProfile);
 FillProfiles(v.Profiles.Runs.Count>1?v.Profiles.Active:null);
 profiles.SelectedIndexChanged+=(o,e)=>{if(!filling)Run(()=>{if(view!=1)PanelView(1);else Reload(null);msg.Text=resume.Enabled?"Preview only. Switch saves "+v.Profiles.Active+" first.":"Back up now saves progress to "+v.Profiles.Active+".";});};
 footer=Controls.Count;
 B("Backups",24,244,132,()=>Process.Start("explorer.exe","\""+v.root+"\""));
 B("Log",164,244,78,()=>Process.Start("notepad.exe","\""+v.log+"\""));
 B("About",250,244,89,About);
 L("Unofficial tool   /   Use at your own risk",365,244,259,34,9,muted);
 bottom=Controls.Cast<Control>().Skip(footer).ToArray();
 start=Controls.Count;
 caption=L("SAVED VERSIONS",24,388,596,24,9,muted);
 list=Add(new SaveGrid(),24,415,596,194);
 edit=Add(new TextBox{MaxLength=60,BackColor=panel,ForeColor=Color.White,BorderStyle=BorderStyle.FixedSingle},24,547,223,30);
 list.SelectionChanged+=(o,e)=>{var s=list.SelectedItem as Save;edit.Text=s==null?"":s.label;Display(s);};
 rename=B("Rename",255,543,100,()=>{var s=Primary();v.Rename(s,edit.Text);Reload(s.id);msg.Text="Name saved for this version and its recovery copies.";});
 delete=B("Delete",363,543,103,Remove); restore=B("Restore",474,543,146,()=>Apply(Selected()),true);
 addProfile=B("Add to profile",24,583,163,AddProfile);
 B("Rename active profile",195,583,195,()=>{
  string name=PromptProfile("Rename profile","Rename your active profile. Saved files keep their original names.",v.Profiles.Active,true);
  if(name!=null){v.RenameProfile(name);FillProfiles(name);Reload(null);}
 });
 unlink=B("Remove from profile",398,583,222,()=>{
  string name=Preview;
  if(name==null)return;
  var ids=list.SelectedRows.Cast<DataGridViewRow>().Select(r=>((Save)r.Tag).id).ToArray();
  if(!Ask("Remove these versions from "+name+"? They stay in All saves. Empty inactive profiles disappear."))return;
  v.Unlink(name,ids);FillProfiles(name);Reload(null);
 });
 manager=Controls.Cast<Control>().Skip(start).ToArray();
 foreach(var c in manager){c.Top-=c.Top>=543?76:146;c.Visible=false;}
 foreach(var c in imports){c.Top+=121;c.Visible=false;}
 foreach(var c in settings){c.Top+=23;c.Visible=false;}
 
 Shown+=(o,e)=>Run(()=>{v.Log("Opened 0.18");Reload();});
 }
 Button restore,rename,delete;
 void Display(Save s){
 int n=list.SelectedRows.Count;
 addProfile.Enabled=n>0&&!list.SelectedRows.Cast<DataGridViewRow>().Any(r=>r.Tag==null||((Save)r.Tag).paired);
 unlink.Enabled=Preview!=null&&addProfile.Enabled;
 restore.Enabled=rename.Enabled=edit.Enabled=n==1;
 restore.BackColor=n==1?green:Color.FromArgb(95,102,99);
 delete.Enabled=n>0;delete.Text=n>1?"Delete ("+n+")":"Delete";
 if(n!=1){s=null;edit.Clear();}
 if(s==null){caption.Text=n>1?n+" selected   /   Select one to restore":"Ctrl / Shift to group versions. Click + for recovery files.";return;}
 caption.Text=(s.paired?"RECOVERY .bak    /    ":s.recovery?"UNPAIRED .bak    /    ":"MAIN    /    ")+s.info+"    /    "+Directory.GetParent(s.path).Name.Substring(0,19).Replace("_"," ");
 }
 Save Selected(){var s=list.SelectedItem;if(s==null)throw new IOException("Select exactly one version.");return s;}
 Save Primary(){var s=Selected();return s.parent??s;}
 Control[] imports,settings,manager,bottom; Button files,options;int view,footer;
 void PanelView(int next){
 AutoScrollPosition=Point.Empty;
 view=view==next?0:next;
 foreach(var c in manager)c.Visible=view==1;
 foreach(var c in imports)c.Visible=view==2;
 foreach(var c in settings)c.Visible=view==3;
 int extra=view==1?304:view==2?111:view==3?81:0;
 foreach(var c in bottom)c.Top=244+extra;
 ClientSize=new Size(644,Math.Min(316+extra,Screen.FromControl(this).WorkingArea.Height-60));
 toggle.Text=(view==1?"-   ":"+   ")+"Save manager";
 files.Text=(view==2?"-   ":"+   ")+"Import";
 options.Text=view==3?"Hide settings":"Settings";
 target=null;Reload(null);
 }
 void BrowserGuide(bool android){
 using(var d=new SetupGuide(android)){
 if(d.ShowDialog(this)==DialogResult.OK){target=d.SelectedSave;ShowFile();}
 }}
 void Pick(){using(var d=new OpenFileDialog{Filter="All files|*.*|Game saves|*.json;*.bak",FileName="",RestoreDirectory=true}){
 if(d.ShowDialog(this)==DialogResult.OK){target=new Save(d.FileName);ShowFile();}
 }}
 void ShowFile(){
 nearby.Visible=false;chosen.Visible=true;
 heading.Text="IMPORT   /   Any filename works. The copy is renamed automatically.";
 chosen.Text=target==null?"Select a game save to import.":Path.GetFileName(target.path)+"    /    "+target.info;
 import.Text=target==null?"Choose and import...":"Import selected file";
 }
 void Discover(){
 ShowFile();
 var found=Vault.Nearby(Application.StartupPath);
 if(found.Length==0)return;
 heading.Text="FOUND NEXT TO APP   /   Any name works. The copy is renamed automatically.";
 chosen.Visible=false;nearby.Items.Clear();nearby.Items.AddRange(found);nearby.Visible=true;
 nearby.SelectedIndex=found.Length==1?0:-1;target=nearby.SelectedItem as Save;
 import.Text="Import nearby save";
 }
 internal static Save[] Plan(Vault vault,Save[] selected){
 var all=vault.List();var groups=vault.Groups(all);
 if(selected.Length==0||selected.Any(x=>!all.Any(y=>y.path==x.path&&y.id==x.id)))throw new IOException("Selection changed. Reselect your backups.");
 var mains=new HashSet<string>(selected.Where(x=>!x.paired).Select(x=>x.id));
 var plan=new List<Save>();
 foreach(var main in groups.Where(x=>mains.Contains(x.id))){
 plan.Add(main);
 foreach(var copy in main.copies){
 if(groups.Any(x=>x.id==copy.id||(!mains.Contains(x.id)&&x.copies.Any(y=>y.id==copy.id))))continue;
 plan.Add(copy);
 }
 }
 foreach(var row in selected.Where(x=>x.paired)){
 if(plan.Any(x=>x.id==row.id))continue;
 var owners=groups.Where(x=>x.copies.Any(y=>y.id==row.id)).ToArray();
 if(owners.Length!=1||owners[0].id!=row.parent.id||groups.Any(x=>x.id==row.id)){
 if(mains.Contains(row.parent.id))continue;
 throw new IOException("This recovery file is shared. Select the main backup instead.");
 }
 plan.Add(row);
 }
 if(plan.Count==0||mains.Any(id=>!plan.Any(x=>x.id==id)))throw new IOException("Backup links changed. Reselect your backups.");
 return plan.GroupBy(x=>x.id).Select(x=>x.First()).ToArray();
 }
 internal static void DeleteBatch(Vault vault,Save[] selected,Save[] confirmed=null){
 var rows=Plan(vault,selected);
 if(confirmed!=null&&!rows.Select(x=>x.path).SequenceEqual(confirmed.Select(x=>x.path)))throw new IOException("Backup links changed. Review the selection again.");
 int done=0;
 try{foreach(var item in rows){vault.DeleteSnapshot(item);done++;}}
 catch(Exception e){throw new IOException(done+" of "+rows.Length+" deletions confirmed. Check the backup folder. "+e.Message);}
 }
 void Remove(){
 var selected=list.SelectedRows.Cast<DataGridViewRow>().OrderBy(r=>r.Index).Select(r=>(Save)r.Tag).ToArray();
 var rows=Plan(v,selected);
 if(rows.Any(x=>v.Profiles.Runs.Values.Count(ids=>ids.Contains(x.id))>1))throw new IOException("A selected version belongs to several profiles. Use Remove from profile first.");
 if(!Ask("Delete the selected backups and their linked .bak files from ALL profiles?\n\n"+rows.Length+" archived file(s) will be deleted. Shared copies needed by other saves and live Steam files will be kept."))return;
 using(var d=new Form{Text="Final confirmation",StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,ClientSize=new Size(608,300),BackColor=ink,ForeColor=Color.White,Font=Font,MaximizeBox=false,MinimizeBox=false}){
 var title=new Label{Text="Delete "+rows.Length+" archived file(s), including "+rows.Count(x=>x.paired||x.recovery)+" recovery file(s)? This cannot be undone."};title.SetBounds(16,14,576,28);
 var names=new SaveGrid{Expandable=false};
 names.SetBounds(16,46,576,188);names.LoadRows(rows,null);names.ClearSelection();names.TabStop=false;
 names.SelectionChanged+=(o,e)=>{if(names.SelectedRows.Count>0)names.ClearSelection();};
 var cancel=new Button{Text="Cancel",DialogResult=DialogResult.Cancel,BackColor=panel,FlatStyle=FlatStyle.Flat};cancel.SetBounds(16,244,150,38);
 var yes=new Button{Text="Delete "+rows.Length+" permanently",DialogResult=DialogResult.Yes,BackColor=Color.FromArgb(183,30,46),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};yes.SetBounds(306,244,286,38);
 d.Controls.AddRange(new Control[]{cancel,yes,title,names});d.CancelButton=cancel;d.AcceptButton=cancel;d.ActiveControl=cancel;
 if(d.ShowDialog(this)!=DialogResult.Yes)return;
 }
 try{DeleteBatch(v,selected,rows);}finally{target=null;FillProfiles(Preview);Reload(null);list.ClearSelection();}
 msg.Text=rows.Length+" archived file(s) deleted. Active game files unchanged.";
 }
 internal bool CanYield{get{return !busy&&Enabled&&OwnedForms.Length==0;}}
 void Reload(){target=null;Reload(null);msg.Text="Back up while playing. Only progress saved to disk is included.";}
 void Reload(string focus){
 Save c=null;try{c=v.Current();}catch(IOException){current.Text="Unreadable current save";throw;} var all=v.Groups(v.List());
 current.Text=c==null?"No active save found":c.info;
 activeTitle.Text="ACTIVE PROFILE   /   "+v.Profiles.Active;
 resume.Enabled=Preview!=null&&Preview!=v.Profiles.Active&&v.Profiles.Runs[Preview].Count>0;
 resume.BackColor=resume.Enabled?green:Color.FromArgb(95,102,99);
 resume.ForeColor=ink;
 list.LoadRows(v.Profiles.History(Preview,all),focus??(c==null?"":c.id));
 if(list.SelectedItem==null){edit.Clear();Display(null);}
 else{edit.Text=list.SelectedItem.label;Display(list.SelectedItem);}
 if(view==2 && target==null)Discover();
 }
 internal static void CloseGame(){CloseProcess("Deforest a Planet");}
 internal static void CloseProcess(string name){
 foreach(var p in Process.GetProcessesByName(name))using(p){
 if(!p.HasExited&&(!p.CloseMainWindow()||!p.WaitForExit(30000)))throw new IOException("Game did not close normally. No transfer started.");
 }
 }
 internal static bool Running(string name){
 foreach(var p in Process.GetProcessesByName(name))using(p){if(!p.HasExited)return true;}
 return false;
 }
 internal static void WaitForSteamExit(){
 for(int i=0;i<60;i++){
 if(!Running("Deforest a Planet") && Convert.ToInt32(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam\Apps\5326060","Running",0))==0)return;
 Thread.Sleep(500);
 }
 throw new IOException("Steam still reports the game as running. No files changed.");
 }
 internal static bool LaunchAndCheck(Action start,Func<bool> running,int attempts,int delay){
 start();
 for(int i=0;i<attempts;i++){
 Thread.Sleep(delay);
 if(running()){Thread.Sleep(delay);if(running())return true;}
 }
 return false;
 }
 internal const string SteamUrl="steam://rungameid/5326060";
 async void Apply(Save s,string destination=null){
 if(busy)return;
 bool before=v.guard;
 try{
 if(s==null){if(nearby.Visible){msg.Text="Select a save from the list first.";return;}Pick();s=target;if(s==null)return;}
 if(destination==null){
 if(view==2)destination=PromptProfile("Choose profile","Import into the active profile, select another, or type a new profile name. Your current progress is saved first.",v.Profiles.Active);
 else destination=Preview??v.Profiles.Owner((s.parent??s).id)??v.Profiles.Active;
 if(destination==null)return;
 }
 bool restart=cycle.Checked;
 if(!restart)v.Guard();
 if(!Ask("Back up "+v.Profiles.Active+" and play "+destination+"?\n\n"+(s.paired?"Restore this .bak recovery copy?":"Use this save?")+"\n\n"+(s.label??Path.GetFileName(s.path))+"\n"+s.info+"\n\n"+s.path+"\n\nBoth Steam files will be backed up and replaced. Progress cannot be merged."+(restart?"\n\nThe game will close normally if running, then launch via Steam after verification.":before?"":"\n\nGame protection is OFF.")))return;
 busy=true;Enabled=false;
 if(restart){
 v.guard=true;msg.Text="Waiting for the game to close and the save to settle...";
 v.Log("Auto-cycle closing game");
 await System.Threading.Tasks.Task.Run(()=>{CloseGame();WaitForSteamExit();});
 v.Log("Game closed. Checking save stability");
 }
 Save c;
 if(restart)c=await System.Threading.Tasks.Task.Run(()=>{Save b;return v.StablePair(out b,2200);});
 else c=v.Current();
 v.Switch(s,c,destination);FillProfiles(v.Profiles.Runs.Count>1?destination:null);Reload(s.id);
 if(v.Current().id!=s.id)throw new IOException("Final save verification failed.");
 if(restart){
 msg.Text="Save verified. Waiting for Steam to start the game...";
 v.Log("Steam launch requested");
 bool launched=await System.Threading.Tasks.Task.Run(()=>LaunchAndCheck(
 ()=>{try{Process.Start(new ProcessStartInfo(SteamUrl){UseShellExecute=true});}
 catch(Exception){throw new IOException("Save verified. Steam could not open. Launch the game manually.");}},
 ()=>Running("Deforest a Planet"),90,500));
 if(!launched)throw new IOException("Save verified. Game launch not confirmed within 45 seconds. Check Steam for prompts or start the game manually.");
 v.Log("Game process confirmed after launch");
 }
 target=null;Reload(s.id);msg.Text=restart?"Save verified. Game running.":"Save verified. Check your progress in the game.";
 }catch(Exception ex){Run(()=>{throw ex;});}
 finally{v.guard=before;busy=false;Enabled=true;}
 }
 void About(){MessageBox.Show(this,"Deforest a Planet Save Manager 0.18\nCopyright 2026 Nicolas1167. All rights reserved.\n\nFree for personal use. Unofficial and independent of Venusian Games, Valve and Steam. Game names and trademarks belong to their respective owners. No game files included.\n\nProvided as is, without warranties, to the extent permitted by law. Updates and Steam Cloud conflicts can affect saves. Keep an independent backup.\n\nNo telemetry. Optional links open in your browser. Bundled exporter 1.1.0 is GPL-3.0-only. Backups may contain device identifiers. Local logs may contain paths and checksums.\n\n"+v.root,Text);}
}
class Program{
 const string Key=@"Local\DeforestPlanetSaveManager01";
 static bool Take(Mutex mutex,int ms){
 try{return mutex.WaitOne(ms);}catch(AbandonedMutexException){return true;}
 }
 static void CloseLegacy(){
 foreach(var p in Process.GetProcessesByName("DeforestSaveManager"))using(p){
 try{
 if(p.Id!=Process.GetCurrentProcess().Id&&p.SessionId==Process.GetCurrentProcess().SessionId&&
 p.MainWindowTitle=="Deforest a Planet   /   Save Manager"&&p.MainModule.FileVersionInfo.ProductName=="Deforest a Planet - Save Manager")p.CloseMainWindow();
 }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
 }
 }
 internal static bool Acquire(Mutex m,string key){
 if(Take(m,0))return true;
 for(int n=0;n<360;n++){
 EventWaitHandle signal;
 if(EventWaitHandle.TryOpenExisting(key+"Replace",out signal)){
 using(signal)signal.Set();
 }else if(key==Key&&n%4==0)CloseLegacy();
 if(Take(m,500))return true;
 }
 return false;
 }
 internal static void RunWindow(Form w,string key,Func<bool> ready){
 using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,key+"Replace"))
 using(var timer=new System.Windows.Forms.Timer{Interval=200}){
 bool pending=false;
 timer.Tick+=(o,e)=>{pending=pending||signal.WaitOne(0);if(pending&&ready())w.Close();};
 timer.Start();Application.Run(w);
 }
 }
 [STAThread] static void Main(){
 Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
 using(var m=new Mutex(false,Key)){
 if(!Acquire(m,Key)){MessageBox.Show("The previous Save Manager is still busy. Finish its open dialog or transfer and try again.");return;}
 try{
 var w=new Window(new Vault(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"AppData","LocalLow","Venusian Games")));
 RunWindow(w,Key,()=>w.CanYield);
 }catch(Exception e){MessageBox.Show(e.Message);}
 finally{m.ReleaseMutex();}
 }
 }
}
