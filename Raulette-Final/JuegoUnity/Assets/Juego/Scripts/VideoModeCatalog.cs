using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace Lacetania.Roulette
{
    // Retain the monitor's rational refresh rates (59.94 is distinct from 60).
    internal sealed class VideoModeCatalog
    {
        internal readonly Vector2Int[] Sizes;
        private readonly Resolution[] modes;
        private readonly Dictionary<Vector2Int,RefreshRate[]> rates=new();
        internal VideoModeCatalog(Resolution[] supported,Resolution current)
        {
            modes=supported.Where(m=>m.width>0 && m.height>0 && m.refreshRateRatio.denominator>0 && m.refreshRateRatio.numerator>0).ToArray();
            if(modes.Length==0)modes=new[]{current};
            Sizes=modes.Select(m=>new Vector2Int(m.width,m.height)).Distinct().OrderBy(s=>(long)s.x*s.y).ThenBy(s=>s.x).ToArray();
            foreach(var size in Sizes)rates[size]=modes.Where(m=>m.width==size.x && m.height==size.y).Select(m=>m.refreshRateRatio)
                .GroupBy(r=>Math.Round(r.value,3)).Select(g=>g.First()).OrderBy(r=>r.value).ToArray();
        }
        internal RefreshRate[] Rates(Vector2Int size)=>rates[size];
        internal Vector2Int ClosestSize(int width,int height)
        {
            var best=Sizes[0];long difference=long.MaxValue;
            foreach(var size in Sizes)
            {
                long delta=Math.Abs((long)size.x*size.y-(long)width*height);
                if(delta<difference || delta==difference && Math.Abs(size.x-width)<Math.Abs(best.x-width)){best=size;difference=delta;}
            }
            return best;
        }
        internal RefreshRate ClosestRate(Vector2Int size,double hz)
        {
            var values=Rates(size);var best=values[0];
            foreach(var rate in values)if(Math.Abs(rate.value-hz)<Math.Abs(best.value-hz))best=rate;
            return best;
        }
    }
}
