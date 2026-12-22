using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

namespace Savitar.DisplayControl
{
    internal static class Ports
    {
        internal static readonly uint[] Common = {1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18};
        internal static string Name(uint n)
        {
            switch(n)
            {
                case 0x01: return "VGA 1"; case 0x02: return "VGA 2";
                case 0x03: return "DVI 1"; case 0x04: return "DVI 2";
                case 0x05: return "Composite 1"; case 0x06: return "Composite 2";
                case 0x07: return "S-Video 1"; case 0x08: return "S-Video 2";
                case 0x09: return "Tuner 1"; case 0x0A: return "Tuner 2";
                case 0x0B: return "Tuner 3"; case 0x0C: return "Component 1";
                case 0x0D: return "Component 2"; case 0x0E: return "Component 3";
                case 0x0F: return "DisplayPort 1"; case 0x10: return "DisplayPort 2";
                case 0x11: return "HDMI 1"; case 0x12: return "HDMI 2";
                default: return "Input 0x" + n.ToString("X2");
            }
        }
        internal static List<uint> Parse(string caps)
        {
            List<uint> found = new List<uint>();
            if (String.IsNullOrWhiteSpace(caps)) return found;
            // Limit the search to a top-level VCP token (not a model or a value list).
            Match head = Regex.Match(caps, @"(?i)\bvcp\s*\(");
            if (!head.Success) return found;
            int cursor = head.Index + head.Length, depth = 1;
            while (cursor < caps.Length && depth > 0)
            {
                char c = caps[cursor];
                if(c == '(') { depth++; cursor++; continue; }
                if(c == ')') { depth--; cursor++; continue; }
                if(depth == 1 && Uri.IsHexDigit(c))
                {
                    int start = cursor;
                    while(cursor < caps.Length && Uri.IsHexDigit(caps[cursor])) cursor++;
                    if(caps.Substring(start, cursor-start).Equals("60", StringComparison.OrdinalIgnoreCase))
                    {
                        while(cursor < caps.Length && Char.IsWhiteSpace(caps[cursor])) cursor++;
                        if(cursor >= caps.Length || caps[cursor] != '(') continue;
                        int end = caps.IndexOf(')', cursor+1);
                        if(end < 0) break;
                        foreach(Match m in Regex.Matches(caps.Substring(cursor+1,end-cursor-1), @"(?i)\b[0-9a-f]{1,2}\b"))
                        {
                            uint n;
                            if(uint.TryParse(m.Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out n) && n>0 && !found.Contains(n)) found.Add(n);
                        }
                        return found;
                    }
                    continue;
                }
                cursor++;
            }
            return found;
        }
        internal static bool TryHex(string text, out uint value)
        {
            value = 0; if(text == null) return false;
            string s = text.Trim();
            if(s.StartsWith("0x",StringComparison.OrdinalIgnoreCase)) s=s.Substring(2);
            return s.Length >= 1 && s.Length <= 2 && uint.TryParse(s, NumberStyles.HexNumber,CultureInfo.InvariantCulture,out value) && value>0 && value<=255;
        }
    }

    internal sealed class Feature
    {
        internal readonly byte Code;
        internal readonly string Name;
        internal bool Supported, HighLevel;
        internal uint Minimum, Maximum, Value;
        internal Feature(byte code,string name) { Code=code; Name=name; }
        internal int Percent
        {
            get { return Supported && Maximum > Minimum ? (int)Math.Round(100.0*(Value-Minimum)/(Maximum-Minimum)) : 0; }
        }
        internal uint AtPercent(int percent)
        {
            int safe=Math.Max(0,Math.Min(100,percent));
            return Minimum+(uint)Math.Round((Maximum-Minimum)*safe/100.0);
        }
    }

