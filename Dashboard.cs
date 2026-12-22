using System;
using System.Collections.Generic;
using System.Drawing;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Savitar.DisplayControl
{
    internal sealed class MainWindow:Form
    {
        private readonly MonitorService service=new MonitorService();
        private readonly SettingsStore settings=new SettingsStore();
        private readonly MonitorList list;
        private Label status,count,displayTitle,displayMeta,support,inputNow,inputHint;
        private Button refresh,identify,diagnostic,trayButton,rename,addPort,aliasPort,removePort,switchInput,presetSave,presetApply,presetDelete;
        private ComboBox inputs,presets;
        private FeatureRow brightness,contrast,volume;
        private NotifyIcon tray;
        private ContextMenuStrip trayMenu;
        private bool binding,busy; private volatile bool closing;
        private DisplayInfo Selected{get{return list.SelectedItem as DisplayInfo;}}

        internal MainWindow()
        {
            Text="SAVITAR Display Control";ClientSize=new Size(1060,670);MinimumSize=new Size(930,675);
            StartPosition=FormStartPosition.Manual;BackColor=Theme.Bg;ForeColor=Theme.Text;Font=Theme.Font(10);
            AutoScaleMode=AutoScaleMode.Dpi;Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath)??SystemIcons.Application;
            SuspendLayout();
            Panel header=Theme.Panel();header.BackColor=Theme.Bg;header.Size=new Size(ClientSize.Width,73);header.Dock=DockStyle.Top;
            Label brand=Theme.Label("SAVITAR",21,true);Theme.Place(header,brand,22,10,155,36);
            Theme.Place(header,Theme.Label("DISPLAY CONTROL",10,true,Theme.Gold),25,46,250,20);
            trayButton=Theme.Button("Minimize to tray");diagnostic=Theme.Button("Copy diagnostics");
            Theme.Place(header,trayButton,header.Width-168,20,145,34,AnchorStyles.Top|AnchorStyles.Right);
            Theme.Place(header,diagnostic,header.Width-337,20,157,34,AnchorStyles.Top|AnchorStyles.Right);
            trayButton.Click+=delegate{Hide();tray.ShowBalloonTip(1800,"SAVITAR Display Control","Right-click the tray icon for quick input switching.",ToolTipIcon.Info);};
            diagnostic.Click+=delegate{CopyDiagnostics();};

            Panel footer=Theme.Panel();footer.BackColor=Theme.Bg;footer.Size=new Size(ClientSize.Width,54);footer.Dock=DockStyle.Bottom;
            status=Theme.Label("Detecting monitors and reading supported settings...",9.5f,false,Theme.Muted);
            status.AutoEllipsis=true;Theme.Place(footer,status,23,2,footer.Width-46,27,AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right);
            Label notice=Theme.Label("External display controls require DDC/CI. No monitor setting changes until you click Switch or Apply.",8.5f,false,Theme.Muted);
            Theme.Place(footer,notice,23,29,footer.Width-46,20,AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right);

            TableLayoutPanel layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Padding=new Padding(20,0,20,0),BackColor=Theme.Bg,Margin=new Padding(0)};
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,286));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            Panel side=Theme.Panel();side.Dock=DockStyle.Fill;side.Margin=new Padding(0,0,12,0);
            Theme.Place(side,Theme.Label("Displays",15,true),14,9,190,31);
            count=Theme.Label("Scanning…",9,false,Theme.Muted);Theme.Place(side,count,15,42,242,22);
            list=new MonitorList{Settings=settings};side.Controls.Add(list);
            refresh=Theme.Button("Refresh");identify=Theme.Button("Identify");side.Controls.Add(refresh);side.Controls.Add(identify);

            Label contactTitle=Theme.Label("Contact the developer",9.5f,true,Theme.Gold);
            Button discord=Theme.Button("Discord"),github=Theme.Button("GitHub"),instagram=Theme.Button("Instagram");
            discord.AccessibleDescription="Open the developer's Discord profile in your default browser.";
            github.AccessibleDescription="Open the developer's GitHub profile in your default browser.";
            instagram.AccessibleDescription="Open the developer's Instagram profile in your default browser.";
            discord.Click+=delegate{OpenDeveloperLink("https://discord.com/users/271775674690174976");};
            github.Click+=delegate{OpenDeveloperLink("https://github.com/Savigawd");};
            instagram.Click+=delegate{OpenDeveloperLink("https://www.instagram.com/Savigawd/");};
            side.Controls.Add(contactTitle);side.Controls.Add(discord);side.Controls.Add(github);side.Controls.Add(instagram);

            Action resizeSide=delegate
            {
                if(side.Width<40||side.Height<204)return;
                int h=side.ClientSize.Height;
                list.SetBounds(8,72,side.ClientSize.Width-16,Math.Max(0,h-198));
                int w=(side.ClientSize.Width-37)/2;
                refresh.SetBounds(13,h-120,w,34);identify.SetBounds(refresh.Right+11,h-120,w,34);
                contactTitle.SetBounds(14,h-78,side.ClientSize.Width-28,24);
                int cw=(side.ClientSize.Width-38)/3;
                discord.SetBounds(13,h-49,cw,34);
                github.SetBounds(discord.Right+6,h-49,cw,34);
                instagram.SetBounds(github.Right+6,h-49,side.ClientSize.Width-13-(github.Right+6),34);
            };
            side.Resize+=delegate{resizeSide();};
            refresh.Click+=delegate{Run(service.Scan);};
            identify.Click+=delegate{foreach(var d in service.Displays.Where(x=>x.Live).ToArray())new IdentifyWindow(d,settings.DisplayName(d)).Show();};
            list.SelectedIndexChanged+=delegate{if(!binding)RenderSelected();};
            layout.Controls.Add(side,0,0);

            TableLayoutPanel stack=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,BackColor=Theme.Bg,Margin=new Padding(0)};
            stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            stack.RowStyles.Add(new RowStyle(SizeType.Absolute,87));stack.RowStyles.Add(new RowStyle(SizeType.Absolute,141));
            stack.RowStyles.Add(new RowStyle(SizeType.Percent,100));stack.RowStyles.Add(new RowStyle(SizeType.Absolute,87));
            Panel selection=Theme.Panel();selection.Dock=DockStyle.Fill;selection.Margin=new Padding(0,0,0,8);
            displayTitle=Theme.Label("Select a display",19,true);displayTitle.AutoEllipsis=true;
            displayMeta=Theme.Label("Detected monitor details will appear here.",9.5f,false,Theme.Muted);displayMeta.AutoEllipsis=true;
            support=Theme.Label("",9,true,Theme.Green);support.AutoEllipsis=true;rename=Theme.Button("Rename display");
            selection.Controls.Add(displayTitle);selection.Controls.Add(displayMeta);selection.Controls.Add(support);selection.Controls.Add(rename);
            Action resizeTitle=delegate
            {
                if(selection.Width<200)return;
                displayTitle.SetBounds(15,4,selection.Width-177,31);displayMeta.SetBounds(16,38,selection.Width-170,19);
                support.SetBounds(16,57,selection.Width-170,17);rename.SetBounds(selection.Width-154,21,137,32);
            };
            selection.Resize+=delegate{resizeTitle();};rename.Click+=delegate{RenameDisplay();};stack.Controls.Add(selection,0,0);

            Panel input=Theme.Panel();input.Dock=DockStyle.Fill;input.Margin=new Padding(0,0,0,8);
            Theme.Place(input,Theme.Label("Input source",12,true),15,8,178,26);
            inputNow=Theme.Label("Current: checking…",9,false,Theme.Muted);inputNow.TextAlign=ContentAlignment.MiddleRight;inputNow.AutoEllipsis=true;
            inputs=Theme.Combo();switchInput=Theme.Button("Switch input",true);
            addPort=Theme.Button("Add input");aliasPort=Theme.Button("Rename port");removePort=Theme.Button("Remove added");
            inputHint=Theme.Label("",8.5f,false,Theme.Muted);inputHint.AutoEllipsis=true;
            foreach(Control c in new Control[]{inputNow,inputs,switchInput,addPort,aliasPort,removePort,inputHint})input.Controls.Add(c);
            Action resizeInput=delegate
            {
                if(input.Width<200)return;
                inputNow.SetBounds(195,9,Math.Max(30,input.Width-212),23);
                inputs.SetBounds(16,39,input.Width-174,30);switchInput.SetBounds(input.Width-145,37,129,34);
                addPort.SetBounds(16,76,97,28);aliasPort.SetBounds(121,76,105,28);removePort.SetBounds(234,76,121,28);
                inputHint.SetBounds(16,109,input.Width-32,17);
            };
            input.Resize+=delegate{resizeInput();};
            inputs.SelectedIndexChanged+=delegate{if(!binding)UpdateInputButtons();};
            switchInput.Click+=delegate{if(Selected!=null&&inputs.SelectedItem is PortChoice)SwitchSelected(Selected.Key,((PortChoice)inputs.SelectedItem).Code,((PortChoice)inputs.SelectedItem).Manual);};
            addPort.Click+=delegate{AddPort();};aliasPort.Click+=delegate{RenamePort();};removePort.Click+=delegate{RemovePort();};stack.Controls.Add(input,0,1);

            Panel picture=Theme.Panel();picture.Dock=DockStyle.Fill;picture.Margin=new Padding(0,0,0,8);
            Theme.Place(picture,Theme.Label("Picture & sound",12,true),15,7,225,26);
            Label hint=Theme.Label("Adjust a value, then Apply.",8.5f,false,Theme.Muted);hint.TextAlign=ContentAlignment.MiddleRight;picture.Controls.Add(hint);
            brightness=new FeatureRow(0x10,"Brightness");contrast=new FeatureRow(0x12,"Contrast");volume=new FeatureRow(0x62,"Volume");
            foreach(FeatureRow row in new[]{brightness,contrast,volume}){picture.Controls.Add(row);row.Requested+=SetFeature;}
            Action resizePicture=delegate
            {
                if(picture.Width<300)return;
                int w=picture.Width-32;hint.SetBounds(240,9,Math.Max(30,picture.Width-256),22);
                int rh=Math.Max(39,Math.Min(56,(picture.Height-42)/3));
                brightness.SetBounds(16,35,w,rh);contrast.SetBounds(16,35+rh,w,rh);volume.SetBounds(16,35+rh*2,w,rh);
            };
            picture.Resize+=delegate{resizePicture();};stack.Controls.Add(picture,0,2);

            Panel preset=Theme.Panel();preset.Dock=DockStyle.Fill;preset.Margin=new Padding(0);
            Theme.Place(preset,Theme.Label("Picture presets",12,true),15,5,250,27);
            presets=Theme.Combo();presetApply=Theme.Button("Apply preset",true);presetSave=Theme.Button("Save current");presetDelete=Theme.Button("Delete");
            foreach(Control c in new Control[]{presets,presetApply,presetSave,presetDelete})preset.Controls.Add(c);
            Action resizePresets=delegate
            {
                if(preset.Width<370)return;
                int w=preset.Width-352;
                presets.SetBounds(16,38,w,30);presetApply.SetBounds(presets.Right+8,36,112,34);presetSave.SetBounds(presetApply.Right+8,36,116,34);presetDelete.SetBounds(presetSave.Right+8,36,68,34);
            };
            preset.Resize+=delegate{resizePresets();};presets.SelectedIndexChanged+=delegate{if(!binding)UpdatePresetButtons();};
            presetApply.Click+=delegate{if(Selected!=null&&presets.SelectedItem is PicturePreset){string key=Selected.Key;PicturePreset p=(PicturePreset)presets.SelectedItem;Run(delegate{return service.ApplyPreset(key,p);});}};
            presetSave.Click+=delegate{SavePreset();};presetDelete.Click+=delegate{DeletePreset();};stack.Controls.Add(preset,0,3);
            layout.Controls.Add(stack,1,0);
            Controls.Add(layout);Controls.Add(footer);Controls.Add(header);
            ResumeLayout(true);
            resizeSide();resizeTitle();resizeInput();resizePicture();resizePresets();

            tray=new NotifyIcon{Icon=Icon,Text="SAVITAR Display Control",Visible=true};tray.DoubleClick+=delegate{ShowDashboard();};BuildTrayMenu();
            Screen target=Screen.PrimaryScreen;
            foreach(Screen screen in Screen.AllScreens)
                if(!screen.Primary&&screen.WorkingArea.Width>=Width&&screen.WorkingArea.Height>=Height){target=screen;break;}
            Rectangle area=target.WorkingArea;Location=new Point(area.Left+Math.Max(0,(area.Width-Width)/2),area.Top+Math.Max(0,(area.Height-Height)/2));
            Shown+=delegate{Run(service.Scan);};
            FormClosing+=delegate{closing=true;tray.Visible=false;tray.Dispose();if(trayMenu!=null)trayMenu.Dispose();if(!busy)service.Dispose();};
            RenderSelected();
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try{int dark=1;if(DwmSetWindowAttribute(Handle,20,ref dark,4)!=0)DwmSetWindowAttribute(Handle,19,ref dark,4);}catch{}
        }

        private void OpenDeveloperLink(string url)
        {
            try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
            catch(Exception ex){MessageBox.Show(this,"Could not open the developer's page: "+ex.Message,"Contact the developer",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        }

        private void ShowDashboard(){Show();WindowState=FormWindowState.Normal;Activate();}
        private void SetStatus(string message,bool ok,bool verified)
        {status.Text=message;status.ForeColor=ok&&verified?Theme.Green:Theme.Gold;if(!Visible&&tray!=null)tray.ShowBalloonTip(2500,"SAVITAR Display Control",message,ok?ToolTipIcon.Info:ToolTipIcon.Warning);}
        private void Run(Func<Operation> task)
        {
            if(busy||closing)return;
            busy=true;SetBusy();status.ForeColor=Theme.Muted;status.Text="Communicating with displays…";
            string key=Selected==null?null:Selected.Key;
            ThreadPool.QueueUserWorkItem(delegate
            {
                Operation result;try{result=task();}catch(Exception ex){result=Operation.Report(false,false,"Operation failed: "+ex.Message);}
                if(closing||IsDisposed){service.Dispose();return;}
                try{BeginInvoke((Action)delegate
                {
                    if(closing){service.Dispose();return;}
                    busy=false;Rebind(key);SetStatus(result.Message,result.Ok,result.Verified);
                    if(!String.IsNullOrEmpty(settings.LoadWarning)){SetStatus(settings.LoadWarning,false,false);settings.LoadWarning="";}
                });}
                catch(InvalidOperationException){service.Dispose();}
            });
        }
        private void SetBusy()
        {
            list.Enabled=!busy;refresh.Enabled=!busy;identify.Enabled=!busy&&list.Items.Count>0;diagnostic.Enabled=!busy;
            rename.Enabled=!busy&&Selected!=null&&Selected.IdentitySafe;inputs.Enabled=!busy&&inputs.Items.Cast<object>().Any(x=>x is PortChoice);
            addPort.Enabled=!busy&&Selected!=null&&Selected.IdentitySafe&&Selected.DdcResponded;
            presets.Enabled=!busy&&presets.Items.Cast<object>().Any(x=>x is PicturePreset);brightness.SetBusy(busy);contrast.SetBusy(busy);volume.SetBusy(busy);
            UpdateInputButtons();UpdatePresetButtons();BuildTrayMenu();
        }
        private void Rebind(string key)
        {
            binding=true;list.BeginUpdate();list.Items.Clear();
            foreach(var d in service.Displays)list.Items.Add(d);
            int index=0;
            if(key!=null)for(int i=0;i<list.Items.Count;i++)if(((DisplayInfo)list.Items[i]).Key.Equals(key,StringComparison.OrdinalIgnoreCase)){index=i;break;}
            if(list.Items.Count>0)list.SelectedIndex=index;
            list.EndUpdate();binding=false;
            count.Text=service.Displays.Count(x=>x.Live)+" detected"+(service.Displays.Any(x=>!x.Live)?" · "+service.Displays.Count(x=>!x.Live)+" cached":"");
            RenderSelected();
        }
        private List<PortChoice> Choices(DisplayInfo d)
        {
            List<uint> raw=new List<uint>(d.Inputs);DisplaySettings cfg=settings.For(d.Key);
            foreach(PortSetting p in cfg.Ports.Values)if(p.Manual&&!raw.Contains(p.Code))raw.Add(p.Code);
            if(d.LastInputKnown&&d.Input>0&&d.Input<=255&&!raw.Contains(d.Input))raw.Add(d.Input);
            return raw.Distinct().Select(n=>new PortChoice{Code=n,Label=settings.PortName(d,n)+(cfg.Ports.ContainsKey(n)&&cfg.Ports[n].Manual&&!d.Inputs.Contains(n)?" (manual)":""),Manual=cfg.Ports.ContainsKey(n)&&cfg.Ports[n].Manual&&!d.Inputs.Contains(n)}).ToList();
        }
        private void RenderSelected()
        {
            DisplayInfo d=Selected;binding=true;inputs.Items.Clear();presets.Items.Clear();
            if(d==null)
            {
                displayTitle.Text="No display selected";displayMeta.Text="Connect a monitor and refresh.";support.Text="";inputNow.Text="Current: —";inputHint.Text="";
                brightness.Bind(null,false);contrast.Bind(null,false);volume.Bind(null,false);
            }
            else
            {
                displayTitle.Text=settings.DisplayName(d);displayMeta.Text="Display "+d.Number+(settings.DisplayName(d)==d.Name?"":" • "+d.Name)+" • "+d.SizeLabel+(d.Primary?" • Primary":"");
                support.Text=d.Live?(d.DdcResponded?"DDC/CI responding":(d.IdentitySafe?"DDC/CI unavailable":"Cannot uniquely identify this display")):"Not active in Windows · cached handle";
                support.ForeColor=d.Live&&d.DdcResponded?Theme.Green:Theme.Gold;
                inputNow.Text=d.LastInputKnown?"Current: "+settings.PortName(d,d.Input)+(d.Live?"":" (last read)"):"Current: not verified";
                foreach(PortChoice choice in Choices(d))inputs.Items.Add(choice);
                if(inputs.Items.Count>0)
                {
                    int index=0;if(d.LastInputKnown)for(int i=0;i<inputs.Items.Count;i++)if(((PortChoice)inputs.Items[i]).Code==d.Input){index=i;break;}
                    inputs.SelectedIndex=index;
                }
                else { inputs.Items.Add("No verified input ports"); inputs.SelectedIndex=0; }
                inputHint.Text=d.CapabilitiesRead&&Ports.Parse(d.Capabilities).Count>0?"Ports reported by monitor; add a known input if needed.":
                    (d.DdcResponded?"Input list incomplete or unconfirmed. Add a known port if needed.":"Input control unavailable. Enable DDC/CI in the monitor menu.");
                brightness.Bind(d.Brightness,d.Live&&!busy);contrast.Bind(d.Contrast,d.Live&&!busy);volume.Bind(d.Volume,d.Live&&!busy);
                foreach(PicturePreset p in settings.For(d.Key).Presets)presets.Items.Add(p);
                if(presets.Items.Count==0)presets.Items.Add("No saved presets");presets.SelectedIndex=0;
            }
            binding=false;SetBusy();list.Invalidate();
        }
        private void UpdateInputButtons()
        {
            DisplayInfo d=Selected;PortChoice port=inputs.SelectedItem as PortChoice;
            bool valid=!busy&&d!=null&&d.IdentitySafe&&port!=null&&(d.LastInputKnown||d.Inputs.Count>0||(port.Manual&&d.DdcResponded));
            switchInput.Enabled=valid;aliasPort.Enabled=valid;
            removePort.Enabled=valid&&settings.For(d.Key).Ports.ContainsKey(port.Code)&&settings.For(d.Key).Ports[port.Code].Manual;
        }
        private void UpdatePresetButtons()
        {
            DisplayInfo d=Selected;bool exists=d!=null&&!busy;bool live=exists&&d.Live;
            presetApply.Enabled=live&&presets.SelectedItem is PicturePreset;presetDelete.Enabled=exists&&presets.SelectedItem is PicturePreset;
            presetSave.Enabled=live&&(d.Brightness.Supported||d.Contrast.Supported||d.Volume.Supported);
        }
        private void SaveSettings(string success)
        {
            string error;bool saved=settings.Save(out error);RenderSelected();
            SetStatus(saved?success:"Changed for this session, but settings could not be saved: "+error,saved,saved);
        }
        private void SelectPort(uint code)
        {for(int i=0;i<inputs.Items.Count;i++)if(inputs.Items[i] is PortChoice&&((PortChoice)inputs.Items[i]).Code==code){inputs.SelectedIndex=i;break;}}
        private void RenameDisplay()
        {
            DisplayInfo d=Selected;if(d==null||busy)return;
            string text=Dialogs.AskName(this,"Rename display","Custom name (leave blank to use monitor model)",settings.For(d.Key).Name,60,true);
            if(text==null)return;settings.For(d.Key).Name=text;SaveSettings("Display name saved.");
        }
        private void AddPort()
        {
            DisplayInfo d=Selected;if(d==null||busy)return;
            PortSetting p=Dialogs.AddPort(this,Choices(d).Select(c=>c.Code));
            if(p==null)return;settings.For(d.Key).Ports[p.Code]=p;SaveSettings("Input added. It is user-defined and has not been verified.");SelectPort(p.Code);
        }
        private void RenamePort()
        {
            DisplayInfo d=Selected;PortChoice c=inputs.SelectedItem as PortChoice;if(d==null||c==null||busy)return;
            DisplaySettings cfg=settings.For(d.Key);PortSetting p;
            if(!cfg.Ports.TryGetValue(c.Code,out p))p=new PortSetting{Code=c.Code};
            string text=Dialogs.AskName(this,"Rename input","Nickname for "+Ports.Name(c.Code)+" (blank restores the default)",p.Name,45,true);
            if(text==null)return;p.Name=text;cfg.Ports[c.Code]=p;SaveSettings("Input nickname saved.");SelectPort(c.Code);
        }
        private void RemovePort()
        {
            DisplayInfo d=Selected;PortChoice c=inputs.SelectedItem as PortChoice;if(d==null||c==null||busy)return;
            PortSetting p;if(!settings.For(d.Key).Ports.TryGetValue(c.Code,out p)||!p.Manual)return;
            settings.For(d.Key).Ports.Remove(c.Code);SaveSettings("Manually added input removed.");
        }
        private void SwitchSelected(string key,uint port,bool manual)
        {
            if(busy)return;
            if(manual)
            {
                ShowDashboard();
                if(MessageBox.Show(this,"This input was added manually and has not been verified by the monitor. Use it only if this is a real input on the selected display.\n\nSwitch now?","Verify manually added input",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;
            }
            Run(delegate{return service.Switch(key,port,manual);});
        }
        private void SetFeature(byte code,int percent)
        {if(Selected==null||busy)return;string key=Selected.Key;Run(delegate{return service.Change(key,code,percent);});}
        private void SavePreset()
        {
            DisplayInfo d=Selected;if(d==null||busy||!d.Live)return;
            string name=Dialogs.AskName(this,"Save picture preset","Name for the last verified picture and sound settings","",40,false);if(name==null)return;
            DisplaySettings cfg=settings.For(d.Key);
            PicturePreset p=new PicturePreset{Name=name,Brightness=d.Brightness.Supported?d.Brightness.Percent:-1,Contrast=d.Contrast.Supported?d.Contrast.Percent:-1,Volume=d.Volume.Supported?d.Volume.Percent:-1};
            PicturePreset existing=cfg.Presets.FirstOrDefault(x=>x.Name.Equals(name,StringComparison.OrdinalIgnoreCase));
            if(existing!=null){if(MessageBox.Show(this,"Replace the existing preset?","Save preset",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;cfg.Presets.Remove(existing);}
            cfg.Presets.Add(p);SaveSettings("Picture preset saved: "+name+".");
            if(presets.Items.Contains(p))presets.SelectedItem=p;
        }
        private void DeletePreset()
        {
            DisplayInfo d=Selected;PicturePreset p=presets.SelectedItem as PicturePreset;if(d==null||p==null||busy)return;
            if(MessageBox.Show(this,"Delete preset “"+p.Name+"”?","Delete preset",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
            settings.For(d.Key).Presets.Remove(p);SaveSettings("Preset deleted.");
        }
        private void CopyDiagnostics()
        {
            if(busy)return;
            StringBuilder b=new StringBuilder("SAVITAR Display Control 1.0.2\r\n");
            foreach(DisplayInfo d in service.Displays)
            {
                b.AppendLine("Display "+d.Number+": "+d.Name+" | "+d.SizeLabel+" | "+(d.Live?"active":"cached"));
                b.AppendLine("  DDC/CI: "+(d.DdcResponded?"responding":"unavailable")+"; input: "+(d.LastInputKnown?Ports.Name(d.Input):"unknown"));
                b.AppendLine("  Reported/observed inputs: "+String.Join(", ",d.Inputs.Select(c=>Ports.Name(c)+" (0x"+c.ToString("X2")+")").ToArray()));
                foreach(Feature f in new[]{d.Brightness,d.Contrast,d.Volume})b.AppendLine("  "+f.Name+": "+(f.Supported?f.Percent+"%":"unavailable"));
            }
            try{Clipboard.SetText(b.ToString());SetStatus("Monitor diagnostics copied (no serial numbers or device paths).",true,true);}
            catch(Exception ex){SetStatus("Clipboard unavailable: "+ex.Message,false,false);}
        }
        private void BuildTrayMenu()
        {
            if(tray==null)return;
            ContextMenuStrip next=new ContextMenuStrip();
            next.Items.Add("Open dashboard",null,delegate{ShowDashboard();});
            ToolStripItem scan=next.Items.Add("Refresh displays",null,delegate{BeginInvoke((Action)delegate{Run(service.Scan);});});scan.Enabled=!busy;
            next.Items.Add(new ToolStripSeparator());
            if(!busy)
                foreach(DisplayInfo d in list.Items.Cast<DisplayInfo>())
                {
                    ToolStripMenuItem monitor=new ToolStripMenuItem("Display "+d.Number+" · "+settings.DisplayName(d));
                    foreach(PortChoice choice in Choices(d))
                    {
                        string key=d.Key;uint code=choice.Code;bool manual=choice.Manual;
                        ToolStripMenuItem cmd=new ToolStripMenuItem(choice.Label);
                        cmd.Checked=d.LastInputKnown&&d.Input==code;cmd.Enabled=d.IdentitySafe&&(d.LastInputKnown||d.Inputs.Count>0||(manual&&d.DdcResponded));
                        cmd.Click+=delegate{BeginInvoke((Action)delegate{SwitchSelected(key,code,manual);});};monitor.DropDownItems.Add(cmd);
                    }
                    if(monitor.DropDownItems.Count==0)monitor.Enabled=false;next.Items.Add(monitor);
                }
            else next.Items.Add(new ToolStripMenuItem("Communicating with displays…"){Enabled=false});
            next.Items.Add(new ToolStripSeparator());next.Items.Add("Exit",null,delegate{BeginInvoke((Action)delegate{Close();});});
            ContextMenuStrip old=trayMenu;trayMenu=next;tray.ContextMenuStrip=next;if(old!=null)old.Dispose();
        }
    }
}




