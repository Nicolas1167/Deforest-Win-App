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
 try{v.guard=true;failed=false;try{v.Guard();}catch(IOException){failed=true;}Check(failed,"running process block");v.guard=false;v.Guard();Check(true,"guard override");}finally{if(!p.HasExited)p.Kill();p.WaitForExit();}}
 Application.EnableVisualStyles();
 using(var w=new Window(v)){
 w.ShowInTaskbar=false;w.Opacity=0;w.Show();Application.DoEvents();
 var toggle=w.Controls.OfType<Button>().First(x=>x.Text.StartsWith("+"));
 var list=w.Controls.OfType<ListBox>().First();
 Check(!list.Visible,"starts collapsed");toggle.PerformClick();Check(list.Visible&&list.Items.Count==2,"expanded list");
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
