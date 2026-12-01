using System.Buffers.Binary;
using System.IO;

namespace AssetWiiUdio;

// DI2 PC SHD scope descriptors. Read from the matching installed game,
// never substitute DI3 record sizes for a shader with the same identifier.
public static class Di2ShaderMetadata
{
    public static PcShaderMetadata.Profile Read(byte[] bytes)
    {
        if(bytes.Length<0x100||bytes.Length>4*1024*1024)throw new InvalidDataException("Invalid DI2 shader size.");
        uint U32(int p){if(p<0||p>bytes.Length-4)throw new InvalidDataException("Truncated DI2 shader metadata.");return BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(p,4));}
        int U16(int p)=>BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(p,2));
        if(U32(0x60)!=bytes.Length)throw new InvalidDataException("DI2 shader length mismatch.");
        int instanceParameters=bytes[0x68],instanceSamplers=bytes[0x69],instanceSize=U16(0x6a);
        int materialParameters=bytes[0xa0],materialSamplers=bytes[0xa1],materialSize=U16(0xa2);
        int total=instanceSize+materialSize;
        if(total==0||instanceSamplers*8>instanceSize||materialSamplers*8>materialSize)throw new InvalidDataException("Invalid DI2 shader scopes.");
        int start=(0x100+bytes[0x19]*0x50+bytes[0x1a]*2+3)&~3;
        int hashes=start+(bytes[0x18]+bytes[0x1a]+instanceParameters+materialParameters)*4;
        var offsets=Enumerable.Range(0,instanceSamplers).Select(i=>i*8).Concat(Enumerable.Range(0,materialSamplers).Select(i=>instanceSize+i*8)).ToArray();
        var roles=new string[offsets.Length];
        for(int i=0;i<roles.Length;i++)roles[i]=U32(hashes+i*4) switch {
            0xc8ae6fb7=>"g_diffuse0_sampler",
            0x1cee68d4=>"g_dither_pattern_sampler",
            uint hash=>"hash:"+hash.ToString("x8")
        };
        return new(total,offsets,roles,Array.IndexOf(roles,"g_diffuse0_sampler"));
    }
}
