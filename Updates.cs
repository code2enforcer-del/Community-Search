using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Net.Http;

sealed class UpdateConfig { public string ManifestUrl {get;set;}=""; public string PublicKey {get;set;}=""; }
sealed class ReleaseManifest { public int Version {get;set;} public string Url {get;set;}=""; public string Sha256 {get;set;}=""; public string BrowserVersion {get;set;}=""; public string BrowserUrl {get;set;}=""; }
static class Updates {
 static readonly HttpClient Http=new(){Timeout=TimeSpan.FromSeconds(45)};
 static readonly JsonSerializerOptions Json=new(){PropertyNameCaseInsensitive=true};
 public static string Sites(string root){var p=Path.Combine(root,"ManagedWebsites");return Directory.Exists(p)?p:Path.Combine(AppContext.BaseDirectory,"Websites");}
 public static async Task<string> Check(string root){
  var cfg=JsonSerializer.Deserialize<UpdateConfig>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"updates-config.json")),Json)??new();
  if(string.IsNullOrWhiteSpace(cfg.ManifestUrl)||string.IsNullOrWhiteSpace(cfg.PublicKey))return "Updates are not configured by the publisher.";
  if(!Uri.TryCreate(cfg.ManifestUrl,UriKind.Absolute,out var uri)||uri.Scheme!="https")throw new Exception("HTTPS required");
  var bytes=await Http.GetByteArrayAsync(uri);var sig=Convert.FromBase64String(await Http.GetStringAsync(cfg.ManifestUrl+".sig"));
  using var rsa=RSA.Create();rsa.ImportFromPem(cfg.PublicKey);if(!rsa.VerifyData(bytes,sig,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1))throw new Exception("Invalid update signature");
  var m=JsonSerializer.Deserialize<ReleaseManifest>(bytes,Json)??throw new Exception("Invalid manifest");
  var marker=Path.Combine(root,"website-version.txt");int old=File.Exists(marker)&&int.TryParse(File.ReadAllText(marker),out var n)?n:0;
  string result="Applications are up to date.";
  if(m.Version>old){
   if(!Uri.TryCreate(m.Url,UriKind.Absolute,out var download)||download.Scheme!="https")throw new Exception("HTTPS required");
   var data=await Http.GetByteArrayAsync(download);if(data.Length>100_000_000||!Convert.ToHexString(SHA256.HashData(data)).Equals(m.Sha256,StringComparison.OrdinalIgnoreCase))throw new Exception("Invalid update package");
   var stage=Path.Combine(root,"Sites-stage-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(stage);
   var target=Path.Combine(root,"ManagedWebsites");var backup=target+".backup";
   try{using var zip=new ZipArchive(new MemoryStream(data));long total=0;foreach(var e in zip.Entries){total+=e.Length;if(total>200_000_000)throw new Exception("Package too large");}zip.ExtractToDirectory(stage);if(!Directory.EnumerateDirectories(stage).Any(d=>File.Exists(Path.Combine(d,"index.html"))))throw new Exception("No websites in package");
    if(Directory.Exists(backup))Directory.Delete(backup,true);if(Directory.Exists(target))Directory.Move(target,backup);
    try{Directory.Move(stage,target);File.WriteAllText(marker,m.Version.ToString());}catch{if(Directory.Exists(target))Directory.Delete(target,true);if(Directory.Exists(backup))Directory.Move(backup,target);throw;}
    result="Applications updated. Restart Community Search to load them.";
   }finally{if(Directory.Exists(stage))Directory.Delete(stage,true);}
  }
  if(Version.TryParse(m.BrowserVersion,out var v)&&v>new Version(7,0)&&Uri.TryCreate(m.BrowserUrl,UriKind.Absolute,out var link)&&link.Scheme=="https")result+=" Browser update available: "+link.AbsoluteUri;
  return result;
 }
}
