using System;
using System.Runtime.InteropServices;

// The destruction core (native/kaiju_core.cpp). Proven against Godot's by tools/unity/check_core.py.
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct KcVertex
{
    public float px, py, pz, nx, ny, nz;
    public byte r, g, b, a;
    public float u, v;
}

// One toppling part from kc_topple: part is the grounded part's label (1-based, as kc_label numbers them),
// level the lowest y level whose load overhangs its support, dirX/dirZ the tip direction (one of them 0, the
// other -1 or 1, or both 0), pivotX/pivotZ the box edge it tips over (or the centre of mass on the free axis).
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct KcTip
{
    public int part, level, dirX, dirZ;
    public float pivotX, pivotZ;
}

// One debris particle from kc_debris: world position, the cell's palette colour (R | G<<8 | B<<16, alpha 255),
// world velocity and the per-particle hash it was scattered by.
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct KcParticle
{
    public float px, py, pz;
    public uint color;
    public float vx, vy, vz;
    public uint seed;
}

// The C entry points of kaiju_core.dll (unity/native/kaiju_core.cpp), each documented at its definition there.
// Grids are w x h x d bytes indexed x + z*w + y*w*d; a cell value of 0 is empty. The caller owns every buffer
// and sizes it; nothing here checks a length beyond the cap arguments. Callers: City.cs, CityDraw.cs,
// CityDraw.BodyBite.cs, Debris.cs, SliceGame.cs.
public static unsafe class Native
{
    const string L = "kaiju_core";

    // The core's ABI version; returns 1.
    [DllImport(L)] public static extern int kc_version();
    // Clears every cell whose centre is within r of (cx, cy, cz), in cells, in cells and (when not null) drawn;
    // writes up to cap removed indices to output and returns how many were removed.
    [DllImport(L)] public static extern int kc_carve_sphere(byte* cells, byte* drawn, int w, int h, int d, float cx, float cy, float cz, float r, int* output, int cap);
    // Labels each cell's grounded part in lab (1, 2, ... in scan order, 0 not grounded) and returns the part count.
    [DllImport(L)] public static extern int kc_label(byte* cells, byte* fix, int hasFixtures, int w, int h, int d, int* lab);
    // Packs the ungrounded parts into output, part by part, with each part's size in sizes; returns the parts
    // written and stores the cells written in total.
    [DllImport(L)] public static extern int kc_islands(int* lab, byte* cells, byte* fix, int hasFixtures, int w, int h, int d, int* output, int outCap, int* sizes, int sizeCap, int* total);
    // Finds, for each of count grounded parts, the lowest level that tips (see KcTip); returns the tips written.
    [DllImport(L)] public static extern int kc_topple(int* lab, byte* cells, byte* fix, int w, int h, int d, int count, KcTip* output, int cap);
    // Counts the solid cells of region (rx, ry, rz) and writes their box to lo (inclusive) and hi (exclusive).
    [DllImport(L)] public static extern int kc_region_bbox(byte* cells, int w, int h, int d, int rx, int ry, int rz, int* lo, int* hi);
    // Writes the box of the n listed cells to lo (inclusive) and hi (exclusive).
    [DllImport(L)] public static extern void kc_cells_bounds(int* index, int n, int w, int d, int* lo, int* hi);
    // Copies the n listed cells (cells, drawn, looks) into the smaller dst grids at offset lo and clears cells
    // and drawn at the source. The dst grids must be zero-filled by the caller.
    [DllImport(L)] public static extern void kc_cells_move(byte* cells, byte* drawn, byte* looks, int* index, int n, int w, int d, int* lo, int nw, int nd, byte* dstCells, byte* dstDrawn, byte* dstLooks);
    // Makes a mesher for one w x h x d grid with its looks, palette (RGBA per look), finish table, origin
    // (fx, fy, fz), voxel size and z mirror. Free it with kc_mesher_destroy.
    [DllImport(L)] public static extern IntPtr kc_mesher_create(int w, int h, int d, int ox, int oy, int oz, float fx, float fy, float fz, float voxel, byte* looks, byte* palette, byte* finish, int mirror);
    // Frees a mesher from kc_mesher_create.
    [DllImport(L)] public static extern void kc_mesher_destroy(IntPtr m);
    // Meshes region (rx, ry, rz) of grid g into this thread's buffers and returns their vertex and index counts;
    // call kc_mesh_copy on the same thread to copy them out.
    [DllImport(L)] public static extern void kc_mesh_region(IntPtr m, byte* g, int rx, int ry, int rz, int* outVerts, int* outIndex);
    // Copies the last kc_mesh_region result of this thread into arrays sized from its counts.
    [DllImport(L)] public static extern void kc_mesh_copy(KcVertex* verts, uint* index);
    // Turns the first min(n, cap) listed cells into particles: positions through mat (column-major, Unity axes),
    // the body's velocity plus a burst away from centre seeded by tick; returns the particles written.
    [DllImport(L)] public static extern int kc_debris(IntPtr m, int* index, int n, float* mat, float* velocity, float* centre, float burst, float up, float scatter, uint tick, KcParticle* output, int cap);
}
