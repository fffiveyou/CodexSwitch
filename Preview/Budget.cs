using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Drawing;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Globalization;

partial class Switcher {
 public class Meter {
  public bool enabled;
  public bool dirty;
  public decimal start,limit,reserve,percent,spent;
  public decimal input=8,cached=0.4m,output=40;
  public Dictionary<string,long> offsets=new Dictionary<string,long>();
  public Dictionary<string,long> totals=new Dictionary<string,long>();
  public string Hit(){
   if(limit>0 && spent>=limit)return "累计花费达到上限";
   if(start>0 && reserve>0 && start-spent<=reserve)return "剩余金额达到下限";
   if(start>0 && percent>0 && 100*(start-spent)<=start*percent)return "剩余比例达到下限";
   return null;
  }
  public void Count(string path,string line){
   if(!line.Contains("\"type\":\"token_count\"") || !line.Contains("\"type\":\"event_msg\""))return;
   dynamic e=json.DeserializeObject(line);
   if(e["type"]!="event_msg"||e["payload"]["type"]!="token_count")return;
   dynamic info=e["payload"]["info"];if(info==null)return;
   long total=info["total_token_usage"]["total_tokens"];
   long prior;if(totals.TryGetValue(path,out prior)&&prior==total)return;
   dynamic u=info["last_token_usage"];
   long i=u["input_tokens"],c=u["cached_input_tokens"],o=u["output_tokens"];
   if(i<0||o<0||c<0||c>i)throw new InvalidDataException();
   spent+=((i-c)*input+c*cached+o*output)/1000000m;
   totals[path]=total;
  }
  public void Scan(string root,bool charge){
   if(!Directory.Exists(root))throw new DirectoryNotFoundException();
   foreach(var f in new DirectoryInfo(root).EnumerateFiles("*.jsonl",SearchOption.AllDirectories)){
    string p=f.FullName;long pos;
    offsets.TryGetValue(p,out pos);
    long end=f.Length;
    if(!charge){if(pos!=end)dirty=true;offsets[p]=end;continue;}
    if(end==pos)continue;
    if(pos>end)throw new InvalidDataException();
    try{using(var stream=new FileStream(p,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
     stream.Position=pos;
     byte[] buf=new byte[32768];int n;var line=new MemoryStream();
     while(stream.Position<end && (n=stream.Read(buf,0,(int)Math.Min(buf.Length,end-stream.Position)))>0){
      int a=0;
      for(int j=0;j<n;j++)if(buf[j]==10){
       if(line.Length<65536)line.Write(buf,a,j-a);
       if(line.Length<65536)Count(p,Encoding.UTF8.GetString(line.GetBuffer(),0,(int)line.Length));
       dirty=true;line.SetLength(0);a=j+1;offsets[p]=stream.Position-n+a;
      }
      if(line.Length<65536)line.Write(buf,a,n-a);
     }
    }}catch(FileNotFoundException){}
   }
  }
 }
 [DllImport("ntdll.dll")] static extern int NtSuspendProcess(IntPtr h);
 [DllImport("ntdll.dll")] static extern int NtResumeProcess(IntPtr h);
 [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access,bool inherit,int id);
 [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
 // A helper owns one suspension. Losing the controller closes its pipe.
 static int Hold(string[] a){
  IntPtr h=IntPtr.Zero;bool frozen=false;
  try{
   using(var p=Process.GetProcessById(int.Parse(a[1]))){
    h=OpenProcess(0x0800,false,p.Id);
    if(h==IntPtr.Zero||p.StartTime.ToFileTimeUtc()!=long.Parse(a[2])||p.ProcessName!="codex")return 1;
    if(NtSuspendProcess(h)!=0)return 2;
    frozen=true;Console.WriteLine("OK");Console.Out.Flush();Console.ReadLine();
   }
  }catch{return 3;}
  finally{if(frozen)NtResumeProcess(h);if(h!=IntPtr.Zero)CloseHandle(h);}
  return 0;
 }
 static Process Freeze(Process target){
  var start=new ProcessStartInfo(Application.ExecutablePath,"--hold "+target.Id+" "+target.StartTime.ToFileTimeUtc()){
   UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,CreateNoWindow=true};
  var p=Process.Start(start);
  var ready=p.StandardOutput.ReadLineAsync();
  if(!ready.Wait(2000)||ready.Result!="OK"){p.StandardInput.Close();p.Dispose();throw new IOException();}
  return p;
 }
 Dictionary<int,Process> held=new Dictionary<int,Process>();
 void ReleaseAll(){
  foreach(var p in held.Values){try{p.StandardInput.Close();p.WaitForExit(1500);}catch{} p.Dispose();}
  held.Clear();
 }
 string PauseAll(){
  int missed=0;
  foreach(var p in Process.GetProcessesByName("codex"))using(p){
   try{
    Process child;
    if(held.TryGetValue(p.Id,out child)&&!child.HasExited)continue;
    held[p.Id]=Freeze(p);
   }catch{missed++;}
  }
  return "已挂起 "+held.Count+" 个 Codex 核心进程"+(missed>0?"，失败 "+missed+" 个":"");
 }
 Meter meter=new Meter();
 string settings {get{return Path.Combine(vault,"budget.json");}}
 string logs {get{return Path.Combine(home,"sessions");}}
 Timer watch=new Timer();
 NotifyIcon tray;
 Button budget;
 Form panel;
 Label amount,detail;
 NumericUpDown[] nums=new NumericUpDown[7];
 string reason;
 bool exiting;
 void Persist(){Write(settings,Encoding.UTF8.GetBytes(json.Serialize(meter)));meter.dirty=false;}
 static System.Threading.EventWaitHandle reopen;
 void SetupBudget(){
  var wake=new Timer(){Interval=500};
  wake.Tick+=delegate{if(reopen!=null&&reopen.WaitOne(0)){Show();WindowState=FormWindowState.Normal;Activate();}};
  wake.Start();
  budget=ActionButton("预算保护   ·   未启用，点击设置",28,444,504,72,green,delegate{ShowBudget();});
  tray=new NotifyIcon(){Icon=this.Icon,Text="Codex 模式切换 · 预算保护"};
  tray.DoubleClick+=delegate{Show();WindowState=FormWindowState.Normal;Activate();ShowBudget();};
  var menu=new ContextMenuStrip();
  menu.Items.Add("查看预算",null,delegate{ShowBudget();});
  menu.Items.Add("切换模式",null,delegate{Show();WindowState=FormWindowState.Normal;Activate();});
  menu.Items.Add("退出并解除保护",null,delegate{
   if(MessageBox.Show("退出将恢复已暂停的任务，并停止监控。确定退出？","预算保护",MessageBoxButtons.YesNo)==DialogResult.Yes){
    exiting=true;Close();
   }
  });
  tray.ContextMenuStrip=menu;
  FormClosing+=delegate(object sender,FormClosingEventArgs e){
   if(!exiting&&meter.enabled&&e.CloseReason==CloseReason.UserClosing){
    e.Cancel=true;Hide();tray.ShowBalloonTip(3000,"预算保护运行中","双击托盘图标查看，右键可退出。",ToolTipIcon.Info);
   }
  };
  FormClosed+=delegate{wake.Dispose();watch.Stop();tray.Dispose();};
  watch.Interval=2000;watch.Tick+=delegate{Poll();};
  try{if(File.Exists(settings))meter=json.Deserialize<Meter>(File.ReadAllText(settings));
   if(meter.enabled){tray.Visible=true;watch.Start();budget.Text="预算保护   ·   正在检查";}}
  catch{meter=new Meter();budget.Text="预算设置加载失败，请重新设置";}
 }
 void ShowBudget(){
  if(panel!=null&&!panel.IsDisposed){panel.Show();panel.WindowState=FormWindowState.Normal;panel.Activate();return;}
  panel=new Form(){Icon=this.Icon,Text="Codex 预算保护  /  USD",ClientSize=new Size(560,726),Font=Font,BackColor=BackColor,ForeColor=ink,StartPosition=FormStartPosition.CenterScreen,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedSingle};
  amount=new Summary(){Bounds=new Rectangle(28,22,504,92),Font=new Font(Font.FontFamily,14,FontStyle.Bold),ForeColor=green};
  detail=new Label(){Bounds=new Rectangle(28,120,504,52)};
  panel.Controls.Add(amount);panel.Controls.Add(detail);
  string[] labels={"起始余额","累计花费上限","最低剩余金额","最低剩余比例","输入","缓存输入","输出"};
  decimal[] values={meter.start,meter.limit,meter.reserve,meter.percent,meter.input,meter.cached,meter.output};
  for(int i=0;i<7;i++){
   int x=i<4?28+(i%2)*260:28+(i-4)*172,y=i<4?218+(i/2)*82:440;
   panel.Controls.Add(new Label(){Text=labels[i],Bounds=new Rectangle(x,y,i<4?244:160,24)});
   nums[i]=new NumericUpDown(){Bounds=new Rectangle(x,y+26,i<4?244:160,28),Maximum=i==3?100:1000000,DecimalPlaces=i<4?2:4,Value=values[i],Increment=i<4?1:0.1m};
   panel.Controls.Add(nums[i]);
  }
  panel.Controls.Add(new Label(){Bounds=new Rectangle(28,384,504,50),Text="计费单价    ·    每百万 Token\n默认按 GPT-6.3 Astra 标准短上下文估算"});
  panel.Controls.Add(new Label(){Bounds=new Rectangle(28,522,504,86),Text="本机 API 日志按统一单价估算，实际扣费可能更高。\n不含其他设备、工具费、充值及未回报的请求。\n暂停期间请勿强退 Codex，恢复后请求可能超时。"});
  PanelButton("保存并启用",372,622,160,green,delegate{Configure(false);});
  PanelButton("重新计费",200,622,160,ink,delegate{Configure(true);});
  PanelButton("关闭并恢复",28,622,160,Color.Firebrick,delegate{
   if(MessageBox.Show("停止监控并恢复已挂起任务？","预算保护",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
   meter.enabled=false;watch.Stop();ReleaseAll();reason=null;tray.Visible=false;
   try{Persist();}catch{MessageBox.Show("未能保存关闭状态。");}
   Show();RefreshMeter("已关闭");budget.Text="预算保护   ·   已关闭";
  });
  panel.Controls.Add(new Label(){Bounds=new Rectangle(28,674,504,32),Text="提高上限后保存可恢复。重新计费会从当前时刻清零。"});
  StyleBudget();RefreshMeter(reason??(meter.enabled?"监控已开启":"尚未开启，设置阈值后保存"));panel.Show();
 }
 void PanelButton(string title,int x,int y,int w,Color color,EventHandler action){
  var b=new Tile(){Text=title,Bounds=new Rectangle(x,y,w,42),BackColor=color,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
  b.Click+=action;panel.Controls.Add(b);
 }
 void RefreshMeter(string msg){
  if(panel==null||panel.IsDisposed)return;
  amount.Text="估算已用 $"+meter.spent.ToString("F4")+(meter.start>0?"    估算剩余 $"+(meter.start-meter.spent).ToString("F4"):"");
  detail.Text=msg;
 }
 void Configure(bool reset){
  var v=Array.ConvertAll(nums,n=>n.Value);
  if((v[1]+v[2]+v[3]==0)||(v[2]+v[3]>0&&v[0]<=v[2])||v[3]>=100||v[4]<=0||v[6]<=0){
   MessageBox.Show("请设置至少一个阈值。余额保护需填写高于保留金额的起始余额，比例须小于 100%，输入和输出单价须大于 0。");return;
  }
  if(reset&&MessageBox.Show("清零累计费用并按所填起始余额重新监控？这可能恢复暂停的任务。","重新计费",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
  var old=meter;
  try{
   var next=reset?new Meter():json.Deserialize<Meter>(json.Serialize(old));
   if(!old.enabled||reset)next.Scan(logs,false);
   next.start=v[0];next.limit=v[1];next.reserve=v[2];next.percent=v[3];next.input=v[4];next.cached=v[5];next.output=v[6];next.enabled=true;
   meter=next;Persist();
  }catch{meter=old;MessageBox.Show("无法初始化会话目录或保存设置。");return;}
  tray.Visible=true;watch.Start();reason=null;Poll();
 }
 void Poll(){
  string hit=meter.Hit(),msg="";
  if(hit==null){
   try{
    bool charge=Mode(Read(auth))=="API";
    decimal before=meter.spent;int count=meter.offsets.Count;
    meter.Scan(logs,charge);
    if(meter.dirty||before!=meter.spent||count!=meter.offsets.Count)Persist();
    hit=meter.Hit();msg=charge?"API 监控中，每 2 秒检查本机日志":"等待 API 模式，订阅期间不累计费用";
   }catch{hit="无法核对登录、日志或预算文件，保护性暂停";}
  }
  if(hit!=null){
   string status=PauseAll();budget.Text="预算保护   ·   "+status;
   if(reason==null){
    reason=hit;System.Media.SystemSounds.Exclamation.Play();ShowBudget();panel.TopMost=true;panel.TopMost=false;
    tray.ShowBalloonTip(8000,"Codex 预算提醒",hit+"，"+status,ToolTipIcon.Warning);
   }
   RefreshMeter(hit+"\n"+status);return;
  }
  if(reason!=null||held.Count>0){ReleaseAll();reason=null;}
  budget.Text="预算保护   ·   估算已用 $"+meter.spent.ToString("F4")+"   /   "+(msg.StartsWith("API")?"监控中":"订阅待机");
  RefreshMeter(msg);
 }
 static int UiTest(){
  vault=Path.Combine(Path.GetTempPath(),"empty-"+Guid.NewGuid().ToString("N"));
  Application.EnableVisualStyles();
  using(var app=new Switcher()){
   app.ShowBudget();
   app.meter.Scan(app.logs,false);
   bool pass=app.meter.offsets.Count>0&&app.state.Text.Contains("订阅")&&app.nums[4].Value==8;
   app.panel.Close();app.tray.Dispose();return pass?0:21;
  }
 }
 static int BudgetTest(){
  string d=Path.Combine(Path.GetTempPath(),"meter-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(d);string f=Path.Combine(d,"sample.jsonl"),exe=Path.Combine(d,"codex.exe");
  Process sample=null,helper=null;
  try{
   var m=new Meter(){start=2,percent=50};
   string line="{\"type\":\"event_msg\",\"payload\":{\"type\":\"token_count\",\"info\":{\"total_token_usage\":{\"total_tokens\":130000},\"last_token_usage\":{\"input_tokens\":120000,\"cached_input_tokens\":20000,\"output_tokens\":10000}}}}\n";
   File.WriteAllText(f,line);m.Scan(d,false);if(m.spent!=0)return 11;
   File.AppendAllText(f,line+line);m.Scan(d,true);m.Scan(d,true);
   if(m.spent!=1.208m||m.Hit()==null)return 12;
   File.AppendAllText(f,line.Replace("130000","260000"));m.Scan(d,false);m=json.Deserialize<Meter>(json.Serialize(m));m.Scan(d,true);if(m.spent!=1.208m)return 20;
   m.percent=0;m.limit=m.spent;if(m.Hit()==null)return 13;
   m.limit=0;m.reserve=0.792m;if(m.Hit()==null)return 14;
   m=json.Deserialize<Meter>(json.Serialize(m));m.Scan(d,true);if(m.spent!=1.208m)return 15;
   File.Copy(Application.ExecutablePath,exe);
   sample=Process.Start(new ProcessStartInfo(exe,"--dummy"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true});
   if(sample.StandardOutput.ReadLine()!="ready")return 16;
   helper=Freeze(sample);sample.StandardInput.WriteLine("go");
   if(sample.WaitForExit(350))return 17;
   helper.StandardInput.Close();if(!sample.WaitForExit(3000))return 18;
   return 0;
  }catch{return 19;}
  finally{
   if(helper!=null){helper.StandardInput.Close();helper.WaitForExit(2000);}
   if(sample!=null&&!sample.HasExited){sample.StandardInput.Close();sample.WaitForExit(2000);}
   if(File.Exists(f))File.Delete(f);if(File.Exists(exe))File.Delete(exe);Directory.Delete(d);
  }
 }
}
