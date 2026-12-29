using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using LibrarySearch.Serialization;
using System.Windows.Forms;

namespace LibrarySearch {
 public sealed class UpdateState {
  public bool Automatic {get;set;}
  public bool IncludeBeta {get;set;}
  public string LastAttemptUtc {get;set;}
  public string NotifiedVersion {get;set;}
  public UpdateState(){Automatic=true;IncludeBeta=ReleaseInfo.Version.Contains("-");LastAttemptUtc="";NotifiedVersion="";}
  public static UpdateState Load(){try{string path=Path.Combine(ReleaseInfo.ProfileRoot,"updates.json");if(File.Exists(path))return Json.Read<UpdateState>(path)??new UpdateState();}catch(Exception error){UserLog.Write("Update preferences",error);}return new UpdateState();}
  public void Save(){Directory.CreateDirectory(ReleaseInfo.ProfileRoot);Json.WriteAtomic(Path.Combine(ReleaseInfo.ProfileRoot,"updates.json"),this);}
  public bool Due(DateTime utc){DateTime last;return Automatic&&(!DateTime.TryParse(LastAttemptUtc,null,System.Globalization.DateTimeStyles.RoundtripKind,out last)||utc<last.ToUniversalTime()||(utc-last.ToUniversalTime()).TotalHours>=24);}
 }
 public sealed class WebsiteRelease {
  public string Version,Date,Channel,FileName,SHA256,Notes;
  public long Size;
  public int MinAdMajor,MaxAdMajor;
  public Uri DownloadUri {get{return new Uri(UpdateClient.Site+"downloads/"+Uri.EscapeDataString(FileName));}}
 }
 public static class UpdateClient {
  public const string Site="https://ad.kn21.xyz/";
  public const int MaxPackageBytes=64*1024*1024;
  static string Value(Dictionary<string,object> row,string key){object value;return row.TryGetValue(key,out value)&&value!=null?Convert.ToString(value):"";}
  static Dictionary<string,object> Object(Dictionary<string,object> row,string key){object value;return row.TryGetValue(key,out value)?value as Dictionary<string,object>:null;}
  static bool HasAdTarget(Dictionary<string,object> row,int adMajor){object files;return row.TryGetValue("files",out files)&&files is object[]&&((object[])files).OfType<Dictionary<string,object>>().Any(file=>Value(file,"id")=="ad"+adMajor);}
  static string[] VersionParts(string value){if(!Regex.IsMatch(value??"",@"\A(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(?:-[a-z0-9]+(?:\.[a-z0-9]+)*)?\z")||(value??"").Length>80)throw new IOException("官网版本号格式不正确。");return value.Split(new[]{'-'},2);}
  static int NumberCompare(string a,string b){a=a.TrimStart('0');b=b.TrimStart('0');int length=a.Length.CompareTo(b.Length);return length!=0?length:string.CompareOrdinal(a,b);}
  public static int CompareVersions(string a,string b){
   var x=VersionParts(a);var y=VersionParts(b);var ax=x[0].Split('.');var by=y[0].Split('.');for(int i=0;i<3;i++){int result=NumberCompare(ax[i],by[i]);if(result!=0)return result;}
   if(x.Length==1||y.Length==1)return x.Length==y.Length?0:x.Length==1?1:-1;
   ax=x[1].Split('.');by=y[1].Split('.');for(int i=0;i<Math.Min(ax.Length,by.Length);i++){bool an=ax[i].All(char.IsDigit),bn=by[i].All(char.IsDigit);int result=an&&bn?NumberCompare(ax[i],by[i]):an!=bn?(an?-1:1):string.CompareOrdinal(ax[i],by[i]);if(result!=0)return result;}return ax.Length.CompareTo(by.Length);
  }
  public static WebsiteRelease Parse(string json,int adMajor,bool includeBeta=true){
   var root=new JavaScriptSerializer{MaxJsonLength=1024*1024,RecursionLimit=32}.DeserializeObject(json) as Dictionary<string,object>;var current=root==null?null:Object(root,"current");if(current==null)throw new IOException("官网版本数据不完整。");
   var channels=Object(root,"channels");var candidates=new List<Dictionary<string,object>>{current};
   if(channels!=null)foreach(string key in new[]{"stable","beta"}){var candidate=Object(channels,key);if(candidate!=null){if(Value(candidate,"channel")!=key)throw new IOException("官网通道数据不一致。");candidates.Add(candidate);}}
   var allowed=candidates.Where(row=>includeBeta||(Value(row,"channel")=="stable"&&!Value(row,"version").Contains("-"))).Where(row=>HasAdTarget(row,adMajor)).ToArray();
   if(allowed.Length==0)throw new IOException("官网尚未提供当前通道中兼容 AD"+adMajor+" 的安装包。");
   if(allowed.Length>0){current=allowed[0];foreach(var candidate in allowed.Skip(1))if(CompareVersions(Value(candidate,"version"),Value(current,"version"))>0)current=candidate;}
   string version=Value(current,"version");VersionParts(version);string channel=Value(current,"channel");if(channel!="stable"&&channel!="beta")throw new IOException("官网版本通道无法识别。");
   object raw;if(!current.TryGetValue("files",out raw)||!(raw is object[]))throw new IOException("官网缺少下载文件。");
   var files=((object[])raw).OfType<Dictionary<string,object>>().Where(row=>Value(row,"id")=="ad"+adMajor).ToArray();if(files.Length!=1)throw new IOException("官网尚未提供 AD"+adMajor+" 的唯一兼容安装包。");var file=files[0];
   string filename=Value(file,"file"),hash=Value(file,"sha256");long size;
   bool universal=filename=="LibrarySearch-"+version+".zip";
   if((filename!="LibrarySearch-AD"+adMajor+"-"+version+".zip"&&!universal)||!Regex.IsMatch(hash,@"\A[0-9a-fA-F]{64}\z")||!long.TryParse(Value(file,"size"),out size)||size<1024||size>MaxPackageBytes)throw new IOException("官网安装包名称、大小或校验值无效。");
   if(universal||file.ContainsKey("adMajors")){
    object supported;if(!file.TryGetValue("adMajors",out supported)||!(supported is object[]))throw new IOException("多版本安装包缺少明确的 AD 版本清单。");
    var majors=new List<int>();foreach(object item in (object[])supported){int value;if(!int.TryParse(Convert.ToString(item),out value)||value<18||majors.Contains(value))throw new IOException("官网 AD 版本清单无效。");majors.Add(value);}if(!majors.Contains(adMajor))throw new IOException("多版本安装包不支持当前 AD。");
   }
   int min=adMajor,max=adMajor;
   if(file.ContainsKey("minAdMajor")&&!int.TryParse(Value(file,"minAdMajor"),out min))throw new IOException("官网兼容范围无效。");if(file.ContainsKey("maxAdMajor")&&!int.TryParse(Value(file,"maxAdMajor"),out max))throw new IOException("官网兼容范围无效。");if(min<1||max<min||adMajor<min||adMajor>max)throw new IOException("官网安装包不兼容当前 AD 主版本。");
   string notes="";if(root.TryGetValue("releases",out raw)&&raw is object[])foreach(var item in (object[])raw){var row=item as Dictionary<string,object>;if(row!=null&&Value(row,"version")==version){notes=Value(row,"zh");break;}}
   if(notes.Length>4000)notes=notes.Substring(0,4000);
   return new WebsiteRelease{Version=version,Date=Value(current,"date"),Channel=channel,FileName=filename,SHA256=hash.ToUpperInvariant(),Size=size,MinAdMajor=min,MaxAdMajor=max,Notes=notes};
  }
  public static bool IsNewer(WebsiteRelease release,string installed,bool includeBeta){return (includeBeta||(release.Channel=="stable"&&!release.Version.Contains("-")))&&CompareVersions(release.Version,installed)>0;}
  static HttpWebRequest Request(Uri uri){if(uri.Scheme!="https"||uri.Host!="ad.kn21.xyz"||!uri.IsDefaultPort||uri.UserInfo.Length!=0)throw new IOException("更新地址必须来自官网 HTTPS。");ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;var request=(HttpWebRequest)WebRequest.Create(uri);request.AllowAutoRedirect=false;request.UserAgent="LibrarySearch/"+ReleaseInfo.Version;request.Timeout=20000;request.ReadWriteTimeout=20000;return request;}
  public static WebsiteRelease Check(int adMajor,CancellationToken cancellation,bool includeBeta=true){
   cancellation.ThrowIfCancellationRequested();var request=Request(new Uri(Site+"assets/releases.json"));request.Headers[HttpRequestHeader.CacheControl]="no-cache";
   try{using(cancellation.Register(request.Abort))using(var response=(HttpWebResponse)request.GetResponse())using(var stream=response.GetResponseStream())using(var reader=new StreamReader(stream,Encoding.UTF8)){
    if(response.StatusCode!=HttpStatusCode.OK)throw new IOException("官网版本接口返回异常状态。");var body=new StringBuilder();var buffer=new char[4096];int count;while((count=reader.Read(buffer,0,buffer.Length))>0){cancellation.ThrowIfCancellationRequested();if(body.Length+count>1024*1024)throw new IOException("官网版本数据过大。");body.Append(buffer,0,count);}cancellation.ThrowIfCancellationRequested();return Parse(body.ToString(),adMajor,includeBeta);
   }}catch(WebException error){cancellation.ThrowIfCancellationRequested();throw new IOException("暂时无法连接官网，请稍后检查更新。",error);}
  }
  public static void VerifyFile(string path,WebsiteRelease release){if(new FileInfo(path).Length!=release.Size||!LibraryStore.Hash(path).Equals(release.SHA256,StringComparison.OrdinalIgnoreCase))throw new IOException("安装包 SHA-256 或大小不符，已停止使用本次下载，请重新检查更新。");}
  public static void Download(WebsiteRelease release,string destination,CancellationToken cancellation,Action<int> progress){
   cancellation.ThrowIfCancellationRequested();if(release.Size<1024||release.Size>MaxPackageBytes)throw new IOException("安装包大小超限。");destination=Path.GetFullPath(destination);string temporary=destination+"."+Guid.NewGuid().ToString("N")+".part";var request=Request(release.DownloadUri);var clock=Stopwatch.StartNew();
   try{
    using(cancellation.Register(request.Abort))using(var response=(HttpWebResponse)request.GetResponse())using(var input=response.GetResponseStream())using(var output=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
     if(response.StatusCode!=HttpStatusCode.OK||(response.ContentLength>=0&&response.ContentLength!=release.Size))throw new IOException("官网安装包大小已变化，请重新检查更新。");
     byte[] buffer=new byte[65536];int count;long total=0;while((count=input.Read(buffer,0,buffer.Length))>0){cancellation.ThrowIfCancellationRequested();if(clock.Elapsed.TotalSeconds>120||total+count>release.Size)throw new IOException("下载超时或安装包大小超限。");output.Write(buffer,0,count);total+=count;progress((int)(total*100/release.Size));}
    }
    cancellation.ThrowIfCancellationRequested();VerifyFile(temporary,release);cancellation.ThrowIfCancellationRequested();if(File.Exists(destination))File.Replace(temporary,destination,null);else File.Move(temporary,destination);
   }catch(WebException error){cancellation.ThrowIfCancellationRequested();throw new IOException("下载未完成，请检查网络后重试。",error);}
   finally{if(File.Exists(temporary))File.Delete(temporary);}
  }
  public static void OpenPage(string relative){Process.Start(new ProcessStartInfo(Site+relative){UseShellExecute=true});}
  public static string DetectAltiumSystem(string distributionRoot){
   try{
    if(!string.IsNullOrWhiteSpace(distributionRoot)){
     var dir=new DirectoryInfo(Path.GetFullPath(distributionRoot));
     if(dir.Parent!=null&&dir.Parent.Name.Equals("LibrarySearchBeta",StringComparison.OrdinalIgnoreCase)&&dir.Parent.Parent!=null){
      string sys=dir.Parent.Parent.FullName;
      if(File.Exists(Path.Combine(sys,"Altium.Dxp.Interfaces.dll")))return sys;
     }
    }
    string exe=Process.GetCurrentProcess().MainModule.FileName;
    if(Path.GetFileName(exe).Equals("X2.exe",StringComparison.OrdinalIgnoreCase)){
     string sys=Path.Combine(Path.GetDirectoryName(exe),"System");
     if(File.Exists(Path.Combine(sys,"Altium.Dxp.Interfaces.dll")))return sys;
    }
   }catch{}
   return null;
  }
  public static string ExtractPackage(string zipPath,string destinationDirectory){
   Directory.CreateDirectory(destinationDirectory);
   string root=Path.GetFullPath(destinationDirectory).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar)+Path.DirectorySeparatorChar;
   using(var archive=ZipFile.OpenRead(zipPath)){
    foreach(var entry in archive.Entries){
     if(string.IsNullOrEmpty(entry.FullName))continue;
     string target=Path.GetFullPath(Path.Combine(destinationDirectory,entry.FullName));
     if(!target.StartsWith(root,StringComparison.OrdinalIgnoreCase))throw new IOException("安装包包含非法路径。");
     if(entry.FullName.EndsWith("/")||entry.FullName.EndsWith("\\")){Directory.CreateDirectory(target);continue;}
     Directory.CreateDirectory(Path.GetDirectoryName(target));
     entry.ExtractToFile(target,true);
    }
   }
   if(File.Exists(Path.Combine(destinationDirectory,"Install.ps1")))return destinationDirectory;
   var subdirs=Directory.GetDirectories(destinationDirectory);
   if(subdirs.Length==1&&File.Exists(Path.Combine(subdirs[0],"Install.ps1")))return subdirs[0];
   throw new IOException("安装包缺少 Install.ps1。");
  }
  public static string WriteAndLaunchAutoUpdater(string stageDirectory,string packageRoot,string altiumSystem,string version){
   string scriptPath=Path.Combine(stageDirectory,"Apply-Update.ps1");
   string adExe=Path.Combine(Path.GetDirectoryName(altiumSystem),"X2.exe");
   bool en=UiText.IsEnglish;
   string qPkg=packageRoot.Replace("'","''");
   string qSys=altiumSystem.Replace("'","''");
   string qStage=stageDirectory.Replace("'","''");
   string qExe=adExe.Replace("'","''");
   string qVer=version.Replace("'","''");
   string doneMsg=en?("LibrarySearch "+qVer+" has been installed.\n\nReopen Altium Designer now?"):("LibrarySearch "+qVer+" 已自动更新完成！\n\n是否立即重新打开 Altium Designer？");
   string doneTitle=en?"LibrarySearch Update Complete":"LibrarySearch 更新完成";
   string failPrefix=en?"Automatic update did not finish: ":"自动更新未完成：";
   string failHint=en?("\n\nExtracted package is kept at:\n"+qPkg):("\n\n已解压的安装包保留在：\n"+qPkg+"\n\n可手动运行其中的 Install.cmd。");
   string failTitle=en?"LibrarySearch Update":"LibrarySearch 更新提示";
   string script="$ErrorActionPreference='Stop'\r\n"
    +"$pkg='"+qPkg+"'\r\n"
    +"$sys='"+qSys+"'\r\n"
    +"$stage='"+qStage+"'\r\n"
    +"$adExe='"+qExe+"'\r\n"
    +"$deadline=(Get-Date).AddHours(6)\r\n"
    +"while((Get-Process X2 -ErrorAction SilentlyContinue) -and (Get-Date) -lt $deadline){Start-Sleep -Milliseconds 1500}\r\n"
    +"if(Get-Process X2 -ErrorAction SilentlyContinue){exit 0}\r\n"
    +"Start-Sleep -Milliseconds 1200\r\n"
    +"Add-Type -AssemblyName System.Windows.Forms\r\n"
    +"try{\r\n"
    +" $installer=Join-Path $pkg 'Install.ps1'\r\n"
    +" $shell=Join-Path $env:WINDIR 'System32\\WindowsPowerShell\\v1.0\\powershell.exe'\r\n"
    +" $p=Start-Process -FilePath $shell -ArgumentList @('-NoProfile','-ExecutionPolicy','Bypass','-File',$installer,'-AltiumSystem',$sys) -Wait -PassThru -WindowStyle Hidden\r\n"
    +" if($p.ExitCode -ne 0){throw ('Installer exit code '+$p.ExitCode)}\r\n"
    +" $res=[System.Windows.Forms.MessageBox]::Show('"+doneMsg+"','"+doneTitle+"',[System.Windows.Forms.MessageBoxButtons]::YesNo,[System.Windows.Forms.MessageBoxIcon]::Information)\r\n"
    +" if($res -eq [System.Windows.Forms.DialogResult]::Yes -and (Test-Path -LiteralPath $adExe)){Start-Process -FilePath $adExe}\r\n"
    +" try{Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue}catch{}\r\n"
    +"}catch{\r\n"
    +" [System.Windows.Forms.MessageBox]::Show(('"+failPrefix+"'+$_.Exception.Message+'"+failHint+"'),'"+failTitle+"',[System.Windows.Forms.MessageBoxButtons]::OK,[System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null\r\n"
    +"}\r\n";
   File.WriteAllText(scriptPath,script,new UTF8Encoding(true));
   string shell=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),@"WindowsPowerShell\v1.0\powershell.exe");
   Process.Start(new ProcessStartInfo{FileName=shell,Arguments="-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \""+scriptPath+"\"",UseShellExecute=false,CreateNoWindow=true});
   return scriptPath;
  }
 }
 internal sealed class DarkNotesView : UserControl {
  [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr handle,int message,IntPtr wParam,IntPtr lParam);
  readonly TextBox box=new TextBox();
  readonly DarkBar bar;
  public DarkNotesView(string text){
   BackColor=PanelTheme.Input;ForeColor=PanelTheme.Ink;Padding=new Padding(1);
   var inner=new Panel{Dock=DockStyle.Fill,BackColor=PanelTheme.Input,Padding=new Padding(8,8,4,8)};
   box.Text=text;box.ReadOnly=true;box.Multiline=true;box.WordWrap=true;box.ScrollBars=ScrollBars.None;box.Dock=DockStyle.Fill;box.BackColor=PanelTheme.Input;box.ForeColor=PanelTheme.Ink;box.BorderStyle=BorderStyle.None;
   bar=new DarkBar(this);bar.Dock=DockStyle.Right;bar.Width=10;bar.Visible=false;
   inner.Controls.Add(box);inner.Controls.Add(bar);Controls.Add(inner);
   box.SizeChanged+=(s,e)=>SyncBar();box.TextChanged+=(s,e)=>SyncBar();box.HandleCreated+=(s,e)=>SyncBar();
   box.MouseWheel+=(s,e)=>{int lines=SystemInformation.MouseWheelScrollLines;int delta=-(e.Delta/120)*(lines<0?VisibleLines():lines);ScrollBy(delta);};
   box.KeyUp+=(s,e)=>SyncBar();box.MouseUp+=(s,e)=>SyncBar();
  }
  protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);using(var pen=new Pen(PanelTheme.Border))e.Graphics.DrawRectangle(pen,0,0,Math.Max(0,Width-1),Math.Max(0,Height-1));}
  internal int TotalLines(){return box.IsHandleCreated?Math.Max(1,(int)SendMessage(box.Handle,0x00BA,IntPtr.Zero,IntPtr.Zero)):1;}
  internal int VisibleLines(){int lh=Math.Max(1,TextRenderer.MeasureText("Ag",box.Font).Height);return Math.Max(1,box.ClientSize.Height/lh);}
  internal int FirstLine(){return box.IsHandleCreated?Math.Max(0,(int)SendMessage(box.Handle,0x00CE,IntPtr.Zero,IntPtr.Zero)):0;}
  internal void ScrollBy(int delta){if(!box.IsHandleCreated||delta==0)return;SendMessage(box.Handle,0x00B6,IntPtr.Zero,new IntPtr(delta));SyncBar();}
  internal void ScrollTo(int line){int max=Math.Max(0,TotalLines()-VisibleLines());int target=Math.Max(0,Math.Min(max,line));ScrollBy(target-FirstLine());}
  internal void SyncBar(){
   if(IsDisposed||Disposing||!box.IsHandleCreated)return;
   int total=TotalLines(),vis=VisibleLines();
   bool needed=total>vis;
   if(bar.Visible!=needed)bar.Visible=needed;
   if(needed)bar.UpdateMetrics(total,vis,FirstLine());
  }
  sealed class DarkBar : Control {
   readonly DarkNotesView owner;int total=1,visible=1,first,grabOffset;bool dragging,hover;
   public DarkBar(DarkNotesView host){owner=host;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);BackColor=PanelTheme.Input;TabStop=false;}
   public void UpdateMetrics(int t,int v,int f){total=Math.Max(1,t);visible=Math.Max(1,v);first=Math.Max(0,f);Invalidate();}
   Rectangle Thumb {get{int max=Math.Max(1,total-visible);int h=Math.Min(Height,Math.Max(24,(int)((long)Height*visible/total)));int top=(int)((long)Math.Max(0,Height-h)*Math.Min(max,first)/max);return new Rectangle(2,top,Math.Max(4,Width-4),h);}}
   protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(PanelTheme.Input);using(var brush=new SolidBrush(dragging?PanelTheme.Focus:hover?Color.FromArgb(130,130,130):Color.FromArgb(101,101,101)))e.Graphics.FillRectangle(brush,Thumb);}
   protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
   protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
   protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;var t=Thumb;if(t.Contains(e.Location)){dragging=true;grabOffset=e.Y-t.Top;Capture=true;Invalidate();}else owner.ScrollBy(e.Y<t.Top?-visible:visible);}
   protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(!dragging)return;int max=Math.Max(1,total-visible);int span=Math.Max(1,Height-Thumb.Height);int pos=(int)((long)Math.Max(0,Math.Min(span,e.Y-grabOffset))*max/span);owner.ScrollTo(pos);}
   protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);dragging=false;Capture=false;Invalidate();}
   protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture){dragging=false;Invalidate();}}
  }
 }
 internal sealed class UpdatePage : UserControl {
  readonly WebsiteRelease release;readonly string altiumSystem;readonly PanelButton download=new PanelButton(),saveAs=new PanelButton(),close=new PanelButton();readonly Label state=new Label();CancellationTokenSource operation;bool staged;
  public event Action CloseRequested;
  public UpdatePage(WebsiteRelease value,string distributionRoot=null){
   release=value;altiumSystem=UpdateClient.DetectAltiumSystem(distributionRoot);BackColor=PanelTheme.Surface;ForeColor=PanelTheme.Ink;
   var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(4,8,4,4),ColumnCount=1,RowCount=5};layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));foreach(var height in new[]{66,0,84,48,40})layout.RowStyles.Add(height==0?new RowStyle(SizeType.Percent,100):new RowStyle(SizeType.Absolute,height));Controls.Add(layout);
   layout.Controls.Add(new Label{Text=UiText.Pick("新版本 ","New version ")+release.Version+"\r\n"+UiText.Pick("发布日期 ","Released ")+release.Date,Dock=DockStyle.Fill},0,0);
   string notesText=string.IsNullOrWhiteSpace(release.Notes)?UiText.Pick("改进使用体验。","General improvements and bug fixes."):release.Notes;
   layout.Controls.Add(new DarkNotesView(notesText){Dock=DockStyle.Fill},0,1);
   string hintText=altiumSystem!=null
    ?UiText.Pick("安装包 ","Package ")+(release.Size/1048576.0).ToString("F2")+" MB\r\n"+UiText.Pick("点击「下载并自动更新」后将在后台下载并校验，关闭 AD 后自动完成替换。","Downloads and verifies in the background; automatically installs once you close AD.")
    :UiText.Pick("安装包 ","Package ")+(release.Size/1048576.0).ToString("F2")+" MB\r\n"+UiText.Pick("下载后会自动校验文件。请完整解压，保存工程并关闭 AD，再运行 Install.cmd。","SHA-256 is verified after download. Extract all files, close AD, then run Install.cmd.");
   layout.Controls.Add(new Label{Text=hintText,Dock=DockStyle.Fill},0,2);
   state.Dock=DockStyle.Fill;state.AutoEllipsis=true;state.ForeColor=PanelTheme.Muted;layout.Controls.Add(state,0,3);
   var buttons=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=altiumSystem!=null?3:2,RowCount=1};
   close.Text=UiText.Pick("返回","Back");close.Dock=DockStyle.Fill;close.Kind=PanelButtonKind.Command;
   if(altiumSystem!=null){
    buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,24));buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,28));buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,48));
    saveAs.Text=UiText.Pick("另存 ZIP","Save ZIP");saveAs.Dock=DockStyle.Fill;saveAs.Kind=PanelButtonKind.Command;saveAs.Click+=(s,e)=>DownloadManual();
    download.Text=UiText.Pick("下载并自动更新","Auto Update");download.Dock=DockStyle.Fill;download.Kind=PanelButtonKind.Primary;download.Click+=(s,e)=>DownloadAndAutoUpdate();
    buttons.Controls.Add(close,0,0);buttons.Controls.Add(saveAs,1,0);buttons.Controls.Add(download,2,0);
   }else{
    buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,35));buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,65));
    download.Text=UiText.Pick("下载安装包","Download");download.Dock=DockStyle.Fill;download.Kind=PanelButtonKind.Primary;download.Click+=(s,e)=>DownloadManual();
    buttons.Controls.Add(close,0,0);buttons.Controls.Add(download,1,0);
   }
   layout.Controls.Add(buttons,0,4);
   close.Click+=(s,e)=>{if(operation!=null){try{operation.Cancel();}catch{}}else if(CloseRequested!=null)CloseRequested();};
  }
  void Post(Action action){if(IsDisposed||Disposing||!IsHandleCreated)return;try{BeginInvoke(new Action(delegate{if(!IsDisposed&&!Disposing)action();}));}catch(InvalidOperationException){}}
  void DownloadAndAutoUpdate(){
   if(operation!=null||staged||altiumSystem==null)return;
   download.Enabled=false;saveAs.Enabled=false;close.Text=UiText.Pick("取消下载","Cancel");
   operation=new CancellationTokenSource();var pending=operation;
   string stageDir=Path.Combine(ReleaseInfo.ProfileRoot,"Updates",release.Version+"-"+Guid.NewGuid().ToString("N").Substring(0,8));
   string zipPath=Path.Combine(stageDir,release.FileName);
   string extractDir=Path.Combine(stageDir,"package");
   ThreadPool.QueueUserWorkItem(delegate{
    string message;bool ok=false;
    try{
     Directory.CreateDirectory(stageDir);
     UpdateClient.Download(release,zipPath,pending.Token,percent=>Post(()=>state.Text=UiText.Pick("正在下载并校验 ","Downloading & verifying ")+percent+"%…"));
     pending.Token.ThrowIfCancellationRequested();
     Post(()=>state.Text=UiText.Pick("正在解压安装包…","Extracting package…"));
     string pkgRoot=UpdateClient.ExtractPackage(zipPath,extractDir);
     pending.Token.ThrowIfCancellationRequested();
     UpdateClient.WriteAndLaunchAutoUpdater(stageDir,pkgRoot,altiumSystem,release.Version);
     ok=true;
     message=UiText.Pick("新版本已就绪：保存工程并关闭 AD 后将自动完成更新。","Update ready: save your work and close AD to install automatically.");
    }catch(OperationCanceledException){
     try{if(Directory.Exists(stageDir))Directory.Delete(stageDir,true);}catch{}
     message=UiText.Pick("已取消更新。","Update cancelled.");
    }catch(Exception error){
     UserLog.Write("Auto update",error);
     message=UiText.Pick("自动更新准备失败，请检查网络或改用「另存 ZIP」。","Auto-update failed. Check network or use Save ZIP.");
    }
    pending.Dispose();
    Post(delegate{
     operation=null;state.Text=message;state.ForeColor=ok?PanelTheme.Focus:PanelTheme.Muted;
     if(ok){staged=true;download.Text=UiText.Pick("等待关闭 AD…","Close AD to Finish");download.Enabled=false;saveAs.Enabled=true;close.Text=UiText.Pick("返回","Back");}
     else{download.Enabled=true;saveAs.Enabled=true;close.Text=UiText.Pick("返回","Back");}
    });
   });
  }
  void DownloadManual(){if(operation!=null)return;string path;using(var save=new SaveFileDialog{Title=UiText.Pick("保存安装包","Save Installer"),FileName=release.FileName,Filter=UiText.Pick("ZIP 安装包 (*.zip)|*.zip","ZIP Package (*.zip)|*.zip"),OverwritePrompt=true}){if(save.ShowDialog(this)!=DialogResult.OK)return;path=save.FileName;}
   download.Enabled=false;saveAs.Enabled=false;close.Text=UiText.Pick("取消下载","Cancel");operation=new CancellationTokenSource();var pending=operation;
   ThreadPool.QueueUserWorkItem(delegate{
    string message;
    try{UpdateClient.Download(release,path,pending.Token,percent=>Post(()=>state.Text=UiText.Pick("正在下载 ","Downloading ")+percent+"%…"));message=UiText.Pick("安装包已保存并通过校验。\r\n","Package saved and verified.\r\n")+path;}
    catch(OperationCanceledException){message=UiText.Pick("已取消下载。","Download cancelled.");}
    catch(Exception error){UserLog.Write("Update download",error);message=UiText.Pick("下载未完成，请检查网络后重试。","Download failed. Check your network and try again.");}
    pending.Dispose();Post(delegate{operation=null;state.Text=message;state.ForeColor=PanelTheme.Muted;download.Enabled=!staged;saveAs.Enabled=true;close.Text=UiText.Pick("返回","Back");});
   });
  }
  protected override void Dispose(bool disposing){if(disposing&&operation!=null){try{operation.Cancel();}catch(ObjectDisposedException){}}base.Dispose(disposing);}
 }
}
