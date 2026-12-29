using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Silvernight {
// One buffer, one WinMM voice. Only our own stream is ever paused or stopped.
// The release asset is a canonical stereo 48 kHz/16-bit PCM RIFF, without extra chunks.
sealed class GreetingAudio {
    [StructLayout(LayoutKind.Sequential,Pack=2)]
    struct Format {
        public ushort type,channels;
        public uint rate,bytesPerSecond;
        public ushort alignment,bits,extra;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Header {
        public IntPtr data;
        public uint length,recorded;
        public IntPtr user;
        public uint flags,loops;
        public IntPtr next,reserved;
    }
    [DllImport("winmm.dll")] static extern uint waveOutOpen(out IntPtr device,uint id,ref Format format,IntPtr callback,IntPtr instance,uint flags);
    [DllImport("winmm.dll")] static extern uint waveOutPrepareHeader(IntPtr device,IntPtr h,uint size);
    [DllImport("winmm.dll")] static extern uint waveOutWrite(IntPtr device,IntPtr h,uint size);
    [DllImport("winmm.dll")] static extern uint waveOutPause(IntPtr device);
    [DllImport("winmm.dll")] static extern uint waveOutRestart(IntPtr device);
    [DllImport("winmm.dll")] static extern uint waveOutReset(IntPtr device);
    [DllImport("winmm.dll")] static extern uint waveOutUnprepareHeader(IntPtr device,IntPtr h,uint size);
    [DllImport("winmm.dll")] static extern uint waveOutClose(IntPtr device);
    static readonly uint Size=(uint)Marshal.SizeOf(typeof(Header));
    IntPtr device,header;
    bool prepared,paused;

    public bool Start(string path){
        Stop();
        if(device!=IntPtr.Zero)return false;
        bool started=false;
        try{
            byte[] data;
            using(var f=File.OpenRead(path)){
                if(f.Length<48||f.Length>48000*4*20+44)return false;
                using(var reader=new BinaryReader(f))data=reader.ReadBytes((int)f.Length);
            }
            if(data.Length<48||data.Length%4!=0||Encoding.ASCII.GetString(data,0,4)!="RIFF"||
               Encoding.ASCII.GetString(data,8,8)!="WAVEfmt "||BitConverter.ToUInt32(data,4)!=data.Length-8||
               BitConverter.ToUInt32(data,16)!=16||BitConverter.ToUInt16(data,20)!=1||
               BitConverter.ToUInt16(data,22)!=2||BitConverter.ToUInt32(data,24)!=48000||
               BitConverter.ToUInt32(data,28)!=192000||BitConverter.ToUInt16(data,32)!=4||
               BitConverter.ToUInt16(data,34)!=16||Encoding.ASCII.GetString(data,36,4)!="data"||
               BitConverter.ToUInt32(data,40)!=data.Length-44)return false;
            var format=new Format{type=1,channels=2,rate=48000,bytesPerSecond=192000,alignment=4,bits=16};
            IntPtr opened;
            if(waveOutOpen(out opened,UInt32.MaxValue,ref format,IntPtr.Zero,IntPtr.Zero,0)!=0)return false;
            device=opened;
            int count=data.Length-44;
            header=Marshal.AllocHGlobal((int)Size+count);
            var h=new Header{data=IntPtr.Add(header,(int)Size),length=(uint)count};
            Marshal.StructureToPtr(h,header,false);
            Marshal.Copy(data,44,h.data,count);
            prepared=waveOutPrepareHeader(device,header,Size)==0;
            started=prepared&&waveOutWrite(device,header,Size)==0;
            return started;
        }catch(IOException){return false;}
        catch(UnauthorizedAccessException){return false;}
        finally{if(!started)Stop();}
    }
    public bool Pause(){
        if(paused)return true;
        if(device==IntPtr.Zero||waveOutPause(device)!=0)return false;
        paused=true;return true;
    }
    public bool Resume(){
        if(!paused)return true;
        if(waveOutRestart(device)!=0)return false;
        paused=false;return true;
    }
    public void Stop(){
        paused=false;
        if(device==IntPtr.Zero)return;
        if(prepared){
            waveOutReset(device);
            // Do not release memory still owned by a driver. Retry on Stop/next Start.
            if(waveOutUnprepareHeader(device,header,Size)!=0)return;
            prepared=false;
        }
        if(header!=IntPtr.Zero){Marshal.FreeHGlobal(header);header=IntPtr.Zero;}
        if(waveOutClose(device)==0)device=IntPtr.Zero;
    }
}
}
