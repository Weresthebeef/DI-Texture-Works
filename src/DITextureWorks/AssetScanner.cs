using System.IO;
using System.IO.Compression;
using AssetWiiUdio;
namespace DITextureWorks;
public static class AssetScanner
{
 const long MaxArchive=512L*1024*1024,MaxTexture=128L*1024*1024,MaxMtb=16L*1024*1024;
 static string Normalize(string value)=>value.Replace('\\','/');
 static string Rel(string root,string file)=>Normalize(Path.GetRelativePath(root,file));
 static byte[] ReadBounded(Stream stream,long length,long max)
 {
  if(length<0||length>max)throw new InvalidDataException("Asset exceeds size limit.");
  var data=new byte[checked((int)length)];stream.ReadExactly(data);if(stream.ReadByte()!=-1)throw new InvalidDataException("Asset length mismatch.");return data;
 }
 public static TextureIndex Scan(string root,Action<string> log,CancellationToken ct,ScanOptions? options=null)
 {
  root=AssetScopes.NormalizeRoot(root);options??=new ScanOptions();
  var index=new TextureIndex{AssetsRoot=root,Categories=options.Categories.ToList()};var groups=new Dictionary<string,CharacterEntry>(StringComparer.OrdinalIgnoreCase);
  var sources=new Dictionary<string,List<TextureSource>>(StringComparer.OrdinalIgnoreCase);
  PcShaderCatalog? shaderCatalog=null;
  string shaderArchive=Path.Combine(root,"shaders","shaders.zip");
  if(File.Exists(shaderArchive)&&!File.Exists(Path.Combine(Directory.GetParent(root)!.FullName,"DisneyInfinity1.exe")))
  {
   log("Loading installed PC shader metadata index...");
   try{shaderCatalog=new PcShaderCatalog(shaderArchive);}catch(Exception ex){index.Errors.Add("shaders/shaders.zip: "+ex.Message);}
  }
  log("Finding selected asset types: "+string.Join(", ",options.Categories));var files=new List<string>();
  foreach(var file in AssetScopes.Files(root,options,ct)){ct.ThrowIfCancellationRequested();files.Add(file);if(files.Count%1000==0)log($"Found {files.Count:N0} files...");}
  index.Statistics.Files=files.Count;
  index.Statistics.FilesByType=files.GroupBy(f=>AssetScopes.CategoryForPath(Rel(root,f))).ToDictionary(g=>g.Key,g=>g.Count());
  index.Statistics.CharacterFiles=index.Statistics.FilesByType.GetValueOrDefault("Characters");
  HashSet<string>? wanted=null;
  void Texture(string file,string member,long size,ArchiveLocation? location=null)
  {
   string name=Path.GetFileName(Normalize(member.Length>0?member:file)),kind=Path.GetExtension(name).ToLowerInvariant();
   if(kind is not (".tbody" or ".tstream" or ".dds" or ".png"))return;
   string id=Path.GetFileNameWithoutExtension(name);if(id.Length!=16||!id.All(Uri.IsHexDigit)||(wanted!=null&&!wanted.Contains(id)))return;
   if(size<0||size>MaxTexture){index.Errors.Add(file+" :: "+member+": texture exceeds size limit");return;}
   if(!sources.TryGetValue(id,out var list))sources[id]=list=new();
   if(!list.Any(x=>x.SourceFile.Equals(file,StringComparison.OrdinalIgnoreCase)&&x.ArchiveMember.Equals(member,StringComparison.OrdinalIgnoreCase)))
    list.Add(new(){SourceFile=file,ArchiveMember=member,Kind=kind,Bytes=size,Location=location});
  }
  void Material(string file,string member,byte[] data)
  {
   string source=member.Length>0?file+" :: "+member:file;
   var asset=AssetScopes.Describe(file,member);
   if(!index.Categories.Contains(asset.Category,StringComparer.OrdinalIgnoreCase))return;
   if(!groups.TryGetValue(asset.Key,out var c))groups[asset.Key]=c=new(){Name=asset.Name,Category=asset.Category,AssetPath=asset.Key,SourceScope=asset.Scope};
   try
   {
    var bundle=MaterialBundleReader.Read(data,shaderCatalog==null?null:shaderCatalog.Resolve);index.Statistics.Materials++;
    if(bundle.Status.StartsWith("Unresolved",StringComparison.OrdinalIgnoreCase)||bundle.Status.Contains("no automatic assignment"))index.Errors.Add(source+": "+bundle.Status);
    foreach(string id in bundle.Textures.Distinct(StringComparer.OrdinalIgnoreCase))
    {
     var usage=bundle.Materials.SelectMany(m=>m.TextureIndices.Select((value,slot)=>(m,value,slot)))
      .Where(x=>x.value>=0&&x.value<bundle.Textures.Count&&bundle.Textures[x.value].Equals(id,StringComparison.OrdinalIgnoreCase)).ToArray();
     c.Textures.Add(new(){Id=id,MtbSource=source,MaterialStatus=bundle.Status,
      Material=string.Join("; ",usage.Select(x=>$"[{x.m.Index}] {x.m.Shader}").Distinct()),
      Sampler=string.Join("; ",usage.Select(x=>$"material {x.m.Index}, slot {x.slot}"+(x.m.SamplerNames!=null&&x.slot<x.m.SamplerNames.Length?" ("+x.m.SamplerNames[x.slot]+")":""))) });
    }
   }
   catch(Exception ex){index.Errors.Add(source+": "+ex.Message);}
  }
  int at=0;
  void ScanFile(string file,bool scanMaterials)
  {
   ct.ThrowIfCancellationRequested();string relative=Rel(root,file),ext=Path.GetExtension(file).ToLowerInvariant();
   try
   {
    long length=new FileInfo(file).Length;
    if(ext is ".tbody" or ".tstream" or ".dds" or ".png"){Texture(relative,"",length);return;}
    if(ext==".mtb"){if(length>MaxMtb)throw new InvalidDataException("MTB exceeds size limit");if(scanMaterials)Material(relative,"",File.ReadAllBytes(file));return;}
    if(ext!=".zip"&&ext!=".bin"&&ext!=".dat"&&ext.Length!=0)return;
    if(length<4||length>MaxArchive){if(ext==".zip")throw new InvalidDataException("Archive is empty/truncated or exceeds 512 MiB scan limit");return;}
    bool zip=ArchiveFormats.IsStandardZip(file);
    if(zip)
    {
     using var archive=ZipFile.OpenRead(file);
     if(archive.Entries.Count>100000)throw new InvalidDataException("Archive member count exceeds limit");
     foreach(var m in archive.Entries){ct.ThrowIfCancellationRequested();string kind=Path.GetExtension(m.FullName).ToLowerInvariant();
      if(kind==".mtb"&&scanMaterials){using var stream=m.Open();Material(relative,m.FullName,ReadBounded(stream,m.Length,MaxMtb));}
      else Texture(relative,m.FullName,m.Length);}
    }
    else
    {
     var archive=TargetedArchive.ReadIndex(file);
     foreach(var item in archive){ct.ThrowIfCancellationRequested();var m=item.Member;
      if(m.Name.EndsWith(".mtb",StringComparison.OrdinalIgnoreCase)&&scanMaterials){if(m.Size>MaxMtb)throw new InvalidDataException("Archived MTB exceeds limit");Material(relative,m.Name,TargetedArchive.Extract(file,m.Name,item.Location));}
      else Texture(relative,m.Name,m.Size,item.Location);}
    }

    index.Statistics.Archives++;
   }
   catch(OperationCanceledException){throw;}
   catch(Exception ex){if(ext==".zip"||ext.Length==0)index.Statistics.FailedArchives++;index.Errors.Add(relative+": "+ex.Message);}
  }
  foreach(string file in files)
  {
   ct.ThrowIfCancellationRequested();at++;
   if(at==1||at%25==0)log($"Asset files {at:N0}/{files.Count:N0}: {Rel(root,file)}");
   ScanFile(file,true);
  }
  wanted=groups.Values.SelectMany(c=>c.Textures).Select(t=>t.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
  // Never walk external trees. Probe only exact referenced names and known PC buckets.
  var external=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(string id in wanted)
  {
   ct.ThrowIfCancellationRequested();
   foreach(string extension in new[]{".tbody",".tstream",".dds",".png"})
   {
    string candidate=Path.Combine(root,"textures",id+extension);
    if(File.Exists(candidate))external.Add(candidate);
   }
   string bucket=Path.Combine(root,"textures",id[..2]+".zip");if(File.Exists(bucket))external.Add(bucket);
  }
  // A selected Texture Materials scan already visited these buckets.
  external.ExceptWith(files);
  log($"Selected asset MTBs reference {wanted.Count:N0} texture IDs; checking {external.Count:N0} required external files/buckets only.");
  int done=0;
  foreach(string file in external.OrderBy(x=>x,StringComparer.OrdinalIgnoreCase))
  {
   ct.ThrowIfCancellationRequested();log($"External texture lookup {++done}/{external.Count}: {Rel(root,file)}");ScanFile(file,false);
  }
  foreach(string id in sources.Keys.Where(id=>!wanted.Contains(id)).ToArray())sources.Remove(id);
  index.Statistics.ExternalFiles=external.Count;
  index.Statistics.Files=files.Count+external.Count;
  index.Statistics.TextureSources=sources.Values.Sum(x=>x.Count);
  log($"Resolving {groups.Count:N0} asset groups against {index.Statistics.TextureSources:N0} exact texture sources...");
  foreach(var c in groups.Values)foreach(var t in c.Textures)
  {
   ct.ThrowIfCancellationRequested();if(!sources.TryGetValue(t.Id,out var matches))continue;
   t.Sources=matches.OrderBy(x=>x.SourceFile,StringComparer.OrdinalIgnoreCase).ThenBy(x=>x.ArchiveMember,StringComparer.OrdinalIgnoreCase).ToList();
   string mtbFile=t.MtbSource.Split(" :: ")[0];
   int Rank(TextureSource x)
   {
    int form=x.Kind==".tstream"?0:100;
    if(x.SourceFile.Equals(mtbFile,StringComparison.OrdinalIgnoreCase))return form;
    if(x.SourceFile.Equals("textures/"+t.Id[..2]+".zip",StringComparison.OrdinalIgnoreCase))return form+1;
    if(c.SourceScope.Length>0&&x.SourceFile.StartsWith(c.SourceScope,StringComparison.OrdinalIgnoreCase))return form+2;
    return form+3;
   }
   int best=matches.Min(Rank);var preferred=matches.Where(x=>Rank(x)==best).ToArray();
   if(preferred.Length!=1){t.Status=$"Ambiguous ({preferred.Length} equally preferred sources)";t.SelectionReason="All candidates retained; no arbitrary first match";continue;}
   var chosen=preferred[0];t.SourceFile=chosen.SourceFile;t.ArchiveMember=chosen.ArchiveMember;t.Location=chosen.Location;t.Status="Resolved";
   t.SelectionReason=(chosen.Kind==".tstream"?"Stream companion preferred; dimensions not inferred":"Original base texture")+"; exact 16-hex filename match, ranked by source scope";
  }
  index.Characters=groups.Values.OrderBy(x=>x.Category,StringComparer.OrdinalIgnoreCase).ThenBy(x=>x.Name,StringComparer.OrdinalIgnoreCase).ToList();index.IndexedUtc=DateTime.UtcNow;
  log($"Complete: {index.Characters.Count:N0} groups, {index.Characters.Sum(c=>c.Textures.Count(t=>t.Status=="Resolved")):N0} resolved references, {index.Errors.Count:N0} diagnostics.");return index;
 }
 static readonly BoundedCache<IReadOnlyList<IndexedTextureMember>> archiveCache=new(8,8L*1024*1024);
 public static CacheSnapshot ArchiveCache=>archiveCache.Snapshot;
 public static void ClearArchiveCache()=>archiveCache.Clear();
 public static string SourceIdentity(TextureIndex index,TextureEntry texture)
 {
  string full=SourcePath(index,texture);var info=new FileInfo(full);
  return full.ToUpperInvariant()+"|"+info.Length+"|"+info.LastWriteTimeUtc.Ticks;
 }
 static string SourcePath(TextureIndex index,TextureEntry texture)
 {
  if(texture.Status!="Resolved")throw new InvalidOperationException("Texture source is not uniquely resolved.");
  string root=Path.GetFullPath(index.AssetsRoot).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
  string full=Path.GetFullPath(Path.Combine(root,texture.SourceFile.Replace('/',Path.DirectorySeparatorChar)));
  if(!full.StartsWith(root,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Source path escapes asset root.");
  if(new FileInfo(full).Length>(texture.ArchiveMember.Length==0?MaxTexture:MaxArchive))throw new InvalidDataException("Source exceeds extraction size limit.");
  return full;
 }
 public static byte[] Extract(TextureIndex index,TextureEntry texture)
 {
  string full=SourcePath(index,texture);
  if(texture.ArchiveMember.Length==0)return File.ReadAllBytes(full);
  string identity=SourceIdentity(index,texture);
  bool zip=ArchiveFormats.IsStandardZip(full);
  if(zip){using var archive=ZipFile.OpenRead(full);var entries=archive.Entries.Where(x=>Normalize(x.FullName).Equals(Normalize(texture.ArchiveMember),StringComparison.OrdinalIgnoreCase)).ToArray();if(entries.Length!=1)throw new InvalidDataException("ZIP member missing or duplicated");using var stream=entries[0].Open();return ReadBounded(stream,entries[0].Length,MaxTexture);}
  var info=new FileInfo(full);var location=texture.Location;
  if(location==null||location.SourceLength!=info.Length||location.SourceWriteTicks!=info.LastWriteTimeUtc.Ticks)
  {
   var members=archiveCache.GetOrAdd(identity,()=>TargetedArchive.ReadIndex(full),list=>list.Sum(m=>256L+m.Member.Name.Length*2));
   var matches=members.Where(m=>Normalize(m.Member.Name).Equals(Normalize(texture.ArchiveMember),StringComparison.OrdinalIgnoreCase)).ToArray();if(matches.Length!=1)throw new InvalidDataException("DI member missing or duplicated");location=matches[0].Location;
  }
  var result=TargetedArchive.Extract(full,texture.ArchiveMember,location);texture.Location=location;
  foreach(var candidate in texture.Sources.Where(x=>x.SourceFile.Equals(texture.SourceFile,StringComparison.OrdinalIgnoreCase)&&x.ArchiveMember.Equals(texture.ArchiveMember,StringComparison.OrdinalIgnoreCase)))candidate.Location=location;
  return result;
 }
}
