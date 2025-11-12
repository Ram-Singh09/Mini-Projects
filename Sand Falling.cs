using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Runtime.Versioning;
using Raylib_cs;

// for registering
public sealed class Falling_Sand_Sim
{
    // Vars ----------------------------

    // all cells
    private Cell[] Cells;

    // manage active cells
    private Dictionary<int, int> Active_cells;
    private List<int> New_cadates, Removed_cadates;

    // temprature related
    private short Base_temprature;

    // cells data
    private readonly Vec2i Cell_size, Cell_count;

    // helpers
    private KeyboardKey Current_key, Last_key;
    private Timed_Text Cell_name;
    private Random Rand;
    private readonly int[] Index_finder;

    // Functions -----------------------

    // cons
    public Falling_Sand_Sim()
    {
        // init vars
        Cell_count = new Vec2i(50, 50);
        Cell_size = new Vec2i(10, 10);
        Base_temprature = 30;
        Cells = new Cell[Cell_count.X * Cell_count.Y];
        Active_cells = new Dictionary<int, int>(20);
        Cell_name = new Timed_Text()
        {
            Font_size = 24,
            Time_ms = 2 * 1000,
            Txt_color = Color.White,
            Position = new Vec2i(0, 0)
        };
        New_cadates = new List<int>(Cells.Length / 20);
        Removed_cadates = new List<int>(Cells.Length / 20);
        Rand = new Random();

        for (int i = 0; i < Cell_count.Y; i++)
            for (int j = 0; j < Cell_count.X; j++)
            {
                Cells[i * Cell_count.X + j] = new Cell(true);
                Cells[i * Cell_count.X + j].Shape =
                new Rectangle(j * Cell_size.X, i * Cell_size.Y, Cell_size.X, Cell_size.Y);
            }

        // in clock wise oreder strting top left
        Index_finder = new int[8]
        {-Cell_count.X - 1, -Cell_count.X, -Cell_count.X + 1,
        1, Cell_count.X + 1, Cell_count.X, Cell_count.X - 1, -1};
    }

    // sim update
    public void Update()
    {
        Add_Cell();
        Simulate();
        Draw();
    }

    private void Simulate()
    {
        // helper
        bool Updated = false;
        int Index = 0;

        // clear list for new candidates
        New_cadates.Clear();
        Removed_cadates.Clear();

        // update all active indicies
        foreach (KeyValuePair<int, int> i in Active_cells)
        {
            // updation checker
            Updated = false;
            Index = i.Value;

            // sim heat
            Updated = Simulate_Heat(i.Value) ? true : Updated;

            // skip if static
            if ((Cells[i.Value].State & Cell_State.Static) == 0)
            {
                // simulate falling
                if ((Cells[Index].State & Cell_State.Omni_flow) > 0)
                    Updated = Simulate_Flow(Index, (Cells[Index].State & Cell_State.Dir_up) > 0) ? true : Updated;
                else if ((Cells[Index].State & Cell_State.Omni_flow) == 0)
                    Updated = Simulate_Fall(Index) ? true : Updated;
            }

            // keep in active list else remove
            if (Updated) New_cadates.Add(Index);
            else Removed_cadates.Add(Index);
        }

        // remove candidtaes from active list
        for (int i = 0; i < Removed_cadates.Count; i++)
            Active_cells.Remove(Removed_cadates[i]);
        
        // add new candidtaes to active list
        for (int i = 0; i < New_cadates.Count; i++)
            Add_Neighbours(New_cadates[i]);
    }

