using System.Collections.Generic;
using UnityEngine;
using Watermelon.JellyMerge;

public static class Extensions
{
    public static bool IsColor(this CellType color)
    {
        return (int)color >= (int)CellType.Color1 && (int)color <= (int)CellType.Color64;
    }

    public static bool IsSpaceOr(this CellType color, CellType spaceOr)
    {
        return color == CellType.None || color == spaceOr;
    }

    public static Mesh GenerateBorder(this Level level, Vector2 environmentSize)
    {
        List<Vector3> verts = new List<Vector3>();
        List<int>     tris  = new List<int>();

        // top plane
        float mostLeftX  = -(environmentSize.x - level.size.x) * 0.5f - 0.5f;
        float mostRightX = level.size.x - mostLeftX - 1f;
        float mostLowZ   = -(environmentSize.y - level.size.y) * 0.5f;
        float mostHighZ  = level.size.y - mostLowZ;

        verts.Add(new Vector3(mostLeftX, 1f, mostHighZ));
        verts.Add(new Vector3(-0.5f, 1f, mostHighZ));
        verts.Add(new Vector3(level.size.x - 0.5f, 1f, mostHighZ));
        verts.Add(new Vector3(mostRightX, 1f, mostHighZ));

        verts.Add(new Vector3(mostLeftX, 1f, level.size.y - 0.5f));
        verts.Add(new Vector3(-0.5f, 1f, level.size.y - 0.5f));
        verts.Add(new Vector3(level.size.x - 0.5f, 1f, level.size.y - 0.5f));
        verts.Add(new Vector3(mostRightX, 1f, level.size.y - 0.5f));

        tris.AddRange(new int[] { 0, 5, 4 });
        tris.AddRange(new int[] { 0, 1, 5 });
        tris.AddRange(new int[] { 1, 2, 6 });
        tris.AddRange(new int[] { 1, 6, 5 });
        tris.AddRange(new int[] { 2, 3, 7 });
        tris.AddRange(new int[] { 2, 7, 6 });

        verts.Add(new Vector3(mostLeftX, 1f, -0.5f));
        verts.Add(new Vector3(-0.5f, 1f, -0.5f));
        verts.Add(new Vector3(level.size.x - 0.5f, 1f, -0.5f));
        verts.Add(new Vector3(mostRightX, 1f, -0.5f));

        tris.AddRange(new int[] { 4, 9, 8 });
        tris.AddRange(new int[] { 4, 5, 9 });
        tris.AddRange(new int[] { 6, 7, 11 });
        tris.AddRange(new int[] { 6, 11, 10 });

        verts.Add(new Vector3(mostLeftX, 1f, mostLowZ));
        verts.Add(new Vector3(-0.5f, 1f, mostLowZ));
        verts.Add(new Vector3(level.size.x - 0.5f, 1f, mostLowZ));
        verts.Add(new Vector3(mostRightX, 1f, mostLowZ));

        tris.AddRange(new int[] { 8, 9, 13 });
        tris.AddRange(new int[] { 8, 13, 12 });
        tris.AddRange(new int[] { 9, 10, 14 });
        tris.AddRange(new int[] { 9, 14, 13 });
        tris.AddRange(new int[] { 10, 15, 14 });
        tris.AddRange(new int[] { 10, 11, 15 });

        // vertical borders
        verts.Add(new Vector3(-0.5f, 1f, level.size.y - 0.5f)); //16
        verts.Add(new Vector3(level.size.x - 0.5f, 1f, level.size.y - 0.5f));
        verts.Add(new Vector3(-0.5f, 0f, level.size.y - 0.5f));
        verts.Add(new Vector3(level.size.x - 0.5f, 0f, level.size.y - 0.5f));
        verts.Add(new Vector3(-0.5f, 1f, -0.5f)); //20
        verts.Add(new Vector3(level.size.x - 0.5f, 1f, -0.5f));
        verts.Add(new Vector3(-0.5f, 0f, -0.5f));
        verts.Add(new Vector3(level.size.x - 0.5f, 0f, -0.5f)); //23

        tris.AddRange(new int[] { 20, 16, 18 });
        tris.AddRange(new int[] { 20, 18, 22 });
        tris.AddRange(new int[] { 16, 17, 19 });
        tris.AddRange(new int[] { 16, 19, 18 });
        tris.AddRange(new int[] { 17, 21, 19 });
        tris.AddRange(new int[] { 19, 21, 23 });

        Mesh mesh = new Mesh
        {
            vertices  = verts.ToArray(),
            triangles = tris.ToArray()
        };
        mesh.RecalculateNormals();
        return mesh;
    }
}