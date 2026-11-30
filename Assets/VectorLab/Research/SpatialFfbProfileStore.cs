using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace VectorLab.Research
{
    // Preferences contain only virtual gain/polarity, never arm or qualification state.
    public sealed class SpatialFfbProfileStore
    {
        public const int Capacity=16;
        private readonly List<SpatialFfbVirtualProfile> entries=new List<SpatialFfbVirtualProfile>();
        public int Count=>entries.Count;
        public SpatialFfbProfileStore Copy()
        {
            var copy=new SpatialFfbProfileStore();copy.entries.AddRange(entries);return copy;
        }
        public bool TryGet(Guid instance,Guid product,out SpatialFfbVirtualProfile profile)
        {
            foreach(var item in entries)if(item.Matches(instance,product)){profile=item;return true;}
            profile=default;return false;
        }
        public bool Set(SpatialFfbVirtualProfile profile)
        {
            if(!profile.Valid)return false;
            for(int i=0;i<entries.Count;i++)if(entries[i].Matches(profile.Instance,profile.Product))
            {entries[i]=profile;return true;}
            if(entries.Count>=Capacity)return false;
            entries.Add(profile);return true;
        }
        public bool Remove(Guid instance,Guid product)
        {
            int i=entries.FindIndex(p=>p.Matches(instance,product));
            if(i<0)return false;entries.RemoveAt(i);return true;
        }
        public string Encode()
        {
            var s=new StringBuilder("1");
            foreach(var item in entries)
                s.Append('|').Append(item.Instance.ToString("N")).Append(',').Append(item.Product.ToString("N"))
                    .Append(',').Append(item.Inverted?"1":"0").Append(',').Append(item.Gain.ToString("R",CultureInfo.InvariantCulture));
            return s.ToString();
        }
        public static bool TryDecode(string text,out SpatialFfbProfileStore store)
        {
            store=new SpatialFfbProfileStore();
            if(string.IsNullOrEmpty(text))return true;
            if(text.Length>4096)return false;
            string[] records=text.Split('|');
            if(records[0]!="1"||records.Length>Capacity+1)return false;
            var parsed=new SpatialFfbProfileStore();
            for(int i=1;i<records.Length;i++)
            {
                string[] p=records[i].Split(',');
                if(p.Length!=4||!Guid.TryParseExact(p[0],"N",out Guid instance)||!Guid.TryParseExact(p[1],"N",out Guid product)||
                    (p[2]!="0"&&p[2]!="1")||!double.TryParse(p[3],NumberStyles.Float,CultureInfo.InvariantCulture,out double gain)||
                    parsed.TryGet(instance,product,out _)||!parsed.Set(new SpatialFfbVirtualProfile(instance,product,p[2]=="1",gain)))return false;
            }
            store=parsed;return true;
        }
    }

    // Reports observations only. No preferences or diagnostic results can arm hardware.
    public static class SpatialFfbQualification
    {
        public const bool PhysicalOutputAvailable=false;
        public static string Report(SpatialFfbDiscovery.Result scan,Guid instance,Guid product,SpatialFfbDiscovery.Preparation plan)
        {
            bool identity=SpatialFfbDiscovery.TrySelect(scan,instance,product,out _);
            return "FFB QUALIFICATION / PHYSICAL OUTPUT BLOCKED\n"+
                "Fresh discovery snapshot: "+(scan!=null&&scan.Success&&!scan.Truncated?"AVAILABLE":"MISSING/INCOMPLETE")+"\n"+
                "Exact GUID pair / one actuator / constant force: "+(identity?"PASS":"NOT VERIFIED")+"\n"+
                "Instance: "+instance.ToString("D")+"\nProduct: "+product.ToString("D")+"\n"+
                "Dry-run descriptor: "+(identity&&plan!=null&&plan.Success?"PASS (software only)":"NOT VERIFIED")+"\n"+
                "Actual steering axis and polarity: NOT VERIFIED\n"+
                "Measured force/torque and safe limits: NOT VERIFIED\n"+
                "Driver/firmware duration expiry and emergency cutoff: NOT VERIFIED\n"+
                "Device disconnect, application freeze and driver stall: NOT VERIFIED\n"+
                "Unity player and physical wheel test: NOT VERIFIED\n"+
                "This report is diagnostic, not authorization to enable a motor.";
        }
    }
}