    // adding cells
    private void Add_Cell()
    {
        // set key
        Current_key = (KeyboardKey)Raylib.GetKeyPressed();

        // manage key
        if (Current_key == KeyboardKey.Null) Current_key = Last_key;
        else
        {
            Last_key = Current_key;

            // show element name
            switch (Current_key)
            {
                case KeyboardKey.Kp0: Cell_name.Txt = "Eraser"; Cell_name.Start = true; break;
                case KeyboardKey.Kp1: Cell_name.Txt = "Sand"; Cell_name.Start = true; break;
                case KeyboardKey.Kp2: Cell_name.Txt = "Water"; Cell_name.Start = true; break;
                case KeyboardKey.Kp3: Cell_name.Txt = "Wood"; Cell_name.Start = true; break;
                case KeyboardKey.Kp4: Cell_name.Txt = "Fire"; Cell_name.Start = true; break;
            }
        }

        // skip if not used
        if (!Raylib.IsMouseButtonDown(MouseButton.Left)) return;

        // get index of cell
        Vector2 Pos = Raylib.GetMousePosition();
        int Index = (int)Pos.Y / Cell_size.Y * Cell_count.X + (int)Pos.X / Cell_size.X;

        // skip out of bounds
        if (Index < 0 || Index > Cells.Length) return;

        // set cell
        switch (Current_key)
        {
            case KeyboardKey.Kp0: Cells[Index].Reinit(Cell_Type.Nothing); Active_cells.TryAdd(Index, Index); break;
            case KeyboardKey.Kp1: Cells[Index].Reinit(Cell_Type.Sand); Active_cells.TryAdd(Index, Index); break;
            case KeyboardKey.Kp2: Cells[Index].Reinit(Cell_Type.Water); Active_cells.TryAdd(Index, Index); break;
            case KeyboardKey.Kp3: Cells[Index].Reinit(Cell_Type.Wood); Active_cells.TryAdd(Index, Index); break;
            case KeyboardKey.Kp4: Apply_Effect(Effect_Type.Fire, Index); Active_cells.TryAdd(Index, Index); break;
        }

        // update other cells around it
        Add_Neighbours(Index);
    }
    private void Add_Neighbours(int aIndex)
    {
        // direction checker
        bool Up, Down, Left, Right, Updated;

        // validate indicies
        Up = aIndex - Cell_count.X > -1;
        Down = aIndex + Cell_count.X < Cells.Length;
        Left = aIndex % Cell_count.X != 0;
        Right = aIndex % Cell_count.X != Cell_count.X - 1;

        // add to active list
        if (Up) Active_cells.TryAdd(aIndex - Cell_count.X, aIndex - Cell_count.X);
        if (Down) Active_cells.TryAdd(aIndex + Cell_count.X, aIndex + Cell_count.X);
        if (Left) Active_cells.TryAdd(aIndex - 1, aIndex - 1);
        if (Right) Active_cells.TryAdd(aIndex + 1, aIndex + 1);
        if (Down && Left) Active_cells.TryAdd(aIndex + Cell_count.X - 1, aIndex + Cell_count.X - 1);
        if (Down && Right) Active_cells.TryAdd(aIndex + Cell_count.X + 1, aIndex + Cell_count.X + 1);
        if (Up && Left) Active_cells.TryAdd(aIndex - Cell_count.X - 1, aIndex - Cell_count.X - 1);
        if (Up && Right) Active_cells.TryAdd(aIndex - Cell_count.X + 1, aIndex - Cell_count.X + 1);
    }
    
