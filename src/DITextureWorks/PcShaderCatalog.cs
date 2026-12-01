using System.IO;
using System.IO.Compression;
using AssetWiiUdio;

namespace DITextureWorks;

public sealed class PcShaderCatalog
{
 readonly string archive;
 readonly Dictionary<string,IndexedTextureMember[]> members=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,string[]>? zipMembers;
 readonly long length,ticks;
 readonly Dictionary<string,PcShaderMetadata.Profile?> cache=new(StringComparer.OrdinalIgnoreCase);
 public PcShaderCatalog(string path)
 {
  archive=path;
  var info=new FileInfo(path);length=info.Length;ticks=info.LastWriteTimeUtc.Ticks;
  if(ArchiveFormats.IsStandardZip(path))
  {
   using var zip=ZipFile.OpenRead(path);
   zipMembers=zip.Entries.Where(e=>e.FullName.EndsWith(".shd",StringComparison.OrdinalIgnoreCase))
    .GroupBy(e=>Path.GetFileNameWithoutExtension(e.FullName),StringComparer.OrdinalIgnoreCase).ToDictionary(g=>g.Key,g=>g.Select(e=>e.FullName).ToArray(),StringComparer.OrdinalIgnoreCase);
   return;
  }
  members=TargetedArchive.ReadIndex(path).Where(e=>e.Member.Name.EndsWith(".shd",StringComparison.OrdinalIgnoreCase))
   .GroupBy(e=>Path.GetFileNameWithoutExtension(e.Member.Name),StringComparer.OrdinalIgnoreCase).ToDictionary(g=>g.Key,g=>g.ToArray(),StringComparer.OrdinalIgnoreCase);
 }
 public PcShaderMetadata.Profile? Resolve(string id)
 {
  if(id.Length is <1 or >32||!id.All(Uri.IsHexDigit))throw new InvalidDataException("Invalid shader identifier.");
  if(cache.TryGetValue(id,out var profile))return profile;
  if(zipMembers!=null)
  {
   if(!zipMembers.TryGetValue(id,out var names))return cache[id]=null;
   if(names.Length!=1)throw new InvalidDataException("Ambiguous installed shader definition: "+id);
   var info=new FileInfo(archive);if(info.Length!=length||info.LastWriteTimeUtc.Ticks!=ticks)throw new IOException("Shader archive changed during scan.");
   using var zip=ZipFile.OpenRead(archive);var entry=zip.GetEntry(names[0])!;
   if(entry.Length>4*1024*1024)throw new InvalidDataException("Shader metadata exceeds 4 MiB.");
   using var stream=entry.Open();var bytes=new byte[checked((int)entry.Length)];stream.ReadExactly(bytes);
   if(stream.ReadByte()!=-1)throw new InvalidDataException("Shader metadata size mismatch.");
   return cache[id]=Di2ShaderMetadata.Read(bytes);
  }
  if(!members.TryGetValue(id,out var entries))return cache[id]=null;
  if(entries.Length!=1)throw new InvalidDataException("Ambiguous installed shader definition: "+id);
  if(entries[0].Member.Size>4*1024*1024)throw new InvalidDataException("Shader metadata exceeds 4 MiB.");
  return cache[id]=PcShaderMetadata.Read(TargetedArchive.Extract(archive,entries[0].Member.Name,entries[0].Location));
 }
}
