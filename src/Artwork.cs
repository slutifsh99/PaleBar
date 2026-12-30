using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PaleBar
{
    // All coordinates are expressed on the same 1920x1080 canvas as the movie.
    internal sealed class Artwork : IDisposable
    {
        private struct Tile { public Rect Uv; public float W,H; }
        private readonly Texture2D atlas;
        private readonly Dictionary<string,Tile> sprites = new Dictionary<string,Tile>();
        private readonly Tile[] icons = new Tile[Rooms.Count+1], names = new Tile[Rooms.Count+1];
        private readonly Tile[] digits = new Tile[10], small = new Tile[10];
        private float x,y,s;

        public Artwork()
        {
            var assembly = typeof(Artwork).Assembly;
            using (var file = assembly.GetManifestResourceStream("PaleBar.Atlas.png"))
            using (var stream = new MemoryStream())
            {
                file.CopyTo(stream);
                atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(atlas,stream.ToArray(),true))
                    throw new InvalidDataException("Bad HUD data");
            }
            atlas.hideFlags = HideFlags.HideAndDontSave;
            atlas.wrapMode = TextureWrapMode.Clamp;
            atlas.filterMode = FilterMode.Bilinear;
            using (var file = assembly.GetManifestResourceStream("PaleBar.Atlas.tsv"))
            using (var reader = new StreamReader(file))
            {
                string row;
                // Use the char[] overload available on both the older Mono
                // player (API 77) and the Unity 6 player (API 78).
                char[] tabs = { '\t' };
                while ((row=reader.ReadLine()) != null)
                {
                    string[] p=row.Split(tabs);
                    int u=int.Parse(p[1]),v=int.Parse(p[2]),w=int.Parse(p[3]),h=int.Parse(p[4]);
                    var uv = new Rect(2f*u/atlas.width, 1-2f*(v+h)/atlas.height,
                        2f*w/atlas.width,2f*h/atlas.height);
                    sprites.Add(p[0],new Tile { Uv=uv,W=w,H=h });
                }
            }
            for(int i=1;i<=Rooms.Count;++i) { icons[i]=sprites["i"+i]; names[i]=sprites["n"+i]; }
            for(int i=0;i<10;++i) { digits[i]=sprites["a"+i]; small[i]=sprites["b"+i]; }
        }

        private void Draw(Tile tile,float left,float top,float width = -1)
        {
            float w=width<0?tile.W:width;
            if (w <= 0) return;
            GUI.DrawTextureWithTexCoords(new Rect(x+left*s, y+top*s, w*s, tile.H*s),atlas,tile.Uv,true);
        }

        private float Number(int value,float right,Tile[] font)
        {
            do
            {
                var t=font[value%10];
                right -= t.W-7;
                Draw(t,right-3,14);
                value/=10;
            } while(value>0);
            return right;
        }

        public void Paint(int id, string scene, Reading r, float scale, bool top)
        {
            s=scale;
            x=Mathf.Round((Screen.width-640*s)*.5f);
            y=Mathf.Round(top ? 20*s : Screen.height-108*s);
            Draw(icons[id],0,0);
            Tile name = scene=="GG_Vengefly" ? sprites["复仇蝇之王"] :
                        scene=="GG_Mantis_Lords" ? sprites["螳螂领主"] : names[id];
            Draw(name,101,14);
            if (!string.IsNullOrEmpty(r.Caption)) Draw(sprites[r.Caption],106+name.W,14);
            float edge=Number(r.Max,604,small);
            Draw(sprites["b/"],edge-16,14);
            Number(r.Hp,edge-19,digits);
            Draw(sprites["rim"],85,48);
            Draw(sprites["life"],102,55,506f*r.Hp/r.Max);
            for(int j=1;j<=3;j++)Draw(sprites["tick"],101+126.5f*j,54);
        }
        public void Dispose() { if(atlas)UnityEngine.Object.Destroy(atlas); }
    }
}
