using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
namespace ExplorerFlick;
static class Win {
    internal const int MouseLL=14, Down=0x201, Up=0x202, Move=0x200, Alt=0x12, Shift=0x10, Esc=0x1B;
    internal const int ExStyle=-20; internal const long Tool=0x80, Transparent=0x20, NoActivate=0x08000000;
    [StructLayout(LayoutKind.Sequential)] internal struct P {internal int X,Y;}
    [StructLayout(LayoutKind.Sequential)] internal struct R {internal int Left,Top,Right,Bottom;}
    [StructLayout(LayoutKind.Sequential)] internal struct Mouse {internal P Pos; internal uint Data, Flags, Time; internal nint Extra;}
    internal delegate nint Hook(int n,nint w,nint l);
    [DllImport("user32.dll",SetLastError=true)] internal static extern nint SetWindowsHookEx(int id,Hook proc,nint mod,uint tid);
    [DllImport("user32.dll")] internal static extern bool UnhookWindowsHookEx(nint h);
    [DllImport("user32.dll")] internal static extern nint CallNextHookEx(nint h,int n,nint w,nint l);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] internal static extern nint GetModuleHandle(string? name);
    [DllImport("user32.dll")] internal static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] internal static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] internal static extern nint WindowFromPoint(P pt);
    [DllImport("user32.dll")] internal static extern nint GetAncestor(nint h,uint f);
    [DllImport("user32.dll")] internal static extern bool IsWindowVisible(nint h);
    [DllImport("user32.dll")] internal static extern bool IsIconic(nint h);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern int GetClassName(nint h,StringBuilder s,int len);
    [DllImport("user32.dll")] internal static extern bool GetWindowRect(nint h,out R r);
    [DllImport("dwmapi.dll")] internal static extern int DwmGetWindowAttribute(nint h,uint attribute,out R rect,int size);
    [DllImport("user32.dll")] internal static extern int GetSystemMetrics(int n);
    [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")] internal static extern nint GetStyle(nint h,int n);
    [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW")] internal static extern nint SetStyle(nint h,int n,nint v);
    [DllImport("user32.dll")] internal static extern bool SetWindowPos(nint h,nint after,int x,int y,int w,int ht,uint flags);
    [StructLayout(LayoutKind.Sequential)] struct MonitorInfo {public uint Size;public R Monitor,Work;public uint Flags;}
    [DllImport("user32.dll")] static extern nint MonitorFromPoint(P p,uint flags);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool GetMonitorInfo(nint h,ref MonitorInfo info);
    internal static Rect MonitorBounds(Point p){
        var h=MonitorFromPoint(new P{X=(int)p.X,Y=(int)p.Y},2);
        var data=new MonitorInfo{Size=(uint)Marshal.SizeOf<MonitorInfo>()};
        if(h!=0&&GetMonitorInfo(h,ref data)){
            var r=data.Monitor;
            return new Rect(r.Left,r.Top,r.Right-r.Left,r.Bottom-r.Top);
        }
        return new Rect(GetSystemMetrics(76),GetSystemMetrics(77),GetSystemMetrics(78),GetSystemMetrics(79));
    }
    [DllImport("user32.dll")] internal static extern bool GetCursorPos(out P p);
    internal static nint RootAt(Point p)=>GetAncestor(WindowFromPoint(new P{X=(int)p.X,Y=(int)p.Y}),2);
    internal static void StyleOverlay(nint h)=>SetStyle(h,ExStyle,(nint)((long)GetStyle(h,ExStyle)|Tool|Transparent|NoActivate));
    internal static bool Pressed(int k)=>(GetAsyncKeyState(k)&0x8000)!=0;
    internal static bool Explorer(nint h) {
        var s=new StringBuilder(80);
        return h!=0&&GetClassName(h,s,s.Capacity)!=0&&s.ToString() is "CabinetWClass" or "ExploreWClass";
    }
    internal static Rect Bounds(nint h) {
        if(DwmGetWindowAttribute(h,9,out var r,16)!=0&&!GetWindowRect(h,out r))return Rect.Empty;
        return r.Right>r.Left&&r.Bottom>r.Top?new Rect(r.Left,r.Top,r.Right-r.Left,r.Bottom-r.Top):Rect.Empty;
    }
}
