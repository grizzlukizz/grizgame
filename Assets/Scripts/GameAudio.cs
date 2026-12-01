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
                var samples=new float[count];
                if(frequency<0) ReadPredictiveSamples(audio,samples);
                else ReadDeltaSamples(audio,samples);
                AudioClip clip=AudioClip.Create(name,count,1,System.Math.Abs(frequency),false);
                clip.SetData(samples,0);
                return clip;
            }
            finally
            {
                Resources.UnloadAsset(asset);
            }
        }

        private static void ReadDeltaSamples(BinaryReader audio,float[] samples)
        {
            short sample=0;
            for(int i=0;i<samples.Length;i++)
            {
                sample=unchecked((short)(sample+audio.ReadInt16()));
                samples[i]=sample/32768f;
            }
        }

        private static void ReadPredictiveSamples(BinaryReader audio,float[] samples)
        {
            int mode=audio.ReadByte();
            int order=mode & 0x7f;
            bool folded=(mode & 0x80)!=0;
            int count=samples.Length;
            byte[] planes=audio.ReadBytes(count*2);
            if(planes.Length!=count*2 || order<1 || order>3)
                throw new InvalidDataException("Invalid predictive sound data");
            short second=0, first=0, sample=0;
            for(int i=0;i<count;i++)
            {
                int word=planes[i] | planes[i+count]<<8;
                int delta=folded?(word>>1)^-(word & 1):word;
                unchecked
                {
                    if(order==3) delta=second=(short)(second+delta);
                    if(order>=2) delta=first=(short)(first+delta);
                    sample=(short)(sample+delta);
                }
                samples[i]=sample/32768f;
            }
        }
    }
}
