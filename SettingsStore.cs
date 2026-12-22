using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace Savitar.DisplayControl
{
    internal sealed class PicturePreset
    {
        internal string Name;
        internal int Brightness=-1, Contrast=-1, Volume=-1;
        public override string ToString(){return Name;}
    }
    internal sealed class PortSetting
    {
        internal uint Code;
        internal string Name="";
        internal bool Manual;
    }
    internal sealed class DisplaySettings
    {
        internal string Name="";
        internal readonly Dictionary<uint,PortSetting> Ports = new Dictionary<uint,PortSetting>();
        internal readonly List<PicturePreset> Presets=new List<PicturePreset>();
    }
    internal sealed class SettingsStore
    {
        private readonly string path;
        private readonly Dictionary<string,DisplaySettings> items=new Dictionary<string,DisplaySettings>(StringComparer.OrdinalIgnoreCase);
        internal string LoadWarning="";
        internal SettingsStore(string pathOverride=null)
        {
            path=pathOverride??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SAVITAR","Display Control","settings.xml");
            Load();
        }
        internal DisplaySettings For(string key)
        {
            DisplaySettings s;
            if(!items.TryGetValue(key,out s)){s=new DisplaySettings();items.Add(key,s);}
            return s;
        }
        internal string DisplayName(DisplayInfo d)
        {
            string name=For(d.Key).Name;
            return String.IsNullOrWhiteSpace(name)?d.Name:name;
        }
        internal string PortName(DisplayInfo d,uint port)
        {
            PortSetting p;
            if(For(d.Key).Ports.TryGetValue(port,out p)&&!String.IsNullOrWhiteSpace(p.Name))
                return p.Name+" · "+Savitar.DisplayControl.Ports.Name(port);
            return Savitar.DisplayControl.Ports.Name(port);
        }
        private static string Clean(string input,int max)
        {
            string s=new string((input??"").Where(c=>!Char.IsControl(c)).ToArray()).Trim();
            return s.Length>max?s.Substring(0,max):s;
        }
        private static int Pct(string s)
        {
            int n;
            return Int32.TryParse(s,NumberStyles.Integer,CultureInfo.InvariantCulture,out n)&&n>=0&&n<=100?n:-1;
        }
        private void Load()
        {
            try
            {
                if(!File.Exists(path))return;
                FileInfo fi=new FileInfo(path);if(fi.Length>1024*1024)throw new InvalidDataException("Settings file too large.");
                XmlReaderSettings readOptions=new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=1024*1024};
                XDocument doc;
                using(XmlReader reader=XmlReader.Create(path,readOptions))doc=XDocument.Load(reader);
                if(doc.Root==null||doc.Root.Name!="displayControl")return;
                foreach(XElement element in doc.Root.Elements("display").Take(256))
                {
                    string key=(string)element.Attribute("key");
                    if(String.IsNullOrWhiteSpace(key)||key.Length>256)continue;
                    DisplaySettings settings=For(key);settings.Name=Clean((string)element.Attribute("name"),60);
                    foreach(XElement p in element.Elements("port").Take(255))
                    {
                        uint code; if(!Ports.TryHex((string)p.Attribute("code"),out code))continue;
                        settings.Ports[code]=new PortSetting { Code=code,Name=Clean((string)p.Attribute("name"),45),Manual=((string)p.Attribute("manual")=="1") };
                    }
                    foreach(XElement p in element.Elements("preset").Take(50))
                    {
                        string name=Clean((string)p.Attribute("name"),40);if(String.IsNullOrWhiteSpace(name))continue;
                        var preset=new PicturePreset{Name=name,Brightness=Pct((string)p.Attribute("brightness")),Contrast=Pct((string)p.Attribute("contrast")),Volume=Pct((string)p.Attribute("volume"))};
                        if(preset.Brightness>=0||preset.Contrast>=0||preset.Volume>=0)settings.Presets.Add(preset);
                    }
                }
            }
            catch(Exception ex){LoadWarning="Settings could not be loaded: "+ex.Message;items.Clear();}
        }
        internal bool Save(out string error)
        {
            error="";
            string temp=null;
            try
            {
                string dir=Path.GetDirectoryName(path);
                Directory.CreateDirectory(dir);
                XElement root=new XElement("displayControl",new XAttribute("version","1"));
                foreach(var item in items)
                {
                    DisplaySettings s=item.Value;
                    if(String.IsNullOrEmpty(s.Name)&&s.Ports.Count==0&&s.Presets.Count==0)continue;
                    XElement display=new XElement("display",new XAttribute("key",item.Key),new XAttribute("name",Clean(s.Name,60)));
                    foreach(PortSetting p in s.Ports.Values)
                        display.Add(new XElement("port",new XAttribute("code",p.Code.ToString("X2")),new XAttribute("name",Clean(p.Name,45)),new XAttribute("manual",p.Manual?"1":"0")));
                    foreach(PicturePreset p in s.Presets)
                        display.Add(new XElement("preset",new XAttribute("name",Clean(p.Name,40)),new XAttribute("brightness",p.Brightness),new XAttribute("contrast",p.Contrast),new XAttribute("volume",p.Volume)));
                    root.Add(display);
                }
                temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
                new XDocument(root).Save(temp);
                if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
                return true;
            }
            catch(Exception ex){error=ex.Message;return false;}
            finally{if(temp!=null&&File.Exists(temp))try{File.Delete(temp);}catch{}}
        }
    }
}
