using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace FastBoost
{
    public class AppRule
    {
        public string Path { get; set; }
        public string Name { get; set; }
        public string Priority { get; set; }
        public string AffinityMask { get; set; }
        public bool TrimWorkingSet { get; set; }
        public bool IoHigh { get; set; }
        public bool NoPowerThrottle { get; set; }
        public bool KeepAwake { get; set; }
        public bool AutoStart { get; set; }
        public bool MeasureFps { get; set; }
        public string Note { get; set; }

        public AppRule()
        {
            Path = "";
            Name = "";
            Priority = "高";
            AffinityMask = "";
            TrimWorkingSet = true;
            IoHigh = true;
            NoPowerThrottle = true;
            KeepAwake = false;
            AutoStart = false;
            MeasureFps = false;
            Note = "";
        }

        public AppRule Clone()
        {
            AppRule r = new AppRule();
            r.Path = Path;
            r.Name = Name;
            r.Priority = Priority;
            r.AffinityMask = AffinityMask;
            r.TrimWorkingSet = TrimWorkingSet;
            r.IoHigh = IoHigh;
            r.NoPowerThrottle = NoPowerThrottle;
            r.KeepAwake = KeepAwake;
            r.AutoStart = AutoStart;
            r.MeasureFps = MeasureFps;
            r.Note = Note;
            return r;
        }
    }

    public class RuleStore
    {
        public bool HighPerfOverlay { get; set; }
        public List<AppRule> Apps { get; set; }

        public RuleStore()
        {
            HighPerfOverlay = true;
            Apps = new List<AppRule>();
        }

        public static string FilePath()
        {
            return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "rules.json");
        }

        public static RuleStore Load()
        {
            RuleStore st = null;
            try
            {
                string p = FilePath();
                if (File.Exists(p))
                {
                    string txt = File.ReadAllText(p, System.Text.Encoding.UTF8);
                    if (txt != null && txt.Trim().Length > 0)
                    {
                        JavaScriptSerializer ser = new JavaScriptSerializer();
                        st = ser.Deserialize<RuleStore>(txt);
                    }
                }
            }
            catch (Exception)
            {
                st = null;
            }
            if (st == null) st = new RuleStore();
            if (st.Apps == null) st.Apps = new List<AppRule>();
            for (int i = 0; i < st.Apps.Count; i++)
            {
                if (st.Apps[i] == null) { st.Apps.RemoveAt(i); i--; continue; }
                if (st.Apps[i].Name == null) st.Apps[i].Name = Path.GetFileNameWithoutExtension(st.Apps[i].Path == null ? "" : st.Apps[i].Path);
                if (st.Apps[i].Path == null) st.Apps[i].Path = "";
                if (st.Apps[i].Priority == null) st.Apps[i].Priority = "高";
                if (st.Apps[i].Priority == "High") st.Apps[i].Priority = "高";
                if (st.Apps[i].Priority == "AboveNormal") st.Apps[i].Priority = "高于正常";
                if (st.Apps[i].Priority == "Normal") st.Apps[i].Priority = "普通";
                if (st.Apps[i].AffinityMask == null) st.Apps[i].AffinityMask = "";
                if (st.Apps[i].Note == null) st.Apps[i].Note = "";
            }
            return st;
        }

        public bool Save()
        {
            try
            {
                JavaScriptSerializer ser = new JavaScriptSerializer();
                string txt = ser.Serialize(this);
                File.WriteAllText(FilePath(), txt, new System.Text.UTF8Encoding(false));
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
