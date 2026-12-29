using System;
using System.Globalization;
using System.IO;
using Microsoft.Win32;

namespace LibrarySearch {
 public static class UiText {
  static string preference="auto";
  static string resolved="zh";
  static string altiumSystemPath;
  public static string Language {
   get{return preference;}
   set{preference=Normalize(value);resolved=Resolve(preference,altiumSystemPath);}
  }
  public static string ResolvedLanguage {get{return resolved;}}
  public static bool IsEnglish {get{return resolved=="en";}}
  public static void Configure(string preferenceValue,string distributionRoot){
   altiumSystemPath=UpdateClient.DetectAltiumSystem(distributionRoot);
   preference=Normalize(preferenceValue);
   resolved=Resolve(preference,altiumSystemPath);
  }
  public static string Normalize(string value){
   if(string.IsNullOrWhiteSpace(value))return "auto";
   string trimmed=value.Trim();
   if(trimmed.Equals("auto",StringComparison.OrdinalIgnoreCase))return "auto";
   if(trimmed.StartsWith("en",StringComparison.OrdinalIgnoreCase))return "en";
   if(trimmed.StartsWith("zh",StringComparison.OrdinalIgnoreCase))return "zh";
   return "auto";
  }
  public static string Resolve(string pref,string altiumSystem){
   string norm=Normalize(pref);
   if(norm=="en"||norm=="zh")return norm;
   return DetectAltiumLanguage(altiumSystem);
  }
  public static string DetectAltiumLanguage(string altiumSystem){
   bool? useLocalized=ReadAltiumUseLocalized(altiumSystem);
   if(useLocalized.HasValue){
    if(!useLocalized.Value)return "en";
    return IsChineseUiCulture()?"zh":"en";
   }
   return IsChineseUiCulture()?"zh":"en";
  }
  static bool IsChineseUiCulture(){
   try{
    return CultureInfo.CurrentUICulture.Name.StartsWith("zh",StringComparison.OrdinalIgnoreCase)
     ||CultureInfo.InstalledUICulture.Name.StartsWith("zh",StringComparison.OrdinalIgnoreCase)
     ||CultureInfo.CurrentCulture.Name.StartsWith("zh",StringComparison.OrdinalIgnoreCase);
   }catch{return true;}
  }
  static bool? ReadAltiumUseLocalized(string altiumSystem){
   try{
    string adRoot=string.IsNullOrWhiteSpace(altiumSystem)?null:Path.GetFullPath(Path.GetDirectoryName(altiumSystem.TrimEnd('\\','/'))).TrimEnd('\\','/');
    string matchedApp=FindAltiumApplicationKey(adRoot);
    if(!string.IsNullOrEmpty(matchedApp)){
     var flag=ReadClientPreferencesLocalized(@"Software\"+matchedApp);
     if(flag.HasValue)return flag;
    }
    using(var altium=Registry.CurrentUser.OpenSubKey(@"Software\Altium")){
     if(altium!=null){
      foreach(string name in altium.GetSubKeyNames()){
       if(name.IndexOf("Altium Designer",StringComparison.OrdinalIgnoreCase)<0)continue;
       var flag=ReadClientPreferencesLocalized(@"Software\Altium\"+name);
       if(flag.HasValue)return flag;
      }
     }
    }
   }catch{}
   return null;
  }
  static string FindAltiumApplicationKey(string adRoot){
   if(string.IsNullOrEmpty(adRoot))return null;
   foreach(string buildsPath in new[]{@"SOFTWARE\Altium\Builds",@"SOFTWARE\WOW6432Node\Altium\Builds"}){
    try{
     using(var builds=Registry.LocalMachine.OpenSubKey(buildsPath)){
      if(builds==null)continue;
      foreach(string name in builds.GetSubKeyNames()){
       using(var entry=builds.OpenSubKey(name)){
        if(entry==null)continue;
        string path=Convert.ToString(entry.GetValue("ProgramsInstallPath")??"").Trim();
        if(path.Length==0)continue;
        try{path=Path.GetFullPath(path).TrimEnd('\\','/');}catch{continue;}
        if(string.Equals(path,adRoot,StringComparison.OrdinalIgnoreCase)){
         string app=Convert.ToString(entry.GetValue("Application")??"").Trim();
         return app.Length>0?app:(@"Altium\"+name);
        }
       }
      }
     }
    }catch{}
   }
   return null;
  }
  static bool? ReadClientPreferencesLocalized(string appRegPath){
   try{
    using(var prefs=Registry.CurrentUser.OpenSubKey(appRegPath+@"\DesignExplorer\Preferences\Client\Client Preferences")){
     if(prefs==null)return null;
     object resVal=prefs.GetValue("Use Localized Resources");
     if(resVal==null)return null;
     bool useRes=IsRegistryTrue(resVal);
     if(!useRes)return false;
     object dlgVal=prefs.GetValue("Use Localized Dialogs");
     if(dlgVal!=null&&!IsRegistryTrue(dlgVal))return false;
     return true;
    }
   }catch{return null;}
  }
  static bool IsRegistryTrue(object value){
   if(value is int)return ((int)value)!=0;
   if(value is long)return ((long)value)!=0;
   string s=Convert.ToString(value??"").Trim();
   return s=="1"||s.Equals("true",StringComparison.OrdinalIgnoreCase);
  }
  public static string Pick(string zh,string en){return IsEnglish?en:zh;}
 }
}
