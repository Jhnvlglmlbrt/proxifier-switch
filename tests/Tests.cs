using System;
using System.IO;
using System.Diagnostics;
using System.ServiceProcess;
using System.Threading;
using System.Windows.Forms;
using System.Linq;
class Tests {
    static readonly string fixture=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PxsTrayFixture12.exe");
    static readonly string source=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"Proxifier\Proxifier.exe");
    static int passed=0;
    static Process host;
    static void Check(bool state,string note){
        if(!state)throw new Exception("FAILED: "+note);
        Console.WriteLine("OK "+note);passed++;
    }
    static void Spawn(string mode) {
        string name="FixtureReady"+Guid.NewGuid().ToString("N");
        using(var ready=new EventWaitHandle(false,EventResetMode.AutoReset,name)){
            host=Process.Start(new ProcessStartInfo(fixture,mode+" "+name){UseShellExecute=false,CreateNoWindow=true});
            if(!ready.WaitOne(4500))throw new Exception("Fixture not ready");
        }
    }
    static void DisposeFixture(){
        if(host==null)return;
        if(!host.HasExited){host.Kill();host.WaitForExit(3000);}
        host.Dispose();host=null;
    }
    static void Case(string name, Action test){
        try{test();}
        catch(Exception e){Console.WriteLine(name+" "+e);Environment.ExitCode=1;}
        finally{DisposeFixture();}
    }
    [STAThread] static void Main(){
        Application.EnableVisualStyles();
        // Only the menu resources of Proxifier Standard 4.14 are read from disk.
        // Every start/exit target is the test fixture. No Windows service is queried or changed.
        if(!File.Exists(source)){
            Console.Error.WriteLine("The tests require Proxifier Standard 4.14 for the File > Exit menu resource.");
            Console.Error.WriteLine("Expected file: "+source);
            Environment.ExitCode=1;return;
        }
        Console.WriteLine("Resource version "+FileVersionInfo.GetVersionInfo(source).FileVersion);
        Case("resources",delegate{
            Check(ProxifierExit.ResourceExit(source)==0x803f,"Verified File / Exit on installed 4.14 resources (0x803f)");
            Check(ProxifierExit.ResourceExit(fixture)==0,"Absent resource does not invent an exit command");
        });
        Case("buttons",delegate{
            using(var f=new SwitchWindow()){
                var buttons=f.Controls.OfType<Button>().ToArray();
                foreach(bool open in new[]{true,false})foreach(int s in new[]{1,4,2,3}){
                    f.Display((ServiceControllerStatus)s,open);
                    Check(buttons[0].Enabled==(s==1||s==4&&!open) && buttons[1].Enabled==(s==4||s==1&&open),"button matrix "+open+" "+s);
                }
            }
        });
        Case("regression",delegate{
            Spawn("normal");
            bool oldSent=Legacy.RequestExit(host.Id);
            if(!oldSent)host.CloseMainWindow();
            Check(!oldSent && !host.WaitForExit(600),"1.1 cannot close this hidden test window");
            var app=new ProxifierApp(fixture,source,delegate{},delegate{throw new Exception("force should not be needed");},2200);
            app.SetOpen(false);
            Check(host.HasExited && host.ExitCode==0,"1.2.1 closes the same process via Exit with exit code 0");
        });
        Case("round trip",delegate{
            bool driver=false;int count=0;
            var app=new ProxifierApp(fixture,source,delegate{if(!driver)throw new Exception("Launched before driver");Spawn("normal");count++;},delegate{throw new Exception("unexpected force");},2200);
            Action<bool> driverStub=delegate(bool on){if(!on && app.IsOpen())throw new Exception("stopped too early");driver=on;};
            SwitchWindow.Sequence(true,app.SetOpen,driverStub);
            Check(driver && app.IsOpen() && host.MainWindowHandle==IntPtr.Zero,"test driver + hidden tray fixture started");
            app.SetOpen(true);
            Check(count==1,"repeat start does not duplicate process");
            int first=host.Id;
            SwitchWindow.Sequence(false,app.SetOpen,driverStub);
            Check(host.HasExited && !app.IsOpen() && !driver,"hidden window without a menu exits before driver stop");
            DisposeFixture();
            SwitchWindow.Sequence(true,app.SetOpen,driverStub);
            Check(driver && app.IsOpen() && first!=host.Id && count==2,"restart has new process ID after driver start");
            SwitchWindow.Sequence(false,app.SetOpen,driverStub);
            Check(!driver && host.HasExited,"second cycle");
        });
        Case("normal menu",delegate{
            Spawn("menu");
            var app=new ProxifierApp(fixture,fixture,delegate{},delegate{throw new Exception("unexpected force");},1800);
            app.SetOpen(false);
            Check(host.HasExited,"fallback to native menu");
        });
        Case("timeout",delegate{
            Spawn("ignore");bool allow=false,driver=true;int asked=0;
            var app=new ProxifierApp(fixture,source,delegate{},delegate{asked++;return allow;},350);
            try {SwitchWindow.Sequence(false,app.SetOpen,x=>driver=x);throw new Exception("Did not cancel");}catch(OperationCanceledException){}
            Check(driver && !host.HasExited && asked==1,"declining termination keeps fixture and simulated driver running");
            allow=true;SwitchWindow.Sequence(false,app.SetOpen,x=>driver=x);
            Check(!driver && host.HasExited && asked==2,"confirmed termination of test fixture before mock driver stop");
        });
        Case("modal",delegate{
            Spawn("dialog");bool called=false,driver=true;
            var app=new ProxifierApp(fixture,source,delegate{},delegate{called=true;return true;},450);
            bool error=false;
            try{SwitchWindow.Sequence(false,app.SetOpen,x=>driver=x);}catch(ApplicationException e){error=e.Message.Contains("диалог");}
            Check(error && driver && !called && !host.HasExited,"disabled frame blocks force and driver change");
        });
        Case("driver failure",delegate{
            bool called=false;
            try {SwitchWindow.Sequence(true,delegate{called=true;},delegate{throw new ApplicationException();});}catch(ApplicationException){}
            Check(!called,"driver failure blocks launch");
        });
        Case("path",delegate{
            Spawn("ignore");
            var app=new ProxifierApp(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"other",Path.GetFileName(fixture)),source,delegate{},delegate{return true;},100);
            bool blocked=false;
            try{app.SetOpen(false);}catch(ApplicationException){blocked=true;}
            Check(blocked && !host.HasExited,"same name, different path not terminated");
        });
        Console.WriteLine("Passed "+passed);
    }
}
