using System;
using System.IO;
using Autodesk.Navisworks.Api.Automation;
class BenchRun {
    [STAThread] static int Main(string[] a){
        using(var app=new NavisworksApplication()){
            app.DisableProgress(); app.AddPluginAssembly(Path.GetFullPath("Bench.dll"));
            app.OpenFile(Path.GetFullPath(a[0]));
            return app.ExecuteAddInPlugin("EasyColorBench.RBN1",Path.GetFullPath("bench.log"));
        }
    }
}
