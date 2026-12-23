using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;
using Autodesk.Navisworks.Api.Plugins;
using RobinColor;
[Plugin("EasyColorBench","RBN1")]
public class Benchmark:AddInPlugin {
    public override int Execute(params string[] a) {
        using(var log=File.CreateText(a[0])) { try {
            var d=Autodesk.Navisworks.Api.Application.ActiveDocument;
            var targets=d.Models.RootItems.SelectMany(n=>n.DescendantsAndSelf).Where(n=>n.HasGeometry && !n.Children.Any()).Take(6000).ToArray();
            int marked=new Paint(d).Change(targets,"#CC2070");
            if(marked<100) throw new Exception("Need at least 100 sample geometry items.");
            using(var form=new Palette(Path.Combine(Path.GetDirectoryName(a[0]),"bench-prefs.txt"))) {
                form.Show();Application.DoEvents();
                var activate=typeof(Form).GetMethod("OnActivated",BindingFlags.NonPublic|BindingFlags.Instance);
                Func<Action,double[]> times=op=>Enumerable.Range(0,6).Select(i=>{var w=Stopwatch.StartNew();op();return w.Elapsed.TotalMilliseconds;}).Skip(1).OrderBy(x=>x).ToArray();
                int pos=0;
                var select=times(()=>{d.CurrentSelection.CopyFrom(new[]{targets[pos++]});Application.DoEvents();});
                var focus=times(()=>{activate.Invoke(form,new object[]{EventArgs.Empty});Application.DoEvents();});
                log.WriteLine("colored={0}; selection+message-pump median/max={1:F2}/{2:F2} ms; activation callback+message-pump median/max={3:F2}/{4:F2} ms",marked,select[2],select[4],focus[2],focus[4]);
                form.Close();
            }
            return 0;
        } catch(Exception ex){log.WriteLine(ex);return 1;} }
    }
}
