using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace ExplorerFlick;
static class FileVisual {
    [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)] struct Info {
        public nint Icon; public int Index; public uint Attr;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string Name;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)] public string Type;
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern nint SHGetFileInfo(string path,uint attributes,out Info data,uint size,uint flags);
    [DllImport("user32.dll")] static extern bool DestroyIcon(nint h);
    public static ImageSource? Icon(string file) {
        try {
            if(SHGetFileInfo("file"+System.IO.Path.GetExtension(file),0x80,out var info,(uint)Marshal.SizeOf<Info>(),0x100|0x10)==0||info.Icon==0)return null;
            try {var b=Imaging.CreateBitmapSourceFromHIcon(info.Icon,Int32Rect.Empty,BitmapSizeOptions.FromWidthAndHeight(36,36));b.Freeze();return b;}
            finally {DestroyIcon(info.Icon);}
        } catch {return null;}
    }
    public static FrameworkElement Badge(ImageSource? icon,int count) {
        var grid=new Grid{Width=56,Height=52};
        if(icon!=null)grid.Children.Add(new Image{Source=icon,Width=33,Height=33,Effect=new DropShadowEffect{Color=Colors.Black,BlurRadius=12,Opacity=.58,ShadowDepth=2}});
        else grid.Children.Add(new TextBlock{Text="▤",Foreground=Brushes.White,FontWeight=FontWeights.Bold,FontSize=30,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center});
        if(count>1)grid.Children.Add(new Border{CornerRadius=new CornerRadius(10),Padding=new Thickness(5,1,5,2),Background=new SolidColorBrush(Color.FromRgb(39,99,185)),VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Right,
            Child=new TextBlock{Text=count.ToString(),Foreground=Brushes.White,FontWeight=FontWeights.Bold,FontSize=12}});
        return grid;
    }
}
