using System.IO;

namespace DITextureWorks;

public sealed class ScanOptions
{
 public List<string> Categories {get;set;}=new(){"Characters","Vehicles","Toys"};
}
public static class AssetScopes
{
 public static readonly string[] Categories={"Characters","Vehicles","Toys","Props","Weapons","Environments","Avatars","Exploders","Materials","Mission Assets","Realms","Choreographies","UI","Flash","Particles","Skydomes","Texture Materials"};
 static readonly (string Path,string Category)[] Roots={
  ("characters","Characters"),("vehicles","Vehicles"),
  ("rumpusobjects","Toys"),("objects_gameplay","Toys"),("env_assets/toybox","Toys"),
  ("objects","Props"),("basicshapes","Props"),("weapons","Weapons"),("env_assets","Environments"),("worlds","Environments"),
  ("avatars","Avatars"),("exploders","Exploders"),("materials","Materials"),("mission_data","Mission Assets"),
  ("realms","Realms"),("choreographies","Choreographies"),("ui","UI"),("flash","Flash"),
  ("particles","Particles"),("skydomes","Skydomes"),("textures","Texture Materials")
 };
 public static string NormalizeRoot(string path)
 {
  string root=Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar);
  if(!Directory.Exists(root))throw new DirectoryNotFoundException(root);
  if(Directory.Exists(Path.Combine(root,"assets")))return Path.Combine(root,"assets");
  foreach(var scope in Roots.OrderByDescending(s=>s.Path.Length))
  {
   string suffix=scope.Path.Replace('/',Path.DirectorySeparatorChar);
   if(root.EndsWith(Path.DirectorySeparatorChar+suffix,StringComparison.OrdinalIgnoreCase))return root[..^(suffix.Length+1)];
  }
  if(!Roots.Any(s=>Directory.Exists(Path.Combine(root,s.Path))))throw new DirectoryNotFoundException("Choose an assets folder, game folder, or supported asset-type folder.");
  return root;
 }
 public static string CategoryForPath(string path)
 {
  path=path.Replace('\\','/').TrimStart('/');
  return Roots.OrderByDescending(s=>s.Path.Length).FirstOrDefault(s=>path.Equals(s.Path,StringComparison.OrdinalIgnoreCase)||path.StartsWith(s.Path+"/",StringComparison.OrdinalIgnoreCase)).Category??"Other";
 }
 public static IEnumerable<string> Files(string root,ScanOptions options,CancellationToken ct)
 {
  var enabled=options.Categories.ToHashSet(StringComparer.OrdinalIgnoreCase);
  if(enabled.Count==0||enabled.Any(c=>!Categories.Contains(c,StringComparer.OrdinalIgnoreCase)))throw new InvalidDataException("Select at least one supported asset type.");
  var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var scope in Roots.Where(s=>enabled.Contains(s.Category)||(s.Category=="Toys"&&enabled.Contains("Environments"))))
  {
   string directory=Path.Combine(root,scope.Path);
   if(!Directory.Exists(directory))continue;
   foreach(string file in Directory.EnumerateFiles(directory,"*",SearchOption.AllDirectories))
   {
    ct.ThrowIfCancellationRequested();
    string type=CategoryForPath(Path.GetRelativePath(root,file));
    if((enabled.Contains(type)||(type=="Toys"&&enabled.Contains("Environments")))&&seen.Add(file))yield return file;
   }
  }
 }
 public static (string Category,string Name,string Key,string Scope) Describe(string file,string member)
 {
  file=file.Replace('\\','/');member=member.Replace('\\','/');
  string category=CategoryForPath(file);
  if(category=="Characters")
  {
   var parts=file.Split('/');string name=parts.Length>2?parts[1]:Path.GetFileNameWithoutExtension(file);
   return(category,name,category+"|"+name,"characters/"+name+"/");
  }
  // Non-character bundles can contain multiple unrelated objects. Keep material
  // paths/container identity so similarly named toys never merge accidentally.
  string stem=Path.ChangeExtension(member.Length>0?member:file,null);
  if(category is "Toys" or "Environments")category=ClassifyToyName(Path.GetFileName(stem));
  string key=member.Length>0?file+"!"+stem:stem;
  return(category,Path.GetFileName(stem),category+"|"+key,Path.GetDirectoryName(file)?.Replace('\\','/')+"/");
 }
 public static void Upgrade(TextureIndex index)
 {
  foreach(var entry in index.Characters)
  {
   string file=entry.Textures.FirstOrDefault()?.MtbSource.Split(" :: ")[0]??"";
   if(string.IsNullOrWhiteSpace(entry.Category))entry.Category=CategoryForPath(file);
   if(entry.Category=="Other"&&index.Version<5)entry.Category="Characters";
   if(entry.Category is "Toys" or "Environments")
   {
    string previous=entry.Category;entry.Category=ClassifyToyName(entry.Name);
    if(entry.AssetPath.StartsWith(previous+"|",StringComparison.Ordinal))entry.AssetPath=entry.Category+entry.AssetPath[previous.Length..];
   }
  }
 }
 public static string ClassifyToyName(string name)=>name.StartsWith("toy_",StringComparison.OrdinalIgnoreCase)?"Toys":"Environments";
 public static string Category(CharacterEntry entry)=>Categories.Contains(entry.Category)?entry.Category:"Other";
}
