using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
namespace ExplorerFlick;
sealed record View(nint Handle,string Directory,Rect Bounds,string[] Files);
static class ShellView {
    public static View[] Read(nint includeSelection=default) {
        var output=new List<View>();
        var shellHandles=new Dictionary<nint,int>();
        object? shell=null, wins=null;
        try {
            shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application",true)!);
            wins=((dynamic)shell!).Windows();
            int count=((dynamic)wins!).Count;
            for(int i=0;i<count;i++){
                object? window=null, doc=null, folder=null,item=null, selected=null;
                try {
                    window=((dynamic)wins!).Item(i); if(window==null)continue;
                    nint h=(nint)(int)((dynamic)window).HWND;
                    if(!Win.Explorer(h)||!Win.IsWindowVisible(h)||Win.IsIconic(h))continue;
                    shellHandles[h]=shellHandles.GetValueOrDefault(h)+1;
                    doc=((dynamic)window).Document;
                    folder=((dynamic)doc!).Folder;
                    item=((dynamic)folder!).Self;
                    string path=((dynamic)item!).Path;
                    var bounds=Win.Bounds(h);
                    if(bounds.IsEmpty||!Flick.Plain(path,true))continue;
                    var files=new List<string>();
                    if(h==includeSelection){
                        selected=((dynamic)doc!).SelectedItems();
                        int n=((dynamic)selected!).Count;
                        if(n is >0 and <=50)for(int k=0;k<n;k++){
                            object? entry=null;
                            try {
                                entry=((dynamic)selected!).Item(k);
                                string f=((dynamic)entry!).Path;
                                if(!Flick.Plain(f,false) || !string.Equals(Path.GetDirectoryName(f),path.TrimEnd('\\'),StringComparison.OrdinalIgnoreCase)
                                    && !string.Equals(Path.GetDirectoryName(f),path,StringComparison.OrdinalIgnoreCase)){files.Clear();break;}
                                files.Add(f);
                            } finally {Release(entry);}
                        }
                    }
                    output.Add(new View(h,path,bounds,files.ToArray()));
                } catch(Exception ex) when(ex is COMException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException or InvalidCastException or ArgumentException) {}
                finally {Release(selected);Release(item);Release(folder);Release(doc);Release(window);}
            }
        } finally {Release(wins);Release(shell);}
        return output.Where(v=>shellHandles[v.Handle]==1).ToArray();
    }
    static void Release(object? o) {if(o!=null&&Marshal.IsComObject(o))Marshal.ReleaseComObject(o);}
}
