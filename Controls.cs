using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Savitar.DisplayControl
{
    internal static class Theme
    {
        internal static readonly Color Bg=Color.FromArgb(19,20,24), Surface=Color.FromArgb(27,29,34), Card=Color.FromArgb(34,36,43),
            Border=Color.FromArgb(57,60,70), Text=Color.FromArgb(240,241,245), Muted=Color.FromArgb(164,168,182),
            Red=Color.FromArgb(193,39,52), Gold=Color.FromArgb(226,187,117), Green=Color.FromArgb(142,220,168);
        internal static Font Font(float size,bool bold=false){return new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular);}
        internal static Label Label(string text,float size=10f,bool bold=false,Color? color=null)
        {return new Label{Text=text,ForeColor=color??Text,Font=Font(size,bold),AutoSize=false,UseMnemonic=false,BackColor=Color.Transparent,TextAlign=ContentAlignment.MiddleLeft,Margin=new Padding(0)};}
        internal static Button Button(string text,bool primary=false)
        {
            Button b=new StyledButton{Text=text,Font=Font(9.5f,true),ForeColor=Text,BackColor=primary?Red:Card,
                FlatStyle=FlatStyle.Flat,UseVisualStyleBackColor=false,Cursor=Cursors.Hand,Margin=new Padding(0)};
            b.FlatAppearance.BorderColor=primary?Color.FromArgb(213,53,64):Border;b.FlatAppearance.BorderSize=1;
            b.FlatAppearance.MouseOverBackColor=primary?Color.FromArgb(221,51,63):Color.FromArgb(50,52,61);return b;
        }
        internal static ComboBox Combo()
        {return new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=Card,ForeColor=Text,
            Font=Font(10),IntegralHeight=false,DropDownHeight=220,Margin=new Padding(0)};}
        internal static Panel Panel(){return new Panel{BackColor=Surface,Margin=new Padding(0)};}
        internal static void Place(Control parent,Control c,int x,int y,int w,int h,AnchorStyles anchor=AnchorStyles.Top|AnchorStyles.Left)
        {c.SetBounds(x,y,w,h);c.Anchor=anchor;parent.Controls.Add(c);}
    }
    internal sealed class StyledButton:Button
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            if(Enabled){base.OnPaint(e);return;}
            using(Brush b=new SolidBrush(Theme.Card))e.Graphics.FillRectangle(b,ClientRectangle);
            using(Pen pen=new Pen(Theme.Border))e.Graphics.DrawRectangle(pen,0,0,Math.Max(0,Width-1),Math.Max(0,Height-1));
            TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,Color.FromArgb(113,117,131),
                TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
        }
        protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);Invalidate();}
    }

    // A keyboard-accessible, branded percentage slider; no hardware writes occur here.
    internal sealed class PercentSlider:Control
    {
        private int value;private bool dragging;
        internal event EventHandler ValueChanged;
        internal int Value
        {
            get{return value;}
            set{int v=Math.Min(100,Math.Max(0,value));if(v==this.value)return;this.value=v;Invalidate();AccessibilityNotifyClients(AccessibleEvents.ValueChange,-1);if(ValueChanged!=null)ValueChanged(this,EventArgs.Empty);}
        }
        internal PercentSlider()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.Selectable,true);
            TabStop=true;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.Slider;BackColor=Theme.Surface;
        }
        protected override AccessibleObject CreateAccessibilityInstance(){return new SliderAccessible(this);}
        private sealed class SliderAccessible:ControlAccessibleObject
        {
            private readonly PercentSlider slider;
            internal SliderAccessible(PercentSlider slider):base(slider){this.slider=slider;}
            public override AccessibleRole Role{get{return AccessibleRole.Slider;}}
            public override string Value{get{return slider.Value+"%";}set{int n;if(Int32.TryParse((value??"").TrimEnd('%'),out n)&&slider.Enabled)slider.Value=n;}}
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
            int left=10,right=Math.Max(left+1,Width-11);float y=Height/2f;float x=left+(right-left)*Value/100f;
            using(Pen rail=new Pen(Color.FromArgb(69,73,84),4)){rail.StartCap=rail.EndCap=LineCap.Round;e.Graphics.DrawLine(rail,left,y,right,y);}
            if(Value>0)using(Pen fill=new Pen(Enabled?Theme.Red:Color.FromArgb(92,94,103),4)){fill.StartCap=fill.EndCap=LineCap.Round;e.Graphics.DrawLine(fill,left,y,x,y);}
            using(Brush thumb=new SolidBrush(Enabled?Theme.Gold:Color.FromArgb(110,112,121)))e.Graphics.FillEllipse(thumb,x-7,y-7,14,14);
            if(Focused&&Enabled)using(Pen focus=new Pen(Theme.Gold,1.2f))e.Graphics.DrawEllipse(focus,x-10,y-10,20,20);
        }
        private void PositionFromMouse(int x){Value=(int)Math.Round(100.0*(x-10)/Math.Max(1,Width-21));}
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(Enabled&&e.Button==MouseButtons.Left){Focus();dragging=true;Capture=true;PositionFromMouse(e.X);}}
        protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(dragging&&Enabled)PositionFromMouse(e.X);}
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(dragging){PositionFromMouse(e.X);dragging=false;Capture=false;}}
        protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture)dragging=false;}
        protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);Cursor=Enabled?Cursors.Hand:Cursors.Default;Invalidate();}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
        protected override bool IsInputKey(Keys keyData){Keys key=keyData&Keys.KeyCode;return key==Keys.Left||key==Keys.Right||key==Keys.Up||key==Keys.Down||key==Keys.Home||key==Keys.End||key==Keys.PageUp||key==Keys.PageDown||base.IsInputKey(keyData);}
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);if(!Enabled)return;
            switch(e.KeyCode){case Keys.Left:case Keys.Down:Value--;break;case Keys.Right:case Keys.Up:Value++;break;case Keys.PageDown:Value-=10;break;case Keys.PageUp:Value+=10;break;case Keys.Home:Value=0;break;case Keys.End:Value=100;break;default:return;}e.Handled=true;e.SuppressKeyPress=true;
        }
    }

    internal sealed class PortChoice
    {
        internal uint Code; internal string Label; internal bool Manual;
        public override string ToString(){return Label;}
    }
    internal sealed class MonitorList:ListBox
    {
        internal SettingsStore Settings;
        private readonly Font nameFont=Theme.Font(10.5f,true), subFont=Theme.Font(8.5f), stateFont=Theme.Font(8), numberFont=Theme.Font(9,true);
        internal MonitorList()
        {
            DrawMode=DrawMode.OwnerDrawFixed;ItemHeight=76;IntegralHeight=false;BorderStyle=BorderStyle.None;
            BackColor=Theme.Surface;ForeColor=Theme.Text;Font=Theme.Font(11);HorizontalScrollbar=false;
        }
        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if(e.Index<0||e.Index>=Items.Count)return;
            DisplayInfo d=(DisplayInfo)Items[e.Index];bool selected=(e.State&DrawItemState.Selected)!=0;
            Rectangle box=Rectangle.Inflate(e.Bounds,-5,-4);
            using(Brush b=new SolidBrush(selected?Color.FromArgb(51,32,40):Theme.Card))e.Graphics.FillRectangle(b,box);
            if(selected)using(Brush b=new SolidBrush(Theme.Red))e.Graphics.FillRectangle(b,box.Left,box.Top,4,box.Height);
            Rectangle screen=new Rectangle(box.Left+13,box.Top+16,32,22);
            using(Pen pen=new Pen(selected?Theme.Gold:Theme.Muted,1.6f))
            {e.Graphics.DrawRectangle(pen,screen);e.Graphics.DrawLine(pen,screen.Left+16,screen.Bottom,screen.Left+16,screen.Bottom+5);e.Graphics.DrawLine(pen,screen.Left+8,screen.Bottom+5,screen.Right-8,screen.Bottom+5);}
            TextRenderer.DrawText(e.Graphics,d.Number,numberFont,screen,Theme.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
            string name=Settings==null?d.Name:Settings.DisplayName(d);
            Rectangle title=new Rectangle(box.Left+56,box.Top+8,Math.Max(0,box.Width-65),25);
            TextRenderer.DrawText(e.Graphics,name,nameFont,title,Theme.Text,TextFormatFlags.Left|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter);
            string state=d.Live?(d.Primary?"Primary · ":"")+d.SizeLabel:"Not active in Windows";
            TextRenderer.DrawText(e.Graphics,state,subFont,new Rectangle(title.X,box.Top+31,title.Width,19),Theme.Muted,TextFormatFlags.Left|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
            string info=d.Live?(d.DdcResponded?"DDC/CI responding":"DDC/CI unavailable"):"Cached display";
            TextRenderer.DrawText(e.Graphics,info,stateFont,new Rectangle(title.X,box.Top+49,title.Width,16),d.Live&&d.DdcResponded?Theme.Green:Theme.Gold,TextFormatFlags.Left|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
        }
        protected override void Dispose(bool disposing){if(disposing){nameFont.Dispose();subFont.Dispose();stateFont.Dispose();numberFont.Dispose();}base.Dispose(disposing);}
    }
    internal sealed class FeatureRow:Panel
    {
        internal readonly byte Code;
        internal PercentSlider Slider;internal Button Apply;internal Label Value;
        private Label name;private bool binding,available;private int original;
        internal event Action<byte,int> Requested;
        internal FeatureRow(byte code,string title)
        {
            Code=code;BackColor=Theme.Surface;Height=52;Margin=new Padding(0,1,0,1);
            name=Theme.Label(title,10,true);Theme.Place(this,name,0,4,112,32);
            Slider=new PercentSlider{Value=0,Height=32,BackColor=Theme.Surface,Margin=new Padding(0),AccessibleName=title+" percentage"};
            Value=Theme.Label("—",10,true,Theme.Muted);Value.TextAlign=ContentAlignment.MiddleRight;
            Apply=Theme.Button("Apply");Apply.Enabled=false;Controls.Add(Slider);Controls.Add(Value);Controls.Add(Apply);
            Resize+=delegate{LayoutRow();};LayoutRow();
            Slider.ValueChanged+=delegate{if(!binding)UpdatePending();};
            Apply.Click+=delegate{if(available&&Requested!=null)Requested(Code,Slider.Value);};
        }
        private void LayoutRow()
        {
            Apply.SetBounds(Math.Max(0,Width-77),6,77,30);Value.SetBounds(Math.Max(0,Width-170),3,81,36);
            Slider.SetBounds(114,6,Math.Max(32,Width-292),30);
        }
        internal void Bind(Feature f,bool enabled)
        {
            binding=true;available=enabled&&f!=null&&f.Supported;original=f!=null&&f.Supported?f.Percent:0;
            Slider.Value=Math.Max(0,Math.Min(100,original));Slider.Enabled=available;Apply.Enabled=false;
            name.ForeColor=available?Theme.Text:Theme.Muted;Value.Text=f!=null&&f.Supported?(f.Percent+"%"):"Unavailable";
            Value.ForeColor=available?Theme.Text:Theme.Muted;binding=false;
        }
        internal void SetBusy(bool busy){Slider.Enabled=available&&!busy;Apply.Enabled=available&&!busy&&Slider.Value!=original;}
        private void UpdatePending(){Value.Text=Slider.Value+"%";Value.ForeColor=Slider.Value!=original?Theme.Gold:Theme.Text;Apply.Enabled=available&&Slider.Value!=original;}
    }
    internal static class Dialogs
    {
        internal static string AskName(IWin32Window owner,string title,string hint,string initial,int max,bool allowEmpty)
        {
            using(Form form=new Form{Text=title,ClientSize=new Size(430,154),BackColor=Theme.Bg,ForeColor=Theme.Text,Font=Theme.Font(10),
                StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false,ShowInTaskbar=false})
            {
                Theme.Place(form,Theme.Label(hint,10,false,Theme.Muted),18,10,394,34);
                TextBox input=new TextBox{Text=initial??"",MaxLength=max,BorderStyle=BorderStyle.FixedSingle,BackColor=Theme.Card,ForeColor=Theme.Text,Font=Theme.Font(11)};
                Theme.Place(form,input,18,52,394,28);Button save=Theme.Button("Save",true),cancel=Theme.Button("Cancel");
                Theme.Place(form,save,306,104,106,34);Theme.Place(form,cancel,190,104,106,34);
                cancel.DialogResult=DialogResult.Cancel;form.CancelButton=cancel;
                save.Click+=delegate{if(!allowEmpty&&String.IsNullOrWhiteSpace(input.Text)){System.Media.SystemSounds.Beep.Play();return;}form.DialogResult=DialogResult.OK;form.Close();};
                form.AcceptButton=save;form.Shown+=delegate{input.Focus();input.SelectAll();};
                return form.ShowDialog(owner)==DialogResult.OK?input.Text.Trim():null;
            }
        }
        internal static PortSetting AddPort(IWin32Window owner,IEnumerable<uint> existing)
        {
            using(Form form=new Form{Text="Add monitor input",ClientSize=new Size(450,282),BackColor=Theme.Bg,ForeColor=Theme.Text,Font=Theme.Font(10),
                StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false,ShowInTaskbar=false})
            {
                Theme.Place(form,Theme.Label("Only add a port that physically exists on your monitor.\nSome monitors use nonstandard input codes.",10,false,Theme.Gold),18,12,414,48);
                ComboBox combo=Theme.Combo();uint[] preferred={0x0F,0x10,0x11,0x12,0x01,0x02,0x03,0x04};
                foreach(uint code in preferred.Concat(Ports.Common).Distinct().Where(x=>!existing.Contains(x)))
                    combo.Items.Add(new PortChoice{Code=code,Label=Ports.Name(code)+"  (0x"+code.ToString("X2")+")"});
                combo.Items.Add(new PortChoice{Code=0,Label="Custom hexadecimal code"});combo.SelectedIndex=0;
                Theme.Place(form,Theme.Label("Input",9,true,Theme.Muted),18,67,414,20);Theme.Place(form,combo,18,89,414,28);
                TextBox raw=new TextBox{MaxLength=4,Text="0x",BackColor=Theme.Card,ForeColor=Theme.Text,BorderStyle=BorderStyle.FixedSingle,Enabled=((PortChoice)combo.SelectedItem).Code==0};
                Theme.Place(form,Theme.Label("Custom code (optional)",9,true,Theme.Muted),18,125,166,22);Theme.Place(form,raw,18,151,166,28);
                TextBox alias=new TextBox{MaxLength=45,BackColor=Theme.Card,ForeColor=Theme.Text,BorderStyle=BorderStyle.FixedSingle};
                Theme.Place(form,Theme.Label("Port nickname (optional)",9,true,Theme.Muted),196,125,236,22);Theme.Place(form,alias,196,151,236,28);
                Label err=Theme.Label("",9,false,Theme.Gold);Theme.Place(form,err,18,186,414,35);
                Button add=Theme.Button("Add input",true),cancel=Theme.Button("Cancel");
                Theme.Place(form,cancel,200,232,112,34);Theme.Place(form,add,320,232,112,34);cancel.DialogResult=DialogResult.Cancel;form.CancelButton=cancel;
                PortSetting answer=null;combo.SelectedIndexChanged+=delegate{raw.Enabled=((PortChoice)combo.SelectedItem).Code==0;};
                add.Click+=delegate
                {
                    uint code=((PortChoice)combo.SelectedItem).Code;
                    if(code==0&&!Ports.TryHex(raw.Text,out code)){err.Text="Enter a valid hexadecimal code from 01 to FF.";return;}
                    if(existing.Contains(code)){err.Text="That input is already available.";return;}
                    answer=new PortSetting{Code=code,Name=alias.Text.Trim(),Manual=true};form.DialogResult=DialogResult.OK;form.Close();
                };
                form.AcceptButton=add;return form.ShowDialog(owner)==DialogResult.OK?answer:null;
            }
        }
    }
    internal sealed class IdentifyWindow:Form
    {
        private System.Windows.Forms.Timer timer;
        protected override bool ShowWithoutActivation{get{return true;}}
        internal IdentifyWindow(DisplayInfo d,string label)
        {
            FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;BackColor=Theme.Bg;StartPosition=FormStartPosition.Manual;ClientSize=new Size(300,150);
            Location=new Point(d.Bounds.Left+(d.Bounds.Width-Width)/2,d.Bounds.Top+(d.Bounds.Height-Height)/2);
            Label number=Theme.Label(d.Number,42,true,Theme.Gold);number.TextAlign=ContentAlignment.MiddleCenter;
            Label title=Theme.Label(label,13,true);title.TextAlign=ContentAlignment.MiddleCenter;
            Theme.Place(this,number,8,5,284,100);Theme.Place(this,title,8,105,284,38);
            timer=new System.Windows.Forms.Timer{Interval=3000};timer.Tick+=delegate{timer.Stop();Close();};Shown+=delegate{timer.Start();};
            FormClosed+=delegate{timer.Dispose();};
        }
    }
}


