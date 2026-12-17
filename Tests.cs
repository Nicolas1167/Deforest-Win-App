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
class Tests {
 static void Check(bool a,string name){if(!a)throw new Exception(name);Console.WriteLine("PASS "+name);}
 [STAThread] public static void Main(){
 var args=Environment.GetCommandLineArgs();
 if(args.Length==3&&args[1]=="handoff"){
 using(var mutex=new Mutex(false,args[2])){
 if(!Program.Acquire(mutex,args[2]))return;
 var watch=Stopwatch.StartNew();
 Program.RunWindow(new Form{Opacity=0,ShowInTaskbar=false},args[2],()=>watch.ElapsedMilliseconds>1100);
 mutex.ReleaseMutex();}
 return;}
 if(Environment.GetCommandLineArgs().Length>1){Application.Run(new Form{Opacity=0,ShowInTaskbar=false});return;}
 string tmp=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
 try{
 var v=new Vault(tmp);v.guard=false;Directory.CreateDirectory(Path.GetDirectoryName(v.main));
 File.Copy(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"AppData","LocalLow","Venusian Games","Deforest a Planet",Vault.Name),v.main);
 var a=v.Current();Console.WriteLine(a.info);
 var f=Path.Combine(tmp,"test.json");
 File.WriteAllText(f,"{}");bool failed=false;try{new Save(f);}catch(IOException){failed=true;}Check(failed,"reject bad JSON structure");
 File.WriteAllText(f,"{\"Version\":9,\"Meta\":{\"PlanetIndex\":0},\"Run\":{},\"WorldSignature\":1,\"Epoch\":1,\"Counter\":1}");
 var b=new Save(f);File.Copy(v.main,v.main+".bak");
 v.Backup();v.Backup();Check(v.List().Count==1,"identical backup deduplication");
 v.Switch(b,a);Check(v.Current().id==b.id&&new Save(v.main+".bak").id==b.id,"import both files");
 var old=v.List().First(x=>x.id==a.id);v.Rename(old,"Home base");v=new Vault(tmp);v.guard=false;
 old=v.List().First(x=>x.label=="Home base");Check(old.id==a.id,"persistent rename");
 v.Switch(old,v.Current());v.Switch(b,v.Current());Check(v.List().Count==2,"A B A B no duplication");
 failed=false;try{v.Switch(old,old);}catch(IOException){failed=true;}Check(failed,"reject stale active save");
 using(var locked=File.Open(v.main,FileMode.Open,FileAccess.Read,FileShare.Read)){
 failed=false;try{v.Switch(old,v.Current());}catch(IOException){failed=true;}
 Check(failed&&v.Current().id==b.id&&new Save(v.main+".bak").id==b.id,"rollback locked main");}
 var exe=Path.Combine(tmp,"Deforest a Planet.exe");
 File.Copy(Path.Combine(Environment.SystemDirectory,"ping.exe"),exe);
 using(var p=Process.Start(new ProcessStartInfo(exe,"-n 6 127.0.0.1"){UseShellExecute=false,CreateNoWindow=true})){
 try{v.guard=true;failed=false;try{v.Guard();}catch(IOException ex){failed=true;Check(ex.Message.Contains("Settings")&&ex.Message.Contains(Vault.CycleLabel),"guard explains Steam option");}Check(failed,"running process block");
 var original=v.Current().id;var recovery=new Save(v.main+".bak").id;
 v.Cycle=true;Check(new Vault(tmp).Cycle,"cycle persists");
 v.Backup();v.Backup();
 Check(!p.HasExited&&v.Current().id==original&&new Save(v.main+".bak").id==recovery&&v.List().Count==2,"live backup with cycle enabled and no duplicates");
 v.Cycle=false;Check(!new Vault(tmp).Cycle,"cycle disabled persists");
 int attempts=0;Check(Window.LaunchAndCheck(()=>{},()=>++attempts>1,4,1),"delayed game start confirmed");
 Check(!Window.LaunchAndCheck(()=>{},()=>false,2,1),"missing game detected");
 Check(!Window.LaunchAndCheck(()=>{},()=>++attempts==4,2,1),"transient start rejected");
 v.guard=false;v.Guard();Check(true,"guard override");}finally{if(!p.HasExited)p.Kill();p.WaitForExit();}}
 Application.EnableVisualStyles();
 using(var w=new Window(v)){
 w.ShowInTaskbar=false;w.Opacity=0;w.Show();Application.DoEvents();
 var toggle=w.Controls.OfType<Button>().First(x=>x.Text=="Save history");
 var list=w.Controls.OfType<SaveGrid>().First();
 Check(!list.Visible,"starts collapsed");toggle.PerformClick();Check(list.Visible&&list.Rows.Count==2,"expanded list");
 Check(list.Columns.Count==6&&list.Rows[0].Cells[4].Value.ToString().Length>0,"six aligned columns");
 Check(list.Rows.Cast<DataGridViewRow>().Single(r=>((Save)r.Tag).id==a.id).Cells[1].Value.ToString()=="Manual","renamed manual backup source");
 Check(list.Rows.Cast<DataGridViewRow>().Single(r=>((Save)r.Tag).id==b.id).Cells[1].Value.ToString()=="Import","import source after repeated restores");
 Check(list.Rows[0].Tag is Save&&list.Rows[1].Tag is Save,"grid row binding");
 var restore=w.Controls.OfType<Button>().First(x=>x.Text=="Restore");
 list.ClearSelection();Check(!restore.Enabled,"zero disables restore");
 list.Rows[0].Selected=true;Check(restore.Enabled,"one enables restore");
 list.Rows[1].Selected=true;Check(!restore.Enabled&&w.Controls.OfType<Button>().Any(x=>x.Text=="Delete (2)"),"multi disables restore, count shown");
 list.Rows[0].Selected=false;Check(restore.Enabled,"back to one");
 toggle.PerformClick();Check(!list.Visible,"collapse");
 Check(!w.Controls.OfType<CheckBox>().First(x=>x.Text.StartsWith("Close game")).Checked,"auto cycle off by default");
 var buttons=w.Controls.OfType<Button>().ToArray();
 Check(!buttons.Any(x=>x.Text=="Refresh")&&buttons.First(x=>x.Visible).Text=="Back up now","backup first, no refresh");
 var imp=buttons.First(x=>x.Text.Contains("Import")&&x.Visible);
 var choose=buttons.First(x=>x.Text=="Choose file...");
 Check(!choose.Visible,"import collapsed");
 imp.PerformClick();Check(choose.Visible&&!list.Visible,"import expanded");
 imp.PerformClick();Check(!choose.Visible,"import collapsed again");
 buttons.First(x=>x.Text=="Settings").PerformClick();
 Check(w.Controls.OfType<CheckBox>().All(x=>x.Visible)&&!choose.Visible&&!list.Visible,"separate settings");
 w.Close();}
 var pv=new Vault(Path.Combine(tmp,"profiles"));pv.guard=false;
 Directory.CreateDirectory(Path.GetDirectoryName(pv.main));
 File.Copy(old.path,pv.main);
 pv.Backup();pv.Backup();
 Check(pv.Profiles.Runs["PC"].Count==1,"manual profile dedup");
 pv.Switch(b,pv.Current(),"Phone");
 pv=new Vault(Path.Combine(tmp,"profiles"));pv.guard=false;
 Check(pv.Profiles.Active=="Phone"&&pv.Profiles.Runs["Phone"].Single()==b.id,"active profile survives restart");
 File.AppendAllText(pv.main," ");
 var changed=pv.Current();
 var pc=pv.Profiles.Latest("PC",pv.List());
 pv.Switch(pc,changed,"PC");
 Check(pv.Profiles.Runs["Phone"].SequenceEqual(new[]{changed.id,b.id})&&pv.Current().id==old.id,"outgoing progress belongs to previous profile");
 pv.RenameProfile("Home");
 pv.AddVersions("Test",new[]{pc,b});
 Check(pv.Profiles.History("Test",pv.List()).First().id==pc.id&&pv.Profiles.Active=="Home","group history without activating");
 using(var fileLock=File.Open(pv.main,FileMode.Open,FileAccess.Read,FileShare.Read)){
 failed=false;try{pv.Switch(b,pv.Current(),"Phone");}catch(IOException){failed=true;}
 Check(failed&&pv.Profiles.Active=="Home"&&pv.Current().id==pc.id,"failed switch keeps active profile");}
 pv.Switch(pv.Profiles.Latest("Phone",pv.List()),pv.Current(),"Phone");
 Check(pv.Current().id==changed.id&&pv.List().Count==3,"resume updated save without duplicates");
 using(var window=new Window(pv)){
 window.Opacity=0;window.ShowInTaskbar=false;window.Show();Application.DoEvents();
 var filter=window.Controls.OfType<ComboBox>().First(x=>x.Visible);
 filter.SelectedItem="Home";
 Check(window.Controls.OfType<SaveGrid>().First().Rows.Count==1&&pv.Profiles.Active=="Phone","preview without switching");
 window.Close();}
 pv.Unlink("Test",new[]{pc.id,b.id});
 Check(!pv.Profiles.Runs.ContainsKey("Test")&&pv.List().Count==3&&pv.Profiles.Runs["Home"].Contains(pc.id),"unlink preserves shared saves");
 var blocked=Path.Combine(pv.root,"profiles.json");
 using(var readLock=File.Open(blocked,FileMode.Open,FileAccess.Read,FileShare.Read)){
 failed=false;try{pv.Switch(pc,pv.Current(),"Home");}catch(IOException){failed=true;}
 Check(failed&&pv.Current().id==changed.id&&pv.Profiles.Active=="Phone"&&new Save(pv.main+".bak").id==changed.id,"profile index lock rolls back both files");}
 pv=new Vault(Path.Combine(tmp,"profiles"));
 Check(pv.Profiles.Active=="Phone"&&pv.Profiles.Runs.Count==2&&pv.Profiles.Latest("Home",pv.List()).id==pc.id,"renamed profiles persist after rollback");
 var grouped=new Vault(Path.Combine(tmp,"paired"));
 Directory.CreateDirectory(Path.GetDirectoryName(grouped.main));
 File.Copy(a.path,grouped.main);File.Copy(old.path,grouped.main+".bak");
 grouped.Backup();grouped.Backup();
 var row=grouped.Groups(grouped.List()).Single();
 Check(row.copies.Count==1&&row.copies[0].id==old.id,"one row with hidden recovery");
 grouped.Rename(row,"My planet");grouped=new Vault(Path.Combine(tmp,"paired"));
 row=grouped.Groups(grouped.List()).Single();
 Check(row.copies.Single().label=="My planet","shared persistent label");
 File.Delete(Path.Combine(grouped.root,row.id+".pairs"));
 Check(grouped.Groups(grouped.List()).Single().copies.Count==1,"legacy pairing via log");
 using(var w=new Window(grouped)){
 w.ShowInTaskbar=false;w.Opacity=0;w.Show();Application.DoEvents();
 w.Controls.OfType<Button>().First(x=>x.Text=="Save history").PerformClick();
 var grid=w.Controls.OfType<SaveGrid>().Single();
 Check(grid.Rows.Count==1&&grid.Rows[0].Cells[5].Value.ToString()=="+","inline plus");
 grid.ToggleCopies(0);
 Check(grid.Rows.Count==2&&grid.Rows[0].Cells[5].Value.ToString()!="+","inline expand");
 grid.ClearSelection();grid.Rows[1].Selected=true;
 Check(grid.SelectedItem.paired&&grid.SelectedItem.parent.id==row.id&&grid.SelectedItem.id==old.id,"recovery selection and rename target");
 Check(grid.Rows[1].DefaultCellStyle.BackColor!=grid.Rows[0].DefaultCellStyle.BackColor,"distinct recovery color");
 grid.ToggleCopies(0);Check(grid.Rows.Count==1&&grid.SelectedItem.id==row.id,"collapse to parent");
 grid.ToggleCopies(0);Check(grid.Rows.Count==2,"reopen without duplicates");w.Close();}
 Check(Window.Plan(grouped,new[]{row,row.copies.Single()}).Length==2,"explicit child only counted once");
 Window.DeleteBatch(grouped,new[]{row});Check(grouped.List().Count==0&&File.Exists(grouped.main+".bak"),"single deletion includes hidden recovery");
 var shared=new Vault(Path.Combine(tmp,"shared"));Directory.CreateDirectory(Path.GetDirectoryName(shared.main));
 File.Copy(v.main,shared.main);File.Copy(old.path,shared.main+".bak");shared.Backup();
 File.AppendAllText(shared.main," ");shared.Backup();
 var both=shared.Groups(shared.List()).ToArray();
 Check(both.Length==2&&Window.Plan(shared,both).Length==3,"shared recovery removed only once with both parents");
 Window.DeleteBatch(shared,new[]{both[0]});Check(shared.List().Count==2,"shared recovery protected");
 Window.DeleteBatch(shared,new[]{both[1]});Check(shared.List().Count==0,"last owner clears recovery");
 string key="DeforestHandoff"+Guid.NewGuid().ToString("N");
 using(var child=Process.Start(Application.ExecutablePath,"handoff "+key)){
 for(int n=0;n<100;n++){EventWaitHandle signal;if(EventWaitHandle.TryOpenExisting(key+"Replace",out signal)){signal.Dispose();break;}Thread.Sleep(50);}
 using(var mutex=new Mutex(false,key)){
 var watch=Stopwatch.StartNew();Check(Program.Acquire(mutex,key)&&child.WaitForExit(5000)&&child.ExitCode==0,"new process takes over");
 Check(watch.ElapsedMilliseconds>=500,"takeover waits until idle");mutex.ReleaseMutex();}
 }
 Check(Save.Duration(353662.99)=="4d 2h 14m 22s"&&Save.Duration(7942)=="2h 12m 22s","day and hour playtime");
 Check(Save.Duration(null)=="Time unavailable"&&Save.Duration(0)=="0s","missing and zero playtime");
 var batch=new Vault(Path.Combine(tmp,"batch"));
 Directory.CreateDirectory(Path.GetDirectoryName(batch.main));File.Copy(v.main,batch.main);File.Copy(old.path,batch.main+".bak");
 batch.Backup();
 for(int i=1;i<=5;i++){
 var path=Path.Combine(tmp,"batch",i+".json");File.WriteAllText(path,File.ReadAllText(f)+new string(' ',i));batch.Archive(new Save(path),"Steam");}
 var six=batch.Groups(batch.List()).ToArray();Check(six.Length==6,"six grouped saves");
 Window.DeleteBatch(batch,six);Check(batch.List().Count==0&&batch.Current().id==b.id&&File.Exists(batch.main+".bak"),"six deleted including archived recovery, live pair intact");
 var history=new Vault(Path.Combine(tmp,"history"));history.guard=false;
 Directory.CreateDirectory(Path.GetDirectoryName(history.main));File.Copy(old.path,history.main);
 history.Switch(b,history.Current());var ordered=history.List();
 Check(ordered[0].source=="Import"&&ordered[1].source=="AutoBackup","import before automatic backup");
 var legacy=Directory.GetParent(ordered[1].path).FullName;
 Directory.Move(legacy,legacy.Replace("_AutoBackup_","_Steam_"));
 File.WriteAllText(history.log,File.ReadAllText(history.log).Replace("Archived AutoBackup","Archived Steam"));
 Check(history.List()[1].source=="AutoBackup","legacy automatic backup");
 history.Switch(old,history.Current());Check(history.List()[0].id==old.id,"latest restore first");
 history.Switch(b,history.Current());Check(history.List()[0].id==b.id,"reused import first");
 using(var wizard=new SetupGuide()){
 string copied="",opened="";bool edgeUsed=false;
 int launches=0;wizard.OpenBrowser=(edge,url)=>{launches++;edgeUsed=edge;opened=url;};
 wizard.WriteClipboard=text=>copied=text;
 wizard.ShowInTaskbar=false;wizard.Opacity=0;wizard.Show();Application.DoEvents();
 Check(wizard.ActiveControl is Button&&wizard.Controls.OfType<TextBox>().All(t=>t.SelectionLength==0),"no selection on opening");
 Func<string,Button> button=name=>wizard.Controls.OfType<Button>().First(x=>x.Visible&&x.Text==name);
 button("Google Chrome").PerformClick();
 Check(launches==0&&copied=="","Chrome selection only shows instructions");button("Open Chrome and copy address").PerformClick();Check(launches==1&&!edgeUsed&&opened=="chrome://extensions"&&copied==opened,"clickable Chrome address");
 button("Use Edge instead").PerformClick();
 Check(launches==1&&copied=="chrome://extensions","switching browsers leaves clipboard and tabs alone");button("Open Edge and copy address").PerformClick();Check(launches==2&&edgeUsed&&opened=="edge://extensions"&&copied==opened,"clickable Edge address");
 button("Next: Load the exporter").PerformClick();
 Check(wizard.Controls.OfType<TextBox>().Any(t=>t.Text.Contains("Developer mode")&&t.Text.Contains("Load unpacked")),"developer mode reminder");
 Check(button("Prepare and copy folder").Enabled,"combined setup action");
 button("Already installed? Skip setup").PerformClick();
 Check(button("Open game in Edge").Enabled,"browser choice retained");
 button("Open game in Edge").PerformClick();
 Check(edgeUsed&&opened==BrowserExport.Game,"launch game in selected browser");
 button("I downloaded my save").PerformClick();
 Check(button("Choose file...").Enabled&&wizard.Controls.OfType<TextBox>().All(x=>x.ReadOnly&&x.ShortcutsEnabled),"selectable instructions and file picker");
 wizard.Close();}
 using(var mobile=new SetupGuide(true)){
 mobile.ShowInTaskbar=false;mobile.Opacity=0;mobile.Show();Application.DoEvents();
 string url="";bool edge=false;mobile.OpenBrowser=(e,u)=>{edge=e;url=u;};
 Func<string,Button> click=name=>mobile.Controls.OfType<Button>().First(x=>x.Visible&&x.Text==name);
 mobile.OpenDefault=u=>url=u;click("Open in default browser").PerformClick();Check(url==SetupGuide.AndroidSite,"default Android browser");
 click("Open exporter in Chrome").PerformClick();Check(!edge&&url=="https://deforest.ism-tools.com/android.html","Android Chrome website");
 click("Open exporter in Edge").PerformClick();Check(edge&&url==SetupGuide.AndroidSite,"Android Edge website");
 click("I downloaded my save").PerformClick();Check(click("Choose downloaded file...").Enabled&&click("Find latest in Downloads").Enabled&&mobile.SelectedSave==null,"Android file review");
 mobile.Close();}
 var ext=BrowserExport.Prepare(tmp);
 Check(File.Exists(Path.Combine(ext,"manifest.json"))&&File.ReadAllText(Path.Combine(ext,"popup.js")).Contains("deforest-a-planet.save.11"),"bundled exporter");
 Check(BrowserExport.Prepare(tmp)!=ext,"existing extension untouched");
 var downloads=Path.Combine(tmp,"Downloads");Directory.CreateDirectory(downloads);
 File.Copy(f,Path.Combine(downloads,Vault.Name));
 File.SetLastWriteTime(Path.Combine(downloads,Vault.Name),DateTime.Now.AddDays(-1));
 var latest=Path.Combine(downloads,"deforest-save-11 (2).json");File.Copy(old.path,latest);
 File.Copy(f,Path.Combine(downloads,"deforest-save-11-other.json"));
 Check(BrowserExport.Latest(downloads).path==latest,"latest matching download");
 File.WriteAllText(latest,"{}");failed=false;try{BrowserExport.Latest(downloads);}catch(IOException){failed=true;}Check(failed,"invalid latest stops selection");
 var extra=Path.Combine(tmp,"anything at all.json");File.Copy(f,extra);
 Check(Vault.Nearby(tmp).Length==2,"multiple arbitrary file names");
 Check(!old.ToString().Contains(old.id.Substring(0,7)),"hidden hash");
 failed=false;try{v.DeleteSnapshot(new Save(f));}catch(IOException){failed=true;}Check(failed&&File.Exists(f),"reject non-archive deletion");
 v.DeleteSnapshot(old);Check(v.List().Count==1&&!File.Exists(old.path)&&!File.Exists(v.LabelPath(old)),"delete snapshot and label");
 v.DeleteSnapshot(v.List().First());Check(v.List().Count==0&&v.Current().id==b.id&&new Save(v.main+".bak").id==b.id,"active save survives deletion");
 Check(Window.SteamUrl=="steam://rungameid/5326060","Steam URI");
 var dummy=Path.Combine(tmp,"ManagerCycleTest.exe");File.Copy(Path.Combine(Application.StartupPath,"Dummy.exe"),dummy);
 using(var task=Process.Start(dummy,"dummy")){
 try{for(int i=0;i<60&&task.MainWindowHandle==IntPtr.Zero;i++){Thread.Sleep(50);task.Refresh();}Window.CloseProcess("ManagerCycleTest");Check(task.WaitForExit(2000),"normal close of stand-in game");}
 finally{if(!task.HasExited)task.Kill();task.WaitForExit();}}

 }finally{Directory.Delete(tmp,true);}
 }
}