    // helpers
    private bool Simulate_Fall(int aIndex)
    {
        bool Down, Left, Right, Updated = false;

        // validate indicies
        Down = aIndex + Cell_count.X < Cells.Length;
        Left = (aIndex) % Cell_count.X != 0;
        Right = aIndex % Cell_count.X != Cell_count.X - 1;

        // fall according to direction
        if (Down && Cells[aIndex + Cell_count.X].Weight < Cells[aIndex].Weight)
        {
            Swap(aIndex, aIndex + Cell_count.X);
            Updated = true;
        }

        else if (Down && Left && Cells[aIndex + Cell_count.X - 1].Weight < Cells[aIndex].Weight)
        {
            Swap(aIndex, aIndex + Cell_count.X - 1);
            Updated = true;
        }

        else if (Down && Right && Cells[aIndex + Cell_count.X + 1].Weight < Cells[aIndex].Weight)
        {
            Swap(aIndex, aIndex + Cell_count.X + 1);
            Updated = true;
        }

        return Updated;
    }
    private bool Simulate_Flow(int aIndex, bool Dir_up)
    {
        bool Up, Down, Left, Right, Updated = false;

        // validate indicies
        Up = aIndex - Cell_count.X > -1;
        Down = aIndex + Cell_count.X < Cells.Length;
        Left = (aIndex) % Cell_count.X != 0;
        Right = aIndex % Cell_count.X != Cell_count.X - 1;

        // fall according to direction
        if (!Dir_up)
        {
            // Down
            if (Down && Cells[aIndex + Cell_count.X].Weight < Cells[aIndex].Weight)
            {
                Swap(aIndex, aIndex + Cell_count.X);
                Updated = true;
            }

            // Down Left
            else if (Down && Left && Cells[aIndex + Cell_count.X - 1].Weight < Cells[aIndex].Weight)
            {
                Swap(aIndex, aIndex + Cell_count.X - 1);
                Updated = true;
            }

            // Down Right
            else if (Down && Right && Cells[aIndex + Cell_count.X + 1].Weight < Cells[aIndex].Weight)
            {
                Swap(aIndex, aIndex + Cell_count.X + 1);
                Updated = true;
            }
        }

        else
        {
            // Up
            if (Up && Cells[aIndex - Cell_count.X].Weight < Cells[aIndex].Weight)
            {
                Swap(aIndex, aIndex - Cell_count.X);
                Updated = true;
            }

            // Up Left
            else if (Up && Left && Cells[aIndex - Cell_count.X - 1].Weight < Cells[aIndex].Weight)
            {
                Swap(aIndex, aIndex - Cell_count.X - 1);
                Updated = true;
            }

            // Up Right
            else if (Up && Right && Cells[aIndex - Cell_count.X + 1].Weight < Cells[aIndex].Weight)
            {
                Swap(aIndex, aIndex - Cell_count.X + 1);
                Updated = true;
            }
        }

        // Randomize left and right movement
        if (Left && Right && Cells[aIndex - 1].Weight < Cells[aIndex].Weight
        && Cells[aIndex + 1].Weight < Cells[aIndex].Weight)
        {
            Swap(aIndex, aIndex + (Rand.Next(1,3) == 1 ? 1 : -1));
            Updated = true;
        }

        if (Left && Cells[aIndex - 1].Weight < Cells[aIndex].Weight)
        {
            Swap(aIndex, aIndex - 1);
            Updated = true;
        }

        else if (Right && Cells[aIndex + 1].Weight < Cells[aIndex].Weight)
        {
            Swap(aIndex, aIndex + 1);
            Updated = true;
        }

        return Updated;
    }
    private bool Simulate_Heat(int aIndex)
    {
        // initial
        bool Updated = false;
        int Temp = 0;

        return Updated;
    }

    private void Swap(int Index_1, int Index_2)
    {
        // get 1st
        Cell Temp = new Cell();
        Temp.Reinit(Cells[Index_1].Cell_type);

        Cells[Index_1].Reinit(Cells[Index_2].Cell_type);
        Cells[Index_2].Reinit(Temp.Cell_type);
    }

    // drawing
    private void Draw()
    {
        Cell Temp;

        // draw all visible shapes
        for (int i = 0; i < Cells.Length; i++)
        {
            Temp = Cells[i];

            if ((Temp.State & Cell_State.Null) == 0)
                Raylib.DrawRectangle((int)Temp.Shape.X, (int)Temp.Shape.Y, (int)Temp.Shape.Width,
                (int)Temp.Shape.Height, Temp.Shape_color);
        }

        // draw selected key if selected
        Cell_name.Draw();
    }

    // effects
    private void Apply_Effect(Effect_Type aType, int aIndex)
    {
        
    }

    // Enums ---------------------------

    public enum Cell_Type : byte
    {
        Nothing = 0, Sand = 1, Water = 2,
        Wood = 3, Vapour = 4
    }
    public enum Cell_State : byte
    {
        Null = 1 << 0, Static = 1 << 1, Omni_flow = 1 << 2,
        Dir_up = 1 << 3, Dir_left = 1 << 4, Updated = 1 << 5

    }
    public enum Cell_Weight : byte
    {
        Nothing = 0, Water = 10, Oil = 9,
        Acid = 11, Solid = 12
    }
    public enum Effect_Type : byte
    {
        Nothing = 0, Fire = 1
    }
    public enum Index_Finder
    {
        TL = 0, T = 1, TR = 2, R = 3, BR = 4,
        B = 5, BL = 6, L = 7
    }

