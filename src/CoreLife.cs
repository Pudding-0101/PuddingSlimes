using System;
using System.Collections.Generic;
using System.Globalization;

namespace Pudding.Slimes
{
    // One entry per expiry time, not per gram. The serialized float list stores
    // alternating seconds remaining and kg, soonest expiry first.
    internal sealed class CoreLife
    {
        internal const int LuxPerKg=1800, RadsPerKg=250, Cycle=600;
        internal readonly int Lifetime;
        private readonly List<float> data;
        internal CoreLife(bool nuclear,List<float> saved)
        {
            Lifetime=(nuclear?20:10)*Cycle;
            data=saved;
            if(data.Count%2!=0) data.Clear();
        }
        internal float Total
        {
            get
            {
                float kg=0;
                for(int i=1;i<data.Count;i+=2) kg+=data[i];
                return kg;
            }
        }
        internal float Expired
        {
            get
            {
                float kg=0;
                for(int i=0;i<data.Count && data[i]<=0;i+=2) kg+=data[i+1];
                return kg;
            }
        }
        internal float Active => Math.Max(0,Total-Expired);
        internal int Count => data.Count/2;
        internal int Portions => (int)Math.Ceiling(Total);
        internal float First => data.Count==0 ? 0 : data[0];
        internal float Last => data.Count==0 ? 0 : data[data.Count-2];
        internal int Lux => (int)Math.Min(int.MaxValue,Math.Round((double)Active*LuxPerKg,MidpointRounding.AwayFromZero));
        internal float Rads => Active*RadsPerKg;

        internal void Add(float kg,float remaining)
        {
            if(!(kg>0)) return;
            remaining=Math.Max(0,Math.Min(Lifetime,remaining));
            int i=0;
            while(i<data.Count && data[i]<remaining) i+=2;
            if(i<data.Count && data[i]==remaining) data[i+1]+=kg;
            else { data.Insert(i,remaining); data.Insert(i+1,kg); }
        }
        internal void Restore(float kg,float elapsed)
        {
            if(data.Count==0) Add(kg,Lifetime-elapsed);
            else Match(kg);
        }
        internal void Match(float kg)
        {
            float change=kg-Total;
            if(change>0) Add(change,Lifetime);
            else if(change<0) Take(-change,null);
        }
        internal void Take(float kg,CoreLife dest)
        {
            if(dest==this) return;
            while(kg>0 && data.Count!=0)
            {
                float piece=Math.Min(kg,data[1]);
                dest?.Add(piece,data[0]);
                kg-=piece;
                if(piece==data[1]) data.RemoveRange(0,2);
                else data[1]-=piece;
            }
        }
        internal void Advance(float dt)
        {
            if(!(dt>0)) return;
            for(int i=0;i<data.Count;i+=2) data[i]=Math.Max(0,data[i]-dt);
            // Multiple expired batches may be held in storage until released.
            while(data.Count>=4 && data[2]==0)
            {
                data[1]+=data[3];
                data.RemoveRange(2,2);
            }
        }
        internal float RemainingAt(int portion)
        {
            float offset=Math.Max(0,portion);
            for(int i=0;i<data.Count;i+=2)
            {
                if(offset<data[i+1]) return data[i];
                offset-=data[i+1];
            }
            return Last;
        }
        internal string Duration(float seconds)
        {
            if(seconds<=0) return SlimeText.Pick("已失活","Inactive");
            string cycles=seconds<6 ? "<0.01" : (seconds/Cycle).ToString("0.##",CultureInfo.InvariantCulture);
            int percent=(int)Math.Ceiling(100d*seconds/Lifetime);
            return cycles+" / "+(Lifetime/Cycle)+SlimeText.Pick(" 周期（"," cycles (")+percent+SlimeText.Pick("%）","%)");
        }
    }
}
