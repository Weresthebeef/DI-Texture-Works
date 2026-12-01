using System.Buffers.Binary;
using System.IO;

namespace AssetWiiUdio;

public static class PcShaderMetadata
{
 public sealed record Profile(int Size,int[] Offsets,string[] Samplers,int ColorSlot);
 // DI3 PC SHD: scope descriptors at 0x68/0xa0; native 64-bit sampler slots.
 public static Profile Read(byte[] bytes)
 {
  if(bytes.Length<0xe0||bytes.Length>4*1024*1024)throw new InvalidDataException("Invalid DI3 shader metadata size.");
  int U16(int p)=>BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(p,2));
  uint U32(int p){if(p<0||p>bytes.Length-4)throw new InvalidDataException("Truncated DI3 shader metadata.");return BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(p,4));}
  int a=bytes[0x68],t=bytes[0x69],s=U16(0x6a),c=bytes[0xa0],u=bytes[0xa1],z=U16(0xa2);
  if(t*8>s||u*8>z)throw new InvalidDataException("DI3 shader samplers exceed scope size.");
  int start=(0xe0+bytes[0x19]*0x50+bytes[0x1a]*2+3)&~3;
  int hashes=start+(bytes[0x18]+bytes[0x1a]+a+c)*4;
  int defaults=(hashes+(t+u)*4+15)&~15;
  if(defaults+(long)s+z!=bytes.Length)throw new InvalidDataException("DI3 shader metadata/default scopes do not cover file exactly.");
  var offsets=Enumerable.Range(0,t).Select(i=>i*8).Concat(Enumerable.Range(0,u).Select(i=>s+i*8)).ToArray();
  var names=new string[offsets.Length];
  for(int i=0;i<names.Length;i++)names[i]=U32(hashes+i*4) switch {
   0xc8ae6fb7=>"g_diffuse0_sampler",0x1cee68d4=>"g_dither_pattern_sampler",
   uint hash=>"hash:"+hash.ToString("x8")
  };
  return new(s+z,offsets,names,Array.IndexOf(names,"g_diffuse0_sampler"));
 }
}