    // structs -------------------------

    // cell struct
    public struct Cell
    {
        // Vars ----------------------

        // basic info
        public Cell_Type Cell_type;
        public short Temprature;
        public Cell_Weight Weight;

        // state of cell
        public Cell_State State;

        // drawablity
        public Rectangle Shape;
        public Color Shape_color;

        // change after reaction
        public Cell_Type Prev, Next;

        // Functions ------------------

        public Cell(bool Null)
        {
            Cell_type = Cell_Type.Nothing;
            State = Cell_State.Null;
            Weight = Cell_Weight.Nothing;
            Temprature = 30;
            Prev = Next = Cell_Type.Nothing;
            Shape = new Rectangle();
            Shape_color = Color.White;
        }
    
        public void Reinit(Cell_Type aType)
        {
            switch (aType)
            {
                case Cell_Type.Nothing:
                    Cell_type = Cell_Type.Nothing;
                    State = Cell_State.Null;
                    Weight = Cell_Weight.Nothing;
                    Temprature = 30;
                    Prev = Next = Cell_Type.Nothing;
                    break;
                
                case Cell_Type.Sand:
                    Cell_type = Cell_Type.Sand;
                    State = 0;
                    Weight = Cell_Weight.Solid;
                    Temprature = 30;
                    Prev = Next = Cell_Type.Nothing;
                    Shape_color = new Color(194, 178, 128, 255);
                    break;

                case Cell_Type.Vapour:
                    Cell_type = Cell_Type.Vapour;
                    State = Cell_State.Omni_flow | Cell_State.Dir_up;
                    Weight = Cell_Weight.Water;
                    Temprature = 30;
                    Prev = Cell_Type.Water;
                    Next = Cell_Type.Nothing;
                    Shape_color = new Color(191, 207, 212, 255);
                    break;
            
                case Cell_Type.Water:
                    Cell_type = Cell_Type.Water;
                    State = Cell_State.Omni_flow;
                    Weight = Cell_Weight.Water;
                    Temprature = 30;
                    Prev = Cell_Type.Nothing;
                    Next = Cell_Type.Vapour;
                    Shape_color = new Color(64, 124, 255, 255);
                    break;
            
                case Cell_Type.Wood:
                    Cell_type = Cell_Type.Wood;
                    State = Cell_State.Static;
                    Weight = Cell_Weight.Solid;
                    Temprature = 30;
                    Prev = Next = Cell_Type.Nothing;
                    Shape_color = new Color(133, 94, 66, 255);
                    break;
            }
        }
    }

}

// 2D shapes (directly issue draw call as auto batched)
public class Base_Shape_2D
{
    // Vars ----------------------------

    protected Vector2 Position, Origin;
    protected Rectangle Texture_rect;
    protected Color Fill_color;
    protected Texture2D Texture;
    protected float Rotation;

    protected bool Visible, Base_updated, Textured;

    // Functions -----------------------

    // cons
    public Base_Shape_2D()
    {
        Position = new Vector2(0.0f, 0.0f);
        Origin = new Vector2(0.0f, 0.0f);
        Fill_color = Color.White;
        Rotation = 0.0f;
        Visible = true;
        Base_updated = true;
        Textured = false;

        Texture = new Texture2D();
    }

