namespace LDtkTypes;

// This file was automatically generated, any modifications will be lost!
#pragma warning disable

using LDtk;
using Microsoft.Xna.Framework;

public partial class ClosingGate : ILDtkEntity
{
    public static ClosingGate Default() => new()
    {
        Identifier = "ClosingGate",
        Uid = 1524,
        Size = new Vector2(8f, 48f),
        Pivot = new Vector2(0f, 0f),
        SmartColor = new Color(138, 143, 152, 255),

    };

    public string Identifier { get; set; }
    public System.Guid Iid { get; set; }
    public int Uid { get; set; }
    public Vector2 Position { get; set; }
    public Vector2 Size { get; set; }
    public Vector2 Pivot { get; set; }
    public Rectangle Tile { get; set; }

    public Color SmartColor { get; set; }

    public Vector2 TriggerTopLeft { get; set; }
    public Vector2 TriggerBottomRight { get; set; }
}
#pragma warning restore
