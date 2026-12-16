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
 var toggle=w.Controls.OfType<Button>().First(x=>x.Text.StartsWith("+"));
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
 w.Controls.OfType<Button>().First(x=>x.Text.StartsWith("+")).PerformClick();
 var grid=w.Controls.OfType<SaveGrid>().Single();
 Check(grid.Rows.Count==1&&grid.Rows[0].Cells[5].Value.ToString()=="+","inline plus");
 grid.ToggleCopies(0);
 Check(grid.Rows.Count==2&&grid.Rows[0].Cells[5].Value.ToString()!="+","inline expand");
 grid.ClearSelection();grid.Rows[1].Selected=true;
 Check(grid.SelectedItem.paired&&grid.SelectedItem.parent.id==row.id&&grid.SelectedItem.id==old.id,"recovery selection and rename target");
 Check(grid.Rows[1].DefaultCellStyle.BackColor!=grid.Rows[0].DefaultCellStyle.BackColor,"distinct recovery color");
 grid.ToggleCopies(0);Check(grid.Rows.Count==1&&grid.SelectedItem.id==row.id,"collapse to parent");
 grid.ToggleCopies(0);Check(grid.Rows.Count==2,"reopen without duplicates");w.Close();}
 grouped.DeleteSnapshot(row);Check(grouped.Groups(grouped.List()).Single().id==old.id,"orphan recovery preserved");
 Check(Save.Duration(353662.99)=="4d 2h 14m 22s"&&Save.Duration(7942)=="2h 12m 22s","day and hour playtime");
 Check(Save.Duration(null)=="Time unavailable"&&Save.Duration(0)=="0s","missing and zero playtime");
 var batch=new Vault(Path.Combine(tmp,"batch"));
 Directory.CreateDirectory(Path.GetDirectoryName(batch.main));File.Copy(v.main,batch.main);File.Copy(old.path,batch.main+".bak");
 batch.Backup();
 for(int i=1;i<=5;i++){
 var path=Path.Combine(tmp,"batch",i+".json");File.WriteAllText(path,File.ReadAllText(f)+new string(' ',i));batch.Archive(new Save(path),"Steam");}
 var six=batch.Groups(batch.List()).ToArray();Check(six.Length==6,"six grouped saves");
 Window.DeleteBatch(batch,six);Check(batch.List().Single().id==old.id&&batch.Current().id==b.id,"six deleted with live save and recovery intact");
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
 wizard.ShowInTaskbar=false;wizard.Opacity=0;wizard.Show();Application.DoEvents();
 Check(wizard.ActiveControl is Button&&wizard.Controls.OfType<TextBox>().All(t=>t.SelectionLength==0),"no selection on opening");
 Func<string,Button> button=name=>wizard.Controls.OfType<Button>().First(x=>x.Visible&&x.Text==name);
 button("Google Chrome").PerformClick();
 Check(button("chrome://extensions").Enabled,"clickable Chrome address");
 button("Use Edge instead").PerformClick();
 Check(button("edge://extensions").Enabled,"clickable Edge address");
 button("Next: Load the exporter").PerformClick();
 Check(wizard.Controls.OfType<TextBox>().Any(t=>t.Text.Contains("Developer mode")&&t.Text.Contains("Load unpacked")),"developer mode reminder");
 Check(button("Prepare and copy folder").Enabled,"combined setup action");
 button("Already installed? Skip setup").PerformClick();
 Check(button("Open game in Edge").Enabled,"browser choice retained");
 button("I downloaded my save").PerformClick();
 Check(button("Choose file...").Enabled&&wizard.Controls.OfType<TextBox>().All(x=>x.ReadOnly&&x.ShortcutsEnabled),"selectable instructions and file picker");
 wizard.Close();}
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