    // setters
    public void Set_Pos(Vector2 aPos)
    {
        Position = aPos;
        Base_updated = true;
    }
    public void Set_Color(Color aCol)
    {
        Fill_color = aCol;
        Base_updated = true;
    }
    public void Set_Texture(Texture2D aTex)
    {
        Texture = aTex;
        Texture_rect = new Rectangle(0.0f, 0.0f, aTex.Width, aTex.Height);

        Base_updated = true;
        Textured = true;
    }
    public void Set_Visible(bool aVisible)
    {
        Visible = aVisible;
        Base_updated = true;
    }
    public void Set_Origin(Vector2 aOrigin)
    {
        Origin = aOrigin;
        Base_updated = true;
    }
    public void Set_Rotation(float aVal)
    {
        Rotation = aVal;
        Base_updated = true;
    }
    public void Set_Tex_Rect(Rectangle aRect)
    {
        Texture_rect = aRect;
        Base_updated = true;
    }
    public void Set_Base_updated(bool aVal)
    {
        Base_updated = aVal;
    }

    // getters
    public Vector2 Get_Pos() { return Position; }
    public Vector2 Get_Origin() { return Origin; }
    public Color Get_Color() { return Fill_color; }
    public Texture2D Get_Texture() { return Texture; }
    public float Get_Rotation() { return Rotation; }
    public bool Is_Visible() { return Visible; }
    public bool Is_Textured() { return Textured; }
    public bool Is_Base_updated() { return Base_updated; }
    public Rectangle Get_Tex_Rect() { return Texture_rect; }

    // remover
    public void Remove_Texture()
    {
        Textured = false;
        Base_updated = true;
    }

    // flag reset
    public void Reset_Base_Updated()
    {
        Base_updated = false;
    }
}

public sealed class My_Rect_Shape : Base_Shape_2D
{
    // Vars ----------------------------

    private Vector2 Size;
    private Rectangle Shape_rect; // maintain for easier drawing
    private bool Updated, Outline_enabled;
    private ushort Outline_tl, Outline_br; // top left and bottom right
    private float Scale;

    // Functions -----------------------

    // cons
    public My_Rect_Shape()
    {
        Size = new Vector2(0.0f, 0.0f);
        Updated = Outline_enabled = false;
        Outline_br = Outline_tl = 0;
        Shape_rect = new Rectangle(0, 0, 0, 0);
        Scale = 1.0f;
    }
    public My_Rect_Shape(Vector2 aPos, Vector2 aSize, Color aCol, bool aVisible, Vector2 aOrigin)
    {
        Position = aPos;
        Size = aSize;
        Fill_color = aCol;
        Origin = aOrigin;
        Rotation = 0.0f;
        Visible = aVisible;
        Base_updated = Outline_enabled = true;
        Updated = true;
        Textured = false;
        Outline_br = Outline_tl = 0;
        Shape_rect = new Rectangle(Position.X, Position.Y, Size.X, Size.Y);
        Scale = 1;
    }

    // setters
    public void Set_Size(Vector2 aSize)
    {
        // store
        Size = aSize;

        // set rect
        Shape_rect.Width = Size.X;
        Shape_rect.Height = Size.Y;

        Updated = true;
    }
    public void Set_Outline(bool aEnable, ushort aThickness)
    {
        Outline_enabled = aEnable;
        Outline_tl = aThickness;
        Outline_br = (ushort)(aThickness * 2);
        Updated = true;
    }
    public void Set_Scale(float aScale)
    {
        Scale = aScale;
        Shape_rect.X = Position.X * aScale;
        Shape_rect.Y = Position.Y * aScale;
        Shape_rect.Width = Size.X * aScale;
        Shape_rect.Height = Size.Y * aScale;

        Updated = true;
    }

    // getters
    public Vector2 Get_Size() { return Size; }
    public Vec2i Get_Outline_Thickness() { return new Vec2i(Outline_tl, Outline_br); }
    public float Get_Scale() { return Scale; }

    // updaer for base shape
    private void Base_Update()
    {
        Shape_rect.X = Position.X;
        Shape_rect.Y = Position.Y;
    }

