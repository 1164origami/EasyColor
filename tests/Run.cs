using System;
using System.IO;
using Autodesk.Navisworks.Api.Automation;
class Run {
 [STAThread] static void Main(string[] a) {
 using(var app=new NavisworksApplication()){
 app.DisableProgress();
 app.AddPluginAssembly(Path.GetFullPath("Check.dll"));
 app.OpenFile(a[0]);
 string log=Path.GetFullPath("log.txt");
 if(app.ExecuteAddInPlugin("RobinCheck.RBN1",log,Path.GetFullPath(a[0]))!=0) Environment.ExitCode=1;
 else {
     app.OpenFile(Path.GetFullPath("log.nwd"));
     Environment.ExitCode=app.ExecuteAddInPlugin("RobinCheck.RBN1",log,Path.GetFullPath("log.nwd"),"again");
 }
 }
 }
}
