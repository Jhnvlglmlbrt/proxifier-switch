using System;
using System.IO;
using System.Diagnostics;
using System.Threading;

internal sealed class ProxifierApp {
    readonly string exe;
    readonly string menuSource;
    readonly Action launch;
    readonly Func<string,bool> allowKill;
    readonly int session;
    readonly int exitTimeout;
    internal ProxifierApp(string path,string resources,Action start,Func<string,bool> confirm,int timeout) {
        exe=path;menuSource=resources;launch=start;allowKill=confirm;exitTimeout=timeout;
        using(var current=Process.GetCurrentProcess()) session=current.SessionId;
    }

    // Only the exact installed process in this interactive session may be closed.
    Process Find(bool strict) {
        var all=Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exe));
        Process selected=null;
        try {
            foreach(var p in all) {
                try {
                    if(p.HasExited)continue;
                    if(p.SessionId!=session) {
                        if(strict)throw new ApplicationException(Ui.DifferentSession);
                        continue;
                    }
                    if(!String.Equals(p.MainModule.FileName,exe,StringComparison.OrdinalIgnoreCase))
                        throw new ApplicationException(Ui.WrongPath);
                    if(selected!=null)throw new ApplicationException(Ui.Duplicates);
                    selected=p;
                }catch(InvalidOperationException){if(!p.HasExited)throw;}
                 catch(System.ComponentModel.Win32Exception){if(!p.HasExited)throw;}
            }
            return selected;
        }catch{selected=null;throw;}
        finally { foreach(var p in all) if(p!=selected)p.Dispose(); }
    }
    internal bool IsOpen(){using(var p=Find(false))return p!=null;}
    internal void EnsureClosed(){
        using(var p=Find(true)) if(p!=null)
            throw new ApplicationException(Ui.Reopened);
    }
    static void CheckPrompt(IntPtr frame,int pid) {
        if(ProxifierExit.Blocked(frame,pid))
            throw new ApplicationException(Ui.WaitingDialog);
    }
    void Close(Process p) {
        int pid=p.Id;
        if(p.HasExited)return;
        var frame=ProxifierExit.FindFrame(pid);
        if(p.HasExited)return;
        CheckPrompt(frame,pid);
        int cmd=ProxifierExit.SendExit(frame,pid,menuSource);
        if(p.WaitForExit(cmd==0?700:exitTimeout))return;
        CheckPrompt(frame,pid);
        string reason=cmd==0 ? Ui.NoMenu : Ui.NoExit;
        if(!allowKill(reason))throw new OperationCanceledException();
        if(p.HasExited)return;
        CheckPrompt(frame,pid);
        // Keep the original process object and handle across the prompt, never kill by name.
        using(var same=Find(true)) {
            if(p.HasExited)return;
            if(same==null || same.Id!=pid || same.StartTime!=p.StartTime)
                throw new ApplicationException(Ui.ProcessChanged);
            try { p.Kill(); } catch(InvalidOperationException){if(!p.HasExited)throw;}
            if(!p.WaitForExit(5000))throw new ApplicationException(Ui.NotTerminated);
        }
    }
    internal void SetOpen(bool on) {
        if(!on) {
            using(var p=Find(true)) if(p!=null)Close(p);
            Thread.Sleep(350);
            EnsureClosed();
            return;
        }
        if(IsOpen())return;
        if(!File.Exists(exe))throw new FileNotFoundException(Ui.MissingApp,exe);
        launch();
        var wait=Stopwatch.StartNew();
        while(wait.ElapsedMilliseconds<15000) {
            using(var p=Find(false)) {
                if(p!=null && !p.WaitForExit(1200) && IsOpen())return;
            }
            Thread.Sleep(200);
        }
        throw new ApplicationException(Ui.NotStarted);
    }
}
