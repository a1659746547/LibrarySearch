using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace LibrarySearch {
 internal sealed class SettingsPage : UserControl {
  readonly DarkScrollPanel content=new DarkScrollPanel();
  readonly PanelButton[] navigation=new PanelButton[4];
  readonly PanelButton close=new PanelButton();
  readonly CheckBox automatic=new CheckBox(),beta=new CheckBox(),download3d=new CheckBox();
  readonly Dictionary<string,Action> actions;
  readonly string root,local,appearance;
  int currentSection;
  public Action SelectedAction {get;private set;}
  public string SelectedLanguage {get;private set;}
  public event Action CloseRequested;
  public event Action<Action> ActionRequested;
  public event Action<string> LanguageChanged;
  public bool Automatic {get{return automatic.Checked;}}
  public bool IncludeBeta {get{return beta.Checked;}}
  public bool Download3dByDefault {get{return download3d.Checked;}}
  public SettingsPage(string libraryRoot,string localRoots,string appearanceLabel,bool autoUpdate,bool includeBeta,Dictionary<string,Action> commands,bool default3d=true,string language=null){
   root=libraryRoot;local=localRoots;appearance=appearanceLabel;actions=commands;
   SelectedLanguage=string.IsNullOrWhiteSpace(language)?UiText.Language:UiText.Normalize(language);
   AutoScaleMode=AutoScaleMode.None;BackColor=PanelTheme.Surface;ForeColor=PanelTheme.Ink;
   var shell=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(2)};shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));shell.RowStyles.Add(new RowStyle(SizeType.Absolute,44));shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));shell.RowStyles.Add(new RowStyle(SizeType.Absolute,44));Controls.Add(shell);
   var nav=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=4,RowCount=1};for(int i=0;i<4;i++)nav.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,25));shell.Controls.Add(nav,0,0);
   for(int i=0;i<4;i++){int index=i;var button=new PanelButton{Dock=DockStyle.Fill,Kind=PanelButtonKind.Filter,Margin=new Padding(0,0,4,6)};button.Click+=(s,e)=>ShowSection(index);navigation[i]=button;nav.Controls.Add(button,i,0);}
   content.Dock=DockStyle.Fill;content.Padding=new Padding(4,0,2,0);shell.Controls.Add(content,0,1);
   var footer=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2};footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,80));shell.Controls.Add(footer,0,2);
   footer.Controls.Add(new Label{Text="LibrarySearch "+ReleaseInfo.Version,Dock=DockStyle.Fill,ForeColor=PanelTheme.Muted,TextAlign=ContentAlignment.MiddleLeft},0,0);close.Dock=DockStyle.Fill;close.Kind=PanelButtonKind.Primary;close.Click+=(s,e)=>{if(CloseRequested!=null)CloseRequested();};footer.Controls.Add(close,1,0);
   automatic.Checked=autoUpdate;beta.Checked=includeBeta;download3d.Checked=default3d;foreach(var box in new[]{automatic,beta,download3d}){box.AutoSize=true;box.Margin=new Padding(0,8,0,8);box.ForeColor=PanelTheme.Ink;}
   ApplyChromeText();
   ShowSection(0);
  }
  void ApplyChromeText(){
   string[] names={UiText.Pick("库目录","Libraries"),UiText.Pick("外观","Display"),UiText.Pick("更新","Updates"),UiText.Pick("帮助","Help")};
   for(int i=0;i<navigation.Length;i++)navigation[i].Text=names[i];
   close.Text=UiText.Pick("完成","Done");
   automatic.Text=UiText.Pick("每天自动检查更新","Check for updates daily");
   beta.Text=UiText.Pick("接收预览版更新","Include preview releases");
   download3d.Text=UiText.Pick("获取元件时同时获取 3D 模型","Fetch 3D models by default");
  }
  void SwitchLanguage(string lang){
   string normalized=UiText.Normalize(lang);
   if(SelectedLanguage==normalized&&UiText.Language==normalized)return;
   SelectedLanguage=normalized;UiText.Language=normalized;
   ApplyChromeText();ShowSection(currentSection);
   if(LanguageChanged!=null)LanguageChanged(normalized);
  }
  void LabelRow(TableLayoutPanel table,string text,bool heading=false){table.RowStyles.Add(new RowStyle(SizeType.AutoSize));var label=new Label{Text=text,AutoSize=true,Dock=DockStyle.Top,MaximumSize=new Size(Math.Max(80,content.ViewportWidth-16),0),ForeColor=heading?PanelTheme.Ink:PanelTheme.Muted,Margin=new Padding(0,heading?10:2,0,heading?8:12)};table.SizeChanged+=(s,e)=>{if(!label.IsDisposed)label.MaximumSize=new Size(Math.Max(80,table.ClientSize.Width-10),0);};table.Controls.Add(label,0,table.RowCount++);}
  void Command(TableLayoutPanel table,string title,string key){var button=new PanelButton{Text=title,Dock=DockStyle.Top,Height=34,Kind=PanelButtonKind.Command,Margin=new Padding(0,0,0,8)};button.Click+=(s,e)=>{Action action;if(actions.TryGetValue(key,out action)){SelectedAction=action;if(ActionRequested!=null)ActionRequested(action);}};table.Controls.Add(button,0,table.RowCount++);}
  public void ShowSection(int index){
   currentSection=index;
   // Keep the update controls alive when their category is not displayed.
   foreach(var box in new[]{automatic,beta,download3d})if(box.Parent!=null)box.Parent.Controls.Remove(box);
   for(int i=0;i<navigation.Length;i++)navigation[i].Active=i==index;
   var table=new TableLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=1,RowCount=0,Padding=new Padding(0,0,6,12)};table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
   if(index==0){
    LabelRow(table,UiText.Pick("在线获取","Online Fetch"),true);table.Controls.Add(download3d,0,table.RowCount++);LabelRow(table,UiText.Pick("取消勾选后先获取符号和封装，也可在元件详情中单独补齐 3D。","Uncheck to fetch symbols and footprints first; 3D models can still be added per part."));
    LabelRow(table,UiText.Pick("元件保存位置","Library Folder"),true);LabelRow(table,root);LabelRow(table,UiText.Pick("下载的符号、封装和模型保存在这里；放置时配套库会复制到工程 Libraries\\LibrarySearch。更改目录不会搬移已有文件。","Downloaded symbols, footprints, and 3D models are stored here and copied to Libraries\\LibrarySearch on placement. Changing folders does not move existing files."));
    Command(table,UiText.Pick("更改保存目录…","Change Folder…"),"changeRoot");Command(table,UiText.Pick("打开保存目录","Open Folder"),"openRoot");Command(table,UiText.Pick("刷新已下载元件","Reload Downloaded Parts"),"reload");Command(table,UiText.Pick("修复已下载总库…","Repair Unified Library…"),"repairUnified");
    LabelRow(table,UiText.Pick("本地元件库","Local Libraries"),true);LabelRow(table,string.IsNullOrWhiteSpace(local)?UiText.Pick("尚未选择本地库目录","No local library folder selected"):local);
    Command(table,UiText.Pick("选择本地库目录…","Select Local Folder…"),"chooseLocal");Command(table,UiText.Pick("重新扫描本地库","Rescan Local Libraries"),"scanLocal");
   }
   else if(index==1){
    LabelRow(table,UiText.Pick("界面语言","Interface Language"),true);
    var langRow=new TableLayoutPanel{Dock=DockStyle.Top,Height=36,ColumnCount=3,RowCount=1,Margin=new Padding(0,0,0,6)};langRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,34));langRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,33));langRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,33));
    var autoBtn=new PanelButton{Text=UiText.Pick("跟随 AD","Follow AD"),Dock=DockStyle.Fill,Kind=PanelButtonKind.Command,Active=SelectedLanguage=="auto",Margin=new Padding(0,0,3,0)};autoBtn.Click+=(s,e)=>SwitchLanguage("auto");
    var zhBtn=new PanelButton{Text="简体中文",Dock=DockStyle.Fill,Kind=PanelButtonKind.Command,Active=SelectedLanguage=="zh",Margin=new Padding(2,0,2,0)};zhBtn.Click+=(s,e)=>SwitchLanguage("zh");
    var enBtn=new PanelButton{Text="English",Dock=DockStyle.Fill,Kind=PanelButtonKind.Command,Active=SelectedLanguage=="en",Margin=new Padding(3,0,0,0)};enBtn.Click+=(s,e)=>SwitchLanguage("en");
    langRow.Controls.Add(autoBtn,0,0);langRow.Controls.Add(zhBtn,1,0);langRow.Controls.Add(enBtn,2,0);table.RowStyles.Add(new RowStyle(SizeType.AutoSize));table.Controls.Add(langRow,0,table.RowCount++);
    LabelRow(table,UiText.Pick("「跟随 AD」会自动同步 Altium Designer 的「本地化 → 使用本地资源」设置；切换后立即生效并自动保存。","Follow AD syncs automatically with Altium Designer's Use Localized Resources setting. Takes effect immediately."));
    LabelRow(table,UiText.Pick("符号外观","Symbol Appearance"),true);LabelRow(table,UiText.Pick("当前方案：","Current preset: ")+appearance+"\r\n"+UiText.Pick("外观用于后续在线获取，已放置的工程元件不会自动改变。","Applies to newly fetched parts; already placed components are unchanged."));Command(table,UiText.Pick("调整符号外观…","Customize Symbol Appearance…"),"appearance");
   }
   else if(index==2){
    LabelRow(table,UiText.Pick("版本更新","Updates"),true);LabelRow(table,UiText.Pick("当前版本：","Current version: ")+ReleaseInfo.Version+"\r\n"+UiText.Pick("安装更新前请保存工程并关闭 AD。","Save your projects and close AD before installing updates."));table.Controls.Add(automatic,0,table.RowCount++);table.Controls.Add(beta,0,table.RowCount++);LabelRow(table,UiText.Pick("更新偏好会在离开设置时保存。","Update preferences are saved when leaving Settings."));
    Command(table,UiText.Pick("立即检查更新","Check for Updates"),"checkUpdate");Command(table,UiText.Pick("打开官网下载页","Open Download Page"),"website");
   }
   else{
    LabelRow(table,UiText.Pick("使用帮助","Help"),true);Command(table,UiText.Pick("使用指南","Online Guide"),"onlineHelp");Command(table,UiText.Pick("离线使用指南","Offline Guide"),"help");Command(table,UiText.Pick("元件使用须知","Usage Notice"),"notice");
    LabelRow(table,UiText.Pick("问题反馈","Feedback"),true);LabelRow(table,UiText.Pick("遇到问题时可导出诊断信息并提交反馈。文件不会自动发送。","Export diagnostics to attach with a bug report. Files are never sent automatically."));Command(table,UiText.Pick("导出诊断信息…","Export Diagnostics…"),"feedback");Command(table,UiText.Pick("打开反馈页面","Open Feedback Page"),"feedbackPage");Command(table,UiText.Pick("关于 LibrarySearch","About LibrarySearch"),"about");
   }
   content.SetContent(table);
  }
  protected override void Dispose(bool disposing){if(disposing){automatic.Dispose();beta.Dispose();download3d.Dispose();}base.Dispose(disposing);}
 }
}
