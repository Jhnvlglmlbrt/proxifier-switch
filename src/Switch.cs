using System;
using System.Drawing;
using System.Windows.Forms;
using System.ServiceProcess;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Reflection;
using System.IO;

[assembly:AssemblyVersion("1.2.1.0")]
[assembly:AssemblyTitle("Proxifier Switch")]
[assembly:AssemblyDescription("Stop and restart Proxifier and its driver before and after playing Apex Legends.")]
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
  Text="Proxifier Switch 1.2.1"; FormBorderStyle=FormBorderStyle.FixedSingle;
  MaximizeBox=false; StartPosition=FormStartPosition.CenterScreen;
  ClientSize=new Size(472,302); BackColor=Color.FromArgb(246,248,252);
  Line("PROXIFIER   /   СЕТЕВОЙ ДРАЙВЕР",16,25,13,muted,true);
  state=Line("Проверка…",44,48,30,ink,true);
  hint=Line("",95,85,15,muted);
  start=ActionButton("Запустить",24,Color.FromArgb(31,96,206),true);
  stop=ActionButton("Остановить",244,Color.FromArgb(179,55,49),false);
  stamp=Line("",252,32,13,muted);
  using(var g=CreateGraphics()) Scale(new SizeF(g.DpiX/96f,g.DpiY/96f));
  timer.Interval=2000; timer.Tick+=delegate{Poll();};
  Shown+=delegate{Poll();timer.Start();};
  FormClosed+=delegate{timer.Dispose();};
  FormClosing+=delegate(object o,FormClosingEventArgs e){if(busy && e.CloseReason==CloseReason.UserClosing)e.Cancel=true;};
 }
 static string Explain(Exception e){
  var w=e.GetBaseException() as Win32Exception;
  if(w==null)return e.GetBaseException().Message;
  if(w.NativeErrorCode==1060)return "Драйвер ProxifierDrv не установлен.";
  if(w.NativeErrorCode==5)return "Нет доступа. Открой приложение от имени администратора.";
  return w.Message+" ("+w.NativeErrorCode+")";
 }
 public void Display(ServiceControllerStatus s,bool open){
  bool run=s==ServiceControllerStatus.Running, off=s==ServiceControllerStatus.Stopped;
  state.Text=run?"Драйвер работает":off?"Драйвер остановлен":s==ServiceControllerStatus.StartPending?"Запуск…":s==ServiceControllerStatus.StopPending?"Остановка…":"Состояние: "+s;
  state.ForeColor=run?Color.FromArgb(0,122,87):ink;
  start.Enabled=off||(run&&!open);stop.Enabled=run||(off&&open);
  hint.Text=(open?"Proxifier открыт. ":"Proxifier закрыт. ")+(run&&open?"При остановке приложение закроется, затем отключится драйвер. Трафик может пойти напрямую.":off&&!open?"После игры нажми «Запустить», чтобы включить драйвер и открыть Proxifier.":run?"«Запустить» откроет приложение. «Остановить» отключит драйвер.":off?"«Остановить» закроет приложение.":"Ожидание ответа Windows…");
 }
 static readonly string Exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"Proxifier\Proxifier.exe");
 static void Launch(){
  var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe");
  using(Process.Start(new ProcessStartInfo(path,"\""+Exe+"\""){UseShellExecute=false})){}
 }
 bool ConfirmStop(string reason){
  if(InvokeRequired)return (bool)Invoke(new Func<string,bool>(ConfirmStop),reason);
  return MessageBox.Show(this,reason+"\n\nЗавершить Proxifier принудительно и остановить драйвер?\nНесохранённые изменения могут потеряться, а трафик может пойти напрямую.",
   Text,MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
 }
 public void Poll(){
  if(busy)return;
  try{
   using(var svc=new ServiceController(Driver))Display(svc.Status,client.IsOpen());
  }catch(Exception e){state.Text="Статус недоступен";state.ForeColor=ink;hint.Text=Explain(e);start.Enabled=stop.Enabled=false;}
  stamp.Text=Driver+"     •     Проверено в "+DateTime.Now.ToString("HH:mm:ss");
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
  state.Text=on?"Запуск…":"Остановка…";hint.Text=on?"Включаю драйвер и открываю Proxifier…":"Закрываю Proxifier и останавливаю драйвер…";
  try{
   await Task.Run(delegate{
    if(on&&!File.Exists(Exe))throw new FileNotFoundException("Не найден "+Exe);
    Sequence(on,client.SetOpen,DriverState);
    using(var check=new ServiceController(Driver)){
     if(check.Status!=(on?ServiceControllerStatus.Running:ServiceControllerStatus.Stopped) || client.IsOpen()!=on)
      throw new ApplicationException("Приложение и драйвер оказались в разных состояниях. Сверь статус в окне Switch.");
    }
   });
  }catch(OperationCanceledException){} catch(Exception e){MessageBox.Show(this,Explain(e),Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
  finally{busy=false;Poll();}
 }
}
