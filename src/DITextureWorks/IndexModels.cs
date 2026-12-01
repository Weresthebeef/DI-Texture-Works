namespace DITextureWorks;
public sealed class TextureIndex
{
 public int Version {get;set;}=5;
 public List<string> Categories {get;set;}=new();
 public string AssetsRoot {get;set;}="";
 public DateTime IndexedUtc {get;set;}=DateTime.UtcNow;
 public List<CharacterEntry> Characters {get;set;}=new();
 public List<string> Errors {get;set;}=new();
 public ScanStatistics Statistics {get;set;}=new();
}
public sealed class ScanStatistics
{
 public int CharacterFiles {get;set;} public int ExternalFiles {get;set;}
 public Dictionary<string,int> FilesByType {get;set;}=new();
 public int Files {get;set;} public int Archives {get;set;} public int FailedArchives {get;set;}
 public int Materials {get;set;} public int TextureSources {get;set;}
}
public sealed class CharacterEntry {public string Name {get;set;}="";public string Category {get;set;}="";public string AssetPath {get;set;}="";public string SourceScope {get;set;}="";public List<TextureEntry> Textures {get;set;}=new();}
public sealed class TextureSource
{
 public ArchiveLocation? Location {get;set;}
 public string SourceFile {get;set;}=""; public string ArchiveMember {get;set;}="";
 public string Kind {get;set;}=""; public long Bytes {get;set;}
}
public sealed class TextureEntry
{
 public ArchiveLocation? Location {get;set;}
 public string Id {get;set;}="";public string Material {get;set;}="";public string Sampler {get;set;}="";
 public string MtbSource {get;set;}="";public string SourceFile {get;set;}="";public string ArchiveMember {get;set;}="";
 public string Status {get;set;}="Unresolved";public string SelectionReason {get;set;}="";
 public string MaterialStatus {get;set;}="";public List<TextureSource> Sources {get;set;}=new();
 public override string ToString()=>Id+"  ["+Status+"]";
}
public sealed class Settings {public string AssetsRoot {get;set;}="";public string IndexFile {get;set;}="";}

