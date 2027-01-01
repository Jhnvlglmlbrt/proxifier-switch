using System;
using System.Drawing;
using System.Windows.Forms;
using System.ServiceProcess;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Reflection;
using System.IO;

[assembly:AssemblyVersion("1.3.0.0")]
[assembly:AssemblyTitle("Proxifier Switch")]
#if RUSSIAN
[assembly:AssemblyDescription("Остановка и запуск Proxifier и его драйвера до и после игры в Apex Legends.")]
#else
[assembly:AssemblyDescription("Stop and restart Proxifier and its driver before and after playing Apex Legends.")]
#endif
public class SwitchWindow : Form {
 const string Driver="ProxifierDrv";
 Color ink=Color.FromArgb(25,36,55), muted=Color.FromArgb(85,101,123);
 Label state, hint, stamp;
 Button start, stop;
 Timer timer=new Timer();
 bool busy;
 [STAThread] public static void Main(){
  Application.EnableVisualStyles();
  Application.Run(new SwitchWindow());
 }
 Label Line(string s,int y,int h,float size,Color c,bool bold=false){
  var l=new Label{Text=s,Bounds=new Rectangle(24,y,424,h),Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel),ForeColor=c,TextAlign=ContentAlignment.MiddleLeft};
  Controls.Add(l); return l;
 }
 Button ActionButton(string s,int x,Color c,bool on){
  var b=new Button{Text=s,Bounds=new Rectangle(x,194,204,46),FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",16,FontStyle.Bold,GraphicsUnit.Pixel),Cursor=Cursors.Hand};
  b.FlatAppearance.BorderSize=0;
  b.EnabledChanged+=delegate{ b.BackColor=b.Enabled?c:Color.FromArgb(221,227,235); b.ForeColor=Color.White; };
  b.Enabled=false;
  b.Click+=delegate{Change(on);}; Controls.Add(b);return b;
 }
 readonly ProxifierApp client;
 public SwitchWindow(){
  client=new ProxifierApp(Exe,Exe,Launch,ConfirmStop,8000);
  var appIcon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  if(appIcon!=null){
   Icon=appIcon;
   Disposed+=delegate{appIcon.Dispose();};
  }
  AutoScaleMode=AutoScaleMode.None;
  Text="Proxifier Switch 1.3.0"; FormBorderStyle=FormBorderStyle.FixedSingle;
  MaximizeBox=false; StartPosition=FormStartPosition.CenterScreen;
  ClientSize=new Size(472,302); BackColor=Color.FromArgb(246,248,252);
  Line(Ui.DriverLabel,16,25,13,muted,true);
  state=Line(Ui.Checking,44,48,30,ink,true);
  hint=Line("",95,85,15,muted);
  start=ActionButton(Ui.Start,24,Color.FromArgb(31,96,206),true);
  stop=ActionButton(Ui.Stop,244,Color.FromArgb(179,55,49),false);
  stamp=Line("",252,32,13,muted);
  using(var g=CreateGraphics()) Scale(new SizeF(g.DpiX/96f,g.DpiY/96f));
  timer.Interval=2000; timer.Tick+=delegate{Poll();};
  Shown+=delegate{Poll();timer.Start();};
  FormClosed+=delegate{timer.Dispose();};
  FormClosing+=delegate(object o,FormClosingEventArgs e){if(busy && e.CloseReason==CloseReason.UserClosing)e.Cancel=true;};
 }
 internal static string Explain(Exception e) {
  // Exception.Message can be in the Windows display language. Map known failures
  // locally and keep a diagnostic code for other system errors.
  Exception root = e.GetBaseException();
  var w = root as Win32Exception;
  if(w!=null) {
   string number = w.NativeErrorCode.ToString(System.Globalization.CultureInfo.InvariantCulture);
   switch(w.NativeErrorCode) {
    case 2: case 3: return Ui.MissingFile+" ("+number+")";
    case 5: return Ui.AccessDenied;
    case 1058: return Ui.ServiceDisabled;
    case 1060: return Ui.MissingDriver;
    case 1053: case 1460: return Ui.Timeout;
    case 1052: case 1061: case 1062: return Ui.UnavailableNow+" ("+number+")";
    default: return Ui.WindowsError+" "+number+".";
   }
  }
  if(root is System.ServiceProcess.TimeoutException || root is System.TimeoutException)return Ui.Timeout;
  if(root is UnauthorizedAccessException)return Ui.AccessDenied;
  var missing=root as FileNotFoundException;
  if(missing!=null)return missing.FileName==null?Ui.MissingFile:Ui.MissingApp+"\n"+missing.FileName;
  if(root.GetType()==typeof(ApplicationException))return root.Message;
  return Ui.Unexpected+" 0x"+root.HResult.ToString("X8")+".";
 }
 static string DriverText(ServiceControllerStatus s) {
  switch(s) {
   case ServiceControllerStatus.Running:return Ui.Running;
   case ServiceControllerStatus.Stopped:return Ui.Stopped;
   case ServiceControllerStatus.StartPending:return Ui.Starting;
   case ServiceControllerStatus.StopPending:return Ui.Stopping;
   case ServiceControllerStatus.ContinuePending:return Ui.Resuming;
   case ServiceControllerStatus.PausePending:return Ui.Pausing;
   case ServiceControllerStatus.Paused:return Ui.Paused;
   default:return Ui.Unavailable;
  }
 }
 internal void MarkChecked(DateTime t){
  stamp.Text=Driver+"     •     "+Ui.Checked+" "+t.ToString("HH:mm:ss",System.Globalization.CultureInfo.InvariantCulture);
 }
 internal void DisplayError(Exception e) {
  state.Text=Ui.Unavailable;
  state.ForeColor=Color.FromArgb(156,48,42);
  hint.Text=Explain(e);
  start.Enabled=stop.Enabled=false;
 }
 public void Display(ServiceControllerStatus s,bool open){
  bool run=s==ServiceControllerStatus.Running, off=s==ServiceControllerStatus.Stopped;
  state.Text=DriverText(s);
  state.ForeColor=run?Color.FromArgb(0,122,87):ink;
  start.Enabled=off||(run&&!open);
  stop.Enabled=run||(off&&open);
  string next=run?(open?Ui.BothOn:Ui.DriverOnly):off?(open?Ui.AppOnly:Ui.BothOff):Ui.Waiting;
  hint.Text=(open?Ui.Open:Ui.Closed)+" "+next;
 }
 static readonly string Exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"Proxifier\Proxifier.exe");
 static void Launch(){
  var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe");
  using(Process.Start(new ProcessStartInfo(path,"\""+Exe+"\""){UseShellExecute=false})){}
 }
 bool ConfirmStop(string reason){
  if(InvokeRequired)return (bool)Invoke(new Func<string,bool>(ConfirmStop),reason);
  using(var dialog=SwitchDialog.ForConfirmation(reason))
   return dialog.ShowDialog(this)==DialogResult.Yes;
 }
 public void Poll(){
  if(busy)return;
  try{
   using(var svc=new ServiceController(Driver))Display(svc.Status,client.IsOpen());
  }catch(Exception e){DisplayError(e);}
  MarkChecked(DateTime.Now);
 }
 public static void Sequence(bool on,Action<bool> app,Action<bool> driver){
  if(!on)app(false);
  driver(on);
  if(on)app(true);
 }
 void DriverState(bool on){
  using(var svc=new ServiceController(Driver)){
   var target=on?ServiceControllerStatus.Running:ServiceControllerStatus.Stopped;
   if(svc.Status==target)return;
   if(on)svc.Start();else {client.EnsureClosed();svc.Stop();}
   svc.WaitForStatus(target,TimeSpan.FromSeconds(15));
  }
 }
 async void Change(bool on){
  if(busy)return;
  busy=true;start.Enabled=stop.Enabled=false;
  state.Text=on?Ui.Starting:Ui.Stopping;
  state.ForeColor=ink;
  hint.Text=on?Ui.BusyStart:Ui.BusyStop;
  try{
   await Task.Run(delegate{
    if(on&&!File.Exists(Exe))throw new FileNotFoundException(Ui.MissingApp,Exe);
    Sequence(on,client.SetOpen,DriverState);
    using(var check=new ServiceController(Driver)){
     if(check.Status!=(on?ServiceControllerStatus.Running:ServiceControllerStatus.Stopped) || client.IsOpen()!=on)
      throw new ApplicationException(Ui.Mismatch);
    }
   });
  }catch(OperationCanceledException){} catch(Exception e){
   using(var dialog=new SwitchDialog(on?Ui.ErrorStart:Ui.ErrorStop,Explain(e),false))
    dialog.ShowDialog(this);
  }
  finally{busy=false;Poll();}
 }
}