    internal sealed class DisplayInfo
    {
        internal string Key, HardwareId, Name, DeviceName, Description;
        internal Rectangle Bounds;
        internal bool Primary, Live, IdentitySafe, PhysicalAvailable, LastInputKnown, CapabilitiesRead;
        internal uint Input;
        internal string Capabilities = "";
        internal readonly List<uint> Inputs = new List<uint>();
        internal Feature Brightness = new Feature(0x10,"Brightness"), Contrast = new Feature(0x12,"Contrast"), Volume = new Feature(0x62,"Volume");
        internal Native.PhysicalHandle Handle;
        internal string Number
        {
            get { Match m=Regex.Match(DeviceName??"", @"DISPLAY(\d+)$", RegexOptions.IgnoreCase); return m.Success ? m.Groups[1].Value : "?"; }
        }
        internal bool DdcResponded { get { return LastInputKnown || Brightness.Supported || Contrast.Supported || Volume.Supported || CapabilitiesRead; } }
        internal string SizeLabel { get { return Bounds.Width + " × " + Bounds.Height; } }
        public override string ToString(){ return "Display "+Number+" "+Name; }
    }

    internal static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct Rect { public int Left,Top,Right,Bottom; internal Rectangle ToRectangle(){return Rectangle.FromLTRB(Left,Top,Right,Bottom);} }
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        internal struct MonitorInfo
        {
            public int Size; public Rect Monitor,Work; public uint Flags;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string Device;
        }
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        internal struct DisplayDevice
        {
            public int Size;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string Name;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string Description;
            public uint State;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string Id;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string RegistryKey;
        }
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        internal struct PhysicalMonitor
        {
            public IntPtr Handle;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string Description;
        }
        internal sealed class PhysicalHandle:IDisposable
        {
            internal IntPtr Handle; internal bool Disposed;
            public void Dispose(){if(!Disposed){DestroyPhysicalMonitor(Handle);Disposed=true;}}
        }
        private delegate bool MonitorCallback(IntPtr h, IntPtr dc, IntPtr rect, IntPtr data);
        [DllImport("user32.dll")] [return:MarshalAs(UnmanagedType.Bool)]
        private static extern bool EnumDisplayMonitors(IntPtr dc,IntPtr clip,MonitorCallback cb,IntPtr data);
        [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetMonitorInfoW(IntPtr h,ref MonitorInfo mi);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] [return:MarshalAs(UnmanagedType.Bool)]
        private static extern bool EnumDisplayDevicesW(string device,uint index,ref DisplayDevice d,uint flags);
        [DllImport("dxva2.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr h,out uint count);
        [DllImport("dxva2.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr h,uint count,[Out] PhysicalMonitor[] monitor);
        [DllImport("dxva2.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyPhysicalMonitor(IntPtr h);
        [DllImport("dxva2.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetVCPFeatureAndVCPFeatureReply(IntPtr h,byte code,out uint type,out uint current,out uint max);
        [DllImport("dxva2.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetVCPFeature(IntPtr h,byte code,uint value);
        [DllImport("dxva2.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetCapabilitiesStringLength(IntPtr h,out uint length);
        [DllImport("dxva2.dll",SetLastError=true,CharSet=CharSet.Ansi)] [return:MarshalAs(UnmanagedType.Bool)]
        private static extern bool CapabilitiesRequestAndCapabilitiesReply(IntPtr h,[Out] StringBuilder text,uint length);
        [DllImport("dxva2.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetMonitorBrightness(IntPtr h,out uint min,out uint current,out uint max);
        [DllImport("dxva2.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetMonitorContrast(IntPtr h,out uint min,out uint current,out uint max);
        [DllImport("dxva2.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetMonitorBrightness(IntPtr h,uint current);
        [DllImport("dxva2.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetMonitorContrast(IntPtr h,uint current);

        private static string Vendor(string hardware)
        {
            string k=hardware.Length>=3?hardware.Substring(0,3).ToUpperInvariant():"";
            switch(k){case "PHL":return "Philips"; case "SAM":return "Samsung";case "MSI":return "MSI";case "DEL":return "Dell";case "GSM":return "LG";case "LGD":return "LG";case "ACR":return "Acer";case "AUS":return "ASUS";case "AOC":return "AOC";case "BNQ":return "BenQ";case "HWP":return "HP";case "LEN":return "Lenovo";case "VSC":return "ViewSonic";default:return "";}
        }
        private static string ModelName(string hardware,string instance,string fallback)
        {
            try
            {
                string path=@"SYSTEM\CurrentControlSet\Enum\DISPLAY\"+hardware+"\\"+instance+@"\Device Parameters";
                using(RegistryKey key=Registry.LocalMachine.OpenSubKey(path))
                {
                    byte[] edid=key==null?null:key.GetValue("EDID") as byte[];
                    if(edid!=null && edid.Length>=128)
                    {
                        for(int i=54;i<=108;i+=18)
                        {
                            if(edid[i]==0 && edid[i+1]==0 && edid[i+3]==0xFC)
                            {
                                string n=Encoding.ASCII.GetString(edid,i+5,13).Trim('\0','\n','\r',' ');
                                if(n.Length>0)
                                {
                                    string v=Vendor(hardware);
                                    return v.Length>0&&!n.StartsWith(v,StringComparison.OrdinalIgnoreCase)?v+" "+n:n;
                                }
                            }
                        }
                    }
                }
            }catch{}
            return (String.IsNullOrWhiteSpace(fallback)||fallback.IndexOf("Generic",StringComparison.OrdinalIgnoreCase)>=0) ?
                (String.IsNullOrWhiteSpace(hardware)?"Unknown display":(Vendor(hardware)+" "+hardware).Trim()) : fallback;
        }

        // Match the physical monitor to the *unique* current GDI device interface, never a display number.
        internal static List<DisplayInfo> Discover()
        {
            List<DisplayInfo> result=new List<DisplayInfo>();
            MonitorCallback cb=delegate(IntPtr h,IntPtr dc,IntPtr rect,IntPtr data)
            {
                MonitorInfo mi=new MonitorInfo();mi.Size=Marshal.SizeOf(typeof(MonitorInfo));
                if(!GetMonitorInfoW(h,ref mi)){return true;}
                DisplayInfo item=new DisplayInfo { DeviceName=mi.Device, Bounds=mi.Monitor.ToRectangle(),
                    Primary=(mi.Flags&1)!=0,Live=true,Name="Unknown display",HardwareId="",Description="" };
                List<DisplayDevice> active=new List<DisplayDevice>();
                for(uint i=0;i<32;i++)
                {
                    DisplayDevice d=new DisplayDevice(); d.Size=Marshal.SizeOf(typeof(DisplayDevice));
                    if(!EnumDisplayDevicesW(mi.Device,i,ref d,1))break;
                    if((d.State&1)!=0)active.Add(d);
                }
                if(active.Count==1)
                {
                    DisplayDevice d=active[0]; item.Description=d.Description??"";
                    string[] split=(d.Id??"").Split('#');
                    if(split.Length>=4 && split[0].EndsWith("DISPLAY",StringComparison.OrdinalIgnoreCase) &&
                        !String.IsNullOrWhiteSpace(split[1])&&!String.IsNullOrWhiteSpace(split[2]))
                    {
                        item.Key=(d.Id??"").ToUpperInvariant();
                        item.HardwareId=split[1];
                        item.Name=ModelName(split[1],split[2],d.Description);
                        item.IdentitySafe=true;
                    }
                    else item.Name=d.Description??"Unknown display";
                }
                if(!item.IdentitySafe)
                {
                    item.Key="UNMAPPED|"+mi.Device;
                    if(active.Count>1)item.Name="Mirrored display group";
                }
                uint count;
                if(item.IdentitySafe && GetNumberOfPhysicalMonitorsFromHMONITOR(h,out count)&&count==1)
                {
                    PhysicalMonitor[] pm=new PhysicalMonitor[1];
                    if(GetPhysicalMonitorsFromHMONITOR(h,count,pm))
                    {
                        // Native handle 0 is legitimate: only API success determines validity.
                        item.Handle=new PhysicalHandle {Handle=pm[0].Handle};
                        item.PhysicalAvailable=true;
                    }
                }
                result.Add(item);
                return true;
            };
            EnumDisplayMonitors(IntPtr.Zero,IntPtr.Zero,cb,IntPtr.Zero);
            GC.KeepAlive(cb);
            // Guard against ambiguous device paths appearing twice.
            foreach(var group in result.GroupBy(x=>x.Key,StringComparer.OrdinalIgnoreCase))
            {
                if(group.Count()>1)
                    foreach(var item in group){if(item.Handle!=null)item.Handle.Dispose();item.Handle=null;item.IdentitySafe=false;item.PhysicalAvailable=false;item.Key="UNMAPPED|"+item.DeviceName;}
            }
            return result.OrderByDescending(x=>x.Primary).ThenBy(x=>x.Bounds.Left).ThenBy(x=>x.Bounds.Top).ToList();
        }

        internal static bool Read(PhysicalHandle h,byte code,out uint value,out uint max)
        {
            value=0;max=0;uint type;
            return h!=null&&!h.Disposed&&GetVCPFeatureAndVCPFeatureReply(h.Handle,code,out type,out value,out max);
        }
        internal static bool ReadInput(PhysicalHandle h,out uint value)
        {
            uint max;
            return Read(h,0x60,out value,out max)&&value>0&&value<=255;
        }
        internal static string Caps(PhysicalHandle h)
        {
            uint len; if(h==null||h.Disposed||!GetCapabilitiesStringLength(h.Handle,out len)||len<2||len>32768)return "";
            StringBuilder s=new StringBuilder((int)len);
            return CapabilitiesRequestAndCapabilitiesReply(h.Handle,s,len)?s.ToString():"";
        }
        internal static Feature ReadFeature(PhysicalHandle h,byte code,string name)
        {
            Feature f=new Feature(code,name); if(h==null||h.Disposed)return f;
            uint min=0,value,max;
            bool ok=Read(h,code,out value,out max)&&max>0&&value<=max&&max<=65535;
            if(!ok&&(code==0x10||code==0x12))
            {
                ok=code==0x10?GetMonitorBrightness(h.Handle,out min,out value,out max):GetMonitorContrast(h.Handle,out min,out value,out max);
                f.HighLevel=ok;
            }
            if(ok&&max>min&&max<=65535&&value>=min&&value<=max)
            { f.Supported=true;f.Minimum=min;f.Maximum=max;f.Value=value; }
            return f;
        }
        internal static bool Write(PhysicalHandle h,byte code,uint value,out int error)
        {
            if(h==null||h.Disposed){error=0;return false;}
            bool ok=SetVCPFeature(h.Handle,code,value);error=ok?0:Marshal.GetLastWin32Error();return ok;
        }
        internal static bool WriteFeature(PhysicalHandle h,Feature f,uint value,out int error)
        {
            error=0;
            if(h==null||h.Disposed||!f.Supported||value<f.Minimum||value>f.Maximum)return false;
            bool ok;
            if(f.HighLevel&&f.Code==0x10)ok=SetMonitorBrightness(h.Handle,value);
            else if(f.HighLevel&&f.Code==0x12)ok=SetMonitorContrast(h.Handle,value);
            else return Write(h,f.Code,value,out error);
            error=ok?0:Marshal.GetLastWin32Error();return ok;
        }
    }

    internal sealed class Operation
    {
        internal bool Ok,Verified;
        internal string Message;
        internal static Operation Report(bool ok,bool verified,string message){return new Operation{Ok=ok,Verified=verified,Message=message};}
    }

    internal sealed class MonitorService:IDisposable
    {
        internal readonly List<DisplayInfo> Displays=new List<DisplayInfo>();
        private readonly object gate=new object();

        private void Probe(DisplayInfo d)
        {
            uint value;
            d.LastInputKnown=Native.ReadInput(d.Handle,out value);
            if(d.LastInputKnown)d.Input=value;
            d.Capabilities=Native.Caps(d.Handle);
            d.CapabilitiesRead=!String.IsNullOrEmpty(d.Capabilities);
            d.Inputs.Clear();d.Inputs.AddRange(Ports.Parse(d.Capabilities));
            if(d.LastInputKnown&&d.Input>0&&d.Input<=255&&!d.Inputs.Contains(d.Input))d.Inputs.Add(d.Input);
            d.Brightness=Native.ReadFeature(d.Handle,0x10,"Brightness");
            d.Contrast=Native.ReadFeature(d.Handle,0x12,"Contrast");
            d.Volume=Native.ReadFeature(d.Handle,0x62,"Volume");
            // Retry input reads only when the monitor otherwise responds to DDC.
            if(!d.LastInputKnown&&(d.Brightness.Supported||d.Contrast.Supported||d.Volume.Supported||d.CapabilitiesRead))
            {
                for(int attempt=0;attempt<2&&!d.LastInputKnown;attempt++)
                {
                    Thread.Sleep(80);
                    d.LastInputKnown=Native.ReadInput(d.Handle,out value);
                    if(d.LastInputKnown){d.Input=value;if(!d.Inputs.Contains(value))d.Inputs.Add(value);}
                }
            }
        }

        internal Operation Scan()
        {
            lock(gate)
            {
                List<DisplayInfo> fresh=Native.Discover();
                foreach(DisplayInfo d in fresh)
                {
                    DisplayInfo old=Displays.FirstOrDefault(x=>x.Key.Equals(d.Key,StringComparison.OrdinalIgnoreCase));
                    try{Probe(d);}catch{ }
                    // Retain previously learned inputs if the display omits capabilities on a later read.
                    if(old!=null)
                    {
                        if(!d.CapabilitiesRead)
                            foreach(uint port in old.Inputs)if(!d.Inputs.Contains(port))d.Inputs.Add(port);
                        if(old.Handle!=null)old.Handle.Dispose();
                    }
                }
                // Retain a disconnected device only if we previously had a trustworthy identity and DDC handle.
                foreach(DisplayInfo old in Displays)
                    if(!fresh.Any(x=>x.Key.Equals(old.Key,StringComparison.OrdinalIgnoreCase)))
                    {
                        if(old.IdentitySafe&&old.Handle!=null&&old.DdcResponded)
                        {old.Live=false;old.Primary=false;fresh.Add(old);}
                        else if(old.Handle!=null)old.Handle.Dispose();
                    }
                Displays.Clear();Displays.AddRange(fresh);
                return Operation.Report(true,true,Displays.Count(d=>d.Live)+" display(s) detected. Select one to configure.");
            }
        }

        private DisplayInfo Lookup(string key) {return Displays.FirstOrDefault(x=>x.Key.Equals(key,StringComparison.OrdinalIgnoreCase));}

        private DisplayInfo Resolve(string key,bool allowCached)
        {
            DisplayInfo old=Lookup(key);
            if(old==null||!old.IdentitySafe)return null;
            List<DisplayInfo> fresh=Native.Discover();
            DisplayInfo exact=fresh.FirstOrDefault(x=>x.IdentitySafe&&x.Key.Equals(key,StringComparison.OrdinalIgnoreCase));
            foreach(DisplayInfo other in fresh)
                if(other!=exact&&other.Handle!=null)other.Handle.Dispose();
            if(exact!=null)
            {
                if(old.Handle!=null)old.Handle.Dispose();
                old.Handle=exact.Handle;old.Live=true;old.Bounds=exact.Bounds;old.DeviceName=exact.DeviceName;
                old.PhysicalAvailable=exact.PhysicalAvailable;
                if(old.Handle!=null)return old;
                return null;
            }
            old.Live=false;
            // Use cached handles only if the same handle answers a fresh DDC input read.
            uint value;
            if(allowCached&&old.Handle!=null&&Native.ReadInput(old.Handle,out value))
            {old.LastInputKnown=true;old.Input=value;return old;}
            return null;
        }

        internal Operation Switch(string key,uint port,bool userDefined)
        {
            lock(gate)
            {
                if(port==0||port>255)return Operation.Report(false,false,"Invalid input code.");
                DisplayInfo d=Resolve(key,true);
                if(d==null)return Operation.Report(false,false,"Display cannot be reached. Use the monitor joystick or run this app on the currently active device.");
                uint current;
                bool known=Native.ReadInput(d.Handle,out current);
                if(known){d.LastInputKnown=true;d.Input=current;if(!d.Inputs.Contains(current))d.Inputs.Add(current);}
                if(known&&current==port)return Operation.Report(true,true,Ports.Name(port)+" is already active.");
                if(!known&&d.Inputs.Count==0&&!(userDefined&&d.Live&&d.DdcResponded))
                    return Operation.Report(false,false,"This monitor has not confirmed input control. Check DDC/CI and refresh.");
                int error;
                bool sent=Native.Write(d.Handle,0x60,port,out error);
                Thread.Sleep(650);
                if(Native.ReadInput(d.Handle,out current))
                {
                    d.LastInputKnown=true;d.Input=current;if(!d.Inputs.Contains(current))d.Inputs.Add(current);
                    if(current==port)return Operation.Report(true,true,Ports.Name(port)+" is active.");
                    return Operation.Report(false,false,"Monitor still reports "+Ports.Name(current)+". Check the input on the monitor.");
                }
                d.LastInputKnown=false;
                if(sent)return Operation.Report(true,false,"Input command accepted. New input could not be read back; check the screen.");
                return Operation.Report(false,false,"No confirmation (0x"+unchecked((uint)error).ToString("X8")+"). Check the screen before retrying.");
            }
        }

        private static void UpdateFeature(DisplayInfo d,Feature f)
        {
            if(f.Code==0x10)d.Brightness=f;else if(f.Code==0x12)d.Contrast=f;else d.Volume=f;
        }
        internal Operation Change(string key,byte code,int percent)
        {
            lock(gate)
            {
                if(code!=0x10&&code!=0x12&&code!=0x62)return Operation.Report(false,false,"Unsupported setting.");
                DisplayInfo d=Resolve(key,false);
                if(d==null)return Operation.Report(false,false,"Display is not reachable. Refresh the display list.");
                return ChangeResolved(d,code,percent);
            }
        }
        private Operation ChangeResolved(DisplayInfo d,byte code,int percent)
        {
            Feature f=Native.ReadFeature(d.Handle,code,code==0x10?"Brightness":code==0x12?"Contrast":"Volume");
            UpdateFeature(d,f);
            if(!f.Supported)return Operation.Report(false,false,f.Name+" is unavailable on this monitor or in its current picture mode.");
            uint raw=f.AtPercent(percent);
            if(f.Value==raw)return Operation.Report(true,true,f.Name+" is already "+f.Percent+"%.");
            int error;
            if(!Native.WriteFeature(d.Handle,f,raw,out error))return Operation.Report(false,false,f.Name+" command was not confirmed (0x"+unchecked((uint)error).ToString("X8")+").");
            Thread.Sleep(180);
            Feature check=Native.ReadFeature(d.Handle,code,f.Name);
            if(check.Supported)
            {
                UpdateFeature(d,check);
                if(check.Value==raw)return Operation.Report(true,true,f.Name+" set to "+check.Percent+"%.");
                return Operation.Report(false,false,f.Name+" was read back as "+check.Percent+"%; requested "+percent+"%.");
            }
            f.Supported=false;
            return Operation.Report(true,false,f.Name+" command accepted; current value could not be read back.");
        }

        internal Operation ApplyPreset(string key,PicturePreset preset)
        {
            lock(gate)
            {
                DisplayInfo d=Resolve(key,false);
                if(d==null)return Operation.Report(false,false,"Display is not reachable.");
                List<Operation> results=new List<Operation>();
                if(preset.Brightness>=0)results.Add(ChangeResolved(d,0x10,preset.Brightness));
                if(preset.Contrast>=0)results.Add(ChangeResolved(d,0x12,preset.Contrast));
                if(preset.Volume>=0)results.Add(ChangeResolved(d,0x62,preset.Volume));
                if(results.Count==0)return Operation.Report(false,false,"This preset has no settings.");
                int verified=results.Count(x=>x.Verified);
                return Operation.Report(results.All(x=>x.Ok),verified==results.Count, "Preset “"+preset.Name+"”: "+verified+"/"+results.Count+" settings verified. "+String.Join(" ",results.Where(x=>!x.Verified).Select(x=>x.Message).ToArray()));
            }
        }

        public void Dispose()
        {
            lock(gate){foreach(DisplayInfo d in Displays)if(d.Handle!=null)d.Handle.Dispose();Displays.Clear();}
        }
    }
}

