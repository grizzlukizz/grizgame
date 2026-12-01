using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace Zone04
{
    internal static class GameAudio
    {
        public static AudioClip Load(string name)
        {
            TextAsset asset=Resources.Load<TextAsset>("Sounds/"+name);
            if(asset==null) return null;
            try
            {
                using var buffer=new MemoryStream(asset.bytes,false);
                using var compressed=new GZipStream(buffer,CompressionMode.Decompress);
                using var audio=new BinaryReader(compressed);
                int frequency=audio.ReadInt32();
                int count=audio.ReadInt32();
                short previous=0;
                var samples=new float[count];
                for(int i=0;i<samples.Length;i++)
                {
                    previous=unchecked((short)(previous+audio.ReadInt16()));
                    samples[i]=previous/32768f;
                }
                AudioClip clip=AudioClip.Create(name,count,1,frequency,false);
                clip.SetData(samples,0);
                return clip;
            }
            finally
            {
                Resources.UnloadAsset(asset);
            }
        }
    }
}