    public void Draw()
    {
        // skip if not visible
        if (!Visible) return;
        
        // change data connected to base
        if (Base_updated) Base_Update();

        // draw outline if enabled
        Raylib.DrawRectanglePro
        (
            new Rectangle(Shape_rect.X - Outline_tl, Shape_rect.Y - Outline_tl,
            Shape_rect.X + Outline_br, Shape_rect.Y + Outline_br),
            new Vector2(Origin.X, Origin.Y),
            Rotation,
            Color.Black
        );

        // draw acc to tex applied
        if (Textured) Raylib.DrawTexturePro
        (
            Texture,
            Texture_rect,
            Shape_rect,
            new Vector2(Origin.X, Origin.Y),
            Rotation,
            Fill_color
        );
        else Raylib.DrawRectanglePro
        (
            Shape_rect,
            new Vector2(Origin.X, Origin.Y),
            Rotation,
            Fill_color
        );

        // set not Base_Updated once drawn
        Base_updated = Updated = false;
    }
}

// manually set things we needed
public sealed class My_Button : Base_Shape_2D
{
    // Vars ----------------------

    private string Txt;
    private Vector2 Size;
    private byte Font_size;
    private Font Txt_font;
    private Rectangle Shape_rect;
    private bool Draw_outline, Updated;
    private float Outline_size;

    // Functions -----------------

    // cons
    public My_Button(Vector2 aPos, Vector2 aSize, Color aCol, string aTxt, byte aFont_size)
    {
        Position = aPos;
        Size = aSize;
        Fill_color = aCol;
        Txt = aTxt;
        Font_size = aFont_size;
        Draw_outline = false;
        Outline_size = 1;
        Shape_rect.X = aPos.X;
        Shape_rect.Y = aPos.Y;
        Shape_rect.Width = aSize.X;
        Shape_rect.Height = aSize.Y;
        Updated = true;
    }
    public My_Button()
    {
        Position = new Vector2(0,0);
        Size = new Vector2(1,1);
        Txt = null;
        Font_size = 24;
        Txt = "";
        Draw_outline = false;
        Outline_size = 1;
        Shape_rect.X = Position.X;
        Shape_rect.Y = Position.Y;
        Shape_rect.Width = Size.X;
        Shape_rect.Height = Size.Y;
        Updated = true;
    }

    // setters
    public void Set_Size(Vector2 aSize)
    {
        Updated = true;
        Size = aSize;

        Shape_rect.Width = Size.X;
        Shape_rect.Height = Size.Y;
    }
    public void Set_Text(string aTxt)
    {
        Updated = true;
        Txt = aTxt;
    }
    public void Set_Font_Size(byte aSize)
    {
        Updated = true;
        Font_size = aSize;
    }
    public void Set_Font(Font aFont)
    {
        Updated = true;
        Txt_font = aFont;
    }
    public void Set_Outline(bool aOutline, byte aSize)
    {
        Draw_outline = aOutline;
        Outline_size = aSize;

        Updated = true;
    }

    // getters
    public Vector2 Get_Size() { return Size; }
    public string Get_Text() { return Txt; }
    public byte Get_Font_Size() { return Font_size; }
    public Font Get_Font() { return Txt_font; }

    // click checks
    public bool Is_Clicked()
    {
        // update pos if needed
        if (Updated)
        {
            Shape_rect.X = Position.X;
            Shape_rect.Y = Position.Y;
        }
        
        // get info
        return Raylib.IsMouseButtonPressed(MouseButton.Left) &&
        Utility.Is_Inside(Raylib.GetMousePosition(), Shape_rect);
    }

    private void Update_Data()
    {
        Shape_rect.X = Position.X;
        Shape_rect.Y = Position.Y;
    }

    // draw
    public void Draw()
    {
        // skip if not visible
        if (!Visible) return;

        // base class data updated
        if (Base_updated) Update_Data();

        // outline if needed
        if (Draw_outline)
            Raylib.DrawRectanglePro(new Rectangle
            (Position.X - Outline_size, Position.Y - Outline_size, Size.X + Outline_size * 2, Size.Y + Outline_size * 2),
            Origin, Rotation, Color.Black);

        // draw rect
        Raylib.DrawRectanglePro(new Rectangle(Position.X, Position.Y, Size.X, Size.Y)
        , Origin, Rotation, Fill_color);

        // then txt
        if (Txt.Length > 0) Raylib.DrawText(Txt, (int)Position.X, (int)Position.Y, Font_size, Color.Black);

        // mark done
        Updated = false;
    }
}

