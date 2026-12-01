using System.IO;

namespace DITextureWorks;

public static class ArchiveFormats
{
 public static bool IsStandardZip(string path)
 {
  using var stream=File.OpenRead(path);Span<byte> magic=stackalloc byte[4];
  if(stream.Read(magic)!=4)return false;
  // DI1/DI2 standard ZIPs may start with an EOCD record even when nonempty.
  // Use this same detection for indexing, preview and original extraction.
  return magic.SequenceEqual(new byte[]{0x50,0x4b,3,4})||magic.SequenceEqual(new byte[]{0x50,0x4b,5,6});
 }
}
