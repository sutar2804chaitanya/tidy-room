using System;
using System.Collections.Generic;
using UnityEngine;

namespace Core.DragDrop
{
    // Cells are indexed from the lower left. The pointer targets the centre
    // of the rotated bounding rectangle, including for even-width shapes.
    public sealed class PackingGrid
    {
        public sealed class Shape
        {
            public static readonly Shape Single=new Shape(new[]{Vector2Int.zero});
            public readonly Vector2Int Size;
            public readonly Vector2Int[] Cells;

            public Shape(Vector2Int[] cells)
            {
                if(cells==null || cells.Length==0) throw new ArgumentException("Empty footprint");
                var unique=new HashSet<Vector2Int>();
                var lo=cells[0];
                var hi=lo;
                foreach(var p in cells)
                {
                    if(!unique.Add(p)) throw new ArgumentException("Repeated footprint cell");
                    lo=Vector2Int.Min(lo,p);
                    hi=Vector2Int.Max(hi,p);
                }
                Size=hi-lo+Vector2Int.one;
                Cells=Array.ConvertAll(cells,p=>p-lo);
            }

            public Shape Clockwise() => new Shape(Array.ConvertAll(Cells,p=>new Vector2Int(p.y,-p.x)));
        }

        public readonly Rect Bounds;
        public readonly Vector2 CellSize;
        readonly object[,] owners;
        public PackingGrid(Rect bounds,Vector2Int size)
        {
            if(size.x<=0 || size.y<=0 || bounds.width<=0 || bounds.height<=0)
                throw new ArgumentOutOfRangeException(nameof(size));
            Bounds=bounds;
            CellSize=new Vector2(bounds.width/size.x,bounds.height/size.y);
            owners=new object[size.x,size.y];
        }

        public Vector2 Center(Vector2Int origin,Vector2Int size) =>
            Bounds.min+Vector2.Scale(CellSize,(Vector2)origin+(Vector2)size*.5f);

        public Vector2Int Origin(Vector2 point,Shape shape)
        {
            var p=point-Bounds.min;
            return Vector2Int.FloorToInt(new Vector2(p.x/CellSize.x,p.y/CellSize.y)
                -((Vector2)shape.Size-Vector2.one)*.5f);
        }

        public bool Fits(Vector2Int origin,Shape shape)
        {
            if(origin.x<0 || origin.y<0 || origin.x+shape.Size.x>owners.GetLength(0) ||
                origin.y+shape.Size.y>owners.GetLength(1)) return false;
            foreach(var p in shape.Cells)
                if(owners[origin.x+p.x,origin.y+p.y]!=null) return false;
            return true;
        }

        public bool Reserve(object owner,Vector2Int origin,Shape shape)
        {
            if(owner==null || !Fits(origin,shape)) return false;
            foreach(var p in shape.Cells) owners[origin.x+p.x,origin.y+p.y]=owner;
            return true;
        }

        public void Release(object owner)
        {
            for(int x=0;x<owners.GetLength(0);x++)
            for(int y=0;y<owners.GetLength(1);y++)
                if(ReferenceEquals(owners[x,y],owner)) owners[x,y]=null;
        }
    }
}
