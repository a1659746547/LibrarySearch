using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using LibrarySearch.Serialization;
using System.Windows.Forms;

namespace LibrarySearch {
 public sealed class ModelCandidate {
  public string Code,Model,Manufacturer,Package,Description;
  public bool HasLibrary;
 }
 public sealed class ModelSearchPage {
  public ModelCandidate[] Items;
  public int Total,Page;
  public int PageSize=ModelSearchClient.PageSize;
 }
 internal sealed class ModelSearchPageCache {
  sealed class Entry {public ModelSearchPage Page;public DateTime Expires;public long Used;}
  readonly object gate=new object();
  readonly Dictionary<string,Entry> pages=new Dictionary<string,Entry>(StringComparer.OrdinalIgnoreCase);
  readonly Func<DateTime> utcNow;readonly TimeSpan lifetime;readonly int capacity;long sequence;
  internal ModelSearchPageCache():this(()=>DateTime.UtcNow,TimeSpan.FromMinutes(5),64){}
  internal ModelSearchPageCache(Func<DateTime> clock,TimeSpan ttl,int limit){
   if(clock==null||ttl<=TimeSpan.Zero||limit<1)throw new ArgumentException("Invalid search cache policy");
   utcNow=clock;lifetime=ttl;capacity=limit;
  }
  static string Key(string query,int page,int size){return size+"/"+page+"/"+query.Trim();}
  static ModelSearchPage Copy(ModelSearchPage page){return new ModelSearchPage{Page=page.Page,PageSize=page.PageSize,Total=page.Total,Items=page.Items.Select(item=>new ModelCandidate{Code=item.Code,Model=item.Model,Manufacturer=item.Manufacturer,Package=item.Package,Description=item.Description,HasLibrary=item.HasLibrary}).ToArray()};}
  internal ModelSearchPage Get(string query,int page,int size){
   lock(gate){Entry entry;string key=Key(query,page,size);if(!pages.TryGetValue(key,out entry))return null;
    if(entry.Expires<=utcNow()){pages.Remove(key);return null;}entry.Used=++sequence;return Copy(entry.Page);
   }
  }
  internal void Store(string query,int page,int size,ModelSearchPage result){
   if(result==null||result.Items==null)throw new IOException("型号搜索结果不完整。");
   var copy=Copy(result);
   lock(gate){var now=utcNow();foreach(var key in pages.Where(pair=>pair.Value.Expires<=now).Select(pair=>pair.Key).ToArray())pages.Remove(key);
    string wanted=Key(query,page,size);
    if(!pages.ContainsKey(wanted)&&pages.Count>=capacity)pages.Remove(pages.OrderBy(pair=>pair.Value.Used).First().Key);
    pages[wanted]=new Entry{Page=copy,Expires=now+lifetime,Used=++sequence};
   }
  }
 }
 public static class ModelSearchClient {
  public const int PageSize=10;
  public static bool IsCode(string value){return Regex.IsMatch((value??"").Trim(),@"\AC[0-9]{1,12}\z",RegexOptions.IgnoreCase);}
  public static string ValidateQuery(string value){
   string query=(value??"").Trim();
   if(query.Length<2||query.Length>100||query.Any(char.IsControl))throw new ArgumentException("请输入 2–100 个字符的搜索关键词。");
   return query;
  }
  static string Text(Dictionary<string,object> row,params string[] keys){
   if(row==null)return "";
   foreach(string key in keys){object value;if(row.TryGetValue(key,out value)&&value!=null){string text=Convert.ToString(value).Trim();if(text.Length>0)return Regex.Replace(WebUtility.HtmlDecode(Regex.Replace(text,"<[^>]*>","")),@"[\r\n\t]+"," ");}}
   return "";
  }
  static string FirstNonEmpty(params string[] values){foreach(string value in values){if(!string.IsNullOrEmpty(value))return value;}return "";}
  static Dictionary<string,object> Dict(Dictionary<string,object> row,string key){object value;return row!=null&&row.TryGetValue(key,out value)?value as Dictionary<string,object>:null;}
  static bool IsTruthy(Dictionary<string,object> row,string key){object value;if(row==null||!row.TryGetValue(key,out value)||value==null)return false;if(value is bool)return (bool)value;string text=Convert.ToString(value).Trim();return text.Length>0&&!text.Equals("false",StringComparison.OrdinalIgnoreCase)&&text!="0";}
  public static ModelSearchPage Parse(string json,int page){return Parse(json,page,PageSize);}
  public static ModelSearchPage Parse(string json,int page,int pageSize){
   var root=new JavaScriptSerializer{MaxJsonLength=8*1024*1024,RecursionLimit=128}.DeserializeObject(json) as Dictionary<string,object>;
   object raw;int status;
   if(root==null||!root.TryGetValue("code",out raw)||!int.TryParse(Convert.ToString(raw),out status)||status!=200)throw new IOException("暂时无法搜索，请稍后重试，或直接输入立创料号。");
   if(!root.TryGetValue("result",out raw))throw new IOException("型号搜索结果格式已变化。");
   var result=raw as Dictionary<string,object>;
   if(result==null||!result.TryGetValue("productList",out raw)||!(raw is object[]))throw new IOException("型号搜索结果格式已变化。");
   var items=new List<ModelCandidate>();var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach(var item in (object[])raw){
    var row=item as Dictionary<string,object>;if(row==null)continue;
    string code=Text(row,"code","number").ToUpperInvariant();if(!IsCode(code)||!seen.Add(code))continue;
    string available=Text(row,"hasDevice");
    items.Add(new ModelCandidate{Code=code,Model=Text(row,"model","mpn"),Manufacturer=Text(row,"brandName","manufacturer"),Package=Text(row,"standard","package"),Description=Text(row,"name","desc"),HasLibrary=available.Length>0&&!available.Equals("false",StringComparison.OrdinalIgnoreCase)&&available!="0"});
   }
   int total;if(!result.TryGetValue("total",out raw)||!int.TryParse(Convert.ToString(raw),out total)||total<0)throw new IOException("型号搜索结果缺少总数，请稍后重试。");
   return new ModelSearchPage{Items=items.Take(pageSize).ToArray(),Total=total,Page=page,PageSize=pageSize};
  }
  public static ModelSearchPage ParseDevices(string json,int page){return ParseDevices(json,page,PageSize);}
  public static ModelSearchPage ParseDevices(string json,int page,int pageSize){
   var root=new JavaScriptSerializer{MaxJsonLength=8*1024*1024,RecursionLimit=128}.DeserializeObject(json) as Dictionary<string,object>;
   if(root==null||!IsTruthy(root,"success"))return new ModelSearchPage{Items=new ModelCandidate[0],Total=0,Page=page,PageSize=pageSize};
   var result=Dict(root,"result");var lists=Dict(result,"lists");object rawList;
   if(lists==null||!lists.TryGetValue("lcsc",out rawList)||!(rawList is object[]))return new ModelSearchPage{Items=new ModelCandidate[0],Total=0,Page=page,PageSize=pageSize};
   var items=new List<ModelCandidate>();var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach(var entry in (object[])rawList){
    var row=entry as Dictionary<string,object>;if(row==null)continue;
    var attrs=Dict(row,"attributes");
    string code=FirstNonEmpty(Text(row,"product_code"),Text(attrs,"Supplier Part")).ToUpperInvariant();
    if(!IsCode(code)||!seen.Add(code))continue;
    var footprint=Dict(row,"footprint");
    bool hasLib=Dict(row,"symbol")!=null||footprint!=null||Text(attrs,"Symbol","Footprint").Length>0;
    items.Add(new ModelCandidate{
     Code=code,
     Model=FirstNonEmpty(Text(attrs,"Manufacturer Part"),Text(row,"display_title","title")),
     Manufacturer=Text(attrs,"Manufacturer"),
     Package=FirstNonEmpty(Text(footprint,"display_title","title"),Text(attrs,"Supplier Footprint")),
     Description=FirstNonEmpty(Text(row,"description"),Text(attrs,"LCSC Part Name")),
     HasLibrary=hasLib
    });
   }
   int total=items.Count;var facets=Dict(result,"facets");object rawTotal;int parsedTotal;
   if(facets!=null&&facets.TryGetValue("lcsc",out rawTotal)&&int.TryParse(Convert.ToString(rawTotal),out parsedTotal)&&parsedTotal>=0)total=Math.Max(parsedTotal,items.Count);
   return new ModelSearchPage{Items=items.Take(pageSize).ToArray(),Total=total,Page=page,PageSize=pageSize};
  }
  public static ModelSearchPage ParseDirectComponent(string json,string requestedCode,int page){return ParseDirectComponent(json,requestedCode,page,PageSize);}
  public static ModelSearchPage ParseDirectComponent(string json,string requestedCode,int page,int pageSize){
   var root=new JavaScriptSerializer{MaxJsonLength=8*1024*1024,RecursionLimit=128}.DeserializeObject(json) as Dictionary<string,object>;
   if(root==null||!IsTruthy(root,"success"))return new ModelSearchPage{Items=new ModelCandidate[0],Total=0,Page=page,PageSize=pageSize};
   var result=Dict(root,"result");if(result==null)return new ModelSearchPage{Items=new ModelCandidate[0],Total=0,Page=page,PageSize=pageSize};
   var szlcsc=Dict(result,"szlcsc");
   var dataStr=Dict(result,"dataStr");var head=Dict(dataStr,"head");var cpara=Dict(head,"c_para");
   var pkgDetail=Dict(result,"packageDetail");
   string code=FirstNonEmpty(Text(szlcsc,"number"),Text(cpara,"Supplier Part"),(requestedCode??"").Trim()).ToUpperInvariant();
   if(!IsCode(code))return new ModelSearchPage{Items=new ModelCandidate[0],Total=0,Page=page,PageSize=pageSize};
   bool hasLib=Text(result,"uuid").Length>0||dataStr!=null;
   var item=new ModelCandidate{
    Code=code,
    Model=FirstNonEmpty(Text(cpara,"Manufacturer Part"),Text(result,"title"),Text(cpara,"name")),
    Manufacturer=Text(cpara,"Manufacturer"),
    Package=FirstNonEmpty(Text(pkgDetail,"title"),Text(cpara,"package")),
    Description=Text(result,"description"),
    HasLibrary=hasLib
   };
   return new ModelSearchPage{Items=new[]{item},Total=1,Page=page,PageSize=pageSize};
  }
  static string ReadResponseBody(HttpWebRequest request,CancellationToken cancellation){
   using(cancellation.Register(request.Abort))using(var response=(HttpWebResponse)request.GetResponse())using(var stream=response.GetResponseStream())using(var reader=new StreamReader(stream,Encoding.UTF8)){
    var buffer=new char[8192];var body=new StringBuilder();int count;
    while((count=reader.Read(buffer,0,buffer.Length))>0){cancellation.ThrowIfCancellationRequested();if(body.Length+count>8*1024*1024)throw new IOException("型号搜索响应过大，请缩小关键词范围。");body.Append(buffer,0,count);}
    cancellation.ThrowIfCancellationRequested();return body.ToString();
   }
  }
  static ModelSearchPage SearchDevices(string keyword,int page,CancellationToken cancellation,int pageSize){
   var request=(HttpWebRequest)WebRequest.Create("https://pro.lceda.cn/api/v2/devices/search");
   request.Method="POST";request.ContentType="application/x-www-form-urlencoded";
   request.UserAgent="Mozilla/5.0 LibrarySearch/"+ReleaseInfo.Version;request.Accept="application/json";request.Timeout=15000;request.ReadWriteTimeout=15000;request.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
   byte[] payload=Encoding.UTF8.GetBytes("wd="+Uri.EscapeDataString(keyword)+"&page="+page+"&pageSize="+pageSize+"&path=all&uid=0819f05c4eef4c71ace90d822a990e87");
   request.ContentLength=payload.Length;
   using(cancellation.Register(request.Abort))using(var reqStream=request.GetRequestStream()){reqStream.Write(payload,0,payload.Length);}
   return ParseDevices(ReadResponseBody(request,cancellation),page,pageSize);
  }
  static ModelSearchPage SearchDirectComponent(string code,CancellationToken cancellation,int pageSize){
   string normalized=code.Trim().ToUpperInvariant();
   var request=(HttpWebRequest)WebRequest.Create("https://lceda.cn/api/products/"+Uri.EscapeDataString(normalized)+"/components?version=6.4.19.5");
   request.Method="GET";request.UserAgent="Mozilla/5.0 LibrarySearch/"+ReleaseInfo.Version;request.Accept="application/json";request.Timeout=15000;request.ReadWriteTimeout=15000;request.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
   return ParseDirectComponent(ReadResponseBody(request,cancellation),normalized,1,pageSize);
  }
  public static ModelSearchPage Search(string keyword,int page,CancellationToken cancellation){return Search(keyword,page,cancellation,PageSize);}
  public static ModelSearchPage Search(string keyword,int page,CancellationToken cancellation,int pageSize){
   if(pageSize<10||pageSize>50)throw new ArgumentOutOfRangeException("pageSize");
   keyword=ValidateQuery(keyword);if(page<1||page>1000)throw new ArgumentOutOfRangeException("page");cancellation.ThrowIfCancellationRequested();
   // Older .NET host applications may retain a TLS 1.0 default. Preserve their flags and enable TLS 1.2.
   ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
   var request=(HttpWebRequest)WebRequest.Create("https://pro.lceda.cn/api/eda/product/search?keyword="+Uri.EscapeDataString(keyword)+"&type=3&currPage="+page+"&pageSize="+pageSize);
   request.Method="GET";request.UserAgent="Mozilla/5.0 LibrarySearch/"+ReleaseInfo.Version;request.Accept="application/json";request.Timeout=25000;request.ReadWriteTimeout=25000;request.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
   ModelSearchPage primary;
   try{
    primary=Parse(ReadResponseBody(request,cancellation),page,pageSize);
   }catch(WebException error){cancellation.ThrowIfCancellationRequested();throw new IOException("搜索连接超时，请检查网络后重试。",error);}
   if(primary.Total>0&&primary.Items.Length>0)return primary;
   try{
    var fallback=SearchDevices(keyword,page,cancellation,pageSize);
    if(fallback.Items.Length>0)return fallback;
   }catch(OperationCanceledException){throw;}catch{}
   if(page==1&&IsCode(keyword)){
    try{
     var direct=SearchDirectComponent(keyword,cancellation,pageSize);
     if(direct.Items.Length>0)return direct;
    }catch(OperationCanceledException){throw;}catch{}
   }
   return primary;
  }
 }
}
