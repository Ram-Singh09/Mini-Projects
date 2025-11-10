using System;
using System.Drawing;

public sealed class Snake_Shape_Node
{
    public Vec2f Position, Direction, Left, Right;
    public float Radius;

    public Snake_Shape_Node Next = null;
}

public sealed class Snake
{
    // Vars -------------------------------

    // joint points
    private Snake_Shape_Node[] Points;

    // speed related
    private float Speed = 0.2f;

    // helpers
    private readonly byte Points_count = 10;
    private readonly float Dis_bw_nodes = 10.0f;

    // Functions --------------------------

    /// <param name="aPoint_count"> Num of points in body</param>
    /// <param name="aSizes"> Radius of each point to draw shape</param>
    /// <exception cref="System.Exception"></exception>
    public Snake(byte aPoint_count, float[] aSizes)
    {
        // error check
        if (aSizes == null || aSizes.Length < aPoint_count)
        {
            Console.WriteLine("incorrect sizes for points");
            return;
        }

        // init vars
        Points_count = aPoint_count > 2 ? aPoint_count : (byte)2;
        Points = new Snake_Shape_Node[Points_count];

        // for easy access
        Snake_Shape_Node Temp, Head;

        // head point
        Head = Points[0] = new Snake_Shape_Node();
        Head.Position = new Vec2f(0.0f, 0.0f);
        Head.Direction = Utility.Angle_To_Dir2D(90.0f);
        Head.Radius = aSizes[0];
        Head.Left = Head.Position + Utility.Angle_To_Dir2D(Utility.Dir2D_To_Angle(Head.Direction) - 90.0f) * Head.Radius;
        Head.Right = Head.Position + Utility.Angle_To_Dir2D(Utility.Dir2D_To_Angle(Head.Direction) + 90.0f) * Head.Radius;

        // other points
        for (int i = 1; i < Points_count; i++)
        {
            Temp = Points[i] = new Snake_Shape_Node();
            Head = Points[i - 1];

            Temp.Position = new Vec2f(Head.Position.X, Head.Position.Y + Dis_bw_nodes);
            Temp.Direction = Utility.Dir_To(Temp.Position, Head.Position);
            Temp.Radius = aSizes[i];
            Temp.Left = Temp.Position + Utility.Angle_To_Dir2D(Utility.Dir2D_To_Angle(Temp.Direction) - 90.0f) * Temp.Radius;
            Temp.Right = Temp.Position + Utility.Angle_To_Dir2D(Utility.Dir2D_To_Angle(Temp.Direction) + 90.0f) * Temp.Radius;
            Temp.Next = Head;
        }

    }

    public void Set_Pos(Vec2f aPos, float aDelta)
    {
        // specifically for head
        Snake_Shape_Node Temp = Points[0], Head;
        Temp.Direction = Utility.Dir_To(Temp.Position, aPos);
        Temp.Position += Temp.Direction * Speed * aDelta;

        // perpendicular left(negate to make right)
        Vec2f Perp = new Vec2f(-Temp.Direction.Y, Temp.Direction.X);

        Temp.Left = Temp.Position + Perp * Temp.Radius;
        Temp.Right = Temp.Position - Perp * Temp.Radius;

        for (int i = 1; i < Points.Length; i++)
        {
            // set ref
            Temp = Points[i];
            Head = Points[i - 1];

            // set data
            Temp.Direction = Utility.Dir_To(Temp.Position, Head.Position);
            Temp.Position = Head.Position - Temp.Direction * Dis_bw_nodes;
            
            Perp = new Vec2f(-Temp.Direction.Y, Temp.Direction.X);

            Temp.Left = Temp.Position + Perp * Temp.Radius;
            Temp.Right = Temp.Position - Perp * Temp.Radius;
        }

    }

    // made like triangle strip not triangle all points are unique
    public void Get_Draw_Points(Span<Vec2f> Draw_points)
    {
        ushort Index = 0;
        Snake_Shape_Node Current;

        // right side
        for (int i = 0; i < Points.Length; i++)
            Draw_points[Index++] = Points[i].Right;

        // left side fliped to maintain order 
        for (int i = Points.Length -1; i >= 0; i--)
            Draw_points[Index++] = Points[i].Left;
    }
    
}
