using System.IO;
using System.IO.Compression;
using System.Text;
using AssetWiiUdio;
namespace DITextureWorks;
public sealed record ArchiveLocation(string Profile,bool IndexEncrypted,long SourceLength,long SourceWriteTicks,int IndexSlot,uint IndexCrc,long HeaderOffset,long PayloadOffset,long PackedSize,long Size,int Method,uint Crc,string Name);
public sealed record IndexedTextureMember(DisneyInfinityArchive.Member Member,ArchiveLocation Location);
// Saved locations are hints: live index entries, headers, sizes and CRCs are rechecked.
public static class TargetedArchive
{
 static readonly byte[] Standard=Convert.FromHexString("681BBEEA63160188F9B7945104A51499"),Psx=Convert.FromHexString("3E9FB2A6BE59CCCBD904BEEFFFE118FB");
 // Original PC PSX variant from the supplied QuickBMS script. The recovered
 // Wii U PSX key is a separate profile, not a replacement for this one.
 static readonly byte[] LegacyPsx=Convert.FromHexString("7DDD6D92F3A46ABAF061EBC3C01D7D88");
 static byte[] Key(string p)=>p switch{"standard"=>Standard,"recovered-psx"=>Psx,"legacy-psx"=>LegacyPsx,_=>throw new InvalidDataException("Unknown key profile")};
 static byte[] Read(FileStream f,long p,int n){if(p<0||n<0||p>f.Length||n>f.Length-p)throw new InvalidDataException("Archive range outside file");f.Position=p;var b=new byte[n];f.ReadExactly(b);return b;}
 static byte[] Ctr(byte[] input,byte[] key,long position=0)
 {
  if(position<0)throw new InvalidDataException("Negative CTR position");
  using var aes=System.Security.Cryptography.Aes.Create();aes.Mode=System.Security.Cryptography.CipherMode.ECB;aes.Padding=System.Security.Cryptography.PaddingMode.None;aes.Key=key;using var t=aes.CreateEncryptor();
  byte[] counter=new byte[16],stream=new byte[16],result=new byte[input.Length];ulong block=(ulong)(position/16);for(int i=15;i>=8;i--){counter[i]=(byte)block;block>>=8;}int skip=(int)(position%16),at=0;
  while(at<input.Length){t.TransformBlock(counter,0,16,stream,0);int n=Math.Min(16-skip,input.Length-at);for(int i=0;i<n;i++)result[at+i]=(byte)(input[at+i]^stream[skip+i]);at+=n;skip=0;for(int i=15;i>=0;i--)if(++counter[i]!=0)break;}return result;
 }
 static FileStream Open(string p)=>new(p,FileMode.Open,FileAccess.Read,FileShare.Read,65536,FileOptions.RandomAccess);
 static uint Count(byte[] h,FileStream f){uint n=BitConverter.ToUInt32(h,4);if(n>100000||8L+n*8L>f.Length)throw new InvalidDataException("Invalid archive index count");return n;}
 static (string Profile,bool Encrypted,uint Count) Header(FileStream f)
 {
  var raw=Read(f,0,8);if(BitConverter.ToUInt32(raw)==0xffff4b50)return("standard",false,Count(raw,f));
  foreach(string p in new[]{"standard","recovered-psx","legacy-psx"}){var b=Ctr(raw,Key(p));if(BitConverter.ToUInt32(b)==0xffff4b50)return(p,true,Count(b,f));}
  throw new InvalidDataException("No supported PK-FFFF signature");
 }
 static ArchiveLocation Member(FileStream f,string path,string profile,bool encrypted,int slot,uint indexCrc,long offset,uint count)
 {
  if(offset<8L+count*8L)throw new InvalidDataException("Local header overlaps index");
  var key=Key(profile);var h=Ctr(Read(f,offset,30),key);if(BitConverter.ToUInt32(h)!=0x04034b50)throw new InvalidDataException("Invalid encrypted local header");
  int method=BitConverter.ToUInt16(h,8),nameBytes=BitConverter.ToUInt16(h,26),extra=BitConverter.ToUInt16(h,28);long packed=BitConverter.ToUInt32(h,18),size=BitConverter.ToUInt32(h,22);uint crc=BitConverter.ToUInt32(h,14);
  if(nameBytes<1||nameBytes>4096)throw new InvalidDataException("Invalid filename length");string name=Encoding.UTF8.GetString(Ctr(Read(f,offset+30,nameBytes),key,30));long payload=checked(offset+30+nameBytes+extra);
  if(payload>f.Length||packed>f.Length-payload)throw new InvalidDataException("Member outside archive");return new(profile,encrypted,f.Length,File.GetLastWriteTimeUtc(path).Ticks,slot,indexCrc,offset,payload,packed,size,method,crc,name);
 }
 public static IReadOnlyList<IndexedTextureMember> ReadIndex(string path)
 {
  using var f=Open(path);var(profile,encrypted,count)=Header(f);long ticks=File.GetLastWriteTimeUtc(path).Ticks;var raw=Read(f,8,checked((int)count*8));var table=encrypted?Ctr(raw,Key(profile),8):raw;
  var rows=Enumerable.Range(0,(int)count).Select(i=>(Slot:i,Crc:BitConverter.ToUInt32(table,i*8),Offset:BitConverter.ToUInt32(table,i*8+4))).OrderBy(x=>x.Offset);var members=new List<IndexedTextureMember>();
  foreach(var r in rows){var l=Member(f,path,profile,encrypted,r.Slot,r.Crc,r.Offset,count);members.Add(new(new(l.Name,l.PayloadOffset,l.PackedSize,l.Size,l.Method,l.Crc,true,$"index CRC {l.IndexCrc:x8}; local header 0x{l.HeaderOffset:X}"),l));}
  if(members.Select(m=>m.Member.Name.Replace('\\','/')).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=members.Count)throw new InvalidDataException("Duplicate archive member names");
  if(ticks!=File.GetLastWriteTimeUtc(path).Ticks)throw new IOException("Archive changed while indexing");return members;
 }
 public static byte[] Extract(string path,string expected,ArchiveLocation saved)
 {
  using var f=Open(path);if(f.Length!=saved.SourceLength||File.GetLastWriteTimeUtc(path).Ticks!=saved.SourceWriteTicks)throw new IOException("Archive fingerprint changed");
  var(profile,encrypted,count)=Header(f);if(profile!=saved.Profile||encrypted!=saved.IndexEncrypted||saved.IndexSlot<0||saved.IndexSlot>=count)throw new InvalidDataException("Saved profile/index mismatch");long at=8L+saved.IndexSlot*8L;var raw=Read(f,at,8);var index=encrypted?Ctr(raw,Key(profile),at):raw;
  if(BitConverter.ToUInt32(index)!=saved.IndexCrc||BitConverter.ToUInt32(index,4)!=saved.HeaderOffset)throw new InvalidDataException("Saved location no longer matches index");
  var actual=Member(f,path,profile,encrypted,saved.IndexSlot,saved.IndexCrc,saved.HeaderOffset,count);
  if(actual!=saved||!actual.Name.Replace('\\','/').Equals(expected.Replace('\\','/'),StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Saved location disagrees with live header");
  if(actual.PackedSize>128L*1024*1024||actual.Size>128L*1024*1024)throw new InvalidDataException("Texture exceeds limit");var payload=Read(f,actual.PayloadOffset,(int)actual.PackedSize);int prefix=Path.GetExtension(actual.Name).Equals(".dct",StringComparison.OrdinalIgnoreCase)?payload.Length:Math.Min(512,payload.Length);
  Ctr(payload.AsSpan(0,prefix).ToArray(),Key(profile),actual.PayloadOffset-actual.HeaderOffset).CopyTo(payload,0);byte[] result;
  if(actual.Method==0)result=payload;
  else if(actual.Method==8){using var source=new MemoryStream(payload,false);using var z=new DeflateStream(source,CompressionMode.Decompress);result=new byte[(int)actual.Size];z.ReadExactly(result);if(z.ReadByte()!=-1)throw new InvalidDataException("Expanded member exceeds declared size");}
  else throw new NotSupportedException("Compression method "+actual.Method);
  if(result.LongLength!=actual.Size||Crc32(result)!=actual.Crc)throw new InvalidDataException("Member size/CRC mismatch");
  if(File.GetLastWriteTimeUtc(path).Ticks!=saved.SourceWriteTicks)throw new IOException("Archive changed during extraction");return result;
 }
 static readonly uint[] Table=Enumerable.Range(0,256).Select(i=>{uint c=(uint)i;for(int j=0;j<8;j++)c=(c>>1)^((c&1)!=0?0xedb88320u:0);return c;}).ToArray();
 static uint Crc32(byte[] b){uint c=0xffffffff;foreach(byte v in b)c=(c>>8)^Table[(c^v)&255];return ~c;}
}
