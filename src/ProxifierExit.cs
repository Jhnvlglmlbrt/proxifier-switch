using System;
using System.Text;
using System.Runtime.InteropServices;
using System.ComponentModel;

internal static class ProxifierExit {
    private delegate bool Visitor(IntPtr h, IntPtr param);
    [DllImport("user32.dll")] static extern bool EnumWindows(Visitor f, IntPtr param);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint which);
    [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int max);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int max);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")] static extern IntPtr GetMenu(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetSubMenu(IntPtr h, int index);
    [DllImport("user32.dll")] static extern int GetMenuItemCount(IntPtr menu);
    [DllImport("user32.dll")] static extern int GetMenuItemID(IntPtr menu, int index);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetMenuString(IntPtr menu, int index, StringBuilder s, int max, uint flags);
    [DllImport("user32.dll",SetLastError=true,CharSet=CharSet.Unicode)] static extern bool PostMessage(IntPtr h, uint message, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern IntPtr LoadLibraryEx(string path, IntPtr file, uint flags);
    [DllImport("kernel32.dll")] static extern bool FreeLibrary(IntPtr module);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr LoadMenu(IntPtr module, IntPtr name);
    [DllImport("user32.dll")] static extern bool DestroyMenu(IntPtr menu);

    static int FileExit(IntPtr menu) {
        if(menu==IntPtr.Zero) return 0;
        var file=GetSubMenu(menu,0);
        if(file==IntPtr.Zero) return 0;
        int n=GetMenuItemCount(file);
        for(int i=n-1;i>=0;i--) {
            int id=GetMenuItemID(file,i);
            if(id<=0 || id>=65535) continue;
            var text=new StringBuilder(256);
            GetMenuString(file,i,text,text.Capacity,0x400);
            string label=text.ToString().Replace("&","").Split('\t')[0].Trim().TrimEnd('.','…').ToLowerInvariant();
            if(label=="exit" || label=="quit" || label=="выход" || label=="выйти" || label=="exit proxifier") return id;
        }
        return 0;
    }

    // The main frame's File menu is resource 128 in Standard 4.14.
    // Resource 7 is a different menu. Never infer an exit ID from WM_CLOSE.
    internal static int ResourceExit(string exe) {
        var module=LoadLibraryEx(exe,IntPtr.Zero,0x22); // data and image resources only
        if(module==IntPtr.Zero) return 0;
        try {
            var menu=LoadMenu(module,(IntPtr)128);
            if(menu==IntPtr.Zero) return 0;
            try { return FileExit(menu); }
            finally { DestroyMenu(menu); }
        } finally { FreeLibrary(module); }
    }

    internal static bool Belongs(IntPtr hwnd,int pid) {
        int owner;
        return hwnd!=IntPtr.Zero && GetWindowThreadProcessId(hwnd,out owner)!=0 && owner==pid;
    }
    internal static bool Blocked(IntPtr frame,int pid) {
        if(Belongs(frame,pid) && !IsWindowEnabled(frame)) return true;
        bool dialog=false;
        EnumWindows(delegate(IntPtr h,IntPtr ignored) {
            if(!Belongs(h,pid) || !IsWindowVisible(h)) return true;
            var c=new StringBuilder(256);
            GetClassName(h,c,c.Capacity);
            if(c.ToString()=="#32770") dialog=true;
            return !dialog;
        },IntPtr.Zero);
        return dialog;
    }

    // A tray window may be hidden and an MFC menu bar may have no attached HMENU.
    internal static IntPtr FindFrame(int pid) {
        int best=0;
        IntPtr frame=IntPtr.Zero;
        EnumWindows(delegate(IntPtr h,IntPtr ignored) {
            if(!Belongs(h,pid) || GetWindow(h,4)!=IntPtr.Zero) return true;
            var s=new StringBuilder(256);
            GetClassName(h,s,s.Capacity);
            string cls=s.ToString();
            if(cls=="#32770" || cls=="#32768") return true;
            int style=GetWindowLong(h,-16);
            bool caption=(style & 0x00c00000)==0x00c00000;
            bool thick=(style & 0x00040000)!=0;
            bool appClass=cls.StartsWith("Afx:",StringComparison.OrdinalIgnoreCase) || cls.IndexOf("Proxifier",StringComparison.OrdinalIgnoreCase)>=0;
            s.Clear(); GetWindowText(h,s,s.Capacity);
            bool title=s.ToString().IndexOf("Proxifier",StringComparison.OrdinalIgnoreCase)>=0;
            bool menu=FileExit(GetMenu(h))>0;
            if(!menu && !(caption && (appClass || title || thick))) return true;
            int rank=(menu?40:0)+(thick?12:0)+(title?8:0)+(appClass?4:0)+(caption?2:0);
            if(rank>best) { best=rank;frame=h; }
            return true;
        },IntPtr.Zero);
        return frame;
    }
    internal static int SendExit(IntPtr h,int pid,string exe) {
        if(!Belongs(h,pid))return 0;
        int command=ResourceExit(exe);
        if(command==0) command=FileExit(GetMenu(h));
        if(command==0 || !Belongs(h,pid))return 0;
        if(!PostMessage(h,0x0111,(IntPtr)command,IntPtr.Zero)) {
            int error=Marshal.GetLastWin32Error();
            if(error==5) throw new ApplicationException("Windows отклонила команду выхода из Proxifier. Драйвер не изменён.");
            throw new Win32Exception(error);
        }
        return command;
    }
}
