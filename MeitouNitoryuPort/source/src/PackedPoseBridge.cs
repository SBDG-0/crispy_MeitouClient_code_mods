using System.Numerics;
using HarmonyLib;
using Meitou.Data.Characters;

namespace Meitou.Nitoryu;

// Delegate to the engine's own layout accessors; do not assume a SIMD lane width.
internal static class PackedPoseBridge
{
    delegate Vector3 ReadPosition(ReadOnlySpan<float> values, int bone);
    delegate Quaternion ReadRotation(ReadOnlySpan<float> values, int bone);
    delegate void WritePosition(Span<float> values, int bone, Vector3 position);
    delegate void WriteRotation(Span<float> values, int bone, Quaternion rotation);
    static ReadPosition _position = null!;
    static ReadRotation _rotation = null!;
    static WritePosition _setPosition = null!;
    static WriteRotation _setRotation = null!;
    [ThreadStatic] static Vector3[]? _positions;
    [ThreadStatic] static Quaternion[]? _rotations;

    internal static void Bind()
    {
        var type = typeof(PoseScratch).Assembly.GetType("Meitou.Data.Characters.BoneLanes", true)!;
        _position = AccessTools.Method(type,"Position").CreateDelegate<ReadPosition>();
        _rotation = AccessTools.Method(type,"Rotation").CreateDelegate<ReadRotation>();
        _setPosition = AccessTools.Method(type,"SetPosition").CreateDelegate<WritePosition>();
        _setRotation = AccessTools.Method(type,"SetRotation").CreateDelegate<WriteRotation>();
    }

    internal static (Quaternion[] Rotations, Vector3[] Positions) Read(float[] packed, int count)
    {
        if (_positions is null || _positions.Length != count) _positions = new Vector3[count];
        if (_rotations is null || _rotations.Length != count) _rotations = new Quaternion[count];
        for (int i=0;i<count;i++) { _positions[i]=_position(packed,i); _rotations[i]=_rotation(packed,i); }
        return (_rotations,_positions);
    }

    internal static void Write(float[] packed, Quaternion[] rotations, Vector3[] positions)
    {
        for (int i=0;i<positions.Length;i++) { _setPosition(packed,i,positions[i]); _setRotation(packed,i,rotations[i]); }
    }
}
