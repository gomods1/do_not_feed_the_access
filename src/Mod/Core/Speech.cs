using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Text;

namespace DoNotFeedTheAccess {
    internal static class Speech {
        [DllImport("kernel32.dll")] static extern int GetCurrentProcessId();
        static readonly Queue<string> lines=new Queue<string>();
        static readonly AutoResetEvent signal=new AutoResetEvent(false);
        static volatile bool done;
        static Thread worker;
        static string directory;
        public static bool Braille=true;
#if TEST
        static volatile bool reconnect;
        public static void ReconnectForTest() { reconnect=true;signal.Set(); }
#endif
        public static void Start(string path) {
            directory=path;
#if TEST
            // A new game has its own trace. A host reconnect in this game
            // appends to it, preserving the complete sequence for comparison.
            try {File.WriteAllText(Path.Combine(path,"bridge.log"),"");}
            catch(IOException e){Log.Info("Bridge log: "+e.Message);}
#endif
            worker=new Thread(Run);
            worker.IsBackground=true;
            worker.Start();
        }
        public static void Say(string text) {
            if (string.IsNullOrEmpty(text) || done) return;
            text=text.Replace('\n',' ').Replace('\r',' ').Replace('\0',' ').Trim();
            if(text.Length==0)return;
#if TEST
            Log.Info("Spoke: "+text);
#endif
            lock(lines) {
                if(lines.Count>=128) lines.Dequeue();
                lines.Enqueue((Braille ? "say 1 " : "say 0 ")+text);
            }
            signal.Set();
        }
        static void Run() {
            int pid=GetCurrentProcessId();
            int delay=125;
            while(!done) {
                int started=Environment.TickCount;
                try {
                    var start=new ProcessStartInfo(Path.Combine(directory,"MonkeySpeech.exe"),pid.ToString());
                    start.WorkingDirectory=directory;
                    start.UseShellExecute=false;
                    start.CreateNoWindow=true;
                    start.RedirectStandardInput=true;
                    using(Process host=Process.Start(start)) {
                        Log.Info("Speech host "+host.Id);
                        Stream pipe=host.StandardInput.BaseStream;
                        Log.Info("Speech connected");
                        while(!done && !host.HasExited) {
#if TEST
                            if(reconnect) {reconnect=false;break;}
#endif
                            string line=null;
                            lock(lines) if(lines.Count!=0) line=lines.Peek();
                            if(line==null){signal.WaitOne(500,false); continue;}
                            byte[] data=Encoding.UTF8.GetBytes(line+"\n");
                            pipe.Write(data,0,data.Length);
                            pipe.Flush();
                            lock(lines) if(lines.Count>0 && lines.Peek()==line) lines.Dequeue();
                        }
                        pipe.Close();
                        if(!done)host.WaitForExit(1000);
                    }
                } catch(Exception e){Log.Info("Bridge: "+e);}
                // Retry a lost connection quickly, but back off if the host
                // is missing or fails repeatedly during startup.
                if(unchecked(Environment.TickCount-started)>=5000)delay=125;
                if(!done)Thread.Sleep(delay);
                delay=Math.Min(2500,delay*2);
            }
        }
        public static void Stop() {
            done=true;
            signal.Set();
            if(worker!=null) worker.Join(350);
        }
    }
}
