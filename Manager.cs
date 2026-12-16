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
[assembly:System.Reflection.AssemblyVersion("0.3.0.0")]
[assembly:System.Reflection.AssemblyProduct("Deforest a Planet - Save Manager")]
[assembly:System.Reflection.AssemblyCopyright("Copyright 2026 Nicolas1167")]
class Save {
 public string path,id,info,label;
 public byte[] data;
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
 info="Planet "+checked((int)m["PlanetIndex"]+1)+"   /   v"+Convert.ToInt32(s["Version"]);
 }catch{throw new IOException("Unrecognized save structure in "+f.Name+". Check the game version and file. No incompatible save can be imported.");}
 }
 public override string ToString(){return label+"    /    "+info;}
}
class Vault {
 public const string Name="deforest-save-11.json";
 public string main,root,log;
 public bool guard=true;
 public Vault(string parent){
 main=Path.Combine(parent,"Deforest a Planet",Name);
 root=Path.Combine(parent,"Deforest a Planet Backups");
 Directory.CreateDirectory(root);
 log=Path.Combine(root,"manager.log");
 guard=!File.Exists(Path.Combine(root,"guard.off"));
 }
 public void Log(string s){File.AppendAllText(log,DateTime.Now.ToString("s")+"  "+s+Environment.NewLine);}
 public void DeleteSnapshot(Save s){
 var dir=Directory.GetParent(s.path);
 if(dir.Parent.FullName!=root||!List().Any(x=>x.path==s.path&&x.id==s.id)||
 (dir.Attributes&FileAttributes.ReparsePoint)!=0||(File.GetAttributes(s.path)&FileAttributes.ReparsePoint)!=0)
 throw new IOException("Backup changed. Refresh before deleting.");
 Log("Removing snapshot "+s.id);
 File.Delete(s.path);
 if(!Directory.EnumerateFileSystemEntries(dir.FullName).Any())Directory.Delete(dir.FullName);
 File.Delete(LabelPath(s));Log("Removed snapshot "+s.id);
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
 public void Guard(){
 if(guard && Process.GetProcessesByName("Deforest a Planet").Length>0)throw new IOException("Close Deforest a Planet before changing saves.");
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
 if(!Path.GetFileName(dir).EndsWith(s.id.Substring(0,12)))throw new IOException("Checksum mismatch");
 s.label=File.Exists(LabelPath(s))?File.ReadAllText(LabelPath(s)):Path.GetFileName(dir).Split('_')[0]+"  "+Path.GetFileName(dir).Split('_')[1].Replace('-',':');
 a.Add(s);
 }catch(Exception e){Log("Skipped "+Path.GetFileName(dir)+" "+e.Message);}
 }
 return a;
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
 public void Backup(){
 Guard();var c=Current();if(c==null)throw new IOException("Launch the game once to create a save.");
 Archive(c,"Steam");
 if(File.Exists(main+".bak"))Archive(new Save(main+".bak"),"Recovery");
 Log("Backup checked "+c.id);
 }
 static bool Same(string p,Save s){return s==null?!File.Exists(p):File.Exists(p)&&new Save(p).id==s.id;}
 static void Put(string p,Save s,Save expected){
 string tmp=p+"."+Guid.NewGuid().ToString("N")+".tmp";
 try{
 File.WriteAllBytes(tmp,s.data);
 if(new Save(tmp).id!=s.id||!Same(p,expected))throw new IOException("Save changed during transfer. Refresh and retry.");
 if(expected==null)File.Move(tmp,p);else File.Replace(tmp,p,null);
 }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 public void Switch(Save target,Save previous){
 Guard();
 if(!Directory.Exists(Path.GetDirectoryName(main)))throw new IOException("Launch the Steam game once, then close it.");
 if(!Same(main,previous)||!Same(target.path,target))throw new IOException("Save changed. Refresh and try again.");
 if(previous!=null&&previous.id==target.id){Archive(previous,"Steam");return;}
 string bak=main+".bak";
 Save b=File.Exists(bak)?new Save(bak):null;
 Archive(previous,"Steam");Archive(b,"Recovery");Archive(target,"Imported");
 Log("Switch started "+target.id+" guard="+guard);
 Guard();
 bool changed=false;
 try{
 Put(bak,target,b);changed=true;
 Guard();Put(main,target,previous);
 if(!Same(main,target)||!Same(bak,target))throw new IOException("Verification failed.");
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
class Window:Form{
 Vault v; Save target; Label current,chosen,msg,caption;ListBox list; TextBox edit;Button toggle;CheckBox protect,cycle; ComboBox nearby; Label heading; Button import; bool busy;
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
 L("SAVE MANAGER   /   0.3",445,14,180,32,10,muted);
 L("CURRENT STEAM SAVE",24,62,590,20,9,muted);
 current=L("",24,82,598,29,11,Color.White);
 int start=Controls.Count;
 heading=L("IMPORT FROM FILE",24,121,590,20,9,muted);
 chosen=L("",24,141,595,28,10,Color.White);
 B("Choose file...",24,177,140,Pick);
 import=B("Import selected file",174,177,446,()=>Apply(target),true);
 nearby=Add(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Visible=false,BackColor=panel,ForeColor=Color.White,FlatStyle=FlatStyle.Flat},24,143,596,29);
 nearby.SelectedIndexChanged+=(o,e)=>{if(nearby.Visible)target=nearby.SelectedItem as Save;};
 imports=Controls.Cast<Control>().Skip(start).ToArray();
 start=Controls.Count;
 cycle=Add(new CheckBox{Text="Close game before import or restore, then launch via Steam",ForeColor=green},24,250,592,28);
 cycle.CheckedChanged+=(o,e)=>{protect.Enabled=!cycle.Checked;};
 Activated+=(o,e)=>{if(!busy && view==0 && Visible)Run(()=>Reload(null));};
 FormClosing+=(o,e)=>{if(busy)e.Cancel=true;};
 protect=Add(new CheckBox{Text="Block changes while the game is running",Checked=v.guard,ForeColor=muted},24,219,400,31);
 protect.CheckedChanged+=(o,e)=>Run(()=>{
 if(!protect.Checked&&!Ask("Changing an open game can overwrite progress. Disable protection until you enable it again?")){protect.Checked=true;return;}
 string p=Path.Combine(v.root,"guard.off");
 try{if(protect.Checked)File.Delete(p);else File.WriteAllText(p,"Disabled by user");v.guard=protect.Checked;v.Log("Protection "+v.guard);}
 finally{if(protect.Checked!=v.guard)protect.Checked=v.guard;}
 });
 settings=Controls.Cast<Control>().Skip(start).ToArray();
 B("Back up now",24,121,596,()=>{v.Backup();Reload(null);msg.Text="Backup verified. Identical copies are reused.";},true);
 msg=L("",24,160,595,29,10,green);
 toggle=B("+   Save manager",24,195,216,()=>PanelView(1));
 files=B("+   Import",248,195,182,()=>PanelView(2));
 options=B("Settings",438,195,182,()=>PanelView(3));
 footer=Controls.Count;
 B("Backups",24,244,132,()=>Process.Start("explorer.exe","\""+v.root+"\""));
 B("Log",164,244,78,()=>Process.Start("notepad.exe","\""+v.log+"\""));
 B("About",250,244,89,About);
 L("Unofficial tool   /   Use at your own risk",365,244,259,34,9,muted);
 bottom=Controls.Cast<Control>().Skip(footer).ToArray();
 start=Controls.Count;
 caption=L("SAVED VERSIONS",24,388,595,24,9,muted);
 list=Add(new ListBox{BackColor=panel,ForeColor=Color.White,BorderStyle=BorderStyle.None,HorizontalScrollbar=true,IntegralHeight=false},24,415,596,116);
 edit=Add(new TextBox{MaxLength=60,BackColor=panel,ForeColor=Color.White,BorderStyle=BorderStyle.FixedSingle},24,547,223,30);
 list.SelectedIndexChanged+=(o,e)=>{Save s=list.SelectedItem as Save;edit.Text=s==null?"":s.label;caption.Text=s==null?"SAVED VERSIONS":"SELECTED    /    "+Directory.GetParent(s.path).Name.Split(new[]{"_"+s.id.Substring(0,12)},StringSplitOptions.None)[0].Replace("_","   /   ");};
 B("Rename",255,543,100,()=>{var s=Selected();v.Rename(s,edit.Text);Reload(s.id);msg.Text="Display name saved. The filename stays unchanged.";});
 B("Delete",363,543,103,Remove); B("Restore",474,543,146,()=>Apply(Selected()),true);
 L("Edit the selected name above. Clear it and click Rename to reset it.",24,582,596,26,9,muted);
 manager=Controls.Cast<Control>().Skip(start).ToArray();
 foreach(var c in manager){c.Top-=146;c.Visible=false;}
 foreach(var c in imports){c.Top+=121;c.Visible=false;}
 foreach(var c in settings){c.Top+=23;c.Visible=false;}
 
 Shown+=(o,e)=>Run(()=>{v.Log("Opened 0.3");Reload();});
 }
 Save Selected(){var s=list.SelectedItem as Save;if(s==null)throw new IOException("Select a saved version first.");return s;}
 Control[] imports,settings,manager,bottom; Button files,options;int view,footer;
 void PanelView(int next){
 AutoScrollPosition=Point.Empty;
 view=view==next?0:next;
 foreach(var c in manager)c.Visible=view==1;
 foreach(var c in imports)c.Visible=view==2;
 foreach(var c in settings)c.Visible=view==3;
 int extra=view==1?234:view==2?111:view==3?81:0;
 foreach(var c in bottom)c.Top=244+extra;
 ClientSize=new Size(644,Math.Min(316+extra,Screen.FromControl(this).WorkingArea.Height-60));
 toggle.Text=(view==1?"-   ":"+   ")+"Save manager";
 files.Text=(view==2?"-   ":"+   ")+"Import";
 options.Text=view==3?"Hide settings":"Settings";
 target=null;Reload(null);
 }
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
 void Remove(){
 var s=Selected();
 if(!Ask("Delete this backup?\n\n"+s+"\n\nYour active Steam files will stay untouched."))return;
 using(var d=new Form{Text="Final confirmation",StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,ClientSize=new Size(480,205),BackColor=ink,ForeColor=Color.White,Font=Font,MaximizeBox=false,MinimizeBox=false}){
 var caution=new Label{Text="Permanently delete this backup and its label?\n\n"+s.label+"\n"+s.info+"\n\nThis cannot be undone.",UseMnemonic=false,AutoEllipsis=true};caution.SetBounds(20,12,440,136);
 var cancel=new Button{Text="Cancel",DialogResult=DialogResult.Cancel,BackColor=panel,FlatStyle=FlatStyle.Flat};cancel.SetBounds(20,154,155,36);
 var yes=new Button{Text="Delete permanently",DialogResult=DialogResult.Yes,BackColor=Color.FromArgb(183,30,46),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};yes.SetBounds(200,154,260,36);
 d.Controls.AddRange(new Control[]{cancel,yes,caution});d.CancelButton=cancel;d.AcceptButton=cancel;d.ActiveControl=cancel;
 if(d.ShowDialog(this)!=DialogResult.Yes)return;
 }
 v.DeleteSnapshot(s);target=null;Reload(null);msg.Text="Backup deleted. Active game files were not changed.";
 }
 void Reload(){target=null;Reload(null);msg.Text="Identical saves reuse the existing backup.";}
 void Reload(string focus){
 Save c=null;try{c=v.Current();}catch(IOException){current.Text="Unreadable current save";throw;} var all=v.List();var active=all.FirstOrDefault(s=>c!=null&&s.id==c.id);
 current.Text=c==null?"No active save found":(active==null?"":active.label+"    /    ")+c.info;
 list.Items.Clear();edit.Clear();caption.Text="SAVED VERSIONS    /    "+all.Count;
 foreach(var s in all){list.Items.Add(s);if(s.id==(focus??(c==null?"":c.id)))list.SelectedItem=s;}
 if(view==2 && target==null)Discover();
 }
 internal static void CloseGame(){CloseProcess("Deforest a Planet");}
 internal static void CloseProcess(string name){
 foreach(var p in Process.GetProcessesByName(name))using(p){
 if(!p.HasExited&&(!p.CloseMainWindow()||!p.WaitForExit(30000)))throw new IOException("Game did not close normally. No transfer started.");
 }
 }
 internal const string SteamUrl="steam://rungameid/5326060";
 async void Apply(Save s){
 if(busy)return;
 bool before=v.guard;
 try{
 if(s==null){if(nearby.Visible){msg.Text="Select a save from the list first.";return;}Pick();s=target;if(s==null)return;}
 bool restart=cycle.Checked;
 if(!restart)v.Guard();
 if(!Ask("Use this save?\n\n"+(s.label??Path.GetFileName(s.path))+"\n"+s.info+"\n\n"+s.path+"\n\nBoth Steam files will be backed up and replaced. Progress cannot be merged."+(restart?"\n\nThe game will close normally if running, then launch via Steam after verification.":before?"":"\n\nGame protection is OFF.")))return;
 busy=true;Enabled=false;
 if(restart){
 v.guard=true;msg.Text="Waiting for the game to close and the save to settle...";
 await System.Threading.Tasks.Task.Run((Action)CloseGame);
 var last=v.Current();await System.Threading.Tasks.Task.Delay(2200);
 var now=v.Current();if((last==null?"":last.id)!=(now==null?"":now.id))throw new IOException("Save still changing. Wait for Steam sync and retry.");
 }
 var c=v.Current();
 v.Switch(s,c);
 if(v.Current().id!=s.id)throw new IOException("Final save verification failed.");
 if(restart){
 try{Process.Start(new ProcessStartInfo(SteamUrl){UseShellExecute=true});v.Log("Steam launch requested");}
 catch(Exception){throw new IOException("Save verified. Launch Deforest a Planet manually from Steam.");}
 }
 target=null;Reload(s.id);msg.Text=restart?"Save verified. Steam launch requested.":"Save verified. Check your progress in the game.";
 }catch(Exception ex){Run(()=>{throw ex;});}
 finally{v.guard=before;busy=false;Enabled=true;}
 }
 void About(){MessageBox.Show(this,"Deforest a Planet Save Manager 0.3\nCopyright 2026 Nicolas1167. All rights reserved.\n\nFree for personal use. Unofficial and independent of Venusian Games, Valve and Steam. Game names and trademarks belong to their respective owners. No game files included.\n\nProvided as is, without warranties, to the extent permitted by law. Updates and Steam Cloud conflicts can affect saves. Keep an independent backup.\n\nNo telemetry or network access. Backups may contain device identifiers. Local logs may contain paths and checksums.\n\n"+v.root,Text);}
}
class Program{
 [STAThread] static void Main(){
 Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
 using(var m=new Mutex(true,@"Local\DeforestPlanetSaveManager01",out acquired)){
 if(!acquired){MessageBox.Show("Save Manager is already running.");return;}
 try{Application.Run(new Window(new Vault(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"AppData","LocalLow","Venusian Games"))));}
 catch(Exception e){MessageBox.Show(e.Message);}
 }}
 static bool acquired;
}

