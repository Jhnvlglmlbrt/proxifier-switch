using System;using System.Text;using System.Runtime.InteropServices;internal static class Legacy { delegate bool Visitor(IntPtr h,IntPtr data);
 [DllImport("user32.dll")] static extern bool EnumWindows(Visitor v,IntPtr data);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll")] static extern IntPtr GetMenu(IntPtr h);
 [DllImport("user32.dll")] static extern IntPtr GetSubMenu(IntPtr h,int i);
 [DllImport("user32.dll")] static extern int GetMenuItemCount(IntPtr h);
 [DllImport("user32.dll")] static extern int GetMenuItemID(IntPtr h,int i);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetMenuString(IntPtr h,int i,StringBuilder b,int n,uint flags);
 [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
 public static bool RequestExit(int id){
  bool sent=false;
  EnumWindows(delegate(IntPtr h,IntPtr data){
   int pid;GetWindowThreadProcessId(h,out pid);if(pid!=id)return true;
   var bar=GetMenu(h);if(bar==IntPtr.Zero)return true;
   for(int k=0;k<GetMenuItemCount(bar);k++){
    var m=GetSubMenu(bar,k);if(m==IntPtr.Zero)continue;
    for(int j=0;j<GetMenuItemCount(m);j++){
     var label=new StringBuilder(256);
     GetMenuString(m,j,label,256,0x400);
     string name=label.ToString().Replace("&","").Split('\t')[0].Trim().ToLowerInvariant();
     int command=GetMenuItemID(m,j);
     if(command>0&&(name=="exit"||name=="выход"||name=="exit proxifier"||name=="quit")){
      sent=PostMessage(h,0x111,(IntPtr)command,IntPtr.Zero);
      if(sent)return false;
     }
    }
   }
   return true;
  },IntPtr.Zero);
  return sent;
 }
}
