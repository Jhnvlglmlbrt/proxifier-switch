using System;
using System.Windows.Forms;
using System.Threading;
sealed class Fixture : Form {
    string mode;
    Fixture(string mode){
        this.mode=mode;Text="Test - Proxifier";
        if(mode=="menu"){
            Menu=new MainMenu();
            var file=Menu.MenuItems.Add("&File");
            file.MenuItems.Add("E&xit",delegate{Application.ExitThread();});
        }
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x10){ Hide();return; }
        if(m.Msg==0x111 && m.WParam.ToInt32()==0x803f) {
            if(mode=="normal")Application.ExitThread();
            if(mode=="dialog")Enabled=false;
            return;
        }
        base.WndProc(ref m);
    }
    [STAThread] static void Main(string[] args){
        using(var form=new Fixture(args[0])){
            var h=form.Handle;
            using(var t=new System.Windows.Forms.Timer{Interval=22000}){
                t.Tick+=delegate{Application.ExitThread();};t.Start();
                using(var evt=EventWaitHandle.OpenExisting(args[1]))evt.Set();
                Application.Run();
            }
        }
    }
}
