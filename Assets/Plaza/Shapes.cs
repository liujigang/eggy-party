using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>在局部坐标中累积顶点、法线、颜色和三角形。一起运动的零件合成一个网格，需要独立运动的零件分别生成。</summary>
public sealed class Shapes
{
    readonly List<Vector3> points = new List<Vector3>();
    readonly List<Vector3> normals = new List<Vector3>();
    readonly List<Color32> colors = new List<Color32>();
    readonly List<int> indices = new List<int>();
    static Material candy;
    static readonly Dictionary<PrimitiveType, Mesh> meshes = new Dictionary<PrimitiveType, Mesh>();

    /// <summary>在父节点下创建空的变换节点，用作模型定位和旋转的支点。</summary>
    /// <param name="name">层级视图中的节点名称。</param>
    /// <param name="parent">父节点。</param>
    /// <param name="position">相对父节点的局部位置。</param>
    /// <returns>新建节点的 Transform。</returns>
    public static Transform Pivot(string name, Transform parent, Vector3 position)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = position;
        return t;
    }

    /// <summary>将已累积的几何数据上传为一个网格，并绑定共用的顶点色材质。</summary>
    /// <param name="name">对象和网格名称。</param>
    /// <param name="parent">模型的父节点。</param>
    /// <param name="origin">网格原点相对父节点的局部位置。</param>
    /// <param name="readable">后续还需由 CPU 读取网格时设为 true，例如创建网格碰撞体。</param>
    /// <returns>生成的模型节点。</returns>
    public Transform Finish(string name, Transform parent, Vector3 origin = default, bool readable = false)
    {
        var t = Pivot(name, parent, origin);
        if (!candy) candy = new Material(Resources.Load<Shader>("Marshmallow"));
        // 顶点数超过 16 位索引范围时改用 32 位索引，避免较大的场景网格索引溢出。
        var mesh = new Mesh { name = name, indexFormat = points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        mesh.SetColors(colors);
        mesh.SetTriangles(indices, 0);
        // UploadMeshData 的参数表示是否丢弃 CPU 副本，含义与 readable 相反。
        mesh.UploadMeshData(!readable);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = candy;
        return t;
    }

    /// <summary>将 0xRRGGBB 颜色拆为顶点色。此处的 Alpha 通道控制 Marshmallow 着色器中的高光强度。</summary>
    static Color32 Paint(int hex, byte gloss = 255)
        => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, gloss);

    /// <summary>向当前网格追加一个长方体。</summary>
    /// <param name="p">局部中心位置。</param>
    /// <param name="size">沿各局部轴的完整尺寸。</param>
    /// <param name="color">RGB 颜色值。</param>
    /// <param name="q">绕中心的旋转，省略时保持原方向。</param>
    public void Box(Vector3 p, Vector3 size, int color, Quaternion q = default)
    {
        if (q == default) q = Quaternion.identity;
        // 仅首次取出 Unity 内置立方体的网格，之后复用其顶点、面法线和三角形拓扑。
        if (!meshes.TryGetValue(PrimitiveType.Cube, out var mesh) || !mesh)
        {
            var source = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesh = meshes[PrimitiveType.Cube] = source.GetComponent<MeshFilter>().sharedMesh;
            source.SetActive(false);
            Object.Destroy(source);
        }
        int start = points.Count;
        foreach (var v in mesh.vertices) points.Add(p + q * Vector3.Scale(size, v));
        foreach (var n in mesh.normals) normals.Add(q * n);
        // 立方体原索引从零开始，合并时要加上已有顶点数。
        foreach (var id in mesh.triangles) indices.Add(start + id);
        for (int i = 0; i < mesh.vertexCount; i++) colors.Add(Paint(color, 0));
    }

    /// <summary>绕局部 Y 轴生成一圈顶点。自下而上调用，按需将本圈与上一圈连接成三角形带。</summary>
    void Ring(Vector3 p, Quaternion q, Vector3 scale, float radius, float y,
              float nx, float ny, int color, int count, bool connect, byte gloss)
    {
        for (int i = 0; i < count; i++)
        {
            float a = 2f * Mathf.PI * i / count;
            var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            points.Add(p + q * Vector3.Scale(scale, radius * d + y * Vector3.up));
            // 非均匀缩放后，法线要按各轴缩放量的倒数修正并归一化，才能与表面保持垂直。
            normals.Add(q * new Vector3(nx*d.x/scale.x, ny/scale.y, nx*d.z/scale.z).normalized);
            colors.Add(Paint(color, gloss));
        }
        if (!connect) return;
        int start = points.Count - count * 2;
        for (int i = 0; i < count; i++)
        {
            // 最后一个顶点通过取模连回第一个顶点，使接缝闭合。
            int a = start + i, b = start + (i+1)%count;
            indices.Add(a); indices.Add(b); indices.Add(a+count);
            indices.Add(b); indices.Add(b+count); indices.Add(a+count);
        }
    }

    /// <summary>从下极点到上极点逐圈构造椭球。radii 是三个轴的半径，segments 为环向分段数，宜取正偶数。</summary>
    public void Orb(Vector3 p, Vector3 radii, int color, int segments = 16, Quaternion q = default)
    {
        if (q == default) q = Quaternion.identity;
        for (int i = 0; i <= segments/2; i++)
        {
            float a = (i * 2f / segments - .5f) * Mathf.PI;
            float r = Mathf.Cos(a), h = Mathf.Sin(a);
            Ring(p,q,radii,r,h,r,h,color,segments,i != 0,255);
        }
    }

    /// <summary>创建带倒角的圆柱或圆盘。</summary>
    /// <param name="p">局部中心。</param>
    /// <param name="r">外半径。</param>
    /// <param name="height">圆柱的完整高度。</param>
    /// <param name="color">RGB 颜色值。</param>
    /// <param name="bevel">上下边缘的倒角宽度，受半径和半高限制。</param>
    /// <param name="count">圆周分段数。</param>
    /// <param name="q">从局部 Y 轴朝向旋转到目标方向的四元数。</param>
    public void Disc(Vector3 p, float r, float height, int color, float bevel = .06f,
                     int count = 40, Quaternion q = default)
    {
        if (q == default) q = Quaternion.identity;
        float h = height*.5f, b = Mathf.Min(bevel,h,r);
        void Row(float radius,float y,float nx,float ny,bool join=true)
            => Ring(p,q,Vector3.one,radius,y,nx,ny,color,count,join,0);
        // 由底面中心向外展开，经过侧壁再收回顶面中心。各圈的法线决定边缘的光照过渡。
        Row(0,-h,0,-1,false);
        Row(r-b,-h,0,-1);
        Row(r,-h+b,1,0);
        Row(r,h-b,1,0);
        Row(r-b,h,0,1);
        Row(0,h,0,1);
    }

    /// <summary>在两个局部坐标点之间放置一根圆杆，长度由端点距离决定。</summary>
    public void Bar(Vector3 a, Vector3 b, float radius, int color, int sides=12)
    {
        Disc((a+b)*.5f,radius,(a-b).magnitude,color,.02f,sides,Quaternion.FromToRotation(Vector3.up,b-a));
    }

    /// <summary>追加一个平面三角形。顶点顺序决定正面及法线方向。</summary>
    public void Triangle(Vector3 a, Vector3 b, Vector3 c, int color)
    {
        var n = Vector3.Cross(b-a,c-a).normalized;
        foreach (var pt in new[]{a,b,c})
        {
            indices.Add(points.Count);
            points.Add(pt); normals.Add(n); colors.Add(Paint(color));
        }
    }

    /// <summary>用交替的内外顶点和凸起的中心拼出五角星正面。需要双面显示时再反向生成一面。</summary>
    public void Star(Vector3 p, float size, int color, Quaternion q, float depth=.29f)
    {
        var tip = p + q * Vector3.forward * (depth*size);
        Vector3 Corner(int i)
        {
            float angle = i * Mathf.PI / 5;
            return p + q * new Vector3(Mathf.Sin(angle),Mathf.Cos(angle),0) * (size * (i%2==0 ? 1f : .53f));
        }
        for (int i = 0; i < 10; i++)
        {
            Vector3 a = Corner(i+1), b = Corner(i);
            Triangle(tip,a,b,color);
        }
    }
}
