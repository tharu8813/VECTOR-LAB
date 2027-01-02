using System.Collections.Generic;

namespace VectorLab.Research
{
    public readonly struct BankEntry
    {
        public readonly double When;
        public readonly string At;
        public readonly int Won;
        public readonly int After;
        public BankEntry(double when,string at,int won,int after){When=when;At=at;Won=won;After=after;}
    }

    // Tracks account balance deltas for the Vector Bank statement without cluttering RefinedSkinPreview.
    public sealed class BankStatementLedger
    {
        public const int MaxEntries=30;
        private readonly List<BankEntry> entries=new List<BankEntry>(MaxEntries+1);
        private int lastKnown=int.MinValue;
        private string pendingLabel;

        public IReadOnlyList<BankEntry> Entries=>entries;

        public void TagNext(string label){pendingLabel=label;}
        public void ClearPending(){pendingLabel=null;}

        public void Step(double clock,TownWallet wallet,string defaultDeposit,string defaultPayment)
        {
            if(wallet==null)return;
            int now=wallet.Account;
            if(lastKnown==int.MinValue){lastKnown=now;pendingLabel=null;return;}
            if(now==lastKnown){pendingLabel=null;return;}
            int delta=now-lastKnown;
            lastKnown=now;
            string label=pendingLabel??(delta>0?defaultDeposit:defaultPayment);
            pendingLabel=null;
            entries.Insert(0,new BankEntry(clock,label,delta,now));
            if(entries.Count>MaxEntries)entries.RemoveAt(MaxEntries);
        }
    }
}
