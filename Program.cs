using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Threading;
[assembly: AssemblyTitle("SAVITAR Display Control")]
[assembly: AssemblyDescription("Universal DDC/CI display input and picture controls")]
[assembly: AssemblyCompany("SAVITAR")]
[assembly: AssemblyProduct("SAVITAR Display Control")]
[assembly: AssemblyVersion("1.0.2.0")]
[assembly: AssemblyFileVersion("1.0.2.0")]

namespace Savitar.DisplayControl
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if(args.Length==1&&args[0]=="--diagnose")
            {
                using(MonitorService service=new MonitorService())
                {
                    service.Scan();
                    foreach(DisplayInfo d in service.Displays)
                    {
                        Console.WriteLine("Display {0} | {1} | {2} | primary={3} | identitySafe={4} | DDC={5}",d.Number,d.Name,d.SizeLabel,d.Primary,d.IdentitySafe,d.DdcResponded);
                        Console.WriteLine("  Current input: {0}; reported/observed inputs: {1}",d.LastInputKnown?Ports.Name(d.Input):"unknown",String.Join(", ",d.Inputs.Select(n=>Ports.Name(n)+" [0x"+n.ToString("X2")+"]").ToArray()));
                        foreach(Feature f in new[]{d.Brightness,d.Contrast,d.Volume})
                            Console.WriteLine("  {0}: {1}",f.Name,f.Supported?f.Value+"/"+f.Maximum+" ("+f.Percent+"%)":"unavailable");
                    }
                    return service.Displays.Count==0?1:0;
                }
            }
            if(args.Length==2&&args[0]=="--selftest")return SelfTest(args[1]);
            bool first;
            using(Mutex instance=new Mutex(true,@"Local\SAVITAR.DisplayControl.v1",out first))
            {
                if(!first){MessageBox.Show("SAVITAR Display Control is already running. Look for its icon in the Windows notification area.","SAVITAR Display Control",MessageBoxButtons.OK,MessageBoxIcon.Information);return 0;}
                Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainWindow());return 0;
            }
        }
        private static void Assert(bool ok,string test)
        {Console.WriteLine((ok?"PASS: ":"FAIL: ")+test);if(!ok)throw new Exception(test);}
        private static int SelfTest(string path)
        {
            try
            {
                Assert(Ports.Parse("(prot(monitor)vcp(02 14(60 01 02) 60(11 12 0F 12) 62))").SequenceEqual(new uint[]{17,18,15}),"VCP input capability parser isolates and deduplicates 0x60");
                Assert(Ports.Parse("(vcp(14(60 11 12) 60 62))").Count==0,"missing input value list is not guessed");
                Assert(Ports.Parse("(vcp(60(11 12").Count==0,"malformed capability string is rejected");
                Assert(Ports.Parse("(vcp(60 ( 0F 1B FF )))").SequenceEqual(new uint[]{15,27,255}),"nonstandard advertised input codes remain selectable");
                uint n;Assert(Ports.TryHex("0x1B",out n)&&n==27&&!Ports.TryHex("0x100",out n)&&!Ports.TryHex("00",out n),"manual port code validation");
                Feature f=new Feature(0x10,"Brightness"){Supported=true,Minimum=10,Maximum=210,Value=110};
                Assert(f.Percent==50&&f.AtPercent(75)==160&&f.AtPercent(-20)==10&&f.AtPercent(120)==210,"setting-range normalization and bounds");
                SettingsStore s=new SettingsStore(Path.GetFullPath(path));DisplaySettings a=s.For("ABCD"),b=s.For("ABCE");
                a.Name="My PC <monitor>";a.Ports[18]=new PortSetting{Code=18,Name="Laptop & dock",Manual=true};
                a.Presets.Add(new PicturePreset{Name="Night",Brightness=22,Contrast=60,Volume=-1});b.Name="Second display";
                string error;Assert(s.Save(out error),"local settings save: "+error);
                SettingsStore read=new SettingsStore(Path.GetFullPath(path));
                Assert(read.For("ABCD").Name==a.Name&&read.For("ABCE").Name==b.Name,"unique monitor IDs maintain independent nicknames");
                Assert(read.For("ABCD").Ports[18].Name=="Laptop & dock"&&read.For("ABCD").Ports[18].Manual,"port nickname and manual source survive restart");
                Assert(read.For("ABCD").Presets[0].Brightness==22&&read.For("ABCD").Presets[0].Volume==-1,"picture preset persists unsupported features correctly");
                read.For("ABCD").Name="Updated";Assert(read.Save(out error)&&new SettingsStore(Path.GetFullPath(path)).For("ABCD").Name=="Updated","atomic settings replacement");
                return 0;
            }catch(Exception ex){Console.WriteLine("SELFTEST ERROR: "+ex.Message);return 1;}
        }
    }
}



