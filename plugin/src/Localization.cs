using System;

namespace LibrarySearch {
 public static class UiText {
  static string language="zh";
  public static string Language {get{return language;}set{language=Normalize(value);}}
  public static bool IsEnglish {get{return language=="en";}}
  public static string Normalize(string value){return !string.IsNullOrWhiteSpace(value)&&value.Trim().StartsWith("en",StringComparison.OrdinalIgnoreCase)?"en":"zh";}
  public static string Pick(string zh,string en){return IsEnglish?en:zh;}
 }
}
