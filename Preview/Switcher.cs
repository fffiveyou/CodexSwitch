using System;
using System.IO;
using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Collections.Generic;

partial class Switcher : Form {
 static string home=Environment.GetEnvironmentVariable("CODEX_HOME")??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex");
 static string vault=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CodexModeSwitch");
 static string auth {get{return Path.Combine(home,"auth.json");}}
 static string chat {get{return Path.Combine(vault,"chat.bin");}}
 static string key {get{return Path.Combine(vault,"key.bin");}}
 static JavaScriptSerializer json=new JavaScriptSerializer();
 static byte[] Read(string p){return File.Exists(p)?File.ReadAllBytes(p):new byte[0];}
 static string Mode(byte[] data){
  if(data.Length==0)return "未登录";
  var j=json.Deserialize<Dictionary<string,object>>(Encoding.UTF8.GetString(data).TrimStart('\uFEFF'));
  object m,t,k;
  if(j.TryGetValue("auth_mode",out m)){
   if((string)m=="chatgpt" && j.TryGetValue("tokens",out t) && t is Dictionary<string,object> && ((Dictionary<string,object>)t).ContainsKey("refresh_token"))return "订阅";
   if((string)m=="apikey" && j.TryGetValue("OPENAI_API_KEY",out k) && !String.IsNullOrWhiteSpace(k as string))return "API";
  }
  throw new InvalidOperationException("无法识别登录文件，已停止切换。");
 }
 static void Write(string p,byte[] bytes){
  Directory.CreateDirectory(Path.GetDirectoryName(p));
  string tmp=p+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{File.WriteAllBytes(tmp,bytes); if(File.Exists(p))File.Replace(tmp,p,null);else File.Move(tmp,p);}
  finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 static void Save(string p,byte[] b){Write(p,ProtectedData.Protect(b,null,DataProtectionScope.CurrentUser));}
 static byte[] DecryptFile(string p){return ProtectedData.Unprotect(Read(p),null,DataProtectionScope.CurrentUser);}
 static string ApiKey(){
  if(File.Exists(key))return Encoding.UTF8.GetString(DecryptFile(key));
  return (Environment.GetEnvironmentVariable("OPENAI_API_KEY",EnvironmentVariableTarget.User)??Environment.GetEnvironmentVariable("OPENAI_API_KEY")??"").Trim();
 }
 static void Check(){
  string cfg=Path.Combine(home,"config.toml");
  if(File.Exists(cfg))foreach(string line in File.ReadLines(cfg)){
   if(Regex.IsMatch(line,@"^\s*\["))break;
   if(Regex.IsMatch(line,@"^\s*(forced_login_method|forced_chatgpt_workspace_id|openai_base_url|model_provider|cli_auth_credentials_store)\s*=") &&
     !Regex.IsMatch(line,"^\\s*(model_provider\\s*=\\s*['\"]openai['\"]|cli_auth_credentials_store\\s*=\\s*['\"]file['\"])\\s*(#.*)?$"))
    throw new InvalidOperationException("检测到自定义服务、登录限制或其他凭据存储，已停止。");
  }
  if(!String.IsNullOrEmpty(Environment.GetEnvironmentVariable("OPENAI_BASE_URL")))throw new InvalidOperationException("检测到自定义 API 地址，已停止切换。");
 }
 static void Change(string target){
  Check();
  byte[] old=Read(auth),next;
  string current=Mode(old);
  if(current==target)return;
  if(target=="API"){
   string s=ApiKey();
   if(String.IsNullOrWhiteSpace(s)||Regex.IsMatch(s,@"\s"))throw new InvalidOperationException("请先填写有效的 API Key。");
   next=Encoding.UTF8.GetBytes(json.Serialize(new {auth_mode="apikey",OPENAI_API_KEY=s}));
   if(current=="订阅"){
    Save(chat,old);
    if(!Equal(old,DecryptFile(chat)))throw new IOException();
   }else if(!File.Exists(chat))throw new InvalidOperationException("请先在 Codex 登录 ChatGPT，以便随时切回。");
  }else{
   if(!File.Exists(chat))throw new InvalidOperationException("没有订阅备份，请在 Codex 中登录 ChatGPT。");
   next=DecryptFile(chat);
  }
  if(Mode(next)!=target||!Equal(old,Read(auth)))throw new InvalidOperationException("登录状态已变化，请刷新后重试。");
  Write(auth,next);
  if(!Equal(next,Read(auth)))throw new IOException();
 }
 static bool Equal(byte[] a,byte[] b){return Convert.ToBase64String(a)==Convert.ToBase64String(b);}
 static bool Busy(){foreach(string n in new[]{"ChatGPT","codex"})if(Process.GetProcessesByName(n).Length>0)return true;return false;}
 Label state,info,source;
 Button api,sub,save;
 TextBox input;
 CheckBox launch;
 Timer timer=new Timer();
 string pending;
 Color ink=Color.FromArgb(25,42,60),green=Color.FromArgb(0,116,94);
 T Add<T>(T c,int x,int y,int w,int h,string text) where T:Control{
  c.SetBounds(x,y,w,h);c.Text=text;Controls.Add(c);return c;
 }
 Label Caption(string s,int x,int y,int w,int h,float size,bool bold){
  var l=Add(new Label(),x,y,w,h,s);l.Font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular);return l;
 }
 Button ActionButton(string s,int x,int y,int w,int h,Color bg,EventHandler f){
  var b=Add(new Tile(),x,y,w,h,s);b.BackColor=bg;b.ForeColor=Color.White;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.Cursor=Cursors.Hand;b.Click+=f;return b;
 }
 Switcher(){
  Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);Text="Codex 模式切换";Font=new Font("Microsoft YaHei UI",10);ForeColor=ink;BackColor=Color.FromArgb(245,248,250);
  FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;ClientSize=new Size(560,544);
  Caption("Codex Switch",71,19,196,35,16,true);
  state=Caption("",270,20,262,33,10,true);
  sub=ActionButton("切换至 ChatGPT 订阅",28,76,244,118,green,delegate{Request("订阅");});
  api=ActionButton("切换至 API 按量计费",288,76,244,118,blue,delegate{Request("API");});
  launch=Add(new CheckBox(),28,263,504,28,"切换成功后自动启动 Codex");launch.Checked=true;
  info=Caption("",28,202,504,56,10,false);
  source=Caption("",28,313,504,26,9,true);
  input=Add(new TextBox(),40,355,344,26,"");input.UseSystemPasswordChar=true;
  save=ActionButton("保存密钥",408,344,124,42,ink,delegate{Guard(delegate{
   string s=input.Text.Trim();
   if(!s.StartsWith("sk-")||s.Length<16||Regex.IsMatch(s,@"\s"))throw new InvalidOperationException("请填写完整的 OpenAI API Key。");
   Save(key,Encoding.UTF8.GetBytes(s));input.Clear();UpdateState();info.Text="已加密保存，下次切入 API 模式时生效。";
  });});
  Caption("可选填新密钥，优先于环境变量。备份仅限当前 Windows 用户解密。",28,393,504,40,9,false).ForeColor=Color.DimGray;
  SetupBudget();StyleMain();timer.Interval=1200;timer.Tick+=delegate{Guard(Tick);};
  Activated+=delegate{if(pending==null)Guard(UpdateState);};
  Guard(UpdateState);
 }
 void Guard(Action f){try{f();}catch(Exception e){timer.Stop();pending=null;save.Enabled=true;info.Text="操作失败  ·  "+(e is InvalidOperationException?e.Message:"无法读写或解密登录文件，请检查权限及文件格式。");}}
 void UpdateState(){
  string m=Mode(Read(auth));state.Text="当前使用  ·  "+(m=="订阅"?"ChatGPT 订阅":m=="API"?"API 按量计费":m);
  api.Enabled=m!="API";sub.Enabled=m!="订阅";save.Enabled=true;
  source.Text=File.Exists(key)?"API Key   ·   使用本机加密密钥":ApiKey().Length>0?"API Key   ·   已检测到环境变量":"API Key   ·   请在下方填写";
  info.Text=Busy()?"Codex 正在运行。选择目标模式后，将等待 Codex 完全退出。":"切换会更新本机共享登录文件，影响桌面端、CLI 和扩展。";
 }
 void Request(string target){Guard(delegate{
  if(pending!=null){timer.Stop();pending=null;UpdateState();return;}
  Check();
  if(target=="API"&&ApiKey().Length==0)throw new InvalidOperationException("请先保存 API Key。");
  pending=target;save.Enabled=false;Tick();
 });}
 void Tick(){
  if(Busy()){info.Text="等待 Codex 和 CLI 完全退出后切至 "+pending+"。再次点击切换按钮可取消。";timer.Start();return;}
  timer.Stop();string t=pending;pending=null;save.Enabled=true;if(meter.enabled){Poll();if(reason!=null){ShowBudget();return;}}Change(t);UpdateState();info.Text="已切换到 "+t+"。请在 Codex 中核对登录状态。";
  if(launch.Checked)try{Process.Start("explorer.exe",@"shell:AppsFolder\OpenAI.Codex_2p2nqsd0c76g0!App");}catch{info.Text="已完成切换，请手动启动 Codex。";}
 }
 [STAThread] static int Main(string[] args){
  if(args.Length==1&&args[0]=="--ui-test")try{return UiTest();}catch(Exception err){Console.WriteLine(err.GetType().Name+err.StackTrace);return 22;}
  if(args.Length==1&&args[0]=="--dummy"){Console.WriteLine("ready");Console.ReadLine();return 0;}
  if(args.Length==3 && args[0]=="--hold")return Hold(args);
  if(args.Length==1 && args[0]=="--budget-test")return BudgetTest();
  if(args.Length==1&&args[0]=="--test"){
   home=vault=Path.Combine(Path.GetTempPath(),"switch-"+Guid.NewGuid().ToString("N"));
   try{
    byte[] fake=Encoding.UTF8.GetBytes("{\"auth_mode\":\"chatgpt\",\"tokens\":{\"refresh_token\":\"dummy\"}}");
    Write(auth,fake);Save(key,Encoding.UTF8.GetBytes("sk-local-test-0000000000000"));Change("API");
    if(Mode(Read(auth))!="API"||Equal(fake,Read(chat)))return 2;
    Change("订阅");if(!Equal(fake,Read(auth)))return 3;
    Change("API");byte[] before=Read(auth);Write(chat,new byte[]{1});
    try{Change("订阅");return 4;}catch(CryptographicException){}
    return Equal(before,Read(auth))?0:5;
   }catch{return 6;}finally{foreach(string p in new[]{auth,key,chat})if(File.Exists(p))File.Delete(p);if(Directory.Exists(home))Directory.Delete(home);}
  }
  bool first;using(var mutex=new System.Threading.Mutex(true,"Local\\CodexModeSwitch",out first)){
   reopen=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,"Local\\CodexSwitchShow");
   if(!first){reopen.Set();return 0;}Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);using(var app=new Switcher()){try{Application.Run(app);}finally{app.ReleaseAll();}}
  }return 0;
 }
}
