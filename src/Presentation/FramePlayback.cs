using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace Pudding.Slimes
{
    // For players without VideoPlayer.url. Only one decoded frame is resident.
    internal sealed class FramePlayback : IDisposable
    {
        private BinaryReader reader;
        private long[] offsets;
        private int fps,previous=-1,previousLength;
        private Texture2D picture;
        private byte[] frameBuffer;
        private float start;
        private FMOD.Sound cue;
        private FMOD.Channel channel;
        private bool opened,playing,finished;

        internal static int Frame(int elapsed,int count) => Math.Min(elapsed,count-1);

        internal void Open(string folder,RawImage screen,float volume)
        {
            reader=new BinaryReader(File.OpenRead(Path.Combine(folder,SlimeText.Movie("Anomaly",".frames"))));
            if(reader.ReadInt32()!=0x31445550) throw new InvalidDataException("Anomaly header");
            int count=reader.ReadInt32();
            fps=reader.ReadInt32();
            int loopStart=reader.ReadInt32();
            if(count!=624 || fps!=30 || loopStart!=432) throw new InvalidDataException("Anomaly timing");
            offsets=new long[count+1];
            int largest=0;
            for(int i=0;i<count;i++)
            {
                int size=reader.ReadInt32();
                offsets[i]=reader.BaseStream.Position;
                if(size<=0 || size>4000000) throw new InvalidDataException("Anomaly frame length");
                if(size>largest) largest=size;
                reader.BaseStream.Seek(size,SeekOrigin.Current);
            }
            if(reader.BaseStream.Position!=reader.BaseStream.Length) throw new InvalidDataException("Anomaly end");
            offsets[count]=reader.BaseStream.Length+4;
            frameBuffer=new byte[largest];
            picture=new Texture2D(1280,720,TextureFormat.RGB24,false);
            screen.texture=picture;
            start=Time.realtimeSinceStartup;
            Tick();
            try
            {
                var audio=FMODUnity.RuntimeManager.CoreSystem;
                opened=audio.createSound(Path.Combine(folder,"Anomaly.wav"),FMOD.MODE.DEFAULT,out cue)==FMOD.RESULT.OK;
                if(opened)
                {
                    playing=audio.playSound(cue,default(FMOD.ChannelGroup),true,out channel)==FMOD.RESULT.OK;
                    if(playing){channel.setVolume(volume);channel.setPaused(false);}
                }
            }
            catch(Exception e){Debug.LogWarning("[PuddingSlimes] Anomaly soundtrack: "+e.Message);}
            start=Time.realtimeSinceStartup;
        }

        internal bool Tick()
        {
            if(finished) return true;
            int elapsed=Math.Max(0,(int)((Time.realtimeSinceStartup-start)*fps));
            int count=offsets.Length-1;
            int index=Frame(elapsed,count);
            if(index!=previous)
            {
                int length=(int)(offsets[index+1]-offsets[index]-4);
                reader.BaseStream.Position=offsets[index];
                int read=0;
                while(read<length)
                {
                    int bytes=reader.Read(frameBuffer,read,length-read);
                    if(bytes<=0) throw new InvalidDataException("Anomaly frame "+index);
                    read+=bytes;
                }
                if(length<4 || frameBuffer[0]!=0xff || frameBuffer[1]!=0xd8 ||
                   frameBuffer[length-2]!=0xff || frameBuffer[length-1]!=0xd9)
                    throw new InvalidDataException("Incomplete Anomaly JPEG "+index);
                // LoadImage receives the entire array. Keep its unused tail zeroed.
                if(previousLength>length)Array.Clear(frameBuffer,length,previousLength-length);
                previousLength=length;
                if(!ImageConversion.LoadImage(picture,frameBuffer,false)) throw new InvalidDataException("Anomaly JPEG "+index);
                previous=index;
            }
            if(elapsed<count) return false;
            // Keep frame 623 visible even if the final update skipped over it.
            finished=true;
            return true;
        }

        public void Dispose()
        {
            reader?.Dispose();
            if(picture!=null) UnityEngine.Object.Destroy(picture);
            if(playing) channel.stop();
            if(opened) cue.release();
        }
    }
}
